using Edrath.Enemies;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaAttackMotionTests
    {
        [Test]public void OffsetsMeetAtImpactAndReturnToRest()
        {
            var a=new EnemyAttackDefinition();
            foreach(bool heavy in new[]{false,true})
            {
                foreach(float time in new[]{a.Windup,a.Windup+a.ActiveSeconds,a.Windup+a.ActiveSeconds+a.Recovery})
                    Assert.Less(Vector2.Distance(NivoriaAttackPose.Offset(time-.0001f,a,heavy),NivoriaAttackPose.Offset(time+.0001f,a,heavy)),.001f);
                Assert.AreEqual(Vector2.zero,NivoriaAttackPose.Offset(0,a,heavy));
                Assert.AreEqual(Vector2.zero,NivoriaAttackPose.Offset(a.Windup+a.ActiveSeconds+a.Recovery,a,heavy));
            }
        }
        [Test]public void ReleasePoseDoesNotSnapToIdleAtRecoveryStart()
        {
            var a=new EnemyAttackDefinition();float start=a.Windup+a.ActiveSeconds;
            Assert.AreEqual(5,NivoriaAttackPose.ArtPose(EnemyAttackStage.Recovery,start+.01f,a));
            Assert.AreEqual(-1,NivoriaAttackPose.ArtPose(EnemyAttackStage.Recovery,start+a.Recovery,a));
            Assert.AreEqual(-1,NivoriaAttackPose.ArtPose(EnemyAttackStage.Idle,0,a));
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void SixFamiliesHaveRealDistinctPreparationAndReleaseInEightDirections(int kind)
        {
            var art=NivoriaFamilies.Art(kind);
            try{for(int d=0;d<8;d++){var first=NivoriaFamilies.AttackFrame(kind,d,false);var second=NivoriaFamilies.AttackFrame(kind,d,true);Assert.AreNotSame(first,second);Assert.AreNotSame(first,art.Frames[d]);Assert.AreEqual(first.pixelsPerUnit,second.pixelsPerUnit);Assert.That(first.pivot.y,Is.InRange(0,2));}}
            finally{Object.DestroyImmediate(art);}
        }
        [Test]public void AttackSheetHasNinetySixWholeSilhouettes()
        {var t=Resources.Load<Texture2D>("Nivoria/FamilyAttacks");Assert.AreEqual(96,NivoriaSpriteSlices.Measure(t.GetPixels32(),t.width,t.height,12).Length);}
    }
}
