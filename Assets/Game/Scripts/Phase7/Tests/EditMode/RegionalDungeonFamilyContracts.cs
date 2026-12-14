using System.Linq;
using Edrath.Enemies;
using NUnit.Framework;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalDungeonFamilyContracts
    {
        [Test]public void ThreeDistinctDungeonsResolveAllSixFamiliesWithoutReplacingTheirGuardians()
        {
            var catalogue=UnityEngine.Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");
            var seen=new System.Collections.Generic.HashSet<string>();
            string[] guardians={"veldrath:vigia-corteza","veldrath:viuda-musgosa","veldrath:sepulturero-micelar"};
            for(int i=0;i<3;i++)
            {
                var d=VeldrathDungeonDefinition.Load(i);d.Validate();
                Assert.That(d.Encounters.Length,Is.EqualTo(3));Assert.That(d.Encounters[2].Enemies.Length,Is.EqualTo(1));
                var boss=d.Encounters[2].Enemies.Single();Assert.That(boss.DefinitionId,Is.EqualTo(guardians[i]));
                Assert.That(EnemySpawnResolver.Resolve(d.Profiles,boss).Role,Is.EqualTo(EnemyRole.Boss));
                foreach(var wave in d.Encounters.Take(2))foreach(var spawn in wave.Enemies)
                {
                    Assert.That(spawn.DefinitionId,Is.Not.Null.And.Not.Empty);var profile=EnemySpawnResolver.Resolve(d.Profiles,spawn);
                    Assert.That(profile,Is.SameAs(catalogue.Find(spawn.DefinitionId)));seen.Add(profile.Id);
                }
            }
            Assert.That(seen.OrderBy(s=>s),Is.EqualTo(catalogue.Profiles.Select(p=>p.Id).OrderBy(s=>s)));
        }
    }
}
