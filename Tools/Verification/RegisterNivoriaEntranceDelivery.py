from pathlib import Path
import sys,json,hashlib
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
sys.path.insert(0,str(ROOT/'Tools/Verification'))
from RegisterNivoriaEntranceAssets import record
resources=ROOT/'Assets/Game/Resources/Nivoria/Entrances'
excluded={'SurfaceAtlas.png','EntranceSurface.shader'}
files=[(p.relative_to(ROOT).as_posix(),'shipped') for p in resources.rglob('*') if p.is_file() and p.name not in excluded]
files += [('Assets/Game/Scripts/Phase10/Runtime/'+n,'source') for n in ['NivoriaLandscape.EntranceArt.cs','NivoriaLandscape.EntranceModels.cs','NivoriaPermafrostAscent.cs','NivoriaAscentBackdrop.cs']]
files += [('Docs/Phase10/EntrancesImplementation_20261207/BridgeFitResult.json','derived'),('Docs/Phase10/EntrancesImplementation_20261207/Stage/Bridge-before-deck-fit.prefab','source')]
record('nivoria/entrance-runtime-kit-20261207-v001','mesh','authored',files,['nivoria/entrance-model-batch-20261207-v001','nivoria/entrance-surface-atlas-20261207-v001'],'Integrated generated hero models and authored traversal kit; exact imported counts in AuthorResult.json. Candidate, human art/balance/GPU review pending. Separate collision proxies; existing AI/controls/camera retained.')
captures=[]
for p in DOC.glob('Evidence/Campaign-*/Entrances.json'):
    captures.append(p.parent)
last=sorted(captures)[-1]
record('nivoria/entrance-runtime-review-20261207-v001','qa-sheet','authored',[(p.relative_to(ROOT).as_posix(),'preview') for p in last.glob('*.png')]+[((DOC/'Gallery.html').relative_to(ROOT).as_posix(),'preview')],['nivoria/entrance-runtime-kit-20261207-v001'],'Actual Unity final PlayMode captures; human acceptance pending. Test-only auxiliary capture cameras did not modify production camera.')
import registry_ledger as ledger
latest=ledger.last_by_id(ledger.load(ROOT/'ArtDirection/assets.jsonl'))
ids=['nivoria/entrance-model-sheet-20261207-v001','nivoria/entrance-model-batch-20261207-v001','nivoria/entrance-runtime-kit-20261207-v001','nivoria/entrance-runtime-review-20261207-v001','nivoria/entrance-surface-atlas-20261207-v001']
rows=[]
for ident in ids:
    r=latest[ident];assert not ledger.validate(r)
    for f in r['files']:
        ok=hashlib.sha256((ROOT/f['path']).read_bytes()).hexdigest()==f['sha256'];assert ok
        rows.append({'id':ident,'path':f['path'],'match':ok})
(DOC/'ArtRegistryVerification.json').write_text(json.dumps({'success':True,'scope':'Only task-created assets, not a whole-project historical ledger certification','files':rows},indent=2),encoding='utf8')
print(json.dumps({'assetIds':ids,'filesVerified':len(rows)}))
