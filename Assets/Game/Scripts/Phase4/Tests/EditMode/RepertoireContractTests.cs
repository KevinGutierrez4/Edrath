using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Enemies.Tests
{
    public sealed class RepertoireContractTests
    {
        [Test]public void ReviewedEightyFivePatternsHaveDistinctIdsAndExactPhaseGates()
        {
            var board=EnemyRepertoireCatalogue.Board;Assert.AreEqual(20,board.items.Length);Assert.AreEqual(85,board.items.Sum(s=>s.actions.Length));
            Assert.AreEqual(85,board.items.SelectMany(s=>s.actions).Select(a=>a.pattern).Distinct().Count());
            foreach(var s in board.items)
            {
                var profile=ScriptableObject.CreateInstance<EnemyDefinition>();profile.Id=s.id;profile.Role=s.boss?EnemyRole.Boss:EnemyRole.Normal;
                try
                {
                    var attacks=EnemyRepertoireCatalogue.Create(profile);Assert.AreEqual(s.actions.Length,attacks.Length);
                    foreach(var a in attacks){a.Validate();Assert.AreEqual(EnemyDelivery.Choreography,a.Delivery);Assert.GreaterOrEqual(a.Windup,.75f);Assert.GreaterOrEqual(a.Recovery,.85f);if(s.boss)Assert.AreEqual(a.MinimumPhase,a.MaximumPhase);else Assert.AreEqual(2,a.MaximumPhase);}
                    if(s.boss){Assert.AreEqual(3,attacks.Count(a=>a.MinimumPhase==1));Assert.AreEqual(3,attacks.Count(a=>a.MinimumPhase==2));}
                }finally{Object.DestroyImmediate(profile);}
            }
            Assert.IsFalse(board.items.SelectMany(s=>s.actions).Any(a=>a.pattern=="new_auto_abyss_roll"));
        }
        [Test]public void EveryChoreographyEmitsBoundedSpatialGeometryAndRealImpactVolumes()
        {
            var sample=new EnemyRepertoireChoreography();var builder=new RepertoireMeshBuilder();var fingerprints=new HashSet<string>();
            foreach(var s in EnemyRepertoireCatalogue.Board.items)foreach(var m in s.actions)
            {
                bool contact=false;var fingerprint=new System.Text.StringBuilder();
                for(int stage=0;stage<3;stage++)for(int frame=0;frame<=24;frame++)
                {
                    float p=frame/24f;sample.Evaluate(s,m,stage,p);Assert.IsFalse(sample.Overflowed,m.pattern);builder.Clear();
                    for(int i=0;i<sample.ShapeCount;i++)builder.Add(sample.Shape(i),Matrix4x4.identity);
                    Assert.IsFalse(builder.Overflowed,m.pattern+" stage="+stage+" frame="+frame);Assert.LessOrEqual(builder.Count,RepertoireMeshBuilder.VertexLimit);
                    if(stage==1)
                    {
                        contact|=sample.Contacts.Count>0;fingerprint.Append(sample.ShapeCount).Append(':').Append(sample.Contacts.Count).Append(':').Append(sample.BodyPosition.ToString("F3"));
                        if(frame%6==0)for(int i=0;i<sample.ShapeCount;i++){var part=sample.Shape(i);fingerprint.Append(part.kind).Append(part.shard).Append(part.transform.position.ToString("F3")).Append(part.transform.localScale.ToString("F3")).Append(part.transform.rotation.ToString("F3"));}
                    }
                }
                Assert.IsTrue(contact,m.pattern+" has no actual impact volumes");Assert.IsTrue(fingerprints.Add(fingerprint.ToString()),m.pattern+" duplicates another choreography");
            }
        }
    }
}
