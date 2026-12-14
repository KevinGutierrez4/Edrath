"""Fresh, isolated Phase 4 audit. No foreground activation or shared writable Unity cache."""
from pathlib import Path
import sys,json,hashlib,shutil,subprocess,time,xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/FullAudit-20261113-01'
BACKUP=ROOT/'.phase-backups/Phase4FullAudit_Before_20261113_01'
LANE=ROOT/'.phase-tests/CartoonFXCombat-20261113-01'
UNITY=Path('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(p,data):p.write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf8')
def resources():
    return [p for d in ('Assets','Packages','ProjectSettings') for p in (ROOT/d).rglob('*') if p.is_file()]
def prepare():
    assert not BASE.exists() and not BACKUP.exists(),'Use fresh audit paths; preserve old evidence.'
    BASE.mkdir(parents=True);BACKUP.mkdir(parents=True)
    files=resources()+list((ROOT/'Tools/Verification').glob('*'))+list((ROOT/'Docs/Phase4').glob('*.md'))
    files += [ROOT/p for p in ('AGENTS.md','.gitignore','ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt')]
    rows=[]
    for p in sorted(set(files)):
        if not p.is_file():continue
        relative=p.relative_to(ROOT);copy=BACKUP/relative;copy.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,copy)
        h=digest(p);assert digest(copy)==h;rows.append({'path':relative.as_posix(),'sha256':h,'bytes':p.stat().st_size})
    write(BACKUP/'Manifest.json',rows);write(BASE/'ProtectedSnapshot.json',[r for r in rows if r['path'].startswith(('Assets/','Packages/','ProjectSettings/'))])
    build=ROOT/'Builds/Windows/phase4-cfx-combat-build-20261113-05'
    write(BASE/'PreviousBuildSnapshot.json',[{'path':p.relative_to(ROOT).as_posix(),'sha256':digest(p)} for p in build.rglob('*') if p.is_file()])
    write(BASE/'AllBuildsInventory.json',[{'path':p.relative_to(ROOT).as_posix(),'bytes':p.stat().st_size,'mtimeNs':p.stat().st_mtime_ns} for p in (ROOT/'Builds/Windows').rglob('*') if p.is_file()])
    write(BASE/'BackupVerified.json',{'files':len(rows),'backup':BACKUP.relative_to(ROOT).as_posix(),'allCopiesMatch':True,'newBuildMustUseFreshDirectory':True})
    print(json.dumps({'backupFilesVerified':len(rows),'sourceSnapshot':len(resources())}),flush=True)
def tests(platform,identifier,group,graphics=None):
    assert platform in ('EditMode','PlayMode') and identifier.replace('-','').isalnum()
    out=BASE/(identifier+'.xml');log=BASE/(identifier+'.log');assert BASE.exists() and not out.exists() and not log.exists()
    # This lane is reused only after its previous owned process exited. Copies, never links.
    for d in ('Assets','Packages','ProjectSettings'):shutil.copytree(ROOT/d,LANE/d,dirs_exist_ok=True)
    for d in (ROOT/'Docs/Phase4/Evidence').iterdir():
        if d.is_dir():(LANE/d.relative_to(ROOT)).mkdir(parents=True,exist_ok=True)
    old=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'
    for name in ('HumanArtisticApproval.json','ApprovedRuntimeLibrary.json'):
        p=LANE/old.relative_to(ROOT)/name;p.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(old/name,p)
    lane_evidence=LANE/'Docs/Phase4/Evidence'
    before={p.relative_to(lane_evidence).as_posix():(p.stat().st_mtime_ns,p.stat().st_size) for p in lane_evidence.rglob('*') if p.is_file()}
    write(BASE/(identifier+'-source.json'),[{'path':p.relative_to(ROOT).as_posix(),'sha256':digest(p)} for p in resources()])
    args=[str(UNITY),'-batchmode','-edrath-cfx-lane','-projectPath',str(LANE),'-runTests','-testPlatform',platform,'-testFilter',group,'-testResults',str(out),'-logFile',str(log)]
    if graphics:assert graphics=='-force-d3d11';args.append(graphics)
    start=time.time();write(BASE/(identifier+'-launch.json'),{'utcStart':start,'args':args,'windowActivation':False,'filter':group,'independentAssetsAndSettings':True})
    proc=subprocess.Popen(args,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW)
    code=proc.wait(timeout=1200)
    changed=[]
    for p in lane_evidence.rglob('*'):
        if not p.is_file():continue
        relative=p.relative_to(lane_evidence)
        if before.get(relative.as_posix())==(p.stat().st_mtime_ns,p.stat().st_size):continue
        dest=BASE/'GeneratedEvidence'/identifier/relative;dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest);changed.append(dest.relative_to(ROOT).as_posix())
    verdict={'exitCode':code,'seconds':time.time()-start,'freshXml':out.exists() and out.stat().st_mtime>=start,'generatedEvidence':changed}
    if out.exists():
        r=ET.parse(out).getroot();verdict.update({k:r.get(k) for k in ('total','passed','failed','skipped','inconclusive','result')})
    write(BASE/(identifier+'-exit.json'),verdict)
    print(json.dumps({k:v for k,v in verdict.items() if k!='generatedEvidence'}),flush=True)
    assert code==0 and verdict['freshXml'] and verdict['result']=='Passed' and all(verdict[k]=='0' for k in ('failed','skipped','inconclusive')),verdict
def build(identifier):
    assert identifier.replace('-','').isalnum()
    destination=ROOT/'Builds/Windows'/identifier;assert not destination.exists()
    for d in ('Assets','Packages','ProjectSettings'):shutil.copytree(ROOT/d,LANE/d,dirs_exist_ok=True)
    log=BASE/(identifier+'.log');assert not log.exists()
    write(BASE/(identifier+'-source.json'),[{'path':p.relative_to(ROOT).as_posix(),'sha256':digest(p)} for p in resources()])
    args=[str(UNITY),'-batchmode','-quit','-projectPath',str(LANE),'-executeMethod','Edrath.Enemies.Editor.CombatDemoBuild.Windows','-edrath-build-id',identifier,'-logFile',str(log)]
    start=time.time();write(BASE/(identifier+'-launch.json'),{'utcStart':start,'args':args,'windowActivation':False,'buildInIndependentCopy':True})
    process=subprocess.Popen(args,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW);code=process.wait(timeout=1200)
    source=LANE/'Docs/Phase4/Evidence/AdvancedAI'/(identifier+'.json');assert source.exists() and source.stat().st_mtime>=start,'Missing fresh Unity BuildReport summary'
    report=json.loads(source.read_text(encoding='utf-8-sig'));write(BASE/(identifier+'-build.json'),report)
    write(BASE/(identifier+'-exit.json'),{'exitCode':code,'seconds':time.time()-start,'report':report})
    assert code==0 and report['success'] and report['errors']==0,report
    shutil.copytree(LANE/'Builds/Windows'/identifier,destination)
    write(BASE/(identifier+'-copy.json'),{'files':[{'path':p.relative_to(ROOT).as_posix(),'sha256':digest(p)} for p in destination.rglob('*') if p.is_file()],'sourceCopy':str(LANE),'complete':True})
    print(json.dumps(report),flush=True)
def native(build,identifier):
    assert all(s.replace('-','').isalnum() for s in (build,identifier))
    exe=ROOT/'Builds/Windows'/build/'Edrath.exe';out=BASE/identifier;assert exe.exists() and not out.exists();out.mkdir()
    args=[str(exe),'-batchmode','-screen-width','1280','-screen-height','720','-edrath-phase4-audit',str(out),'-logFile',str(out/'Player.log')]
    start=time.time();write(out/'launch.json',{'utcStart':start,'args':args,'windowActivation':False,'isolatedPersistence':True})
    process=subprocess.Popen(args,cwd=exe.parent,creationflags=subprocess.CREATE_NO_WINDOW);code=process.wait(timeout=660)
    result=json.loads((out/'result.json').read_text(encoding='utf8')) if (out/'result.json').exists() else {'success':False,'error':'Missing fresh native verdict'}
    verdict={'exitCode':code,'seconds':time.time()-start,**result};write(out/'exit.json',verdict);print(json.dumps(verdict),flush=True)
    assert code==0 and result['success'] and result['combatChecks']>=213 and result['auditChecks']>40,verdict
if __name__=='__main__':
    if sys.argv[1]=='prepare':prepare()
    elif sys.argv[1]=='tests':tests(*sys.argv[2:5])
    elif sys.argv[1]=='tests-d3d11':tests(*sys.argv[2:5],graphics='-force-d3d11')
    elif sys.argv[1]=='native':native(*sys.argv[2:4])
    elif sys.argv[1]=='build':build(sys.argv[2])
    elif sys.argv[1]=='verify':
        tests('EditMode','phase4-audit-edit-02','Edrath.Enemies.Tests')
        tests('PlayMode','phase4-audit-play-02','Edrath.Enemies.Tests;Edrath.Tests.WeaponCollisionJourneyTests;Edrath.Tests.WeaponInputJourneyTests;Edrath.Tests.WeaponAcceptanceJourneyTests;Edrath.Tests.PhaseOneJourneyTests.InputReaderNormalizesDiagonalLatchesOnceAndReadsGamepadAim')
        build('phase4-full-audit-build-20261113-01')
        native('phase4-full-audit-build-20261113-01','native-full-audit-01')
    elif sys.argv[1]=='verify-release':
        tests('EditMode','phase4-audit-edit-03','Edrath.Enemies.Tests')
        tests('PlayMode','phase4-audit-api-after-01','Edrath.Enemies.Tests.Phase4FullAuditJourneyTests')
        build('phase4-full-audit-build-20261113-02')
        native('phase4-full-audit-build-20261113-02','native-full-audit-02')
    elif sys.argv[1]=='release-build':
        build('phase4-full-audit-build-20261113-02')
        native('phase4-full-audit-build-20261113-02','native-full-audit-02')
    else:raise ValueError('prepare or tests <platform> <fresh-id> <filter>')
