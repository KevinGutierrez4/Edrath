"""Record local provenance and candidates; never approves artistic quality."""
from pathlib import Path
import json
import subprocess

ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXSelection'
REGISTRY=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
request_dir=BASE/'RegistryRequests'
request_dir.mkdir(parents=True,exist_ok=True)
pack_id='phase4/cartoonfx-free-r151-source'
log=[]

def record(identifier,files,**kw):
    request={'id':identifier,'kind':'other','source':'authored','status':'candidate','files':files,'tool':{'skill':'art-asset-registry','script':'Tools/Verification/RegisterCartoonFXArt.py'},**kw}
    p=request_dir/(identifier.rsplit('/',1)[-1]+'.json')
    if p.exists():raise RuntimeError('Record request already exists; inspect ledger before rerunning')
    p.write_text(json.dumps(request,ensure_ascii=False,indent=2),encoding='utf-8')
    r=subprocess.run(['py',str(REGISTRY),'record','--root',str(ROOT),'--json',str(p)],capture_output=True,text=True,encoding='utf-8',errors='replace')
    log.append({'id':identifier,'exitCode':r.returncode,'stdout':r.stdout,'stderr':r.stderr})
    (BASE/'RegistryResults.json').write_text(json.dumps(log,ensure_ascii=False,indent=2),encoding='utf-8')
    if r.returncode:raise RuntimeError(r.stdout+r.stderr)

def main():
    package=json.loads((BASE/'PackageInventory.json').read_text(encoding='utf-8'))
    record(pack_id,[{'path':r['path'],'role':'source','vendor':True} for r in package['assets'] if r['imported'] and r.get('bytes',0)>0],source='third-party',license='Standard Unity Asset Store EULA; Cartoon FX Remaster Free R 1.5.1',note='Acquired by the user through Unity Asset Store. Core-only import; original payloads unchanged. Local, no publication or artistic approval.')
    entries=json.loads((BASE/'Selection.json').read_text(encoding='utf-8'))['entries'];ids=[]
    for e in entries:
        if not e['selected']:continue
        identifier='phase4/cfx-candidate-'+e['id'];ids.append(identifier)
        files=[{'path':'Assets/CartoonFXGallery/Variants/'+e['id']+'.prefab','role':'derived'}]
        files += [{'path':p.relative_to(ROOT).as_posix(),'role':'derived'} for p in sorted((ROOT/'Assets/CartoonFXGallery/Materials').glob(e['id']+'_*.mat'))]
        record(identifier,files,parent=[pack_id],links=[{'rel':'depends-on','to':pack_id},{'rel':'made-under','to':'art:edrath-gdd-v3','rev':3},{'rel':'made-by','to':'job:cfx-selection-20261112-01'}],license='Derivative of Cartoon FX Remaster Free, Standard Unity Asset Store EULA',note=e['title']+'; human artistic acceptance pending; gallery only, no combat integration.',params={'scale':e['scale'],'duration':e['duration'],'tint':e['tint'],'opacity':e['opacity']})
    files=[{'path':'Assets/CartoonFXGallery/Scenes/CartoonFXSelectionGallery.unity','role':'derived'},{'path':'Assets/CartoonFXGallery/Data/Selection.asset','role':'derived'}]
    files += [{'path':p.relative_to(ROOT).as_posix(),'role':'derived'} for p in sorted((ROOT/'Assets/CartoonFXGallery/Materials').glob('Gallery*.mat'))]
    record('phase4/cfx-review-scene',files,parent=ids,note='Independent review scene, static existing Pixel Art reference and own preview cameras; not an artistic approval.')
    shots=sorted((BASE/'cfx-capture-20261112-02').glob('*.png'))+[BASE/'UI/Gallery-1920x1080.png']
    record('phase4/cfx-review-captures-20261112-02',[{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in shots],kind='qa-sheet',status='diagnostic',parent=ids,note='Offscreen technical captures. No automatic artistic verdict or approval.')
    old=sorted((BASE/'cfx-capture-20261112-01').glob('*.png'))
    record('phase4/cfx-initial-captures-20261112-01',[{'path':p.relative_to(ROOT).as_posix(),'role':'preview'} for p in old],kind='qa-sheet',status='diagnostic',parent=[pack_id],note='Initial 120 captures before legibility tuning and harness null-reference correction; preserved failure evidence, not final candidate appearance.')
    print(json.dumps({'records':len(log),'allInsertionsValidated':all(r['exitCode']==0 for r in log),'artisticApproval':False}))

if __name__=='__main__':main()
