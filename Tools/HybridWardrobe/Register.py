import sys,json,hashlib,datetime,re
from pathlib import Path
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=Path(__file__).resolve().parents[2];candidate=Path('ArtDirection/candidates/HybridWardrobe_v001')
def sha(p):return hashlib.sha256((root/p).read_bytes()).hexdigest()
rows=ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[])
allfiles=[p.relative_to(root) for p in sorted((root/'Assets/Game/Resources/Wardrobe').rglob('*')) if p.is_file()]
allfiles.extend([Path('Assets/Game/Resources/WardrobeCatalogue.asset'),Path('Assets/Game/Resources/WardrobeCatalogue.asset.meta')])
inputs=[Path('Assets/Game/Resources/ModularAppearanceLibrary.asset'),Path('Assets/Game/Resources/WeaponPresentationLibrary.asset'),Path('Assets/Game/Scripts/Editor/HybridWardrobeTasks.cs')]
# Pin the original bitmap inputs as well as the registration data.
guids=set()
for library in inputs[:2]:guids.update(re.findall(r'guid: ([0-9a-f]{32})',(root/library).read_text(encoding='utf-8-sig')))
for meta in (root/'Assets').rglob('*.png.meta'):
    match=re.search(r'^guid: ([0-9a-f]{32})',meta.read_text(encoding='utf-8-sig'),re.M)
    if match and match.group(1) in guids:inputs.append(meta.with_suffix('').relative_to(root))
for key,kind,files,note in [
 ('artdirection/candidates/hybridwardrobe-v001/collection','frames',allfiles,'32 garments compiled from existing artwork over 896 registered poses, 28672 frame records in 32 atlases. Alpha coverage plus encoded material masks. No hand-redrawn art, no human approval.'),
 ('artdirection/candidates/hybridwardrobe-v001/review','qa-sheet',[candidate/'Review.html',candidate/'ReviewCheck.json',candidate/'Review-browser.png',candidate/'ReviewBrowserCheck.json']+list(p.relative_to(root) for p in sorted((root/candidate/'Evidence').glob('Collection-*/*.png')))+list(p.relative_to(root) for p in sorted((root/candidate/'Evidence').glob('Campaign-*/Wardrobe-8-directions.png')))+list(p.relative_to(root) for p in sorted((root/candidate/'Players').glob('*/Wardrobe/*.png')))+[Path(json.loads((root/candidate/'ReviewBrowserCheck.json').read_text())['screenshot'])],'Unity-composited collection and campaign snapshots; embedded local comparison rendered in real headless Chrome. Technical candidate, motion/naturalness still require human judgment.')]:
 previous=[r for r in rows if r['id']==key]
 record=dict(schema=1,id=key,rev=len(previous)+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),kind=kind,status='candidate',source='authored',files=[dict(path=p.as_posix(),sha256=sha(p),bytes=(root/p).stat().st_size,role='derived') for p in files],inputs=[dict(path=p.as_posix(),sha256=sha(p)) for p in inputs],tool=dict(skill='art-asset-registry',script='Tools/HybridWardrobe/Register.py'),links=[dict(rel='made-under',to='art:direction',rev=2)],note=note)
 errors=ledger.validate(record,strict=True);assert not errors,errors
 ledger.append(str(root/'ArtDirection/assets.jsonl'),record,expect_rev=len(previous))
 for file in record['files']:assert sha(Path(file['path']))==file['sha256']
 rows.append(record)
result=dict(passed=True,utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),records=2,humanArtApproved=False,scope='Only the two new wardrobe records; historical ledger is not recertified')
(root/candidate/'RegistryCheck.json').write_text(json.dumps(result,indent=2));print(json.dumps(result))
