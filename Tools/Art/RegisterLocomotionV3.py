"""Append provenance through the installed registry library. Never invokes Git."""
import sys,json,hashlib,datetime,importlib.util
from pathlib import Path
root=Path(__file__).resolve().parents[2]
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
folder='ArtDirection/candidates/CharacterLocomotion_v003'
def sha(p): return hashlib.sha256((root/p).read_bytes()).hexdigest()
def record(p,kind,prompt=None,inputs=None,parent=None):
    ident=ledger.slugify(p)
    rows=ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[])
    prior=[r for r in rows if r.get('id')==ident]
    if prior and prior[-1]['files'][0]['sha256']==sha(p): return
    rec=dict(schema=1,id=ident,rev=len(prior)+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),kind=kind,status='candidate',source='generated' if kind=='sheet' else 'authored',files=[dict(path=p,role='source' if kind=='sheet' else 'derived',sha256=sha(p),bytes=(root/p).stat().st_size)],tool=dict(skill='imagegen' if kind=='sheet' else 'codex-visual',script='Tools/Art/PrepareLocomotionV3.cjs'),links=[dict(rel='made-under',to='art:direction',rev=2)],inputs=[dict(path=i,sha256=sha(i)) for i in inputs or []],note='New locomotion candidate; user authorized implementation, human artistic approval pending.')
    if prompt: rec['params']=dict(prompt_file=prompt,prompt_sha256=sha(prompt))
    if parent: rec['parent']=parent
    errors=ledger.validate(rec,strict=True)
    if errors: raise ValueError(errors)
    ledger.append(str(root/'ArtDirection/assets.jsonl'),rec,expect_rev=len(prior))
    print(ident)
for name in ['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight']:
    source=f'{folder}/{name}_source.png'
    if not (root/source).exists(): continue
    prompt=f'{folder}/{name}_prompt.txt'
    inputs=['ART_DIRECTION.md',f'Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_{name}.png']
    parents=None
    if name=='Front' and (root/f'{folder}/Front_alpha_prompt.txt').exists():
        old=f'{folder}/Front_background_source.png'
        record(old,'sheet',prompt,inputs)
        prompt=f'{folder}/Front_alpha_prompt.txt';inputs=[old,'ART_DIRECTION.md'];parents=[ledger.slugify(old)]
    record(source,'sheet',prompt,inputs,parents)
if '--frames' in sys.argv:
    data=json.loads((root/f'{folder}/Registration.json').read_text())
    for e in data['entries']:
        record(e['path'],'sprite',inputs=[e['source'],e.get('headReference','ART_DIRECTION.md'),'ART_DIRECTION.md'],parent=[ledger.slugify(e['source'])])
    record(f'{folder}/Registration.json','frames',inputs=['ART_DIRECTION.md'])
if '--live' in sys.argv:
    data=json.loads((root/f'{folder}/Registration.json').read_text())
    changed={e['target']:e['sha256'] for e in data['entries']}
    parts='Assets/Game/Art/ModularAppearance_v001/parts.json'
    changed[parts]=sha(parts)
    rows=ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[])
    latest={r['id']:r for r in rows}
    updated=0
    for old in latest.values():
        if not any(f['path'] in changed and (f.get('sha256')!=changed[f['path']] or f.get('bytes')!=(root/f['path']).stat().st_size) for f in old['files']): continue
        rec=dict(old)
        rec.update(rev=old['rev']+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),status='candidate',source='authored',tool=dict(skill='codex-visual',script='Tools/Art/PrepareLocomotionV3.cjs'),params=dict(registration_file=f'{folder}/Registration.json'),inputs=[dict(path=f'{folder}/Registration.json',sha256=sha(f'{folder}/Registration.json'))],note='Authorized new walk/run integration; only the named locomotion frames/registration changed in this historical bundle. Other members retained. Human approval pending.')
        for key in ['gates','verdict','approver']: rec.pop(key,None)
        rec['files']=[dict(f,sha256=changed[f['path']],bytes=(root/f['path']).stat().st_size) if f['path'] in changed else dict(f) for f in old['files']]
        errors=ledger.validate(rec,strict=True)
        if errors: raise ValueError(errors)
        ledger.append(str(root/'ArtDirection/assets.jsonl'),rec,expect_rev=old['rev']);updated+=1
    for e in data['entries']:
        if not any(any(f['path']==e['target'] for f in row['files']) for row in latest.values()):
            record(e['target'],'sprite',inputs=[e['path'],f'{folder}/Registration.json'],parent=[ledger.slugify(e['path'])])
    print('Updated historical bundles:',updated)
