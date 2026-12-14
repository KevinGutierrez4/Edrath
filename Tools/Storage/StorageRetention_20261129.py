"""Explicit build-retention inventory and lossless historical-log NTFS compression.

No build deletion here: the reviewed allowlist is executed by native PowerShell.
No asset, package, project-setting, image, report or original evidence bytes edited.
"""
import ctypes
import datetime as dt
import gzip
import hashlib
import json
import os
from pathlib import Path
import shutil
import sys

ROOT = Path('C:/Users/Kevin/EDRARH').resolve()
AUDIT = ROOT / 'Docs/DevelopmentRoadmap/StorageCleanup_20261129_01'
REMOVE = [f'edrath-f9-cumulative-20261127-{n:02}' for n in range(5, 10)] + [
    'edrath-f9-cumulative-20261128-06',
    'edrath-f9-cumulative-20261128-07',
    'edrath-f9-cumulative-20261128-08',
    'edrath-f9-cumulative-20261129-01',
]
KEEP = ['edrath-f9-cumulative-20261129-02', 'edrath-f9-cumulative-20261128-05',
        'edrath-f9-cumulative-20261122-04', 'edrath-f7-integrated-20261117-01']
assert Path.cwd().resolve() == ROOT


def stamp():
    return dt.datetime.now(dt.timezone.utc).isoformat()


def relative(p):
    return p.relative_to(ROOT).as_posix()


def sha(p):
    h = hashlib.sha256()
    with p.open('rb') as f:
        for b in iter(lambda: f.read(1024 * 1024), b''):
            h.update(b)
    return h.hexdigest()


def write(name, value):
    p = AUDIT / name
    if p.suffix == '.gz':
        with gzip.open(p, 'xt', encoding='utf-8') as f:
            json.dump(value, f, ensure_ascii=False)
    else:
        with p.open('x', encoding='utf-8') as f:
            json.dump(value, f, ensure_ascii=False, indent=2)


def read(name):
    p = AUDIT / name
    if p.suffix == '.gz':
        with gzip.open(p, 'rt', encoding='utf-8') as f:
            return json.load(f)
    return json.loads(p.read_text(encoding='utf-8-sig'))


def files(folder):
    stack = [folder]
    while stack:
        for p in stack.pop().iterdir():
            s = p.lstat()
            if p.is_symlink() or getattr(s, 'st_file_attributes', 0) & 0x400:
                raise RuntimeError(f'Reparse point forbidden: {p}')
            if p.is_dir():
                stack.append(p)
            elif p.is_file():
                yield p, s


def build_inventory(name):
    folder = (ROOT / 'Builds/Windows' / name).resolve(strict=True)
    assert folder.parent == (ROOT / 'Builds/Windows').resolve()
    rows = []
    for p, s in files(folder):
        rows.append({'path': relative(p), 'bytes': s.st_size, 'mtimeNs': s.st_mtime_ns,
                     'sha256': sha(p), 'links': s.st_nlink})
    return {'name': name, 'path': relative(folder), 'absolute': str(folder),
            'files': len(rows), 'bytes': sum(r['bytes'] for r in rows), 'entries': rows}


if sys.argv[1] == 'plan':
    AUDIT.mkdir(exist_ok=False)
    write('Authorization.json', {
        'utc': stamp(), 'user': 'hace lo que dice aqui elimina las builds y lo que dice en documentos',
        'removeExactBuildFolders': REMOVE, 'keepExactBuildFolders': KEEP,
        'docs': 'Create phase index/summary; lossless NTFS compression of large historical JSON/XML/CSV/log only. Preserve reports/images/evidence/paths.',
        'noPayloadBackup': 'User explicitly authorized disposal of nine obsolete executable distributions; retain all hashes, build/test results and four recovery/reference distributions.',
        'noGameChanges': True,
    })
    disk = shutil.disk_usage(ROOT)
    write('DiskBefore.json', {'utc': stamp(), 'free': disk.free, 'total': disk.total})
    builds = []
    for name in REMOVE + KEEP:
        item = build_inventory(name)
        builds.append(item)
        print(json.dumps({'inventoried': name, 'files': item['files'], 'bytes': item['bytes']}), flush=True)
    write('BuildInventory.json.gz', builds)
    write('BuildPlan.json', {'utc': stamp(), 'remove': [{k: b[k] for k in ('name', 'path', 'absolute', 'files', 'bytes')} for b in builds if b['name'] in REMOVE],
                             'keep': [{k: b[k] for k in ('name', 'path', 'absolute', 'files', 'bytes')} for b in builds if b['name'] in KEEP],
                             'removeLogicalBytes': sum(b['bytes'] for b in builds if b['name'] in REMOVE)})
    before = AUDIT / 'BeforeMetadata'
    before.mkdir()
    backups = []
    for rel in ['Docs/DevelopmentRoadmap/CurrentTaskState.json', 'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']:
        p = ROOT / rel
        dest = before / p.name
        shutil.copy2(p, dest)
        h = sha(p)
        assert sha(dest) == h
        backups.append({'path': rel, 'backup': relative(dest), 'sha256': h})
    write('MetadataBackupManifest.json', backups)
    protected = []
    for rel in ['AGENTS.md', 'ArtDirection/assets.jsonl', 'Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md',
                'Docs/Checklists/Sources/Checklist_Maestro_Definitivo_20261108.original.txt',
                'Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt']:
        p = ROOT / rel
        protected.append({'path': rel, 'sha256': sha(p)})
    write('ProtectedFiles.json', protected)
    print('Build inventory and metadata backups ready', flush=True)

elif sys.argv[1] == 'docs-plan':
    rows = []
    for p, s in files(ROOT / 'Docs'):
        if AUDIT in p.parents:
            continue
        rows.append({'path': relative(p), 'bytes': s.st_size, 'mtimeNs': s.st_mtime_ns,
                     'ino': s.st_ino, 'dev': s.st_dev, 'links': s.st_nlink,
                     'compressed': bool(getattr(s, 'st_file_attributes', 0) & 0x800)})
    write('DocsBefore.json.gz', rows)
    groups = {}
    for r in rows:
        groups.setdefault((r['dev'], r['ino']), []).append(r)
    cutoff = dt.datetime(2026, 11, 29, 4, tzinfo=dt.timezone.utc).timestamp() * 1e9
    candidates, skipped = [], {'alreadyCompressed': 0, 'linksOutsideDocs': 0, 'current': 0}
    for group in groups.values():
        r = group[0]
        if Path(r['path']).suffix.lower() not in ('.json', '.xml', '.csv', '.log') or r['bytes'] < 131072:
            continue
        if r['compressed']:
            skipped['alreadyCompressed'] += 1
            continue
        if r['links'] != len(group):
            skipped['linksOutsideDocs'] += 1
            continue
        if any(x['mtimeNs'] >= cutoff or '/FirstLamentFinish_20261128_01/' in x['path'] or '/CurrentTaskState.json' in x['path'] for x in group):
            skipped['current'] += 1
            continue
        candidates.append({'canonical': r, 'aliases': [x['path'] for x in group]})
    write('CompressionPlan.json.gz', {'utc': stamp(), 'cutoffUtc': '2026-11-29T04:00:00Z',
                                      'minBytes': 131072, 'candidates': candidates, 'skipped': skipped})
    print(json.dumps({'docsFiles': len(rows), 'uniqueCandidates': len(candidates),
                      'logicalUniqueCandidateBytes': sum(x['canonical']['bytes'] for x in candidates), 'skipped': skipped}), flush=True)

elif sys.argv[1] == 'compress':
    plan = read('CompressionPlan.json.gz')
    kernel = ctypes.WinDLL('kernel32', use_last_error=True)
    kernel.CreateFileW.argtypes = [ctypes.c_wchar_p, ctypes.c_uint32, ctypes.c_uint32, ctypes.c_void_p, ctypes.c_uint32, ctypes.c_uint32, ctypes.c_void_p]
    kernel.CreateFileW.restype = ctypes.c_void_p
    kernel.DeviceIoControl.argtypes = [ctypes.c_void_p, ctypes.c_uint32, ctypes.c_void_p, ctypes.c_uint32, ctypes.c_void_p, ctypes.c_uint32, ctypes.POINTER(ctypes.c_uint32), ctypes.c_void_p]
    kernel.CloseHandle.argtypes = [ctypes.c_void_p]
    kernel.GetCompressedFileSizeW.argtypes = [ctypes.c_wchar_p, ctypes.POINTER(ctypes.c_uint32)]
    kernel.GetCompressedFileSizeW.restype = ctypes.c_uint32

    def allocated(p):
        high = ctypes.c_uint32()
        ctypes.set_last_error(0)
        low = kernel.GetCompressedFileSizeW(str(p), ctypes.byref(high))
        if low == 0xffffffff and ctypes.get_last_error():
            raise ctypes.WinError(ctypes.get_last_error())
        return high.value * 4294967296 + low

    def compress(p):
        handle = kernel.CreateFileW(str(p), 0xC0000000, 1, None, 3, 0x80, None)
        if handle == ctypes.c_void_p(-1).value:
            raise ctypes.WinError(ctypes.get_last_error())
        try:
            fmt, returned = ctypes.c_uint16(1), ctypes.c_uint32()
            if not kernel.DeviceIoControl(handle, 0x9C040, ctypes.byref(fmt), 2, None, 0, ctypes.byref(returned), None):
                raise ctypes.WinError(ctypes.get_last_error())
        finally:
            kernel.CloseHandle(handle)

    successes, failures = [], []
    with (AUDIT / 'CompressionJournal.jsonl').open('x', encoding='utf-8') as journal:
        for i, item in enumerate(plan['candidates']):
            r, aliases = item['canonical'], item['aliases']
            p = ROOT / r['path']
            try:
                s = p.stat()
                assert (s.st_size, s.st_mtime_ns, s.st_ino, s.st_dev, s.st_nlink) == (r['bytes'], r['mtimeNs'], r['ino'], r['dev'], r['links']), 'File changed after planning'
                assert all((ROOT / a).stat().st_ino == s.st_ino for a in aliases)
                h, before = sha(p), allocated(p)
                compress(p)
                after = allocated(p)
                assert sha(p) == h and p.stat().st_size == r['bytes'], 'Content changed'
                assert all((ROOT / a).stat().st_ino == s.st_ino for a in aliases), 'Hardlink identity changed'
                row = {'path': r['path'], 'aliases': aliases, 'sha256': h, 'logicalBytes': r['bytes'],
                       'physicalBefore': before, 'physicalAfter': after, 'saved': before - after, 'contentUnchanged': True}
                successes.append(row)
                journal.write(json.dumps({'type': 'compressed', **row}) + '\n')
            except Exception as e:
                row = {'path': r['path'], 'error': str(e)}
                failures.append(row)
                journal.write(json.dumps({'type': 'failed', **row}) + '\n')
            journal.flush()
            if i % 100 == 0:
                print(json.dumps({'processed': i + 1, 'total': len(plan['candidates']), 'failed': len(failures)}), flush=True)
    result = {'utc': stamp(), 'method': 'Native NTFS FSCTL_SET_COMPRESSION (default format); transparent, reversible, no archive relocation',
              'uniqueCompressedFiles': len(successes), 'pathsPreserved': sum(len(r['aliases']) for r in successes),
              'measuredPhysicalBytesSaved': sum(r['saved'] for r in successes), 'failures': failures,
              'contentHashesUnchanged': all(r['contentUnchanged'] for r in successes), 'noImageOrReportBytesEdited': True}
    write('CompressionResult.json', result)
    print(json.dumps(result), flush=True)
    if failures:
        sys.exit(2)
elif sys.argv[1] == 'verify':
    blocked = (AUDIT / 'BuildRemovalBlocked.json').exists()
    if blocked:
        assert not (AUDIT / 'DeletionJournal.jsonl').exists(), 'Unexpected deletion after review rejection'
        removed_names = set()
    else:
        build_result = read('BuildRemovalResult.json')
        removed_names = {r['name'] for r in build_result['removed']}
        assert removed_names == set(REMOVE)
    inventories = read('BuildInventory.json.gz')
    kept, untouched_candidates, errors = [], [], []
    for b in inventories:
        folder = ROOT / b['path']
        if b['name'] in removed_names:
            actual = list(folder.iterdir())
            assert len(actual) == 1 and actual[0].name == 'PAYLOAD_REMOVED.txt', 'Old payload remains'
            continue
        actual = {relative(p): s for p, s in files(folder)}
        changed = [r['path'] for r in b['entries'] if r['path'] not in actual or
                   (actual[r['path']].st_size, actual[r['path']].st_mtime_ns) != (r['bytes'], r['mtimeNs'])]
        extra = sorted(set(actual) - {r['path'] for r in b['entries']})
        exe = next(r for r in b['entries'] if r['path'].endswith('/Edrath.exe'))
        exe_hash = sha(ROOT / exe['path'])
        ok = not changed and not extra and exe_hash == exe['sha256']
        row = {'name': b['name'], 'passed': ok, 'files': len(actual), 'changed': changed,
                     'extra': extra, 'exeSha256': exe_hash,
                     'verification': 'Complete file-set/size/mtime comparison; executable SHA-256 reread. Full pre-removal hashes retained for every file.'}
        (kept if b['name'] in KEEP else untouched_candidates).append(row)
        if not ok:
            errors.append({'build': b['name'], 'reason': 'Retention verification failed'})
    exceptions = {'Docs/DevelopmentRoadmap/CurrentTaskState.json', 'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'}
    old = read('DocsBefore.json.gz')
    missing, changed = [], []
    for r in old:
        if r['path'] in exceptions:
            continue
        p = ROOT / r['path']
        try:
            s = p.stat()
            if (s.st_size, s.st_mtime_ns, s.st_dev, s.st_ino) != (r['bytes'], r['mtimeNs'], r['dev'], r['ino']):
                changed.append(r['path'])
        except FileNotFoundError:
            missing.append(r['path'])
    protected = []
    for r in read('ProtectedFiles.json'):
        ok = sha(ROOT / r['path']) == r['sha256']
        protected.append({'path': r['path'], 'sha256Unchanged': ok})
        if not ok:
            errors.append({'path': r['path'], 'reason': 'Protected hash changed'})
    backups = read('MetadataBackupManifest.json')
    for b in backups:
        assert sha(ROOT / b['backup']) == b['sha256'], 'Backup content changed'
    before_state = json.loads((AUDIT / 'BeforeMetadata/CurrentTaskState.json').read_text(encoding='utf-8-sig'))
    after_state = json.loads((ROOT / 'Docs/DevelopmentRoadmap/CurrentTaskState.json').read_text(encoding='utf-8-sig'))
    phase_state_unchanged = all(after_state.get(k) == v for k, v in before_state.items())
    compression = read('CompressionResult.json')
    result = {'utc': stamp(), 'passed': not errors and not missing and not changed and phase_state_unchanged and not compression['failures'],
              'retainedBuilds': kept, 'removedPayloads': len(removed_names), 'protectedFiles': protected,
              'buildDeletionBlocked': blocked, 'untouchedCandidateBuilds': untouched_candidates,
              'requestedBuildCleanupCompleted': not blocked,
              'originalDocsChecked': len(old), 'missingOriginalDocs': missing, 'changedOriginalDocsMetadata': changed,
              'originalPhaseStateUnchanged': phase_state_unchanged, 'metadataBackupsVerified': len(backups),
              'compression': compression, 'errors': errors,
              'diskAfter': {'free': shutil.disk_usage(ROOT).free, 'total': shutil.disk_usage(ROOT).total}}
    write('IntegrityVerification.json', result)
    print(json.dumps({k: result[k] for k in ('passed', 'removedPayloads', 'originalDocsChecked', 'missingOriginalDocs', 'changedOriginalDocsMetadata', 'errors', 'diskAfter')}), flush=True)
    if not result['passed']:
        sys.exit(2)
else:
    raise ValueError('plan / docs-plan / compress / verify')
