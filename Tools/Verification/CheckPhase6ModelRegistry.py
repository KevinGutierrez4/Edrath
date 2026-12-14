import pathlib,subprocess,sys,json
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'
r=subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','check','--root',str(root),'--json'],capture_output=True,text=True)
(e/'RegistryCheck-all.json').write_text(r.stdout,encoding='utf-8');(e/'RegistryCheck-stderr.txt').write_text(r.stderr,encoding='utf-8')
data=json.loads(r.stdout);issues=[]
def scan(value):
    if isinstance(value,dict):
        if any(isinstance(v,str) and ('phase6/models/user-' in v or '/3d/Phase6Models/' in v or any('InventoryProps/'+k+'.prefab' in v or 'Interactable/User'+k+'/' in v for k in ['Quest','Plant','Mineral','Merchant','Blacksmith','Workbench'])) for v in value.values()):issues.append(value)
        else:
            for v in value.values():scan(v)
    elif isinstance(value,list):
        for v in value:scan(v)
scan(data.get('items',[]))
summary=dict(exitCode=r.returncode,globalErrors=data.get('errors'),globalWarnings=data.get('warnings'),newModelIssues=issues)
(e/'RegistryCheck-summary.json').write_text(json.dumps(summary,indent=2),encoding='utf-8');print(json.dumps(summary)[:1500])
