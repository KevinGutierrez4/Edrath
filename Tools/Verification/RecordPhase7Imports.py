import pathlib,json,subprocess,sys
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase7/Evidence/20261116-01';registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py';art='Assets/Game/Art/Phase7Vegetation_v001';data='Assets/Game/Data/Phase7Veldrath'
def record(name,record):
    p=e/('RegistryImport-'+name+'.json');assert not p.exists();p.write_text(json.dumps(record,indent=2),encoding='utf-8');r=subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(p)],capture_output=True,text=True);(e/('RegistryImport-'+name+'-result.txt')).write_text(r.stdout+r.stderr,encoding='utf-8');print(name,r.returncode,flush=True);assert r.returncode==0,r.stdout+r.stderr
def authored(ident,kind,paths,script):return dict(id=ident,kind=kind,source='authored',status='candidate',files=[dict(path=p,role='shipped') for p in paths],tool=dict(skill='unity-3d-level',script=script),links=[dict(rel='made-by',to='job:phase7-environment-20261116-01')],note='Scene-specific reference content, not canonical dimensions or human art approval.')
record('Shader',authored('phase7/foliage-shader/v001','other',['Assets/Game/Scripts/Phase7/Runtime/VeldrathFoliage.shader'],'Assets/Game/Scripts/Phase7/Runtime/VeldrathFoliage.shader'))
catalog=json.loads((root/'ArtDirection/candidates/Phase7Vegetation_v001/Catalog.json').read_text(encoding='utf-8'))
for row in catalog:
    name=row['name'];parent='phase7/vegetation-source/'+name.lower()+('-v002' if name=='Vines' else '-v001')
    item=authored('phase7/vegetation/'+name.lower()+'-v001','sprite',[art+'/'+name+'.png',art+'/'+name+'.mat',art+'/Prefabs/'+name+'.prefab'],'Assets/Game/Scripts/Phase7/Editor/VeldrathVegetationBuilder.cs')
    item['source']='generated';item['parent']=[parent];item['links']+=[dict(rel='depends-on',to=parent),dict(rel='depends-on',to='phase7/foliage-shader/v001')];item['inputs']=['Docs/Phase7/Evidence/20261116-01/VegetationImport.json'];item['note']='Nearest-neighbour game derivative at 64 PPU, existing environmental palette and binary alpha. Original retained. Candidate pending in-world and human review.';record(name,item)
record('Library',authored('phase7/vegetation-library/v001','other',['Assets/Game/Resources/VeldrathVegetationLibrary.asset'],'Assets/Game/Scripts/Phase7/Editor/VeldrathVegetationBuilder.cs'))
terrain=[p.relative_to(root).as_posix() for p in (root/data).iterdir() if p.is_file() and p.suffix!='.meta' and not p.name.startswith('MossRock')]
record('Terrain',authored('phase7/terrain-reference/v001','other',terrain,'Assets/Game/Scripts/Phase7/Editor/VeldrathTerrainBuilder.cs'))
rocks=[p.relative_to(root).as_posix() for p in (root/data).iterdir() if p.is_file() and p.suffix!='.meta' and p.name.startswith('MossRock')]
record('Rocks',authored('phase7/moss-rocks/v001','mesh',rocks,'Assets/Game/Scripts/Phase7/Editor/VeldrathEnvironmentBuilder.cs'))
