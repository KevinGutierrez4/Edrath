using System.Collections.Generic;
using Edrath.Enemies;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraOriginalAttackTests
    {
        [Test]public void MainCreatureKeepsDepthWriteWhileEchoesCanDisableIt(){var m=new Material(Resources.Load<Shader>("Phase11/JungleCreature"));try{Assert.AreEqual(1,m.GetFloat("_ZWrite"));m.SetFloat("_ZWrite",0);Assert.Zero(m.GetFloat("_ZWrite"));}finally{Object.DestroyImmediate(m);}}
        [Test] public void EverySubjectOwnsUniqueContactTrajectoriesAndNoWindupOrRecoveryDamage()
        {
            var ids=new HashSet<string>();var signatures=new HashSet<string>();int attacks=0;
            foreach(string key in XalkoraRepertoire.Keys)
            {
                var subject=XalkoraRepertoire.Subject("xalkora:"+key);Assert.NotNull(subject);Assert.AreEqual(subject.boss?3:2,subject.actions.Length);
                foreach(var move in subject.actions)
                {
                    Assert.True(ids.Add(move.pattern));Assert.IsNotEmpty(move.response);var shape=new EnemyRepertoireChoreography();bool contact=false;var signature=new System.Text.StringBuilder();
                    for(int stage=0;stage<3;stage++)for(int i=0;i<=240;i++)
                    {
                        shape.Evaluate(subject,move,stage,i/240f,6);Assert.False(shape.Overflowed,move.pattern+" stage="+stage+" i="+i);
                        if(i%8==0){var builder=new RepertoireMeshBuilder();for(int part=0;part<shape.ShapeCount;part++)builder.Add(shape.Shape(part),Matrix4x4.identity);Assert.False(builder.Overflowed,move.pattern+" mesh capacity exceeded");}
                        if(stage!=1)Assert.Zero(shape.Contacts.Count,move.pattern+" damage outside active window");
                        else {contact|=shape.Contacts.Count>0;if(i%16==0)foreach(var v in shape.Contacts){Assert.True(float.IsFinite(v.point.x)&&float.IsFinite(v.point.y)&&float.IsFinite(v.point.z));signature.Append(Mathf.RoundToInt(v.point.x*10)).Append(',').Append(Mathf.RoundToInt(v.point.z*10)).Append(';');}}
                    }
                    Assert.True(contact,move.pattern+" has no functional contact");Assert.True(signatures.Add(signature.ToString()),"Duplicate trajectory: "+move.pattern);attacks++;
                }
            }
            Assert.AreEqual(24,attacks);
        }
        [Test] public void NoExistingRegionPatternIsReusedAndTheirCatalogueRemainsUnchanged()
        {
            var previous=new HashSet<string>();foreach(var s in EnemyRepertoireCatalogue.Board.items)foreach(var a in s.actions)previous.Add(a.pattern);
            foreach(var key in XalkoraRepertoire.Keys)foreach(var a in XalkoraRepertoire.Subject("xalkora:"+key).actions)Assert.False(previous.Contains(a.pattern));
            Assert.Null(XalkoraRepertoire.Subject("nivoria:capitan-escarchado"));Assert.Null(XalkoraRepertoire.Subject("lobo"));
        }
        [Test] public void AllProfilesUseOriginalAbilitiesAndBossUltimatesRemainSecondPhaseOnly()
        {
            for(int n=0;n<10;n++)
            {
                var p=XalkoraCast.Create(n<6?n:n-6,n>=6);p.Validate();Assert.AreEqual(n>=6?3:2,p.Attacks.Length);
                foreach(var a in p.Attacks){Assert.AreEqual(EnemyDelivery.Choreography,a.Delivery);Assert.True(a.RepertoireId.StartsWith("new_auto_xk_"));Assert.GreaterOrEqual(a.Windup,XalkoraRepertoire.IsBeast(p.Id)?.8f:1.2f);Assert.Greater(a.Recovery,1);if(a.Ultimate)Assert.AreEqual(2,a.MinimumPhase);}
                foreach(var sprite in p.DirectionalArt.Frames)Object.DestroyImmediate(sprite);Object.DestroyImmediate(p.DirectionalArt);Object.DestroyImmediate(p.Vitals);Object.DestroyImmediate(p);
            }
        }
        [Test] public void IllusoryMiddleGateHasNoContactsInItsSafeLane()
        {
            var subject=XalkoraRepertoire.Subject("xalkora:oraculo-esporal");var move=subject.actions[2];var shape=new EnemyRepertoireChoreography();
            for(int i=0;i<=120;i++){shape.Evaluate(subject,move,1,i/120f,6);foreach(var v in shape.Contacts)Assert.Greater(Mathf.Abs(v.point.x-4.4f),.8f,"Hollow middle gate unexpectedly solid");}
        }
        [Test] public void EverySelectedFrameHasTransparentFourSidedGuardAndMatchingSupport()
        {
            var pixels=new Dictionary<Texture2D,Texture2D>();int frames=0;
            try{for(int n=0;n<10;n++)
            {
                var p=XalkoraCast.Create(n<6?n:n-6,n>=6);try{foreach(var s in p.DirectionalArt.Frames)
                {
                    Assert.NotNull(Resources.Load<TextAsset>("Phase11/CreatureSupport/"+s.texture.name));
                    if(!pixels.TryGetValue(s.texture,out var source)){source=new Texture2D(2,2);Assert.True(ImageConversion.LoadImage(source,System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(s.texture))));pixels.Add(s.texture,source);}
                    int x=(int)s.rect.x,y=(int)s.rect.y,w=(int)s.rect.width,h=(int)s.rect.height;
                    for(int i=0;i<w;i++){Assert.Less(source.GetPixel(x+i,y).a,.5f,s.name+" bottom");Assert.Less(source.GetPixel(x+i,y+h-1).a,.5f,s.name+" top");}
                    for(int j=0;j<h;j++){Assert.Less(source.GetPixel(x,y+j).a,.5f,s.name+" left");Assert.Less(source.GetPixel(x+w-1,y+j).a,.5f,s.name+" right");}frames++;
                }}finally{foreach(var s in p.DirectionalArt.Frames)Object.DestroyImmediate(s);Object.DestroyImmediate(p.DirectionalArt);Object.DestroyImmediate(p.Vitals);Object.DestroyImmediate(p);}
            }}finally{foreach(var image in pixels.Values)Object.DestroyImmediate(image);}Assert.AreEqual(640,frames);
        }
        [TestCase(6),TestCase(7),TestCase(8),TestCase(9)] public void BossUltimatesThreatenTheCommittedPositionInsteadOfLeavingItPermanentlySafe(int n)
        {
            {
                var subject=XalkoraRepertoire.Subject("xalkora:"+XalkoraRepertoire.Keys[n]);var shape=new EnemyRepertoireChoreography();bool threat=false;
                for(int i=0;i<=240;i++){float reach=n==6?2.8f:5;shape.Evaluate(subject,subject.actions[2],1,i/240f,reach);foreach(var v in shape.Contacts)if(Vector2.Distance(new Vector2(v.point.x,v.point.z),new Vector2(n==6?-.2f:2,0))<v.radius+.32f)threat=true;}
                Assert.True(threat,subject.id+" leaves the committed player position safe for its entire ultimate");
            }
        }
        [TestCase(6),TestCase(7),TestCase(8),TestCase(9)] public void BossBaseMovesCanReachAnUnmovingCommittedTarget(int n)
        {
            var subject=XalkoraRepertoire.Subject("xalkora:"+XalkoraRepertoire.Keys[n]);var shape=new EnemyRepertoireChoreography();
            for(int move=0;move<2;move++){bool threat=false;for(int i=0;i<=240;i++){shape.Evaluate(subject,subject.actions[move],1,i/240f,n==6?2.8f:4.5f);foreach(var v in shape.Contacts)if(Vector2.Distance(new Vector2(v.point.x,v.point.z),new Vector2(n==6?-.2f:1.5f,0))<v.radius+.32f)threat=true;}Assert.True(threat,subject.id+"/"+subject.actions[move].pattern+" cannot threaten its committed target");}
        }
    }
}
