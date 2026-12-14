using Edrath.Enemies;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraBeastMeleeTests
    {
        [TestCase(0,false),TestCase(4,false),TestCase(0,true)]
        public void DirectionalReferencesAndSupportUseTheSameAuthoredColumn(int kind,bool boss)
        {
            var p=XalkoraCast.Create(kind,boss);
            try
            {
                for(int direction=0;direction<8;direction++)for(int pose=0;pose<8;pose++)
                {
                    int source=XalkoraCast.SourceDirection(p.Id,direction);Assert.AreEqual((8-direction)%8,source);
                    var sprite=p.DirectionalArt.Frame(pose,direction);Assert.True(sprite.name.EndsWith("_d"+source));
                    string prefix="Phase11/CreatureCuts/"+sprite.texture.name.Replace("-isolated","")+"-isolated-metrics";
                    var json=Resources.Load<TextAsset>(prefix)??Resources.Load<TextAsset>("Phase11/Creatures/"+sprite.texture.name+"-metrics");Assert.NotNull(json);
                    var cell=JsonUtility.FromJson<XalkoraAtlasMetrics>(json.text).cells[pose*8+source];
                    Assert.AreEqual(new Rect(cell.x,cell.y,cell.w,cell.h),sprite.rect);
                    var support=JsonUtility.FromJson<XalkoraCreatureMotion.SupportData>(Resources.Load<TextAsset>("Phase11/CreatureSupport/"+sprite.texture.name).text);Assert.Greater(support.frames[pose*8+source].points.Length,4);
                }
                Assert.AreEqual(6,XalkoraCast.SourceDirection("xalkora:sacerdote-esporas",6),"Keep other families unchanged");
            }
            finally{foreach(var s in p.DirectionalArt.Frames)Object.DestroyImmediate(s);Object.DestroyImmediate(p.DirectionalArt);Object.DestroyImmediate(p.Vitals);Object.DestroyImmediate(p);}
        }
        [TestCase(0,false),TestCase(4,false),TestCase(0,true)]
        public void BeastsHaveShortPhysicalAttacksAndNoRangedFallback(int kind,bool boss)
        {
            var p=XalkoraCast.Create(kind,boss);
            try
            {
                Assert.Zero(p.PreferredDistance,"AI must approach rather than hold casting distance");
                foreach(var a in p.Attacks)
                {
                    Assert.LessOrEqual(a.Range,3.5f);Assert.AreEqual(Edrath.Character.DamageKind.Physical,a.Kind);
                    Assert.AreEqual(EnemyDelivery.Choreography,a.Delivery);Assert.GreaterOrEqual(a.Recovery,1.25f);
                    Assert.AreEqual(EnemyAffliction.None,a.Affliction);
                }
            }
            finally{foreach(var s in p.DirectionalArt.Frames)Object.DestroyImmediate(s);Object.DestroyImmediate(p.DirectionalArt);Object.DestroyImmediate(p.Vitals);Object.DestroyImmediate(p);}
        }
        [TestCase(0,false),TestCase(4,false),TestCase(0,true)]
        public void LimbsThreatenNearTargetButCannotSpawnAtDistantAim(int kind,bool boss)
        {
            var p=XalkoraCast.Create(kind,boss);
            try
            {
                var subject=XalkoraRepertoire.Subject(p.Id);var close=new EnemyRepertoireChoreography();var distant=new EnemyRepertoireChoreography();
                for(int m=0;m<p.Attacks.Length;m++)
                {
                    float range=p.Attacks[m].Range*.8f;bool threatens=false;int windows=0;bool previous=false;
                    for(int i=0;i<=240;i++)
                    {
                        float t=i/240f;close.Evaluate(subject,subject.actions[m],1,t,range);distant.Evaluate(subject,subject.actions[m],1,t,12);
                        Assert.AreEqual(close.Contacts.Count,distant.Contacts.Count);
                        bool contact=close.Contacts.Count>0;if(contact&&!previous)windows++;previous=contact;
                        for(int v=0;v<close.Contacts.Count;v++)
                        {
                            var a=close.Contacts[v];Assert.AreEqual(a.point,distant.Contacts[v].point,"Limb geometry follows distant target");
                            var planar=new Vector2(a.point.x+3,a.point.z);
                            Assert.LessOrEqual(planar.magnitude+a.radius,3.8f,"Contact exceeds local limb footprint");
                            if(Vector2.Distance(planar,new Vector2(range,0))<a.radius+.32f)threatens=true;
                            Assert.Greater(Vector2.Distance(planar,new Vector2(-2,0)),a.radius+.32f,"Rear escape route unexpectedly covered");
                        }
                        for(int stage=0;stage<=2;stage+=2){distant.Evaluate(subject,subject.actions[m],stage,t,range);Assert.Zero(distant.Contacts.Count);}
                    }
                    Assert.True(threatens,subject.actions[m].pattern+" cannot hit committed near target");
                    Assert.AreEqual(m==1&&kind==0&&!boss?2:boss&&m==2?3:1,windows,"Impact opportunities must be deliberate");
                }
            }
            finally{foreach(var s in p.DirectionalArt.Frames)Object.DestroyImmediate(s);Object.DestroyImmediate(p.DirectionalArt);Object.DestroyImmediate(p.Vitals);Object.DestroyImmediate(p);}
        }
        [Test]public void DoubleClawAndTrampleHaveVisibleResetsBetweenImpacts()
        {
            Assert.Greater(XalkoraCreatureMotion.BeastStrike("hunter_cross",.23f),.5f);
            Assert.Zero(XalkoraCreatureMotion.BeastStrike("hunter_cross",.45f));
            Assert.Greater(XalkoraCreatureMotion.BeastStrike("hunter_cross",.69f),.5f);
            Assert.Zero(XalkoraCreatureMotion.BeastStrike("devo_trample",.33f));
            Assert.Zero(XalkoraCreatureMotion.BeastStrike("devo_trample",.6f));
        }
    }
}
