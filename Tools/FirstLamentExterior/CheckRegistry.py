import sys,json,pathlib,hashlib
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=pathlib.Path(__file__).resolve().parents[2]
latest=ledger.last_by_id(ledger.load(root/'ArtDirection/assets.jsonl'))
base='phase9/first-lament-exterior/20261129'
ids=[base+'/concept',base+'/model',base+'/qa','phase9/place/exterior-surface-v002','phase9/first-lament-entrance-implementation/20261129/model']
rows=[]
for id in ids:
    r=latest[id]
    mismatch=[f['path'] for f in r['files'] if not (root/f['path']).is_file() or hashlib.sha256((root/f['path']).read_bytes()).hexdigest()!=f['sha256']]
    rows.append(dict(id=id,rev=r['rev'],status=r['status'],schemaErrors=ledger.validate(r),hashMismatches=mismatch,files=len(r['files'])))
passed=all(not r['schemaErrors'] and not r['hashMismatches'] for r in rows)
result=dict(passed=passed,rows=rows,conceptApprovedBy='Kevin',unityArtworkHumanApproved=False,globalHistoryRechecked=False)
(root/'Docs/Phase9/FirstLamentExterior_20261129_01/RegistryCheck.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(dict(passed=passed,records=len(rows),files=sum(r['files'] for r in rows))))
sys.exit(0 if passed else 2)
