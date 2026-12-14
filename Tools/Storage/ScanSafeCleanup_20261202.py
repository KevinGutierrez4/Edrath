"""Read-only duplicate survey; writes evidence, never removes project files."""
import collections
import gzip
import hashlib
import json
import os
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Docs/DevelopmentRoadmap/SafeCleanup_20261202_01'
OUT.mkdir(parents=True, exist_ok=True)

def sha(path):
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        while block := f.read(1024 * 1024):
            h.update(block)
    return h.hexdigest()

sizes = collections.defaultdict(dict)
files = 0
for top in ['Docs', 'Evidence']:
    for base, dirs, names in os.walk(ROOT / top, followlinks=False):
        dirs[:] = [d for d in dirs if not (os.lstat(Path(base) / d).st_file_attributes & 0x400)]
        for name in names:
            p = Path(base) / name
            if OUT in p.parents:
                continue
            s = os.stat(p)
            if s.st_file_attributes & 0x400 or s.st_size < 256 * 1024:
                continue
            files += 1
            key = (s.st_dev, s.st_ino)
            sizes[s.st_size].setdefault(key, []).append(p.relative_to(ROOT).as_posix())
print(json.dumps({'stage': 'inventory', 'files': files, 'sizeGroups': len(sizes)}), flush=True)
groups = []
checked = 0
for size, objects in sorted(sizes.items(), reverse=True):
    if len(objects) < 2:
        continue
    hashes = collections.defaultdict(list)
    for identity, paths in objects.items():
        hashes[sha(ROOT / paths[0])].append({'inode': identity[1], 'paths': paths,
                                          'links': os.stat(ROOT / paths[0]).st_nlink})
        checked += 1
    for digest, copies in hashes.items():
        if len(copies) > 1:
            groups.append({'bytes': size, 'sha256': digest, 'copies': copies})
    if checked % 500 < len(objects):
        print(json.dumps({'stage': 'hashing', 'objects': checked, 'groups': len(groups)}), flush=True)
with gzip.open(OUT / 'DuplicateContent.json.gz', 'wt', encoding='utf-8') as f:
    json.dump(groups, f, separators=(',', ':'))
summary = {'filesConsidered': files, 'objectsHashed': checked, 'duplicateGroups': len(groups),
           'extraLogicalBytes': sum(g['bytes'] * (len(g['copies']) - 1) for g in groups),
           'largest': sorted(groups, key=lambda g: -g['bytes'] * (len(g['copies']) - 1))[:8],
           'scope': 'Read-only Docs/Evidence duplicate content, no path removals or modifications'}
(OUT / 'DuplicateSurvey.json').write_text(json.dumps(summary, indent=2), encoding='utf-8')
print(json.dumps(summary), flush=True)
