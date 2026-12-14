import pathlib,json,subprocess,sys
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';registry=pathlib.Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
mapping=json.loads((e/'ModelMapping.json').read_text());results=[]
for kind in mapping:
    data=dict(id='assets/game/resources/inventoryprops/'+kind.lower()+'-model',kind='mesh',source='authored',status='candidate',files=[dict(path='Assets/Game/Resources/InventoryProps/'+kind+'.prefab',role='shipped')],parent=['phase6/models/user-'+kind.lower()+'-v001'],tool=dict(skill='unity-3d-models',script='Assets/Game/Scripts/Phase6/Editor/Phase6ModelAuthoring.cs'),inputs=['Docs/Phase6/Evidence/ModelIntegration-20261115-01/UnityModelAudit.json'],note='Existing wrapper GUID preserved; Model child replaced by user source, root/proxy fitted. Append-only revision, no human approval inferred.')
    p=e/('Registry-'+kind+'-wrapper.json');p.write_text(json.dumps(data,indent=2),encoding='utf-8');r=subprocess.run([sys.executable,str(registry),'record','--root',str(root),'--json',str(p)],capture_output=True,text=True);results.append(dict(kind=kind,exitCode=r.returncode,output=r.stdout+r.stderr));print(kind,r.returncode,flush=True)
    if r.returncode:raise RuntimeError(r.stdout+r.stderr)
(e/'RegistryWrappersReceipt.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
