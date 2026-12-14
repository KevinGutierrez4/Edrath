"""Select expendable screenshots from superseded completed runs; no deletion."""
import collections, ctypes, gzip, hashlib, json, os, re, shutil, time
from html.parser import HTMLParser
from pathlib import Path
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Docs/DevelopmentRoadmap/RetiredScreenshots_20261202_01'
if OUT.exists(): raise RuntimeError('Preserve existing plan')
OUT.mkdir(parents=True)
protected, protected_dirs = set(), set()
image_ext = {'.png', '.jpg', '.jpeg', '.webp'}
def key(p): return str(p.resolve()).casefold()
def link(raw, owner):
    if not isinstance(raw, str) or raw.startswith(('http:', 'https:', 'data:', 'mailto:', '#')): return
    value = unquote(raw.split('#')[0].split('?')[0]).strip('<> ')
    p = Path(value)
    if not p.is_absolute(): p = ROOT / value if value.startswith(('Docs/', 'ArtDirection/')) else owner.parent / value
    try:
        if p.is_file() and p.suffix.lower() in image_ext: protected.add(key(p))
        elif p.is_dir() and re.search(r'(?:[0-9a-f]{32}|-player|play-\d[^/]*|run-posture-play-\d[^/]*)$', p.name): protected_dirs.add(key(p))
    except OSError: pass
class Links(HTMLParser):
    def handle_starttag(self, tag, attrs):
        for name, value in attrs:
            if name in ('src', 'href') and value: link(value, self.owner)
skip = ('Storage', 'UnusedCleanup', 'EvidenceDedup', 'SafeCleanup', 'RetiredScreenshots', 'Phase1To4DocsCleanup', 'Before')
for top in ['Docs', 'ArtDirection']:
    for base, dirs, names in os.walk(ROOT / top):
        dirs[:] = [d for d in dirs if not d.startswith(skip) and not (os.lstat(Path(base)/d).st_file_attributes & 0x400)]
        for name in names:
            p = Path(base)/name
            if p.suffix.lower() not in ('.md', '.html'): continue
            text = p.read_text(encoding='utf-8-sig', errors='replace')
            if p.suffix.lower() == '.html':
                parser = Links(); parser.owner = p; parser.feed(text)
            else:
                for match in re.finditer(r'\]\(([^)\n]+)\)', text): link(match[1], p)
def strings(value):
    if isinstance(value, str): yield value
    elif isinstance(value, dict):
        for v in value.values(): yield from strings(v)
    elif isinstance(value, list):
        for v in value: yield from strings(v)
with (ROOT/'ArtDirection/assets.jsonl').open(encoding='utf-8-sig') as f:
    for line in f:
        if line.strip():
            for s in strings(json.loads(line)): link(s, ROOT/'ledger-owner')
state = ROOT/'Docs/DevelopmentRoadmap/CurrentTaskState.json'
for s in strings(json.loads(state.read_text(encoding='utf-8-sig'))):
    if s.startswith('Docs/'):
        p = ROOT/s
        if p.is_dir(): protected_dirs.add(key(p))
        else: link(s, ROOT/'state-owner')
blocked = {x['path'].casefold() for x in json.loads((ROOT/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01/CaptureRemovalFiles.json').read_text(encoding='utf-8-sig'))}
def read(p):
    try: return json.loads(p.read_text(encoding='utf-8-sig'))
    except (OSError, ValueError): return None
families = collections.defaultdict(list)
def completed(folder):
    for name in ['result.json', 'Result.json']:
        j = read(folder/name)
        if isinstance(j, dict) and not j.get('error') and (j.get('success') is True or j.get('completed') is True):
            return name + ': success/completed, no error'
    return None
for base in (ROOT/'Docs/Phase9').glob('*/Play'):
    for p in base.iterdir():
        if not p.is_dir() or not re.fullmatch('[0-9a-f]{32}', p.name): continue
        proof = completed(p)
        # This precise harness writes Scope.txt only after its asserted motor journey.
        if not proof and base.parent.name == 'FirstLamentMapIntegration_20261127_01' and (p/'Scope.txt').is_file():
            proof = 'FirstLamentMapAcceptance Scope.txt written after assertions; no claim of new test execution'
        if proof: families[str(base)].append((p, proof))
for base in (ROOT/'Docs/Phase9').glob('*/Players'):
    for p in base.iterdir():
        if p.is_dir() and (proof := completed(p)): families[str(base)].append((p, proof))
base = ROOT/'Docs/Verification/WindowsBuilds'
for p in base.iterdir():
    if p.is_dir() and p.name.endswith('-player') and (proof := completed(p)):
        family = re.sub(r'-\d{8}.*$', '', p.name)
        families['windows:'+family].append((p, proof))
for p in (ROOT/'Docs/VisualAuditAndCamera/Evidence').glob('run-posture-play-*'):
    j = read(p/'index.json')
    if isinstance(j,dict) and isinstance(j.get('corrected'), bool) and len(j.get('entries',[])) == (640 if j['corrected'] else 256):
        families['running-posture:'+str(j['corrected'])].append((p,'Complete index written after all assertions: '+str(len(j['entries']))+' diagnostic frames'))
for p in (ROOT/'Docs/Verification/ChargedSpecial').glob('play-*'):
    j = read(p/'index.json')
    if isinstance(j,dict) and len(j.get('entries',[])) == 512:
        families['charged-special'].append((p,'Complete 512-frame diagnostic index; historical, no new tests claimed'))
cutoff = time.time()-48*3600
targets, retained, runs = [], [], []
reasons = collections.Counter()
get_alloc = ctypes.windll.kernel32.GetCompressedFileSizeW
get_alloc.argtypes = [ctypes.c_wchar_p, ctypes.POINTER(ctypes.c_ulong)]
get_alloc.restype = ctypes.c_ulong
for family, rows in families.items():
    rows.sort(key=lambda x:x[0].stat().st_mtime, reverse=True)
    retained.extend(p.relative_to(ROOT).as_posix() for p,_ in rows[:2])
    for folder, proof in rows[2:]:
        if any(key(folder)==q or key(folder).startswith(q+os.sep) for q in protected_dirs): reasons['current-state-or-linked-run']+=1; continue
        selected = 0
        for p in folder.rglob('*.png'):
            rel = p.relative_to(ROOT).as_posix(); s = p.stat()
            if rel.casefold() in blocked or key(p) in protected: reasons['registry-gallery-or-blocked']+=1; continue
            if s.st_mtime >= cutoff: reasons['recent']+=1; continue
            if re.search(r'before|after|compar|baseline|negative|fail|error', str(p.relative_to(folder)), re.I): reasons['comparison-or-negative']+=1; continue
            if any(os.lstat(x).st_file_attributes & 0x400 for x in [p,*p.parents] if x.is_relative_to(ROOT)): raise RuntimeError('Reparse point')
            h = hashlib.sha256(p.read_bytes()).hexdigest()
            hi = ctypes.c_ulong(); lo = get_alloc(str(p),ctypes.byref(hi)); allocated = (hi.value<<32)|lo
            targets.append({'path':rel,'bytes':s.st_size,'sha256':h,'inode':str(s.st_ino),'links':s.st_nlink,'allocated':allocated,
                            'run':folder.relative_to(ROOT).as_posix(),'reason':'Superseded completed-run screenshot; all textual results retained; two latest complete runs and linked/registered/comparison images protected.'})
            selected += 1
        if selected: runs.append({'path':folder.relative_to(ROOT).as_posix(),'family':family,'proof':proof,'images':selected})
counts = collections.Counter(x['inode'] for x in targets)
objects = {x['inode']:x for x in targets}
physical = sum(x['allocated'] for inode,x in objects.items() if counts[inode] == x['links'])
plan = {'targets':targets,'retainedLatestRuns':retained,'runs':runs,'exclusions':dict(reasons),
        'logicalBytes':sum(x['bytes'] for x in targets),'estimatedReleasableAllocatedBytes':physical,
        'scope':'Only expendable PNGs in three authorized Docs roots. No text logs, XML/JSON results, failures, comparison pairs, original source assets, GDD or backups removed.',
        'authority':'User 2026-12-02: remove no-longer-useful or currently low-relevance files from Phase9, Verification and VisualAuditAndCamera.',
        'freeBefore':shutil.disk_usage(ROOT).free}
with gzip.open(OUT/'RemovalPlan.json.gz','wt',encoding='utf-8') as f:json.dump(plan,f,separators=(',',':'))
summary = {k:v for k,v in plan.items() if k!='targets'}
summary['images'] = len(targets)
(OUT/'Summary.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
print(json.dumps({'images':len(targets),'runs':len(runs),'logicalBytes':plan['logicalBytes'],
                  'estimatedReleasableAllocatedBytes':physical,'freeBefore':plan['freeBefore'],'exclusions':dict(reasons)}),flush=True)
