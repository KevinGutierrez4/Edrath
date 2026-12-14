"""A copied, headless Unity test project; never shares writable Assets or Library databases."""
from pathlib import Path
import shutil,subprocess,json,hashlib,sys,time,xml.etree.ElementTree as ET
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'
LANE=ROOT/'.phase-tests/CartoonFXCombat-20261113-01'
UNITY=Path('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe')
def main():
    mode,identifier=sys.argv[1:3]
    if mode not in ('focused','regression','repair','final','retry-counter') or not identifier.replace('-','').isalnum():raise ValueError('Safe mode/id required')
    out=BASE/(identifier+'.xml');log=BASE/(identifier+'.log');exitfile=BASE/(identifier+'-exit.json')
    if any(p.exists() for p in (out,log,exitfile)):raise RuntimeError('Fresh evidence required')
    if not LANE.exists():
        LANE.mkdir(parents=True)
        for folder in ('Assets','Packages','ProjectSettings','Library/PackageCache'):
            print('Copying '+folder,flush=True);shutil.copytree(ROOT/folder,LANE/folder)
        (LANE/'Docs/Phase4/Evidence/CartoonFXCombatIntegration').mkdir(parents=True)
        for name in ('HumanArtisticApproval.json','ApprovedRuntimeLibrary.json'):
            shutil.copy2(BASE/name,LANE/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'/name)
    else:
        # Only called while this lane's prior Editor has exited. The primary workspace is
        # never overwritten; refresh copied source files for the next immutable test snapshot.
        shutil.copytree(ROOT/'Assets',LANE/'Assets',dirs_exist_ok=True)
    for directory in (ROOT/'Docs/Phase4/Evidence').iterdir():
        if directory.is_dir():(LANE/directory.relative_to(ROOT)).mkdir(parents=True,exist_ok=True)
    snapshot=[{'path':p.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for folder in ('Assets','Packages','ProjectSettings') for p in (ROOT/folder).rglob('*') if p.is_file()]
    (BASE/(identifier+'-source.json')).write_text(json.dumps(snapshot,indent=2),encoding='utf8')
    groups='Edrath.Enemies.Tests.CombatFxJourneyTests' if mode=='focused' else r'Edrath.Enemies.Tests.(?!EnemyVisualJourneyTests);Edrath.Tests.WeaponCollisionJourneyTests;Edrath.Tests.WeaponInputJourneyTests;Edrath.Tests.PhaseOneJourneyTests.InputReaderNormalizesDiagonalLatchesOnceAndReadsGamepadAim'
    if mode=='repair':groups=r'Edrath.Enemies.Tests.EnemyCoordinationJourneyTests;Edrath.Enemies.Tests.CombatBalanceJourneyTests.(Axe|Bow|Rapier|Staff)CompletesFourControlledEncounters;Edrath.Tests.WeaponAcceptanceJourneyTests'
    if mode=='final':groups+=';Edrath.Tests.WeaponAcceptanceJourneyTests'
    if mode=='retry-counter':groups='Edrath.Enemies.Tests.EnemyCoordinationJourneyTests.DodgeAndParryProduceDelayedCounterSpaceWithoutRetargetingCommittedAttacks'
    (BASE/(identifier+'-selection.json')).write_text(json.dumps({'filter':groups,'excludedFromHeadlessRun':[] if mode=='focused' else ['Edrath.Enemies.Tests.EnemyVisualJourneyTests (7 cases; windowed/end-of-frame capture constraints)','Edrath.Tests.PhaseOneJourneyTests.BootMenuRestSaveContinueAndTransitionsUseRealUiInput (UI screenshot requires end-of-frame)'],'reason':'Respect user instruction: never activate/focus Unity. New combat screenshots are explicitly rendered offscreen; excluded legacy cases are NOT marked passed.'},indent=2),encoding='utf8')
    args=[str(UNITY),'-batchmode','-edrath-cfx-lane','-projectPath',str(LANE),'-runTests','-testPlatform','PlayMode','-testFilter',groups,'-testResults',str(out),'-logFile',str(log)]
    start=time.time();(BASE/(identifier+'-launch.json')).write_text(json.dumps({'utcStart':start,'lane':str(LANE),'args':args,'noSharedWritableAssets':True},indent=2),encoding='utf8')
    proc=subprocess.Popen(args,cwd=LANE,creationflags=subprocess.CREATE_NO_WINDOW)
    code=proc.wait(timeout=1200)
    if (LANE/'Docs/Phase4/Evidence').exists():
        # Retain native test evidence and old suites' newly produced models without
        # replacing any existing source/evidence in the primary workspace.
        for p in (LANE/'Docs/Phase4/Evidence').rglob('*'):
            if not p.is_file():continue
            relative=p.relative_to(LANE);destination=ROOT/relative
            if not destination.exists():destination.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,destination)
    verdict={'code':code,'seconds':time.time()-start,'xmlExists':out.exists(),'logExists':log.exists(),'lane':str(LANE)}
    if out.exists():
        r=ET.parse(out).getroot();verdict.update({k:r.get(k) for k in ('total','passed','failed','skipped','inconclusive','result')})
    (exitfile).write_text(json.dumps(verdict,indent=2),encoding='utf8');print(json.dumps(verdict),flush=True)
    assert code==0 and verdict.get('result')=='Passed' and verdict.get('failed')=='0' and verdict.get('skipped')=='0' and verdict.get('inconclusive')=='0',verdict
if __name__=='__main__':main()
