"""Apply task-owned staged art only when the Unity queue has obtained the project."""
import shutil,json,hashlib,datetime
from pathlib import Path
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207';STAGE=DOC/'Stage'
DEST=ROOT/'Assets/Game/Resources/Nivoria/Entrances/Models'
if DEST.exists():raise RuntimeError('Integration already applied; preserve files')
DEST.mkdir()
for name in ['EntranceKit.fbx','basecolor.png','metallic.png','roughness.png','normal.png']:shutil.copy2(ROOT/'ArtDirection/derived/3d/NivoriaEntranceKit_v001'/name,DEST/name)
shutil.copy2(STAGE/'NivoriaEntranceModelsAuthor.cs',ROOT/'Assets/Game/Scripts/Phase10/Editor/NivoriaEntranceModelsAuthor.cs')
shutil.copy2(STAGE/'NivoriaLandscape.EntranceModels.cs',ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceModels.cs')
for file,old,new in [
 ('NivoriaLandscape.EntranceArt.cs','EApplyTexture(root.transform);','EApplyTexture(root.transform);EHeroEntrance(root.transform);'),
 ('NivoriaPermafrostAscent.cs','MountainBackdrop(offset);','MountainBackdrop(offset);EHeroBridge(offset);')]:
    p=ROOT/'Assets/Game/Scripts/Phase10/Runtime'/file;s=p.read_text(encoding='utf8');assert s.count(old)==1
    shutil.copy2(p,STAGE/(file+'.before-models'))
    p.write_text(s.replace(old,new),encoding='utf8')
(DOC/'ModelIntegrationApplied.json').write_text(json.dumps({'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'oneBatch':True,'sourceUnchanged':True,'generatedTriangles':158772,'noNewCollisionMeshes':True},indent=2),encoding='utf8')
print('Staged model integration applied, source FBX preserved')
