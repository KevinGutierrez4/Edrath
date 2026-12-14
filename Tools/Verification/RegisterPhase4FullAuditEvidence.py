from pathlib import Path
import json,sys,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/FullAudit-20261113-01'
def main():
    inventory=json.loads((BASE/'CaptureIndex.json').read_text(encoding='utf8'))
    result=json.loads((BASE/'native-full-audit-02/result.json').read_text(encoding='utf8'));assert result['success']
    request=BASE/'RegistryRequest.json';assert not request.exists(),'Preserve append-only results; do not rerun blindly.'
    paths=sorted(p.relative_to(ROOT).as_posix() for p in BASE.rglob('*.png'))+[inventory['offlinePage']]
    record={'id':'phase4/full-audit-20261113-01','kind':'qa-sheet','source':'authored','status':'diagnostic','parent':['phase4/cfx-combat-approved-library'],'links':[{'rel':'made-by','to':'job:phase4-full-audit-20261113-01'}],'files':[{'path':p,'role':'preview'} for p in paths],'tool':{'skill':'art-asset-registry','script':'Tools/Verification/RegisterPhase4FullAuditEvidence.py'},'license':'Local project diagnostic captures containing existing project and acquired vendor assets; no redistribution.','note':'Fresh technical full Phase4 audit: final PlayMode and Windows executable. No artistic approval inferred; twenty effect appearances unchanged. Explicit camera rendering excludes overlay HUD, whose values/lifecycle were verified structurally. Phase4 remains open.'}
    request.write_text(json.dumps(record,indent=2),encoding='utf8')
    script='C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py'
    run=subprocess.run(['py',script,'record','--root',str(ROOT),'--json',str(request)],capture_output=True,text=True,encoding='utf8',errors='replace')
    verdict={'exitCode':run.returncode,'stdout':run.stdout,'stderr':run.stderr};(BASE/'RegistryResult.json').write_text(json.dumps(verdict,indent=2),encoding='utf8');assert run.returncode==0,verdict
    current={}
    for line in (ROOT/'ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
        if line.strip():
            r=json.loads(line);current[r['id']]=r
    for f in current[record['id']]['files']:assert hashlib.sha256((ROOT/f['path']).read_bytes()).hexdigest()==f['sha256']
    before=(ROOT/'.phase-backups/Phase4FullAudit_Before_20261113_01/ArtDirection/assets.jsonl').read_bytes();assert (ROOT/'ArtDirection/assets.jsonl').read_bytes().startswith(before)
    verdict={'newRecordStatus':'diagnostic','newFilesVerified':len(paths),'originalLedgerPrefixPreserved':True,'globalLedgerValidationClaim':False,'artisticApprovalInferred':False}
    (BASE/'RegistryAcceptance.json').write_text(json.dumps(verdict,indent=2),encoding='utf8');print(json.dumps(verdict))
if __name__=='__main__':main()
