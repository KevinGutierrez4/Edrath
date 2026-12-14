from pathlib import Path
import json,subprocess,hashlib,sys
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'
REGISTRY=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
def main():
    native=sys.argv[1];assert json.loads((BASE/native/'result.json').read_text(encoding='utf8'))['success']
    requests=BASE/'RegistryRequests';assert not requests.exists(),'Inspect existing append results instead of overwriting them';requests.mkdir()
    approval=json.loads((BASE/'HumanArtisticApproval.json').read_text(encoding='utf8'));parents=['phase4/cfx-candidate-'+e['id'] for e in approval['effects']]
    results=[]
    def record(r):
        r['tool']={'skill':'art-asset-registry','script':'Tools/Verification/RegisterCartoonFXCombatArt.py'}
        p=requests/(r['id'].rsplit('/',1)[-1]+'.json');p.write_text(json.dumps(r,ensure_ascii=False,indent=2),encoding='utf8')
        run=subprocess.run(['py',str(REGISTRY),'record','--root',str(ROOT),'--json',str(p)],capture_output=True,text=True,encoding='utf8',errors='replace')
        results.append({'id':r['id'],'exitCode':run.returncode,'stdout':run.stdout,'stderr':run.stderr});(BASE/'RegistryResults.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf8')
        if run.returncode:raise RuntimeError(run.stdout+run.stderr)
    record({'id':'phase4/cfx-combat-approved-library','kind':'other','source':'authored','status':'candidate','parent':parents,'links':[{'rel':'depends-on','to':p} for p in parents]+[{'rel':'made-by','to':'job:cfx-combat-integration-20261113'}],'files':[{'path':'Assets/Game/Resources/CombatFxApproved.asset','role':'shipped'},{'path':'Assets/Game/Resources/CombatFxApproved.asset.meta','role':'derived'}],'license':'References the locally acquired Cartoon FX Remaster Free derivatives; Standard Unity Asset Store EULA.','note':'Twenty variant appearances explicitly approved by Kevin; binding configuration technically verified, integrated artistic acceptance pending. No appearance bytes modified.'})
    for identifier in dict.fromkeys(('native-cfx-combat-20261113-01','native-cfx-combat-20261113-02','native-cfx-combat-20261113-03','native-cfx-combat-20261113-04',native)):
        paths=sorted((BASE/identifier).glob('*.png'))
        successful=json.loads((BASE/identifier/'result.json').read_text(encoding='utf8'))['success']
        assert len(paths)==51 if successful else len(paths)>0
        files=[{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in paths]
        if identifier==native:
            files.append({'path':'Docs/Phase4/CartoonFXCombatReview/index.html','role':'preview'})
            files += [{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in sorted(BASE.glob('Review-*.png'))]
        record({'id':'phase4/cfx-combat-'+identifier,'kind':'qa-sheet','source':'authored','status':'diagnostic','parent':['phase4/cfx-combat-approved-library'],'files':files,'links':[{'rel':'made-by','to':'job:cfx-combat-integration-20261113'}],'note':'Real Windows executable captures; source appearances approved, integrated review pending. Earlier runs retained, including obstructed phase-two capture in runs 01/02 and failed resume-readiness assertion in run 04. Final run uses an unobstructed scripted player position and bounded simulation-readiness checks. No camera source/assets modified. Run success: '+str(successful)})
    latest={}
    for line in (ROOT/'ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
        if line.strip():
            r=json.loads(line);latest[r['id']]=r
    checked=0
    for result in results:
        for f in latest[result['id']]['files']:
            assert hashlib.sha256((ROOT/f['path']).read_bytes()).hexdigest()==f['sha256'],f['path'];checked+=1
    for identifier in parents:assert latest[identifier]['status']=='approved'
    summary={'newRecords':len(results),'newInsertionsValidated':True,'newFilesHashed':checked,'approvedVariantIds':len(parents),'integratedArtisticAcceptance':'PENDIENTE','globalLedgerValidationClaim':False,'reason':'Historic incompatible ledger records retained, only new revisions/approval scope verified.'}
    (BASE/'RegistryAcceptance.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf8');print(json.dumps(summary))
if __name__=='__main__':main()
