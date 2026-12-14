using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalGroveContracts
    {
        [Test]public void CrossingsHaveNoGridBypassAndOpenInTheirOwnOrder()
        {
            for(int progress=0;progress<=3;progress++)
            {
                var cells=WhisperGroveLayout.Cells();
                for(int crossing=progress;crossing<3;crossing++)
                {
                    int z=Mathf.RoundToInt(WhisperGroveLayout.Gates[crossing].z/4);
                    cells.RemoveWhere(c=>c.y==z);
                }
                var visited=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();queue.Enqueue(Vector2Int.zero);
                while(queue.Count>0)
                {
                    var p=queue.Dequeue();if(!cells.Contains(p)||!visited.Add(p))continue;
                    foreach(var side in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})queue.Enqueue(p+side);
                }
                Assert.That(visited.Contains(new Vector2Int(0,6)),Is.True);
                Assert.That(visited.Contains(new Vector2Int(6,15)),Is.EqualTo(progress>=1));
                Assert.That(visited.Contains(new Vector2Int(0,23)),Is.EqualTo(progress>=2));
                Assert.That(visited.Contains(new Vector2Int(4,32)),Is.EqualTo(progress>=3));
            }
        }
        [Test]public void AuthoredGroveUsesOwnGuardianAndSixCluesWithStagedEncounterRequirements()
        {
            var definition=VeldrathDungeonDefinition.Load(1);Assert.That(definition,Is.Not.Null);definition.Validate();
            Assert.That(definition.MechanismPositions.Length,Is.EqualTo(6));Assert.That(definition.RequiredMechanismForEncounter,Is.EqualTo(new[]{0,1,3}));
            Assert.That(System.Array.Exists(definition.Profiles,p=>p.Id=="veldrath:viuda-musgosa"&&p.DirectionalArt.Complete),Is.True);
            Assert.That(definition.DisplayName,Is.EqualTo("La Arboleda de los Susurros"));
            Assert.That(Vector3.Distance(WhisperGroveLayout.ThresholdRest,definition.EncounterTriggers[2]),Is.GreaterThan(7),"Rest has clearance from automatic combat plus motor interaction margin");
        }
    }
}
