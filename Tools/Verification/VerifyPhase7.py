"""Fresh F7 Test Runner invocations on the existing isolated lane; no installs/deletes."""
import pathlib, subprocess, json, sys, time, datetime, shutil, hashlib, xml.etree.ElementTree as ET
ROOT=pathlib.Path(__file__).resolve().parents[2]
LANE=ROOT/'.phase-tests/Phase5Mandate-20261114-01'
E=ROOT/'Docs/Phase7/Evidence/20261116-01'
UNITY='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe'
action=sys.argv[1];ident=sys.argv[2]
assert all(c.isalnum() or c=='-' for c in ident)
if action in ['sync','quick']:
    assert json.loads((E/'terrain-author-20261116-01.json').read_text(encoding='utf-8-sig'))['success']
    copied=0
    for base in (['Assets','Packages','ProjectSettings'] if action=='sync' else ['Assets/Game/Scripts/Phase7']):
        for p in (ROOT/base).rglob('*'):
            if not p.is_file():continue
            dst=LANE/p.relative_to(ROOT)
            if not dst.exists() or hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(dst.read_bytes()).digest():
                dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dst);copied+=1
    if action=='quick':
        for base in ['Assets/Game/Resources/VeldrathOverlap.shader','Assets/Game/Resources/VeldrathOverlap.shader.meta']:
            p=ROOT/base
            if p.exists():shutil.copy2(p,LANE/base)
    print(json.dumps(dict(copied=copied,lane=str(LANE))));sys.exit(0)
log=E/(ident+'.log');receipt=E/(ident+'.json');xml=E/(ident+'.xml')
assert not any(p.exists() for p in [log,receipt,xml]),'Fresh evidence ID required'
cmd=[UNITY]+([] if action=='play-visible' else ['-batchmode'])+['-projectPath',str(LANE),'-force-d3d11','-logFile',str(log)]
cmd+=['-edrath-f7-evidence',str(E/ident)]
if action in ['edit','play','play-scripted','play-visible']:
    filt=sys.argv[3] if len(sys.argv)>3 else 'Edrath.Veldrath.Tests'
    if action=='play-scripted':cmd+=['-edrath-cfx-lane']
    cmd+=['-runTests','-testPlatform','EditMode' if action=='edit' else 'PlayMode','-testFilter',filt,'-testResults',str(xml)]
else:raise ValueError(action)
start=time.time();process=subprocess.Popen(cmd,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW)
print(json.dumps(dict(pid=process.pid,command=cmd)),flush=True)
code=process.wait(timeout=1800)
result=dict(startUtc=datetime.datetime.fromtimestamp(start,datetime.timezone.utc).isoformat(),exitCode=code,seconds=time.time()-start,command=cmd)
tests=ET.parse(xml).getroot().attrib if xml.exists() and xml.stat().st_mtime>=start else {}
result['tests']=tests
result['valid']=code==0 and tests.get('result')=='Passed' and int(tests.get('total','0'))>0 and all(int(tests.get(k,'0'))==0 for k in ['failed','skipped','inconclusive'])
receipt.write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result),flush=True)
sys.exit(0 if result['valid'] else 1)
