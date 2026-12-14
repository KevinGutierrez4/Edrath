import sys,json,pathlib,hashlib
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=pathlib.Path(__file__).resolve().parents[2]
latest=ledger.last_by_id(ledger.load(root/'ArtDirection/assets.jsonl'))
ids=['phase9/first-lament-entrance-implementation/20261129/model','phase9/first-lament-entrance-rear/20261129/qa','phase9/place/first-lament-v001']
rows=[]
for id in ids:
    record=latest[id]
    rows.append(dict(id=id,rev=record['rev'],schemaErrors=ledger.validate(record),hashMismatches=[f['path'] for f in record['files'] if hashlib.sha256((root/f['path']).read_bytes()).hexdigest()!=f['sha256']],files=len(record['files'])))
passed=all(not r['schemaErrors'] and not r['hashMismatches'] for r in rows)
(root/'Docs/Phase9/FirstLamentEntranceRear_20261129_01/RegistryCheck.json').write_text(json.dumps(dict(passed=passed,rows=rows,globalHistoryRechecked=False),indent=2),encoding='utf-8')
print(json.dumps(dict(passed=passed,records=len(rows))))
sys.exit(0 if passed else 2)
