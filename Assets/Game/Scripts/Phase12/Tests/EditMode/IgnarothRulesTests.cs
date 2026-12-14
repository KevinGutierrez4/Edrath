using System;
using System.IO;
using Edrath.Exploration;
using Edrath.Ignaroth;
using Edrath.Persistence;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class IgnarothRulesTests
    {
        [Test]public void LegacyV2MigratesInMemoryWithoutRewritingTheFile(){var path=Path.GetFullPath(".phase-evidence/IgnarothStart_20261208/Legacy/"+Guid.NewGuid()+".json");Directory.CreateDirectory(Path.GetDirectoryName(path));string text="{\"schemaVersion\":2,\"sceneId\":\"prototype-room\",\"restPointId\":\"rest-01\"}";File.WriteAllText(path,text);var loaded=new SaveStore(path).Load();Assert.True(loaded.Success,loaded.Detail);Assert.AreEqual(SaveData.CurrentVersion,loaded.Data.schemaVersion);Assert.IsNull(loaded.Data.ignaroth);Assert.AreEqual(text,File.ReadAllText(path));}
        [Test]public void UnearnedProgressAndMalformedStateAreRejected(){Assert.Throws<InvalidDataException>(()=>new IgnarothState{visited=true,inside=true}.Validate(false));Assert.Throws<InvalidDataException>(()=>new IgnarothState{heat=float.NaN}.Validate(false));Assert.Throws<InvalidDataException>(()=>new IgnarothState{discoveredMask=16}.Validate(false));Assert.DoesNotThrow(()=>new IgnarothState().Validate(false));Assert.False(IgnarothRules.Earned(SaveData.AtRestPoint("prototype-room","rest")));}
        [Test]public void PauseCoolingExposureAndBoundsHaveDistinctOutcomes(){Assert.AreEqual(30,IgnarothRules.StepHeat(30,4,false,12,false));Assert.Greater(IgnarothRules.StepHeat(30,1,true,12,false),30);Assert.Less(IgnarothRules.StepHeat(30,1,true,0,false),30);Assert.AreEqual(0,IgnarothRules.StepHeat(10,2,true,12,true));Assert.AreEqual(100,IgnarothRules.StepHeat(99,2,true,12,false));}
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void DungeonMouthsFollowApprovedAtlasPositions(int id){var site=AtlasCatalogue.Load().Region("ignaroth").sites[id];var actual=IgnarothLayout.ToUV(IgnarothLayout.Mouth(id));Assert.That(Vector2.Distance(site.uv,actual),Is.LessThan(.0001));Assert.Less(IgnarothLayout.RoadDistance(IgnarothLayout.Mouth(id)),.01f);}
        [Test]public void HazardsHaveVisibleCentresAndDoNotBlanketTheRoads(){Assert.Greater(IgnarothLayout.Exposure(IgnarothLayout.Origin+IgnarothLayout.Vent(0)),10);Assert.AreEqual(0,IgnarothLayout.Exposure(IgnarothLayout.Origin+IgnarothLayout.Entry));Assert.AreEqual(0,IgnarothLayout.Exposure(IgnarothLayout.Origin+IgnarothLayout.Refuge));}
        [Test]public void SaveStoreRejectsDuplicateEnvelopeAndUnearnedProgressWithoutWriting(){
            string path=Path.GetFullPath(".phase-evidence/IgnarothStart_20261208/Rejected/"+Guid.NewGuid()+".json");var store=new SaveStore(path);var save=SaveData.AtRestPoint("veldrath-reference-v001","reference-entry");save.ignarothStates=new[]{new IgnarothState(),new IgnarothState()};Assert.Throws<InvalidDataException>(()=>store.Save(save));Assert.False(File.Exists(path));save.ignaroth=new IgnarothState{visited=true,inside=true};Assert.Throws<InvalidDataException>(()=>store.Save(save));Assert.False(File.Exists(path));
        }
        [Test]public void CapturedStateDoesNotShareMutableProgress(){var live=new IgnarothState{visited=true,inside=true,discoveredMask=1};var copy=live.Copy();copy.discoveredMask=15;Assert.AreEqual(1,live.discoveredMask);}
    }
}
