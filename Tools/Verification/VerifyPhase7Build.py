"""Build in the existing isolated lane, preserve artifacts and record native process exit."""
import pathlib,sys,subprocess,json,datetime,time,shutil,hashlib
ROOT=pathlib.Path(__file__).resolve().parents[2]
LANE=ROOT/'.phase-tests/Phase5Mandate-20261114-01'
E=ROOT/'Docs/Phase7/Evidence/20261116-01'
UNITY='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe'
action,ident=sys.argv[1:3]
assert all(c.isalnum() or c=='-' for c in ident)
def hashes(root):
    return {str(p.relative_to(root)).replace('\\','/'):hashlib.sha256(p.read_bytes()).hexdigest() for base in ['Assets','Packages','ProjectSettings'] for p in (root/base).rglob('*') if p.is_file()}
if action=='build':
    target=ROOT/'Builds/Windows'/ident;lane=LANE/'Builds/Windows'/ident;receipt=E/(ident+'.process.json');log=E/(ident+'.log')
    assert not any(p.exists() for p in [target,lane,receipt,log]),'Fresh build ID required'
    snapshot=hashes(LANE);(E/(ident+'.source.json')).write_text(json.dumps(snapshot,indent=2),encoding='utf-8')
    cmd=[UNITY,'-batchmode','-quit','-projectPath',str(LANE),'-force-d3d11','-logFile',str(log),'-executeMethod','Edrath.Veldrath.Editor.VeldrathWindowsBuilder.Build','-edrath-build-id',ident]
    start=time.time();p=subprocess.Popen(cmd,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW);print(json.dumps(dict(pid=p.pid,action=action,id=ident)),flush=True);code=p.wait(timeout=1800)
    result=dict(exitCode=code,seconds=time.time()-start,utc=datetime.datetime.now(datetime.timezone.utc).isoformat());receipt.write_text(json.dumps(result,indent=2),encoding='utf-8')
    r=LANE/'Docs/Phase7/Evidence/20261116-01'/(ident+'.json')
    assert code==0 and r.exists(),'Build process failed; see log'
    data=json.loads(r.read_text(encoding='utf-8-sig'));assert data['result']=='Succeeded' and data['errors']==0
    shutil.copytree(lane,target);shutil.copy2(r,E/r.name);messages=pathlib.Path(str(r)+'.messages.txt');shutil.copy2(messages,E/messages.name)
    correspondence=hashes(LANE);(E/(ident+'.postbuild-source.json')).write_text(json.dumps(correspondence,indent=2),encoding='utf-8')
    print(json.dumps(data),flush=True)
elif action in ['run','regression']:
    build=sys.argv[3];exe=ROOT/'Builds/Windows'/build/'Edrath.exe';folder=E/ident
    assert exe.is_file() and not folder.exists(),'Fresh native evidence required'
    folder.mkdir();flag='-edrath-phase7-verify' if action=='run' else '-edrath-phase6-verify'
    cmd=[str(exe),'-force-d3d11','-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',str(folder/'Player.log'),flag,str(folder)]
    start=time.time();p=subprocess.Popen(cmd,cwd=exe.parent);print(json.dumps(dict(pid=p.pid,action=action,id=ident)),flush=True);code=p.wait(timeout=1200)
    result=dict(pid=p.pid,exitCode=code,seconds=time.time()-start,utc=datetime.datetime.now(datetime.timezone.utc).isoformat());(folder/'exit.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    data=json.loads((folder/'result.json').read_text(encoding='utf-8-sig'));print(json.dumps(dict(exit=result,result={k:v for k,v in data.items() if k not in ['checks','performance']})),flush=True)
    assert code==0 and data['completed'] and data['failed']==0 and data['runtimeErrors']==0,'Native verification failed'
else:raise ValueError(action)
