import pathlib,json,sys,re
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';pending=e/'VerificationQueue.json'
assert not pending.exists(),'A request is already queued'
action,id=sys.argv[1:3];assert re.fullmatch(r'[a-zA-Z0-9-]+',id)
data=dict(action=action,id=id)
if len(sys.argv)>3:data['filter' if action in ['edit','play'] else 'build']=sys.argv[3]
staged=e/(id+'.pending');staged.write_text(json.dumps(data),encoding='utf-8');staged.rename(pending);print(json.dumps(data))
