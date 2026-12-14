const fs=require('node:fs');let s=fs.readFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/RegionalEntranceJourney.cs','utf8');
const legacy=s.indexOf('        [UnityTest]public IEnumerator LegacySaveUsesFourRealEntrancesInteriorAtlasAndCorrectPersistentReturns()'),cleanup=s.indexOf('        [UnityTearDown]');
s=s.slice(0,legacy)+`
        [UnityTest,Timeout(720000)]public IEnumerator FourEntrancesUseRealEAndPreserveRestInventoryAndReturn()
        {
            Assert.That(boot.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
            for(int i=0;i<4;i++)
            {
                var presentation=Object.FindAnyObjectByType<DungeonThresholdPresentation>();yield return Wait(()=>presentation!=null&&presentation.Ready,"Threshold names and physical posts");
                if(i==3)
                {
                    // Synthetic legacy-access fixture ONLY. No boss, core or local victories are awarded.
                    // The unavailable historical F7 file is not reconstructed or claimed as migration evidence.
                    world.Canonical.Facts.sliceSanctuaryAccess=true;yield return null;yield return null;
                    Assert.That(presentation.SanctuaryBarrier.enabled,Is.False);Assert.That(presentation.SanctuaryVeil.activeSelf,Is.False);
                }
                var entry=presentation.Entries[i];var ground=Object.FindAnyObjectByType<VeldrathGround>();var start=entry.Portal+entry.Outward*9;start=ground.At(new Vector2(start.x,start.z));
                world.Host.Arena.Player.Teleport(start+Vector3.up*.04f,Quaternion.identity);stage="entry-"+i;yield return Walk(entry.Portal+entry.Outward*1.4f);
                Assert.That(world.Canonical.InteractionLabel(),Does.Contain(VeldrathRegionalLocations.DungeonName(i)));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
                var inventoryBefore=world.Host.Actor.Session.Capture();string inventory=JsonUtility.ToJson(inventoryBefore);
                yield return Shot("D"+(i+1)+"-threshold");yield return PressE();yield return Ready(i==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonScene(i));
                Assert.That(world.Canonical.Completed,Is.Zero);Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
                stage="interior-return-"+i;yield return Walk(world.Canonical.PortalPosition+Vector3.forward*1.3f);yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.25f));
                var after=world.Host.Actor.Session.Capture();Assert.That(after.acceptedQuests.Distinct().Count(),Is.EqualTo(after.acceptedQuests.Length));if(i<3)Assert.That(after.acceptedQuests,Does.Contain("campaign:f9:dungeon:"+(i+1)));
                after.acceptedQuests=inventoryBefore.acceptedQuests;Assert.That(JsonUtility.ToJson(after),Is.EqualTo(inventory),"No items/currency/progress fabricated by entry artwork");
                var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(i));Assert.That(world.TryRest(rest,out var error),Is.True,error);
                Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Saved exterior menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
                Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(i)),Is.LessThan(.25f));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            }
            File.WriteAllText(root+"/result.json","{\\"passed\\":true,\\"scope\\":\\"Four real E entry/start-return/rest/menu/Continue cycles, zero victories/core and inventory unchanged except existing quest acceptance. D4 alone uses an explicit synthetic slice-access flag; not actual F7 migration or combat evidence.\\"}");
        }
`+s.slice(cleanup);
s=s.replaceAll('RegionalEntranceJourney','DungeonEntranceTravelJourney').replaceAll('Docs/Phase9/Evidence/RegionalEntrances/','Docs/Phase9/Entrances_20261205_01/Travel/');
s=s.replace(/\s*if\(TestContext\.CurrentContext\.Test\.Name\.StartsWith\("Legacy"\)\)File\.Copy\([^\n]+\);/,'');
s=s.replace('world.Canonical.AutomaticEncounters=false;','world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;');
s=s.replace('world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released after scene arrival");','world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released after scene arrival");if(path==PhaseSevenScenes.Reference)yield return Wait(()=>Object.FindAnyObjectByType<DungeonThresholdPresentation>()?.Ready==true,"Threshold presentation ready");');
s=s.replace('var p=VeldrathRegionalLocations.ExteriorXZ(3)+Vector2.down*8;','var direction=Object.FindAnyObjectByType<DungeonThresholdPresentation>().Entries[3].Outward;var p=VeldrathRegionalLocations.ExteriorXZ(3)+new Vector2(direction.x,direction.z)*8;');
s=s.replace('c.RegionalEntrancePosition(3)+Vector3.back*1.4f','c.RegionalEntrancePosition(3)+direction*1.4f');
s=s.replace('[UnityTest]public IEnumerator NewCampaign','[UnityTest,Timeout(360000)]public IEnumerator NewCampaign');
// The local-scene helper is Scene(), as declared by the actual project.
fs.writeFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/DungeonEntranceTravelJourney.cs',s);
console.log('Fresh physical entry fixture created; unavailable historical fixture left untouched');
