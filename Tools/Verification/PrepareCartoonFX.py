"""Back up project-owned resources and inspect the acquired Asset Store archive.

Does not extract into Assets, import packages, change settings, or access credentials.
"""
from pathlib import Path
import collections
import hashlib
import json
import re
import shutil
import tarfile

ROOT = Path(__file__).resolve().parents[2]
PACKAGE = Path.home() / 'AppData/Roaming/Unity/Asset Store-5.x/Jean Moreno/Particle Systems/Cartoon FX Remaster Free.unitypackage'
BACKUP = ROOT / '.phase-backups/CartoonFXGallery_Before_20261112_01'
EVIDENCE = ROOT / 'Docs/Phase4/Evidence/CartoonFXSelection'

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    if BACKUP.exists():
        manifest = json.loads((BACKUP / 'Manifest.json').read_text(encoding='utf-8'))
        if any(digest(BACKUP / row['path']) != row['sha256'] for row in manifest['files']):
            raise RuntimeError('Existing backup mismatch')
        inspect_package()
        return
    rows = []
    for folder in ('Assets', 'Packages', 'ProjectSettings'):
        for p in sorted((ROOT / folder).rglob('*')):
            if p.is_file():
                rows.append({'path': p.relative_to(ROOT).as_posix(), 'sha256': digest(p)})
    important = [ROOT / r['path'] for r in rows if Path(r['path']).suffix.lower() in ('.cs', '.asmdef', '.unity', '.asset', '.json', '.meta')]
    important += [ROOT / p for p in ('Docs/Phase4/ImplementationReport.md', 'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md', 'ArtDirection/assets.jsonl') if (ROOT / p).exists()]
    BACKUP.mkdir(parents=True)
    copies = []
    for p in important:
        relative = p.relative_to(ROOT)
        target = BACKUP / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(p, target)
        if digest(p) != digest(target):
            raise RuntimeError(f'Backup mismatch: {relative}')
        copies.append({'path': relative.as_posix(), 'sha256': digest(p)})
    (BACKUP / 'Manifest.json').write_text(json.dumps({'files': copies, 'purpose': 'Before Cartoon FX Free import and isolated gallery'}, indent=2), encoding='utf-8')
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    (EVIDENCE / 'ProtectedSnapshot.json').write_text(json.dumps(rows, indent=2), encoding='utf-8')
    inspect_package()
    print(json.dumps({'backedUp': len(copies), 'protected': len(rows)}))

def inspect_package():
    guid_paths = {}
    for p in (ROOT / 'Assets').rglob('*.meta'):
        match = re.search(r'^guid: ([a-f0-9]+)', p.read_text(encoding='utf-8-sig'), re.M)
        if match:
            guid_paths[match[1]] = p.relative_to(ROOT).as_posix()
    assets = []
    with tarfile.open(PACKAGE, 'r:gz') as archive:
        members = {m.name: m for m in archive.getmembers()}
        for m in archive.getmembers():
            if not m.name.endswith('/pathname'):
                continue
            name = archive.extractfile(m).read().decode('utf-8-sig').splitlines()[0]
            prefix = m.name.rsplit('/', 1)[0]
            if not (name == 'Assets/JMO Assets' or name.startswith('Assets/JMO Assets/')) or '..' in Path(name).parts:
                raise RuntimeError(f'Unexpected package path: {name}')
            if prefix in guid_paths or (ROOT / name).exists():
                raise RuntimeError(f'Existing resource collision: {name}')
            row = {'path': name, 'guid': prefix}
            for key, suffix in (('asset', ''), ('asset.meta', '.meta')):
                member = members.get(prefix + '/' + key)
                if member is not None:
                    data = archive.extractfile(member).read()
                    row['sha256' + suffix] = hashlib.sha256(data).hexdigest()
                    row['bytes' + suffix] = len(data)
            assets.append(row)
    audit = {'package': str(PACKAGE), 'packageSha256': digest(PACKAGE), 'edition': 'Cartoon FX Remaster Free', 'version': 'R 1.5.1 (vendor readme, December 2025)', 'source': 'https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565', 'license': 'Standard Unity Asset Store EULA', 'assets': assets}
    (EVIDENCE / 'PackageInventory.json').write_text(json.dumps(audit, indent=2), encoding='utf-8')
    print(json.dumps({'packageAssets': len(assets), 'extensions': dict(collections.Counter(Path(r['path']).suffix for r in assets)), 'packageSha256': audit['packageSha256']}))

if __name__ == '__main__':
    main()
