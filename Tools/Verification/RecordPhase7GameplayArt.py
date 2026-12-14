import pathlib,json,copy,sys,subprocess,hashlib
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase7/Evidence/20261116-01';latest={}
for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8').splitlines():
    row=json.loads(line);latest[row['id']]=row
items=[]
r=copy.deepcopy(latest['phase7/terrain-reference/v001'])
for key in ['schema','rev','ts']:r.pop(key,None)
for f in r['files']:
    for key in ['sha256','bytes']:f.pop(key,None)
r['inputs']=['Docs/Phase7/Evidence/20261116-01/GameplayComposition.json'];r['note']='Navigation rebaked after localized gameplay composition, preserving the existing navigation asset identity. Terrain pixels and height data unchanged. Human acceptance pending.';r['status']='candidate';items.append(r)
items.append(dict(id='phase7/harvestable-herb/v001',kind='prefab',source='authored',status='candidate',files=[dict(path='Assets/Game/Data/Phase7Veldrath/HarvestableHerb.prefab',role='shipped')],parent=['phase7/vegetation/harvestplant-v001'],inputs=['Assets/Game/Resources/InventoryProps/Plant.prefab','Docs/Phase7/Evidence/20261116-01/GameplayComposition.json'],note='Variant of the existing F6 resource contract; old model retained inactive, new harvestable pixel sprite follows the existing gathering animation. No human art approval.'))
for r in items:
    name=r['id'].replace('/','-');p=e/('RegistryGameplay-'+name+'.json');assert not p.exists(),'Record once; inspect existing receipt on resume';p.write_text(json.dumps(r,indent=2),encoding='utf-8');result=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(p)],capture_output=True,text=True);(e/(p.stem+'-result.txt')).write_text(result.stdout+result.stderr,encoding='utf-8');print(name,result.returncode,flush=True);assert result.returncode==0,result.stdout+result.stderr
