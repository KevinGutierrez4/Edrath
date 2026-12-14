"""Append revisions for the carried-forward art after a backed-up scene visual pass."""
import pathlib,json,subprocess,sys,copy,hashlib
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase7/Evidence/20261116-01';ledger=root/'ArtDirection/assets.jsonl';registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
latest={}
for line in ledger.read_text(encoding='utf-8').splitlines():
    r=json.loads(line);latest[r['id']]=r
def write(name,item):
    for prior in e.glob('RegistryDensity-*.json'):
        old=json.loads(prior.read_text(encoding='utf-8'));receipt=prior.with_name(prior.stem+'-result.txt')
        if old.get('id')==item['id'] and receipt.exists() and receipt.read_text(encoding='utf-8').startswith('OK '):
            assert all(hashlib.sha256((root/f['path']).read_bytes()).hexdigest()==f['sha256'] for f in latest[item['id']]['files']);print(name,'already recorded, hashes match',flush=True);return
    name=item['id'].replace('/','-');p=e/('RegistryDensity-'+name+'.json');assert not p.exists();p.write_text(json.dumps(item,indent=2),encoding='utf-8');result=subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(p)],capture_output=True,text=True);(e/('RegistryDensity-'+name+'-result.txt')).write_text(result.stdout+result.stderr,encoding='utf-8');print(name,result.returncode,flush=True);assert result.returncode==0,result.stdout+result.stderr
ids=['phase7/foliage-shader/v001']+[i for i in latest if i.startswith('phase7/vegetation/')]+['phase7/terrain-reference/v001']
for ident in ids:
    item=copy.deepcopy(latest[ident])
    for key in ['schema','rev','ts']:item.pop(key,None)
    for f in item['files']:
        for key in ['sha256','bytes']:f.pop(key,None)
    for link in item.get('links',[]):
        if link['to']=='phase7/foliage-shader/v001':link.pop('rev',None)
    item['status']='candidate';item['inputs']=['Docs/Phase7/Evidence/20261116-01/DensityVisualPass.json'];item['note']='Carried forward after backed-up density/light pass; existing sprite pixels retained. Shader adds opt-in GPU billboard for the new instanced ground layer. Human acceptance pending.'
    write(ident.rsplit('/',1)[1],item)
paths=[p.relative_to(root).as_posix() for p in (root/'Assets/Game/Data/Phase7Veldrath/Grass').iterdir() if p.is_file() and p.suffix!='.meta']
item=dict(id='phase7/clustered-grass/v001',kind='mesh',source='authored',status='candidate',files=[dict(path=p,role='shipped') for p in paths],parent=['phase7/vegetation/'+n+'-v001' for n in ['drygrass','darkgrass','darkgrassb','tallgrass']],links=[dict(rel='depends-on',to='phase7/foliage-shader/v001'),dict(rel='made-by',to='job:phase7-density-pass-20261116-01')],tool=dict(skill='unity-3d-level',script='Assets/Game/Scripts/Phase7/Editor/VeldrathDensityPass.cs'),inputs=['Docs/Phase7/Evidence/20261116-01/DensityVisualPass.json'],note='Same new pixel textures on instanced grass quads; no per-blade GameObjects or gameplay colliders. Not an art approval or a performance verdict.')
write('Grass',item)
write('Sky',dict(id='phase7/overcast-shader/v001',kind='other',source='authored',status='candidate',files=[dict(path='Assets/Game/Scripts/Phase7/Runtime/VeldrathOvercast.shader',role='shipped')],tool=dict(skill='unity-lighting',script='Assets/Game/Scripts/Phase7/Runtime/VeldrathOvercast.shader'),note='Native scene overcast gradient matched to fog, no external sky texture. Human appearance acceptance pending.'))
