using System;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalPollenContracts
    {
        [Test]public void RefugesValvesAndGuideHaveNoUnavoidablePollenExposure()
        {
            var definition=VeldrathDungeonDefinition.Load(2);Assert.That(definition,Is.Not.Null);definition.Validate();
            foreach(var room in BlackPollenLayout.Rooms)
            {
                Assert.That(room.Contains(Vector3.forward*4),Is.False);Assert.That(room.Contains(BlackPollenLayout.ThresholdRest),Is.False);
                Assert.That(room.Contains(definition.MuralPosition),Is.False);
                foreach(var valve in BlackPollenLayout.Valves)Assert.That(room.Contains(valve),Is.False);
            }
            Assert.That(Vector3.Distance(BlackPollenLayout.ThresholdRest,definition.EncounterTriggers[2]),Is.GreaterThan(7));
            Assert.That(definition.RequiredMechanismForEncounter,Is.EqualTo(new[]{0,0,3}));
            var guardian=Array.Find(definition.Profiles,p=>p.Id=="veldrath:sepulturero-micelar");Assert.That(guardian,Is.Not.Null);
            Assert.That(Array.Find(guardian.Attacks,a=>a.Label==SepultureroSectorPattern.AttackLabel).Damage,Is.Zero,"No hidden melee hit stacked on sector poison");
        }
        [Test]public void PoisonRefreshAndWarningCannotBeConfiguredToZeroOrCatchUpBurst()
        {
            var profile=ScriptableObject.CreateInstance<PollenHazardProfile>();
            try
            {
                profile.Validate();profile.RefreshSeconds=0;Assert.Throws<ArgumentException>(()=>profile.Validate());
                profile.RefreshSeconds=.75f;profile.PoisonSeconds=.5f;Assert.Throws<ArgumentException>(()=>profile.Validate());
                profile.PoisonSeconds=1.5f;profile.SectorWarningSeconds=.1f;Assert.Throws<ArgumentException>(()=>profile.Validate());
            }
            finally{UnityEngine.Object.DestroyImmediate(profile);}
        }
    }
}
