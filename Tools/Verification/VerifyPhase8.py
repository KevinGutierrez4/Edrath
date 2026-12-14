"""Real F8 Test Runner/build/player execution on the existing isolated lane. No installs/deletes."""
import pathlib,subprocess,json,sys,time,datetime,shutil,hashlib,xml.etree.ElementTree as ET
ROOT=pathlib.Path(__file__).resolve().parents[2];LANE=ROOT/'.phase-tests/Phase5Mandate-20261114-01';E=ROOT/'Docs/Phase8/Evidence/Implementation-20261116-01'
UNITY='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe'
action,ident=sys.argv[1:3];assert all(c.isalnum() or c=='-' for c in ident);E.mkdir(parents=True,exist_ok=True)
if action in ['sync','quick']:
    copied=0
    for base in (['Assets','Packages','ProjectSettings'] if action=='sync' else ['Assets/Game/Scripts/Phase8','Assets/Game/Scripts/Runtime/Exploration','Assets/Game/Scripts/Runtime/Save','Assets/Game/Scripts/Runtime/Input']):
        for p in (ROOT/base).rglob('*'):
            if not p.is_file():continue
            dst=LANE/p.relative_to(ROOT)
            if not dst.exists() or hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(dst.read_bytes()).digest():dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dst);copied+=1
    if action=='quick':
        for base in ['Assets/Game/Resources/WorldAtlasG2.json','Assets/Game/Resources/AtlasCartography.shader','Assets/Game/Scripts/Phase6/Runtime/InventoryDemoHost.cs']:
            p=ROOT/base;shutil.copy2(p,LANE/base)
    print(json.dumps(dict(copied=copied,lane=str(LANE))),flush=True);sys.exit(0)
log=E/(ident+'.log');receipt=E/(ident+'.json');xml=E/(ident+'.xml');assert not any(p.exists() for p in [log,receipt,xml]),'Fresh evidence ID required'
# Previous PlayMode fixtures may serialize Unity's newer rational Fixed Timestep
# representation. Preserve that lane-only state and start each run from the real
# project's unchanged settings; never weaken the original-file integrity test.
settings=[]
for p in (ROOT/'ProjectSettings').rglob('*'):
    if not p.is_file():continue
    dst=LANE/p.relative_to(ROOT)
    if dst.exists() and hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(dst.read_bytes()).digest():
        before=E/(ident+'-settings-before')/p.relative_to(ROOT);before.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(dst,before);settings.append(dict(path=p.relative_to(ROOT).as_posix(),previous=hashlib.sha256(dst.read_bytes()).hexdigest(),restored=hashlib.sha256(p.read_bytes()).hexdigest()));shutil.copy2(p,dst)
(E/(ident+'-settings.json')).write_text(json.dumps(settings,indent=2),encoding='utf-8')
cmd=[UNITY]+([] if action=='play-visible' else ['-batchmode'])+['-projectPath',str(LANE),'-force-d3d11','-logFile',str(log)]
if action in ['edit','play','play-scripted','play-visible']:
    filt=sys.argv[3] if len(sys.argv)>3 else 'Edrath.Atlas.Tests'
    if action=='play-scripted':cmd+=['-edrath-cfx-lane']
    cmd+=['-runTests','-testPlatform','EditMode' if action=='edit' else 'PlayMode','-testFilter',filt,'-testResults',str(xml)]
else:raise ValueError(action)
start=time.time();p=subprocess.Popen(cmd,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW);print(json.dumps(dict(pid=p.pid,command=cmd)),flush=True);code=p.wait(timeout=1800)
tests=ET.parse(xml).getroot().attrib if xml.exists() and xml.stat().st_mtime>=start else {}
result=dict(startUtc=datetime.datetime.fromtimestamp(start,datetime.timezone.utc).isoformat(),exitCode=code,seconds=time.time()-start,command=cmd,tests=tests)
result['valid']=code==0 and tests.get('result')=='Passed' and int(tests.get('total','0'))>0 and all(int(tests.get(k,'0'))==0 for k in ['failed','skipped','inconclusive'])
receipt.write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result),flush=True);sys.exit(0 if result['valid'] else 1)
