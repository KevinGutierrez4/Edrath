from pathlib import Path
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntranceExpansion_20261207'
import json
assert json.loads((DOC/'AuthorResult.json').read_text(encoding='utf8'))['success']
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceArt.cs';s=p.read_text(encoding='utf8');assert 'DressEntrance(root.transform)' not in s
s=s.replace('EHeroEntrance(root.transform);','EHeroEntrance(root.transform);DressEntrance(root.transform);')
a='            EntranceAssembly("AncientBearerCryptEntrance",new Vector3(25,0,149),0,CryptEntrance);\n            EntranceAssembly("PermafrostExpeditionThreshold",new Vector3(-27,0,145),-90,ExpeditionThreshold);'
assert a in s;s=s.replace(a,'            EntranceAssembly("PermafrostExpeditionThreshold",new Vector3(-27,0,145),-90,ExpeditionThreshold);\n            EntranceAssembly("AncientBearerCryptEntrance",new Vector3(25,0,149),0,CryptEntrance);');p.write_text(s,encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaPermafrostAscent.cs';s=p.read_text(encoding='utf8');assert 'DressPermafrostMountain(offset)' not in s;s=s.replace('MountainBackdrop(offset);EHeroBridge(offset);','MountainBackdrop(offset);EHeroBridge(offset);DressPermafrostMountain(offset);');p.write_text(s,encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaEntranceJourney.cs';s=p.read_text(encoding='utf8').replace('Docs/Phase10/EntrancesImplementation_20261207/Evidence/','Docs/Phase10/EntranceExpansion_20261207/Evidence/')
anchor='            for(int i=0;i<4;i++){var p=NivoriaFrontier.RouteMarker(i)'
assert s.count(anchor)==1
extra='''            var names=new[]{"NaufragosFrozenShipEntrance","QuietSkyObservatoryEntrance","PermafrostExpeditionThreshold","AncientBearerCryptEntrance"};
            for(int route=0;route<4;route++){var root=GameObject.Find(names[route]);Assert.NotNull(root.transform.Find("Construction_"+names[route]));Assert.AreEqual(route%2==0?-1:1,System.Math.Sign(root.transform.localPosition.x),"Map branch side preserved");Assert.AreEqual(route<2?70:145,NivoriaFrontier.RouteMarker(route).z-NivoriaFrontier.Origin.z,.01f,"Map crossing order preserved");}
            CaptureTown("Map-order",new Vector3(0,190,107),new Vector3(0,0,108));
'''
s=s.replace(anchor,extra+anchor)
anchor='            Assert.AreEqual(3,System.Array.FindAll'
assert s.count(anchor)==1
extra='''            var dressing=GameObject.Find("PermafrostMountainConstruction");Assert.NotNull(dressing);var volumes=dressing.GetComponentsInChildren<NivoriaEntranceVolume>();Assert.GreaterOrEqual(volumes.Length,6);yield return null;float fxClock=volumes[0].Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(fxClock,volumes[0].Clock,"3D ambient mesh effects freeze while paused");Time.timeScale=1;yield return new WaitForSeconds(.1f);Assert.Greater(volumes[0].Clock,fxClock,"3D effects resume normally");
'''
s=s.replace(anchor,extra+anchor);p.write_text(s,encoding='utf8')
print('Four entrances keep original map coordinates; new construction and 3D VFX integrated')
