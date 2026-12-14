import sys,json,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2]
registry=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
doc=root/'Docs/Phase9/DungeonExteriorSectors_20261129_01/Registry';doc.mkdir(exist_ok=True)
existing={json.loads(line)['id'] for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines() if line.strip()}
def record(data):
    if data['id'] in existing:return
    p=doc/(data['id'].replace('/','_')+'.json');p.write_text(json.dumps(data,indent=2),encoding='utf-8')
    subprocess.run([sys.executable,str(registry),'record','--root',str(root),'--json',str(p)],check=True);existing.add(data['id'])
def item(p,role):return {'path':p.relative_to(root).as_posix(),'role':role}
for code in ['D1','D2','D3','D4']:
    refs=root/'ArtDirection/references/DungeonExteriorKits_v001';rid=f'phase9/exterior-kits/{code.lower()}/reference-v001'
    record(dict(id=rid,kind='ref',source='generated',status='candidate',parent=['phase9/veldrath/four-dungeon-exteriors/concept-v001'],files=[item(refs/(code+'.png'),'ref'),item(refs/(code+'-Prompt.txt'),'source')],tool={'skill':'imagegen','version':'builtin'},params={'prompt_file':f'ArtDirection/references/DungeonExteriorKits_v001/{code}-Prompt.txt'},note='Six-piece original collection sheet. No standing 3D trees. User example was not uploaded. Human approval pending.'))
    raw=root/'ArtDirection/raw/3d/DungeonExteriorSectors_v001';derived=root/f'ArtDirection/derived/3d/DungeonExteriorSectors_v001/{code}'
    if not (derived/(code+'.blend')).exists():continue
    mid=f'phase9/exterior-kits/{code.lower()}/collection-v001'
    files=[item(raw/(code+'.glb'),'source'),item(raw/(code+'.fbx'),'source'),item(raw/(code+'.glb.preview.png'),'preview')]+[item(p,'derived') for p in sorted(derived.iterdir()) if p.is_file()]
    receipt=json.loads((root/f'Docs/Phase9/DungeonExteriorSectors_20261129_01/{code}-Separation.json').read_text())
    record(dict(id=mid,kind='mesh',source='generated',status='candidate',parent=[rid],files=files,tool={'skill':'unity-3d-models','script':'Tools/DungeonExteriorSectors/SeparateCollection.py','version':'1'},file={'path':(derived/(code+'.blend')).relative_to(root).as_posix(),'saved':True,'dirty':False},gates=[{'name':'source-topology-preserved','value':receipt['after'],'limit':receipt['before'],'pass':receipt['after']==receipt['before']}],note='Tripo Studio MCP authorized batch. Six disconnected pieces, shared atlas, original PBR geometry preserved. Reference credit estimate only; actual charge/balance not exposed. Scale/appearance still require game review.'))
    art=root/f'Assets/Game/Art/DungeonExteriorSectors_v001/{code}'
    if not (art/'Part5.prefab').exists():continue
    record(dict(id=f'phase9/exterior-kits/{code.lower()}/unity-v001',kind='mesh',source='authored',status='candidate',parent=[mid],files=[item(p,'shipped') for p in sorted(art.iterdir()) if p.is_file()],tool={'skill':'unity-3d-models','script':'Assets/Tools/StudioMapIntegration/Editor/DungeonExteriorSectorAuthor.cs','version':'1'},note='Six prefabs from batch, own URP Lit material, original atlas base/normal, source mesh at generated face limit, screen-size culling. No package shaders or source assets modified. Human art and measured class budget approval pending.'))
