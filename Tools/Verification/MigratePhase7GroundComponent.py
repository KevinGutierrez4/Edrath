"""Preserve the new experimental component and give the scene a stable script identity."""
import pathlib,shutil,json,hashlib
root=pathlib.Path(__file__).resolve().parents[2];archive=root/'.phase-backups/Phase7GroundComponent_20261116_01';assert not archive.exists();archive.mkdir();rows=[]
for name in ['VeldrathTerrain.cs','VeldrathTerrain.cs.meta']:
    p=(root/'Assets/Game/Scripts/Phase7/Runtime'/name).resolve();q=(archive/name).resolve();assert p.is_relative_to(root.resolve()) and q.is_relative_to(root.resolve());h=hashlib.sha256(p.read_bytes()).hexdigest();shutil.move(p,q);assert hashlib.sha256(q.read_bytes()).hexdigest()==h;rows.append(dict(source=str(p.relative_to(root)),archive=name,sha256=h))
for rel in ['Assets/Game/Scripts/Phase7/Editor/VeldrathTerrainBuilder.cs','Assets/Game/Scripts/Phase7/Editor/VeldrathEnvironmentBuilder.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/VeldrathTerrainJourneys.cs']:
    p=root/rel;old=p.read_text(encoding='utf-8');q=archive/rel;q.parent.mkdir(parents=True,exist_ok=True);q.write_text(old,encoding='utf-8');p.write_text(old.replace('<VeldrathTerrain>','<VeldrathGround>'),encoding='utf-8')
(archive/'Manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf-8')
print('Experimental source retained outside Assets; consumers now use VeldrathGround.')
