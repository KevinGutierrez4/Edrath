"""Fresh runs on the existing idle verification lane. No evidence overwrite or deletes."""
import pathlib,subprocess,json,sys,time,datetime,shutil,hashlib,xml.etree.ElementTree as ET,uuid
ROOT=pathlib.Path(__file__).resolve().parents[2];LANE=ROOT/'.phase-tests/Phase5Mandate-20261114-01';E=ROOT/'Docs/Phase6/Evidence/ModelIntegration-20261115-01'
UNITY='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe'
action=sys.argv[1];id=sys.argv[2];assert all(c.isalnum() or c=='-' for c in id)
if action=='sync':
    # Source meta belongs to the main Editor; wait for author receipt before syncing.
    assert json.loads((E/'AuthorReceipt.json').read_text())['success']
    for base in ['Assets','Packages','ProjectSettings']:
        for p in (ROOT/base).rglob('*'):
            if not p.is_file():continue
            dst=LANE/p.relative_to(ROOT)
            if not dst.exists() or p.stat().st_size!=dst.stat().st_size or hashlib.sha256(p.read_bytes()).digest()!=hashlib.sha256(dst.read_bytes()).digest():dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dst)
    print('Synchronized existing lane inputs. No deletion.');sys.exit(0)
log=E/(id+'.log');receipt=E/(id+'.json');xml=E/(id+'.xml')
assert not any(p.exists() for p in [log,receipt,xml]),'Fresh evidence ID required'
cmd=[UNITY,'-batchmode','-edrath-cfx-lane','-projectPath',str(LANE),'-force-d3d11','-logFile',str(log)]
if action in ['edit','play']:
    filter=sys.argv[3] if len(sys.argv)>3 else 'Edrath.Phase6.Tests'
    if action=='play' and filter.startswith('Edrath.Phase6.Tests'):cmd.remove('-edrath-cfx-lane')
    cmd+=['-runTests','-testPlatform','EditMode' if action=='edit' else 'PlayMode','-testFilter',filter,'-testResults',str(xml)]
elif action=='build':cmd+=['-executeMethod','Edrath.Phase6.Editor.InventoryDemoBuilder.Windows','-edrath-build-id',sys.argv[3],'-quit']
else:raise ValueError(action)
start=time.time();process=subprocess.Popen(cmd,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW);print(json.dumps(dict(pid=process.pid,command=cmd)),flush=True);code=process.wait(timeout=1800)
result=dict(startUtc=datetime.datetime.fromtimestamp(start,datetime.timezone.utc).isoformat(),exitCode=code,seconds=time.time()-start,command=cmd)
if action in ['edit','play']:
    tests=ET.parse(xml).getroot().attrib if xml.exists() and xml.stat().st_mtime>=start else {};result['tests']=tests;result['valid']=code==0 and tests.get('result')=='Passed' and int(tests.get('total','0'))>0 and all(int(tests.get(k,'0'))==0 for k in ['failed','skipped','inconclusive'])
else:result['valid']=code==0
receipt.write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result),flush=True);sys.exit(0 if result['valid'] else 1)
