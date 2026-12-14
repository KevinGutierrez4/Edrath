import pathlib,shutil,hashlib,json
root=pathlib.Path(__file__).resolve().parents[2];lane=root/'.phase-tests/Phase5Mandate-20261114-01';rows=[]
for name in ['VeldrathTerrain.cs','VeldrathTerrain.cs.meta']:
    p=(lane/'Assets/Game/Scripts/Phase7/Runtime'/name).resolve();q=(lane/'RetainedF7ExperimentalTerrain'/name).resolve();assert p.is_relative_to(root.resolve()) and q.is_relative_to(root.resolve());assert not q.exists();h=hashlib.sha256(p.read_bytes()).hexdigest();q.parent.mkdir(parents=True,exist_ok=True);shutil.move(p,q);rows.append(dict(path=str(p.relative_to(root)),retained=str(q.relative_to(root)),sha256=h))
(root/'Docs/Phase7/Evidence/20261116-01/LaneGroundMigration.json').write_text(json.dumps(rows,indent=2),encoding='utf-8');print('Retained both experimental lane files outside Assets; no deletion.')
