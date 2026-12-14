"""Build and execute actual Windows player in isolated F8 evidence roots, preserving every attempt."""
import pathlib,sys,subprocess,json,datetime,time,shutil,hashlib
R=pathlib.Path(__file__).resolve().parents[2];L=R/'.phase-tests/Phase5Mandate-20261114-01';E=R/'Docs/Phase8/Evidence/Implementation-20261116-01';U='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe'
action,ident=sys.argv[1:3];assert all(c.isalnum() or c=='-' for c in ident)
def hashes(root):return {p.relative_to(root).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for base in ['Assets','Packages','ProjectSettings'] for p in (root/base).rglob('*') if p.is_file()}
if action=='build':
    target=R/'Builds/Windows'/ident;lane=L/'Builds/Windows'/ident;receipt=E/(ident+'.process.json');log=E/(ident+'.log');assert not any(p.exists() for p in [target,lane,receipt,log]),'Fresh build id'
    settings=[]
    for p in (R/'ProjectSettings').rglob('*'):
        if not p.is_file():continue
        dst=L/p.relative_to(R)
        if dst.exists() and p.read_bytes()!=dst.read_bytes():
            before=E/(ident+'-settings-before')/p.relative_to(R);before.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(dst,before);settings.append(p.relative_to(R).as_posix());shutil.copy2(p,dst)
    (E/(ident+'.settings.json')).write_text(json.dumps(settings,indent=2),encoding='utf-8');(E/(ident+'.source.json')).write_text(json.dumps(hashes(L),indent=2),encoding='utf-8')
    cmd=[U,'-batchmode','-quit','-projectPath',str(L),'-force-d3d11','-logFile',str(log),'-executeMethod','Edrath.Atlas.Editor.AtlasWindowsBuilder.Build','-edrath-build-id',ident]
    started=time.time();p=subprocess.Popen(cmd,cwd=L,creationflags=subprocess.CREATE_NO_WINDOW);print(json.dumps(dict(pid=p.pid,command=cmd)),flush=True);code=p.wait(timeout=1800)
    receipt.write_text(json.dumps(dict(exitCode=code,seconds=time.time()-started,utc=datetime.datetime.now(datetime.timezone.utc).isoformat()),indent=2),encoding='utf-8')
    r=L/'Docs/Phase8/Evidence/Implementation-20261116-01'/(ident+'.json');assert code==0 and r.exists(),'Build failed, preserve log';data=json.loads(r.read_text(encoding='utf-8-sig'));assert data['result']=='Succeeded' and data['errors']==0
    shutil.copytree(lane,target);shutil.copy2(r,E/r.name);shutil.copy2(pathlib.Path(str(r)+'.messages.txt'),E/(r.name+'.messages.txt'));print(json.dumps(data),flush=True)
elif action in ['run','regression']:
    exe=R/'Builds/Windows'/sys.argv[3]/'Edrath.exe';folder=E/ident;assert exe.is_file() and not folder.exists();folder.mkdir()
    flag='-edrath-phase8-verify' if action=='run' else '-edrath-phase7-verify'
    cmd=[str(exe),'-force-d3d11','-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',str(folder/'Player.log'),flag,str(folder)]
    started=time.time();p=subprocess.Popen(cmd,cwd=exe.parent);print(json.dumps(dict(pid=p.pid,command=cmd)),flush=True);code=p.wait(timeout=1500)
    result=dict(pid=p.pid,exitCode=code,seconds=time.time()-started,utc=datetime.datetime.now(datetime.timezone.utc).isoformat());(folder/'exit.json').write_text(json.dumps(result,indent=2),encoding='utf-8');data=json.loads((folder/'result.json').read_text(encoding='utf-8-sig'));print(json.dumps(dict(exit=result,result={k:v for k,v in data.items() if k not in ['checks','windows']})),flush=True);assert code==0 and data['completed'] and data['failed']==0 and data['runtimeErrors']==0,'Native run failed; evidence preserved'
else:raise ValueError(action)
