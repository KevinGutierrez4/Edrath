"""Copy a built-in imagegen result locally and immediately record its lineage."""
import pathlib,subprocess,json,sys,hashlib,shutil
root=pathlib.Path(__file__).resolve().parents[2];name=sys.argv[1];source=pathlib.Path(sys.argv[2]);version=sys.argv[3] if len(sys.argv)>3 else 'v001'
folder=root/'ArtDirection/candidates/Phase7Vegetation_v001';catalog=json.loads((folder/'Catalog.json').read_text(encoding='utf-8'))
row=next(r for r in catalog if r['name']==name);dest=folder/(name+('.source.png' if version=='v001' else '.source-'+version+'.png'))
if dest.exists():assert source.read_bytes()==dest.read_bytes(),'Keep previous candidate'
else:shutil.copy2(source,dest)
assert source.read_bytes()==dest.read_bytes()
prompt=root/row['prompt'];e=root/'Docs/Phase7/Evidence/20261116-01';e.mkdir(parents=True,exist_ok=True)
promptFile=row['prompt'] if version=='v001' else (folder/(name+'.'+version+'.prompt.txt')).relative_to(root).as_posix()
prompt=root/promptFile
data=dict(id='phase7/vegetation-source/'+name.lower()+'-'+version,kind='sprite',source='generated',status='candidate',files=[dict(path=dest.relative_to(root).as_posix(),role='source')],inputs=['ART_DIRECTION.md','Docs/Phase7/VegetationArtDirection.md'],params=dict(prompt_file=promptFile,prompt_sha256=hashlib.sha256(prompt.read_bytes()).hexdigest()),tool=dict(skill='imagegen',script='built-in image_gen.imagegen'),links=[dict(rel='made-by',to='job:phase7-vegetation-20261116-01')],note='One new isolated transparent raster source; not human-approved. Game import and in-world visual acceptance pending.')
if version!='v001':data['parent']=['phase7/vegetation-source/'+name.lower()+'-v001']
suffix='' if version=='v001' else '-'+version
request=e/('RegistrySource-'+name+suffix+'.json');assert not request.exists(),'Source already registered';request.write_text(json.dumps(data,indent=2),encoding='utf-8')
registry='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
r=subprocess.run([sys.executable,registry,'record','--root',str(root),'--json',str(request)],capture_output=True,text=True)
(e/('RegistrySource-'+name+suffix+'-result.txt')).write_text(r.stdout+r.stderr,encoding='utf-8')
print(json.dumps(dict(name=name,source=str(source),copy=str(dest),sha256=hashlib.sha256(dest.read_bytes()).hexdigest(),registryExit=r.returncode)))
if r.returncode:raise RuntimeError(r.stdout+r.stderr)
