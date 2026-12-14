"""Validate only this delivery's current records, not obsolete global history."""
import sys, json, pathlib, hashlib
sys.path.insert(0, 'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root = pathlib.Path(__file__).resolve().parents[2]
latest = ledger.last_by_id(ledger.load(root / 'ArtDirection/assets.jsonl'))
ids = ['phase9/place/first-lament-v001', 'phase9/first-lament-entrance-implementation/20261129/model', 'phase9/first-lament-entrance/20261129/style-guide', 'phase9/first-lament-entrance-implementation/20261129/qa', 'phase9/first-lament-entrance-implementation/20261129/forest-source']
rows = []
for asset_id in ids:
    rec = latest[asset_id]
    mismatches = [f['path'] for f in rec['files'] if hashlib.sha256((root / f['path']).read_bytes()).hexdigest() != f['sha256']]
    rows.append(dict(id=asset_id, rev=rec['rev'], status=rec['status'], files=len(rec['files']), schemaErrors=ledger.validate(rec), hashMismatches=mismatches))
passed = all(not r['schemaErrors'] and not r['hashMismatches'] and r['status'] == 'candidate' for r in rows)
result = dict(passed=passed, rows=rows, humanArtApproved=False, globalHistoryRechecked=False,
              historicalGlobalResult='Prior finish report records 3295 errors and 21 warnings across global history; this scoped check does not resolve or rerun that audit.')
(root / 'Docs/Phase9/FirstLamentEntranceImplementation_20261129_02/RegistryCurrentCheck.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
print(json.dumps(dict(passed=passed, records=len(rows), files=sum(r['files'] for r in rows))))
sys.exit(0 if passed else 2)
