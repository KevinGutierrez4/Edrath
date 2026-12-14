import pathlib,shutil,json,hashlib
root=pathlib.Path(__file__).resolve().parents[2];folder=root/'.phase-backups/Phase7GameplaySeams_20261116_01';assert not folder.exists();rows=[]
for name in ['Assets/Game/Scripts/Phase4/Runtime/ArenaDirector.cs','Assets/Game/Scripts/Phase6/Runtime/InventoryDemoHost.cs','Assets/Game/Scripts/Runtime/SceneFlow/Bootstrap.cs','Assets/Game/Scripts/Runtime/SceneFlow/SceneLoader.cs','Assets/Game/Scripts/Runtime/Save/RestPoint.cs','ProjectSettings/EditorBuildSettings.asset','Assets/Scenes/VeldrathReference.unity','Assets/Game/Data/Phase7Veldrath/VeldrathNavigation.asset']:
    p=root/name;q=folder/name;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);h=hashlib.sha256(p.read_bytes()).hexdigest();assert hashlib.sha256(q.read_bytes()).hexdigest()==h;rows.append(dict(path=name,sha256=h))
(folder/'Manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf-8');print('Eight current files preserved before gameplay adapters.')
