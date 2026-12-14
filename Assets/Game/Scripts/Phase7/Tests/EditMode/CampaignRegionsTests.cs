using System.Linq;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class CampaignRegionsTests
    {
        [TestCase(2,-1)][TestCase(2,0)][TestCase(2,1)][TestCase(2,2)][TestCase(2,3)]
        [TestCase(3,-1)][TestCase(3,0)][TestCase(3,1)][TestCase(3,2)][TestCase(3,3)]
        [TestCase(4,-1)][TestCase(4,0)][TestCase(4,1)][TestCase(4,2)][TestCase(4,3)]
        public void EveryZoneIsUniqueRegisteredSceneWithSharedCore(int region,int dungeon)
        {
            string path=CampaignRegions.Path(region,dungeon);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(path),Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes.Count(s=>s.enabled&&s.path==path),Is.EqualTo(1));
            Assert.That(PhaseSevenScenes.IsCampaignPath(path),Is.True);
            Assert.That(CampaignRegions.Region(path),Is.EqualTo(region));Assert.That(CampaignRegions.Dungeon(path),Is.EqualTo(dungeon));
            var save=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");save.inventory=new Edrath.Inventory.InventorySaveState();
            if(region==2)save.nivoria=new NivoriaState{inside=true,galleryInside=dungeon==0,dungeon=dungeon>0?dungeon:0};
            if(region==3)save.inventory.xalkora=new XalkoraState{inside=true,dungeon=dungeon};
            if(region==4)save.ignaroth=new IgnarothState{inside=true,interior=dungeon+1};
            var legacy=JsonUtility.ToJson(save);Assert.That(CampaignRegions.Resolve(JsonUtility.FromJson<SaveData>(legacy)),Is.EqualTo(path));
            Assert.That(JsonUtility.ToJson(save),Is.EqualTo(legacy),"Routing must not mutate old saves");
        }
        [TestCase(0,-1)][TestCase(2,-1)][TestCase(2,2)][TestCase(3,-1)]
        public void FrozenPreMigrationSaveRoutesWithoutRewritingItsBytes(int region,int dungeon)
        {
            string file=".phase-evidence/CampaignSceneMigration_20261210/LegacySaves/legacy-"+region+"-"+dungeon+".json";
            var bytes=System.IO.File.ReadAllBytes(file);var loaded=new SaveStore(file).Load();Assert.That(loaded.Success,Is.True,loaded.Detail);
            Assert.That(loaded.Data.schemaVersion,Is.EqualTo(SaveData.CurrentVersion));Assert.That(CampaignRegions.Resolve(loaded.Data),Is.EqualTo(region==0?PhaseSevenScenes.Reference:CampaignRegions.Path(region,dungeon)));
            Assert.That(System.IO.File.ReadAllBytes(file),Is.EqualTo(bytes),"Load and routing must preserve the original legacy file");
        }

        [Test]public void ExistingVeldrathDestinationsAndInvalidInputsRetainMeaning()
        {
            Assert.That(CampaignRegions.Resolve(null),Is.Null);Assert.That(CampaignRegions.Path(1),Is.Null);Assert.That(CampaignRegions.Path(4,4),Is.Null);
            foreach(var path in new[]{PhaseSevenScenes.Reference,PhaseSevenScenes.Sanctuary,PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen})Assert.That(PhaseSevenScenes.IsCampaignPath(path),Is.True);
            Assert.That(CampaignRegions.Resolve(SaveData.AtRestPoint(PhaseSevenScenes.SanctuaryId,"sanctuary-entry")),Is.EqualTo(PhaseSevenScenes.Sanctuary));
            Assert.That(CampaignRegions.Resolve(SaveData.AtRestPoint("unregistered","entry")),Is.Null);
        }
    }
}
