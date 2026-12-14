import pathlib,shutil,json,hashlib
root=pathlib.Path(__file__).resolve().parents[2];dest=root/'.phase-backups/Phase7EnvironmentVisualPass_20261116_01';assert not dest.exists();dest.mkdir();paths=[]
for folder in ['Assets/Game/Scripts/Phase7','Assets/Game/Art/Phase7Vegetation_v001','Assets/Game/Data/Phase7Veldrath']:
    paths.extend(p for p in (root/folder).rglob('*') if p.is_file())
paths.extend(root/p for p in ['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathReference.unity.meta','Assets/Game/Resources/VeldrathVegetationLibrary.asset','Assets/Game/Resources/VeldrathVegetationLibrary.asset.meta'])
rows=[]
for p in paths:
    rel=p.relative_to(root);q=dest/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);h=hashlib.sha256(p.read_bytes()).hexdigest();assert hashlib.sha256(q.read_bytes()).hexdigest()==h;rows.append(dict(path=rel.as_posix(),sha256=h))
(dest/'Manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf-8');print(len(rows),'F7 files retained before density/light refinement.')
