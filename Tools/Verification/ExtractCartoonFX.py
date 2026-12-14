"""Extract only the inspected, authorised core; keep vendor file bytes and .meta GUIDs intact."""
from pathlib import Path
import json
import hashlib
import tarfile

root=Path(__file__).resolve().parents[2]
evidence=root/'Docs/Phase4/Evidence/CartoonFXSelection'
audit=json.loads((evidence/'PackageInventory.json').read_text(encoding='utf-8'))
rows=[r for r in audit['assets'] if r['imported']]
for row in rows:
    target=root/row['path']
    if not target.resolve().is_relative_to((root/'Assets/JMO Assets').resolve()):raise RuntimeError('Outside vendor root')
    if target.exists() or Path(str(target)+'.meta').exists():raise RuntimeError('Refusing to overwrite '+str(target))
written=[]
with tarfile.open(audit['package'],'r:gz') as source:
    for row in rows:
        target=root/row['path'];target.parent.mkdir(parents=True,exist_ok=True)
        if row.get('bytes',0)==0 and not target.suffix:
            target.mkdir(exist_ok=True)
        else:
            data=source.extractfile(row['guid']+'/asset').read()
            if hashlib.sha256(data).hexdigest()!=row['sha256']:raise RuntimeError('Payload mismatch')
            target.write_bytes(data);written.append(row['path'])
        data=source.extractfile(row['guid']+'/asset.meta').read()
        if hashlib.sha256(data).hexdigest()!=row['sha256.meta']:raise RuntimeError('Metadata mismatch')
        Path(str(target)+'.meta').write_bytes(data);written.append(row['path']+'.meta')
(evidence/'ExtractedFiles.json').write_text(json.dumps({'method':'Verified source archive payloads plus original metadata; then Unity AssetDatabase.Refresh', 'files':written},indent=2),encoding='utf-8')
print(json.dumps({'files':len(written),'assetRecords':len(rows),'allPayloadHashesMatch':True}))
