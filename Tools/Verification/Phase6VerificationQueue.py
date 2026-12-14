"""Scoped queue: Unity F6 tests/build and native verification, workspace paths only."""
import pathlib,json,subprocess,sys,time,datetime,re,hashlib,shutil
ROOT=pathlib.Path(__file__).resolve().parents[2];E=ROOT/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';LANE=ROOT/'.phase-tests/Phase5Mandate-20261114-01'
queue=E/'VerificationQueue.json';history=E/'QueueHistory.jsonl';deadline=time.time()+7200
def safe(id):
    if not re.fullmatch(r'[a-zA-Z0-9-]+',id):raise ValueError('Safe fresh id')
    return id
while time.time()<deadline:
    if not queue.exists():time.sleep(1);continue
    request=json.loads(queue.read_text(encoding='utf-8'));id=safe(request['id']);action=request['action'];archived=E/('queue-'+id+'.json')
    if archived.exists():raise FileExistsError(archived)
    queue.rename(archived)
    if action=='stop':break
    if action in ['sync','edit','play','build']:
        args=[sys.executable,str(ROOT/'Tools/Verification/VerifyPhase6Models.py'),action,id]
        if action in ['edit','play']:args.append(request.get('filter','Edrath.Phase6.Tests'))
        if action=='build':args.append(safe(request['build']))
        code=subprocess.run(args,cwd=ROOT,creationflags=subprocess.CREATE_NO_WINDOW).returncode
    elif action=='native':
        build=safe(request['build']);directory=E/id
        if directory.exists():raise FileExistsError(directory)
        directory.mkdir();exe=LANE/'Builds/Windows'/build/'Edrath.exe';assert exe.is_file()
        cmd=[str(exe),'-force-d3d11','-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',str(directory/'player.log'),'-edrath-phase6-verify',str(directory)]
        start=time.time();process=subprocess.Popen(cmd,cwd=exe.parent,creationflags=subprocess.CREATE_NO_WINDOW);code=process.wait(timeout=900)
        result=directory/'result.json';data=json.loads(result.read_text(encoding='utf-8')) if result.exists() else {};valid=code==0 and result.exists() and result.stat().st_mtime>=start and data.get('completed') and data.get('failed',1)==0 and data.get('runtimeErrors',1)==0
        receipt=dict(command=cmd,exitCode=code,valid=bool(valid),startUtc=datetime.datetime.fromtimestamp(start,datetime.timezone.utc).isoformat(),seconds=time.time()-start)
        (directory/'execution.json').write_text(json.dumps(receipt,indent=2),encoding='utf-8');code=0 if valid else 1
    elif action=='publish':
        build=safe(request['build']);source=LANE/'Builds/Windows'/build;target=ROOT/'Builds/Windows'/build
        assert source.is_dir() and not target.exists();shutil.copytree(source,target)
        rows=[]
        for p in source.rglob('*'):
            if not p.is_file():continue
            dst=target/p.relative_to(source);digest=hashlib.sha256(p.read_bytes()).hexdigest();assert digest==hashlib.sha256(dst.read_bytes()).hexdigest();rows.append(dict(path=p.relative_to(source).as_posix(),sha256=digest))
        (E/(id+'.json')).write_text(json.dumps(dict(build=build,files=rows),indent=2),encoding='utf-8');code=0
    else:raise ValueError('Not an allowed F6 verification action')
    receipt=dict(id=id,action=action,exitCode=code,utc=datetime.datetime.now(datetime.timezone.utc).isoformat())
    with history.open('a',encoding='utf-8') as f:f.write(json.dumps(receipt)+'\n')
    print(json.dumps(receipt),flush=True)
