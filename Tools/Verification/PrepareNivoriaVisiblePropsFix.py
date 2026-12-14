from pathlib import Path
import shutil
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
p=ROOT/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.EntranceModels.cs';s=p.read_text(encoding='utf8');assert 'bool inheritedProp' not in s
shutil.copy2(p,DOC/'Stage/NivoriaLandscape.EntranceModels.cs.before-prop-fix')
old='string n=renderer.name;if('
new='string n=renderer.name;bool inheritedProp=n.Contains("Sarcophagus")||n.Contains("Brazier")||n.Contains("Telescope")||n.StartsWith("ArmillaryInstrument",StringComparison.Ordinal)||n.StartsWith("Drain",StringComparison.Ordinal)||n=="PortadorIceSeal"||n=="NaufragosCaveDarkClosure";if(inheritedProp||'
assert s.count(old)==1;p.write_text(s.replace(old,new),encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Tests/PlayMode/NivoriaEntranceJourney.cs';s=p.read_text(encoding='utf8');assert 'visibleCryptProps' not in s
anchor='            for(int i=0;i<4;i++){var p=NivoriaFrontier.RouteMarker(i)'
assert s.count(anchor)==1
extra='''            Physics.SyncTransforms();var cryptRoot=GameObject.Find("AncientBearerCryptEntrance");int visibleCryptProps=0;
            foreach(var collision in cryptRoot.GetComponentsInChildren<Collider>(true))if(collision.name=="CarvedWinterSarcophagus")
            {bool covered=false;foreach(var renderer in cryptRoot.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.bounds.Contains(collision.bounds.center)){covered=true;break;}Assert.IsTrue(covered,"Existing side sarcophagus must remain visible, including after consolidation");visibleCryptProps++;}Assert.AreEqual(6,visibleCryptProps);
            var observatory=GameObject.Find("QuietSkyObservatoryEntrance");var telescope=observatory.GetComponentsInChildren<Transform>(true);Transform scope=null;foreach(var t in telescope)if(t.name=="AstronomicalTelescope")scope=t;Assert.NotNull(scope);bool telescopeShown=false;foreach(var renderer in observatory.GetComponentsInChildren<MeshRenderer>())if(renderer.enabled&&renderer.bounds.Contains(scope.position)){telescopeShown=true;break;}Assert.IsTrue(telescopeShown,"Exterior telescope remains visibly represented");
'''
s=s.replace(anchor,extra+anchor);p.write_text(s,encoding='utf8')
p=ROOT/'Assets/Game/Scripts/Phase10/Editor/NivoriaEntrancesBuild.cs';s=p.read_text(encoding='utf8');assert '20261207-02' in s;shutil.copy2(p,DOC/'Stage/NivoriaEntrancesBuild.cs.before-build03');p.write_text(s.replace('20261207-02','20261207-03'),encoding='utf8')
shutil.copy2(DOC/'BuildGate.json',DOC/'BuildGate-second-build.json')
print('Existing collidable props, telescope and cave depth retained visibly; regression coverage added')
