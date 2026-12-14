"""Make a local import archive of the acquired pack, preserving selected bytes/GUIDs."""
import json
from pathlib import Path
import tarfile
import hashlib
import gzip

root = Path(__file__).resolve().parents[2]
evidence = root / 'Docs/Phase4/Evidence/CartoonFXSelection'
audit = json.loads((evidence / 'PackageInventory.json').read_text(encoding='utf-8'))
selected = set()
for item in audit['assets']:
    p = item['path']
    reason = ''
    if '/Demo Assets' in p or '/Welcome Screen' in p or p.endswith('/CFXRF Demo.unity'):
        reason = 'Vendor demonstration/welcome UI; not needed by effect library'
    elif p.endswith('CFXR_UpgradeCheck.cs'):
        reason = 'Legacy migration script can delete files; fresh install has no legacy upgrade'
    elif p.endswith('.unitypackage'):
        reason = 'Nested legacy pack; not imported or expanded'
    item['imported'] = not bool(reason)
    item['exclusionReason'] = reason
    if not reason:
        selected.add(item['guid'])
dest = root / '.phase-backups/CartoonFXGallery_Before_20261112_01/CartoonFXFree_Core02.unitypackage'
if dest.exists():
    raise RuntimeError('Refusing to overwrite filtered archive')
with tarfile.open(audit['package'], 'r:gz') as source, gzip.GzipFile(filename=str(dest), mode='wb', mtime=0) as target:
    for m in source.getmembers():
        if m.name.split('/')[0] in selected:
            # Unity's reader is stricter than tarfile: preserve its original raw tar headers
            # (including directory names without a trailing slash), payload and padding.
            source.fileobj.seek(m.offset)
            target.write(source.fileobj.read(512 + ((m.size + 511) // 512) * 512))
    target.write(bytes(1024))
audit['importArchive'] = dest.relative_to(root).as_posix()
audit['importArchiveSha256'] = hashlib.sha256(dest.read_bytes()).hexdigest()
(evidence / 'PackageInventory.json').write_text(json.dumps(audit, indent=2), encoding='utf-8')
print(json.dumps({'includedAssets': len(selected), 'excludedAssets': len(audit['assets'])-len(selected), 'archive': str(dest)}))
