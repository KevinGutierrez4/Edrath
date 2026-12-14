import sys,json,hashlib,datetime
from pathlib import Path
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts')
import registry_ledger as ledger
root=Path(__file__).resolve().parents[2]
review=Path('ArtDirection/review/CharacterMotionPolish_v005')
candidate=Path('ArtDirection/candidates/CharacterMotionPolish_v005')
data=json.loads((root/review/'GalleryCheck.json').read_text())
files=[review/'Review.html',review/'GalleryCheck.json',candidate/'StaticReview.json']
for directory in [data['before'],data['after']]:files.extend(p.relative_to(root) for p in sorted((root/review/directory).glob('*.png')))
play=json.loads((root/candidate/'Evidence/play-04/NativeResult.json').read_text())
assert play['success'] and play['fresh'] and play['nativeExitCode']==0
started=datetime.datetime.fromisoformat(play['startedUtc'].replace('Z','+00:00'))
for directory in sorted((root/candidate/'Evidence').glob('Campaign-*')):
    captured=datetime.datetime.strptime(directory.name[len('Campaign-'):],'%Y%m%dT%H%M%S%f').replace(tzinfo=datetime.timezone.utc)
    if captured<started:continue
    files.extend(p.relative_to(root) for p in sorted(directory.iterdir()) if p.suffix in ['.png','.csv'] or p.name=='Summary.json')
def sha(p):return hashlib.sha256((root/p).read_bytes()).hexdigest()
ident='artdirection/review/charactermotionpolish-v005/review'
previous=[r for r in ledger.load(str(root/'ArtDirection/assets.jsonl'),errors=[]) if r['id']==ident]
inputs=[Path('Assets/Game/Scripts/Runtime/Character/ModularCosmeticSpriteCache.cs'),Path('Assets/Game/Scripts/Runtime/Character/AccessorySpritePresentation.cs'),Path('Assets/Game/Scripts/Runtime/ArtTests/PixelMotionAvatar.cs'),Path('Assets/Game/Scripts/Runtime/ArtTests/PixelPoseContinuity.cs'),Path('Assets/Game/Scripts/Runtime/Weapons/WeaponHandSockets.cs')]
inputs.extend([Path('Assets/Game/Scripts/Runtime/ArtTests/PixelLocomotionClock.cs'),Path('Assets/Game/Scripts/Phase7/Tests/PlayMode/CharacterMotionPolishJourney.cs'),Path('Assets/Game/Resources/ModularAppearanceLibrary.asset'),Path('Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset')])
record=dict(schema=1,id=ident,rev=len(previous)+1,ts=datetime.datetime.now(datetime.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'),kind='qa-sheet',status='candidate',source='authored',files=[dict(path=p.as_posix(),sha256=sha(p),bytes=(root/p).stat().st_size,role='derived') for p in files],inputs=[dict(path=p.as_posix(),sha256=sha(p)) for p in inputs],tool=dict(skill='art-asset-registry',script='Tools/Art/RegisterMotionPolish.py'),parent=['artdirection/candidates/characterlocomotion-v004-mousereview/frames'],links=[dict(rel='made-under',to='art:direction',rev=2)],note='Existing 128 source drawings preserved. Real cosmetic before/after output and new cumulative-campaign motion evidence. Technical candidate; no human naturalness acceptance or new art generation.')
assert not ledger.validate(record,strict=True),ledger.validate(record,strict=True)
ledger.append(str(root/'ArtDirection/assets.jsonl'),record,expect_rev=len(previous))
for file in record['files']:assert sha(Path(file['path']))==file['sha256']
out=dict(utc=record['ts'],passed=True,scope=ident,files=len(files),humanArtApproved=False,globalHistoricalLedgerNotCertified=True)
(root/candidate/'RegistryCheck.json').write_text(json.dumps(out,indent=2))
print(json.dumps(out))
