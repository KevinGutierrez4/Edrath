import pathlib,hashlib,shutil,json
root=pathlib.Path(__file__).resolve().parents[2];dest=root/'.phase-backups/Phase7TerrainStage2_20261116_01';assert not dest.exists();rows=[]
names=['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathReference.unity.meta','Assets/Game/Data/Phase7Veldrath/VeldrathNavigation.asset','Assets/Game/Scripts/Phase4/Runtime/ArenaDirector.cs','Assets/Game/Scripts/Phase6/Runtime/InventoryDemoHost.cs','Assets/Game/Scripts/Runtime/SceneFlow/Bootstrap.cs','Assets/Game/Scripts/Runtime/SceneFlow/SceneLoader.cs','ProjectSettings/EditorBuildSettings.asset']
for name in names:
    p=root/name;q=dest/name;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);h=hashlib.sha256(p.read_bytes()).hexdigest();assert hashlib.sha256(q.read_bytes()).hexdigest()==h;rows.append(dict(path=name,sha256=h))
(dest/'Manifest.json').write_text(json.dumps(rows,indent=2),encoding='utf-8');print(f'{len(rows)} files preserved before composition and integration seams.')
