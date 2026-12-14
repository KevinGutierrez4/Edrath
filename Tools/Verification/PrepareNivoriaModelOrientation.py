"""Correct actual FBX facing identified in preserved play09 captures; no model regeneration."""
from pathlib import Path
import shutil
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceModels.cs';s=p.read_text(encoding='utf8')
assert 'Quaternion.Euler(0,180,0)' not in s
shutil.copy2(p,DOC/'Stage/NivoriaLandscape.EntranceModels.cs.before-facing')
s=s.replace('case "AncientBearerCryptEntrance":','case "PermafrostExpeditionThreshold":key="Bridge";offset=new Vector3(0,0,5);break;\n                case "AncientBearerCryptEntrance":')
s=s.replace('model.transform.localPosition=offset;','model.transform.localPosition=offset;model.transform.localRotation=Quaternion.Euler(0,180,0);')
s=s.replace('model.transform.localPosition=offset+new Vector3(0,0,6);','model.transform.localPosition=offset+new Vector3(0,0,6);model.transform.localRotation=Quaternion.Euler(0,180,0);')
p.write_text(s,encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaEntranceJourney.cs';s=p.read_text(encoding='utf8')
s=s.replace('"Model_Ship","Model_Observatory","Model_Crypt"','"Model_Ship","Model_Observatory","Model_Crypt","Model_Bridge"')
old='Assert.IsTrue(frontier.InPermafrostAscent);yield return null;'
assert s.count(old)==1
new=old+'\n            var bridge=GameObject.Find("Model_PermafrostBridge");Assert.NotNull(bridge);Assert.AreEqual(0,bridge.GetComponentsInChildren<Collider>().Length);var bridgeOrigin=NivoriaFrontier.AscentOrigin-NivoriaFrontier.Origin;CaptureTown("Mountain-bridge",bridgeOrigin+new Vector3(12,7,-10),bridgeOrigin+new Vector3(0,1,6));'
p.write_text(s.replace(old,new),encoding='utf8')
print('Imported facing corrected for all four models; exterior bridge and bridge capture added')
