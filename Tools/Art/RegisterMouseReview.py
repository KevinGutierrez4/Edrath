import sys,json,hashlib,datetime
from pathlib import Path
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=Path(__file__).resolve().parents[2]
folder=Path('ArtDirection/candidates/CharacterLocomotion_v004_MouseReview')
def sha(p):return hashlib.sha256((root/p).read_bytes()).hexdigest()
def append(ident,kind,files,inputs,parent=None,note=''):
    prior=[r for r in ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[]) if r['id']==ident]
    rec=dict(schema=1,id=ident,rev=len(prior)+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),kind=kind,status='candidate',source='authored',files=[dict(path=p.as_posix(),sha256=sha(p),bytes=(root/p).stat().st_size,role='derived') for p in files],inputs=[dict(path=p.as_posix(),sha256=sha(p)) for p in inputs],tool=dict(skill='art-asset-registry',script='Tools/Art/RegisterMouseReview.py'),links=[dict(rel='made-under',to='art:direction',rev=2)],note=note)
    if parent:rec['parent']=parent
    errors=ledger.validate(rec,strict=True)
    assert not errors,errors
    ledger.append(str(root/'ArtDirection/assets.jsonl'),rec,expect_rev=len(prior))
    print(json.dumps(dict(id=ident,files=len(files),status='candidate')))
data=json.loads((root/folder/'Registration.json').read_text())
if '--review' in sys.argv:
    campaigns=sorted(p for p in (root/folder/'Evidence').glob('Campaign-*') if (p/'Summary.json').exists())
    campaign=campaigns[-1]
    append('artdirection/candidates/characterlocomotion-v004-mousereview/campaign-review','qa-sheet',[folder/'Preview.html']+[p.relative_to(root) for p in sorted(campaign.glob('*.png'))]+[campaign.relative_to(root)/'Summary.json'],[folder/'Registration.json'],parent=['artdirection/candidates/characterlocomotion-v004-mousereview/frames'],note='256 real cumulative-campaign offscreen captures; 1024 pose/weapon/wardrobe combinations checked. Synchronized comparison is a review aid, not human artistic approval or continuous gameplay footage.')
    sys.exit(0)
if '--live' in sys.argv:
    changed={e['target']:e['sha256'] for e in data['entries']}
    parts='Assets/Game/Art/ModularAppearance_v001/parts.json';changed[parts]=sha(Path(parts))
    latest={r['id']:r for r in ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[])}
    count=0
    for old in latest.values():
        if not any(f['path'] in changed and (f['sha256']!=changed[f['path']] or f.get('bytes')!=(root/f['path']).stat().st_size) for f in old['files']):continue
        rec=dict(old);rec.update(rev=old['rev']+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),status='candidate',source='authored',tool=dict(skill='art-asset-registry',script='Tools/Art/RegisterMouseReview.py'),inputs=[dict(path=(folder/'Registration.json').as_posix(),sha256=sha(folder/'Registration.json'))],note='User video correction: two head masks and measured garment waist registration; previous proof retained, no human artistic approval.')
        rec['parent']=list(dict.fromkeys(rec.get('parent',[])+['artdirection/candidates/characterlocomotion-v004-mousereview/frames']))
        rec['files']=[dict(f,sha256=changed[f['path']],bytes=(root/f['path']).stat().st_size) if f['path'] in changed else dict(f) for f in old['files']]
        for key in ['gates','verdict','approver']:rec.pop(key,None)
        assert not ledger.validate(rec,strict=True),ledger.validate(rec,strict=True)
        ledger.append(str(root/'ArtDirection/assets.jsonl'),rec,expect_rev=old['rev']);count+=1
    print(json.dumps(dict(updatedLiveBundles=count)));sys.exit(0)
append('artdirection/candidates/characterlocomotion-v004-mousereview/frames','frames',[Path(e['path']) for e in data['entries']]+[folder/'Registration.json'],[Path('ArtDirection/candidates/CharacterLocomotion_v003/Registration.json'),Path('Tools/Art/ActionHeadPixels.cjs'),Path('Tools/Art/PrepareLocomotionV3.cjs')],parent=[ledger.slugify('ArtDirection/candidates/CharacterLocomotion_v003/Registration.json')],note='User requested correction of deformations in the new character; two head masks corrected, 128 belt landmarks measured; not human approved.')
evidence=Path('ArtDirection/review/CharacterLocomotion_MouseReview_20261203_01')
append('artdirection/review/characterlocomotion-mousereview-20261203-01/video-evidence','qa-sheet',[p.relative_to(root) for p in sorted((root/evidence).glob('*.png'))]+[evidence/'VideoMetadata.json'],[evidence/'VideoMetadata.json'],note='Frames decoded from user-supplied 33.5335-second video. One-second visual sampling plus cursor/pose inspection; audio not examined; original hash in metadata.')
