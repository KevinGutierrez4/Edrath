"""Record final loop and campaign evidence without touching Git or game assets."""
import sys,json,hashlib,datetime
from pathlib import Path
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=Path(__file__).resolve().parents[2]
base=Path('ArtDirection/candidates/CharacterLocomotion_v003')
def sha(p):return hashlib.sha256((root/p).read_bytes()).hexdigest()
receipt=json.loads((root/base/'Evidence/play-final-04/NativeResult.json').read_text())
assert receipt['success'] and receipt['nativeExitCode']==0
campaigns=sorted(p for p in (root/base/'Evidence').glob('Campaign-*') if (p/'Summary.json').exists())
campaign=campaigns[-1]
assert (campaign/'Summary.json').stat().st_mtime>=datetime.datetime.fromisoformat(receipt['startedUtc'].replace('Z','+00:00')).timestamp()
files=sorted((root/base/'Review').rglob('*.png'))+sorted(campaign.glob('*.png'))+[root/base/'Gallery.html']
assert len(list(campaign.glob('*.png')))==256
ident='artdirection/candidates/characterlocomotion-v003/review/final-campaign-loops'
rows=ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[])
old=[r for r in rows if r['id']==ident]
rec=dict(schema=1,id=ident,rev=len(old)+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),kind='qa-sheet',status='candidate',source='authored',parent=['artdirection/candidates/characterlocomotion-v003/registration'],files=[dict(path=p.relative_to(root).as_posix(),role='derived',sha256=sha(p.relative_to(root)),bytes=p.stat().st_size) for p in files],tool=dict(skill='art-asset-registry',script='Tools/Art/ReviewLocomotionV3.cjs'),inputs=[dict(path=(base/'Registration.json').as_posix(),sha256=sha(base/'Registration.json')),dict(path=(base/'Evidence/play-final-04/results.xml').as_posix(),sha256=sha(base/'Evidence/play-final-04/results.xml'))],links=[dict(rel='made-under',to='art:direction',rev=2)],note='Final loop comparisons and actual campaign-player captures; technical review evidence, no human artistic approval claimed.')
assert not ledger.validate(rec,strict=True),ledger.validate(rec,strict=True)
ledger.append(str(root/'ArtDirection/assets.jsonl'),rec,expect_rev=len(old))
print(json.dumps(dict(id=ident,files=len(files),status='candidate')))
