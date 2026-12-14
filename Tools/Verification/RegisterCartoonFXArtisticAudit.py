"""Append current candidate revisions and diagnostic evidence, without human approval."""
from pathlib import Path
import json, subprocess, hashlib

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXArtisticAudit'
OLD=ROOT/'Docs/Phase4/Evidence/CartoonFXSelection/RegistryRequests'
REGISTRY=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
REQUESTS=BASE/'RegistryRequests'

def load(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def main():
    if REQUESTS.exists():raise RuntimeError('Inspect existing append results before rerunning')
    REQUESTS.mkdir()
    results=[]
    entries={e['id']:e for e in load(BASE/'AfterSelection.json')['entries']}
    plan=load(BASE/'ArtisticPlan.json')['entries']
    def record(r):
        r['tool']={'skill':'art-asset-registry','script':'Tools/Verification/RegisterCartoonFXArtisticAudit.py'}
        p=REQUESTS/(r['id'].rsplit('/',1)[-1]+'.json')
        p.write_text(json.dumps(r,ensure_ascii=False,indent=2),encoding='utf8')
        proc=subprocess.run(['py',str(REGISTRY),'record','--root',str(ROOT),'--json',str(p)],capture_output=True,text=True,encoding='utf8',errors='replace')
        results.append({'id':r['id'],'exitCode':proc.returncode,'stdout':proc.stdout,'stderr':proc.stderr})
        (BASE/'RegistryResults.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf8')
        if proc.returncode:raise RuntimeError(proc.stdout+proc.stderr)
    for row in plan:
        if row['decision']!='AJUSTAR':continue
        e=entries[row['id']]
        r=load(OLD/('cfx-candidate-'+e['id']+'.json'))
        r['params']={k:e[k] for k in ('scale','duration','tint','opacity','previewHeight','decision','recommended')}
        r['links']=[x for x in r['links'] if x['rel']!='made-by']+[{'rel':'made-by','to':'job:cfx-artistic-audit-20261112-02'}]
        r['note']=e['title']+'; agent proposal AJUSTAR, adjustment executed. '+e['changes']+' Human artistic approval PENDING; gallery only.'
        record(r)
    r=load(OLD/'cfx-review-scene.json')
    r['note']='Catalogue 6 CONSERVAR / 14 AJUSTAR / 4 DESCARTAR, 20 recommended proposals; scene/cameras unchanged. Human approval pending.'
    record(r)
    ids=['phase4/cfx-candidate-'+r['id'] for r in plan]
    def previews(identifier,paths,note):
        record({'id':identifier,'kind':'qa-sheet','source':'authored','status':'diagnostic','files':[{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in paths],'parent':ids,'note':note})
    previews('phase4/cfx-artistic-first-pass-20261112-01',sorted((BASE/'cfx-art-capture-20261112-01').glob('*.png')),'First artistic pass 100 PNG; technical tests passed, visual weaknesses subsequently corrected; preserved evidence, not final appearance.')
    previews('phase4/cfx-artistic-final-20261112-02',sorted((BASE/'cfx-art-capture-20261112-02').glob('*.png'))+[BASE/'UI/Gallery-1920x1080.png'],'Final 100 PNG plus UI. Offscreen real particle simulation; no human artistic approval.')
    previews('phase4/cfx-artistic-contact-sheets-20261112-01',sorted((BASE/'Before').glob('Sheet-*.*'))+sorted((BASE/'After').glob('Sheet-*.*')),'Six before and six after contact sheets with real PNG frames, all 24 candidates individually inspected; agent recommendations only.')
    previews('phase4/cfx-artistic-browser-cards-20261112-01',sorted(BASE.glob('HTML-Cards-*.png')),'Initial CLI scrolled captures blank/partially painted; retained diagnostic failure. CDP captures wait for compositor and show actual cards at 1920x1080 and 1024x768, visually inspected; no human approval.')
    r=load(OLD/'cfx-html-review-20261112-01.json')
    r['files'] += [{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in sorted(BASE.glob('HTML-[0-9]*x*.png'))]
    r['parent'] += ['phase4/cfx-artistic-final-20261112-02']
    r['note']='Refined offline review, 60 real Chrome DOM checks across four window sizes; export handler checked, download not exercised. Human artistic approval pending.'
    record(r)
    latest={}
    for line in (ROOT/'ArtDirection/assets.jsonl').read_text(encoding='utf8').splitlines():
        if line.strip():
            item=json.loads(line);latest[item['id']]=item
    mismatches=[];count=0
    for result in results:
        for f in latest[result['id']]['files']:
            count+=1
            if hashlib.sha256((ROOT/f['path']).read_bytes()).hexdigest()!=f['sha256']:mismatches.append(f['path'])
    assert not mismatches,mismatches
    summary={'recordsAppended':len(results),'allInsertionsValidated':all(r['exitCode']==0 for r in results),'filesHashed':count,'mismatches':mismatches,'humanArtisticApproval':'PENDIENTE','scope':'New revisions only; incompatible historic ledger records preserved, no global clean claim.'}
    (BASE/'RegistryAcceptance.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf8')
    print(json.dumps(summary))
if __name__=='__main__':main()
