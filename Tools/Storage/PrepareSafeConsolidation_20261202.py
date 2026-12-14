"""Build a guarded plan for the existing historical-evidence consolidation tool."""
import ctypes
import gzip
import hashlib
import json
import os
import shutil
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SURVEY = ROOT / 'Docs/DevelopmentRoadmap/SafeCleanup_20261202_01'
OUT = ROOT / 'Docs/DevelopmentRoadmap/EvidenceDedup_20261202_01'
if OUT.exists():
    raise RuntimeError('Preserve previous preparation')
OUT.mkdir()
load = lambda p: json.loads(p.read_text(encoding='utf-8-sig'))
with gzip.open(SURVEY / 'DuplicateContent.json.gz', 'rt', encoding='utf-8') as f:
    groups = json.load(f)
blocked = {x['path'].lower() for x in load(ROOT / 'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01/CaptureRemovalFiles.json')}
cutoff = time.time() - 48 * 3600
protected_paths = ['AGENTS.md', 'Docs/DevelopmentRoadmap/CurrentTaskState.json',
                   'Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md',
                   'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md',
                   'ArtDirection/assets.jsonl', 'Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt']

def digest(p):
    h = hashlib.sha256()
    with open(p, 'rb') as f:
        while b := f.read(1024 * 1024): h.update(b)
    return h.hexdigest()

def info(rel):
    p = ROOT / rel
    if not rel.startswith('Docs/') or rel.lower() in blocked or p.suffix.lower() != '.png':
        return None
    # Reject junctions and links in every component, even if the final file is normal.
    for part in [p, *p.parents]:
        if part == ROOT: break
        if os.lstat(part).st_file_attributes & 0x400: return None
    s = os.stat(p)
    if s.st_mtime >= cutoff: return None
    return {'size': s.st_size, 'mtime': str(s.st_mtime_ns), 'ino': str(s.st_ino),
            'dev': str(s.st_dev), 'nlink': s.st_nlink}

operations = []
inventory = {}
for g in groups:
    copies = []
    for c in g['copies']:
        # Existing multi-link bodies are retained, not replaced: they may also serve backups.
        if c['links'] != 1 or len(c['paths']) != 1: continue
        rel = c['paths'][0]
        s = info(rel)
        if s and s['nlink'] == 1 and s['ino'] == str(c['inode']) and s['size'] == g['bytes']:
            copies.append((rel, s))
    if len(copies) < 2: continue
    copies.sort()
    canonical, expected = copies[0]
    inventory[canonical] = {'path': canonical, **expected}
    for candidate, state in copies[1:]:
        inventory[candidate] = {'path': candidate, **state}
        operations.append({'canonical': canonical, 'candidate': candidate,
                           'sha256': g['sha256'], 'bytes': g['bytes'], 'kind': 'image',
                           'canonicalExpected': expected, 'expected': state})
protected = [{'path': p, 'sha256': digest(ROOT / p)} for p in protected_paths]
for p in protected_paths:
    target = OUT / 'BeforeMetadata' / p
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(ROOT / p, target)
plan = {'operations': operations, 'inventory': list(inventory.values()), 'protected': protected,
        'cutoff': cutoff, 'scope': 'Historical PNGs only. All paths/content retained. No previously blocked paths, builds, backups, source assets, mutable documents or recent files.'}
with gzip.open(OUT / 'Plan.json.gz', 'wt', encoding='utf-8') as f:
    json.dump(plan, f, separators=(',', ':'))
summary = {'operations': len(operations), 'redundantLogicalBytes': sum(x['bytes'] for x in operations),
           'protected': protected, 'freeBefore': shutil.disk_usage(ROOT).free,
           'authority': 'User 2026-12-02: remove unnecessary project documents/images. Safe alternative retains every historical evidence path and exact contents.',
           'blockedInstallerRemoval': 'PowerShell Remove-Item of Blender ZIP rejected before CreateProcess, blocked by policy. No retry or alternate deletion.'}
(OUT / 'Preparation.json').write_text(json.dumps(summary, indent=2), encoding='utf-8')
(SURVEY / 'BlockedInstallerRemoval.json').write_text(json.dumps({'executed': False, 'removed': False,
    'path': '.phase-tools/blender-4.5.15-windows-x64.zip', 'bytes': 398649826,
    'verifiedExtractedFiles': 5524, 'extractedBytes': 924669131,
    'reason': 'Automatic review rejected Remove-Item before CreateProcess: blocked by policy. No retry.'}, indent=2), encoding='utf-8')
print(json.dumps({'operations': summary['operations'], 'redundantLogicalBytes': summary['redundantLogicalBytes'],
                  'excludedBlockedCapturePaths': len(blocked), 'freeBefore': summary['freeBefore']}))
