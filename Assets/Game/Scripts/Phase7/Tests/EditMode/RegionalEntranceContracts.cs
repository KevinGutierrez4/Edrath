using Edrath.Core;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalEntranceContracts
    {
        [Test]public void EntranceCalibrationMatchesApprovedG2WithoutChangingCartographicSites()
        {
            var catalogue=AtlasCatalogue.Load();for(int i=0;i<4;i++)
            {
                var site=catalogue.Site(VeldrathRegionalLocations.SiteId(i));Assert.That(Vector2.Distance(site.uv,VeldrathRegionalLocations.DungeonUV(i)),Is.LessThan(.00001f));
                Assert.That(Vector2.Distance(AtlasCatalogue.ReferenceToUV(VeldrathRegionalLocations.ExteriorXZ(i)),site.uv),Is.LessThan(.00001f));
                Assert.That(site.sceneId,Is.Null.Or.Empty,"The original G2 metadata stays immutable; explicit physical adapter owns discovery");
            }
        }
        [Test]public void CheckpointsAcceptOnlyFourKnownRegionalEntrancesAndKeepOldSavesValid()
        {
            var save=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-clearing");save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId};Assert.That(Bootstrap.IsWorldSnapshot(save),Is.True);
            save.restPointId=VeldrathRegionalLocations.EntranceRestId(0);Assert.That(Bootstrap.IsWorldSnapshot(save),Is.False);
            save.canonicalVeldrath=new CanonicalVeldrathState();for(int i=0;i<4;i++){save.restPointId=VeldrathRegionalLocations.EntranceRestId(i);Assert.That(Bootstrap.IsWorldSnapshot(save),Is.True);}
            save.restPointId="veldrath-regional-entrance-5";Assert.That(Bootstrap.IsWorldSnapshot(save),Is.False);
            var legacy=JsonUtility.FromJson<VeldrathRegionalState>("{\"version\":1,\"clearedEncounters\":[0,0,0],\"mechanismProgress\":[0,0,0]}");legacy.Validate();Assert.That(legacy.sanctuaryRegionalEntrance,Is.False);
        }
        [Test]public void PhysicalEntranceObservationRequiresProximityAndNeverGrantsCompletion()
        {
            var session=new ExplorationSession();Assert.That(session.ObserveRegionalEntrance(0,Vector2.zero),Is.False);
            Assert.That(session.ObserveRegionalEntrance(4,Vector2.zero),Is.False);Assert.That(session.ObserveRegionalEntrance(0,new Vector2(float.NaN,0)),Is.False);
            for(int i=0;i<4;i++)Assert.That(session.ObserveRegionalEntrance(i,VeldrathRegionalLocations.ExteriorXZ(i)),Is.True);
            Assert.That(session.Capture().completedDungeons.Length,Is.Zero);Assert.That(session.Capture().regionalCores.Length,Is.Zero);Assert.That(session.SiteAvailable("veldrath.dungeon.4"),Is.False);
            Assert.That(session.ObserveRegionalEntrance(0,VeldrathRegionalLocations.ExteriorXZ(0)),Is.False);
        }
    }
}
