import pathlib,subprocess,json,sys
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';registry=pathlib.Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
mapping=json.loads((e/'ModelMapping.json').read_text());receipts=[];suffix='-'+sys.argv[1] if len(sys.argv)>1 else ''
for kind,id in mapping.items():
    folder=root/'Assets/Models/Interactable'/('User'+kind)
    files=[{'path':p.relative_to(root).as_posix(),'role':'shipped'} for p in folder.iterdir() if p.is_file() and p.suffix!='.meta']
    files+=[{'path':p.relative_to(root).as_posix(),'role':'source','vendor':True} for p in (root/'ArtDirection/raw/3d/Phase6Models'/id).rglob('*') if p.is_file()]
    data=dict(id='phase6/models/user-'+kind.lower()+'-v001',kind='mesh',source='unknown',status='candidate',files=files,tool=dict(skill='unity-3d-models',script='Assets/Game/Scripts/Phase6/Editor/Phase6ModelAuthoring.cs'),links=[dict(rel='made-by',to='job:phase6-model-integration-20261115-01')],inputs=['Docs/Phase6/Evidence/ModelIntegration-20261115-01/UnityModelAudit.json'],note='User-supplied FBX and exact PBR sources; license unspecified. Source unchanged; URP surface and normalized Model child. No class budget or human appearance approval inferred.')
    request=e/('Registry-'+kind+suffix+'.json');request.write_text(json.dumps(data,indent=2),encoding='utf-8')
    r=subprocess.run([sys.executable,str(registry),'record','--root',str(root),'--json',str(request)],capture_output=True,text=True)
    (e/('Registry-'+kind+suffix+'-result.txt')).write_text(r.stdout+r.stderr,encoding='utf-8');receipts.append(dict(kind=kind,exitCode=r.returncode,output=r.stdout+r.stderr));print(kind,r.returncode,flush=True)
    if r.returncode:raise RuntimeError(r.stdout+r.stderr)
(e/('RegistryReceipt'+suffix+'.json')).write_text(json.dumps(receipts,indent=2),encoding='utf-8')
