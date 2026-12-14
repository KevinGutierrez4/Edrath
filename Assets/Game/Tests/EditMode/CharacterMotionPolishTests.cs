#if UNITY_EDITOR
using System;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class CharacterMotionPolishTests
    {
        [Test] public void InteractiveTestBridgeCannotRegisterAnotherRunnerInBatchMode()
        {
            if(!Application.isBatchMode){Assert.Pass("Isolation applies to CLI executions only");return;}
            var field=typeof(Edrath.Editor.FirstLamentEntranceLiveBridge).GetField("api",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            Assert.That(field,Is.Not.Null);Assert.That(field.GetValue(null),Is.Null,"Interactive bridge must not attach callbacks or execute queued tests during a CLI run");
        }
        [Test] public void BentSleeveFollowsConnectedArmAndPreservesPalmsHeadAndDisconnectedSkin()
        {
            const int w=40,h=40;var skin=new bool[w*h];
            for(int y=4;y<=18;y++)skin[y*w+10]=true;
            for(int x=10;x<=25;x++)skin[18*w+x]=true;
            for(int y=18;y<=30;y++)skin[y*w+25]=true;
            skin[10*w+35]=true;var hand=new Vector2(10.5f,4.5f);
            var result=CosmeticSpriteCache.SleeveSkinRegion(skin,w,h,hand,hand,new Vector2(35.5f,4.5f),25);
            Assert.That(result.Contains(18*w+25),Is.True,"Bent elbow lies away from a straight hand/shoulder line");
            Assert.That(result.Contains(4*w+10),Is.False,"Palm stays bare");
            Assert.That(result.Contains(30*w+25),Is.False,"Head cutoff is a traversal boundary");
            Assert.That(result.Contains(10*w+35),Is.False,"Unconnected skin cannot become a sleeve");
            foreach(int i in result)Assert.That(skin[i],Is.True,"Never add silhouette pixels");
        }
        [Test] public void AnatomicalShouldersDoNotExchangeSidesWhenHandsCrossTheChest()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int samples=0;
            foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Walk_")||s.Sprite.name.StartsWith("Run_"))){
                var neutral=library.Sources.Single(s=>s.Sprite.name=="Idle_"+PixelMotionSet.Views[source.Direction]+"_0");
                Assert.That(CosmeticSpriteCache.RegisteredShoulder(neutral,true,neutral),Is.EqualTo(neutral.ShoulderLeft));Assert.That(CosmeticSpriteCache.RegisteredShoulder(neutral,false,neutral),Is.EqualTo(neutral.ShoulderRight));
                var left=CosmeticSpriteCache.RegisteredShoulder(source,true,neutral);var right=CosmeticSpriteCache.RegisteredShoulder(source,false,neutral);
                Assert.That(left-source.Neck,Is.EqualTo(neutral.ShoulderLeft-neutral.Neck));Assert.That(right-source.Neck,Is.EqualTo(neutral.ShoulderRight-neutral.Neck));
                var oldLeft=source.LeftHand;var oldRight=source.RightHand;
                try{source.LeftHand=new Vector2(source.Neck.x-50,source.Neck.y);source.RightHand=new Vector2(source.Neck.x+50,source.Neck.y);
                    Assert.That(CosmeticSpriteCache.RegisteredShoulder(source,true,neutral),Is.EqualTo(left));Assert.That(CosmeticSpriteCache.RegisteredShoulder(source,false,neutral),Is.EqualTo(right));
                    if(source.Direction!=2&&source.Direction!=6)Assert.That(Vector2.Distance(left,right),Is.GreaterThan(5));samples++;
                }finally{source.LeftHand=oldLeft;source.RightHand=oldRight;}
            }Assert.That(samples,Is.EqualTo(128));
        }
        [Test] public void NearestGaitPoseReducesActualSilhouetteChangesWithoutExchangingHalfCycles()
        {
            var set=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");var matcher=new PixelPoseContinuity();int improved=0,samples=0;
            foreach(var from in new[]{PixelGait.Idle,PixelGait.Walk,PixelGait.Run})foreach(var to in new[]{PixelGait.Idle,PixelGait.Walk,PixelGait.Run}){
                if(from==to)continue;for(int d=0;d<8;d++)for(int f=0;f<8;f++){
                    var source=set.Frame(from,d,f);float phase=matcher.ClosestPhase(set,source,to,d,f/8f);int picked=Mathf.FloorToInt(phase*8)%8;
                    float before=matcher.Score(source,set.Frame(to,d,f)),after=matcher.Score(source,set.Frame(to,d,picked));
                    Assert.That(after,Is.LessThanOrEqualTo(before+.00001));if(after<before-.01f)improved++;
                    int delta=Mathf.Abs(picked-f);if(to!=PixelGait.Idle)Assert.That(Mathf.Min(delta,8-delta),Is.LessThanOrEqualTo(2));samples++;
                }
            }Assert.That(samples,Is.EqualTo(384));Assert.That(improved,Is.GreaterThan(20));Debug.Log("[POSE-CONTINUITY] improved="+improved+"/"+samples);
        }
        [Test] public void TravelRejectsShortTeleportsAndVerticalSetupWithoutInventingFootsteps()
        {
            Assert.That(PixelLocomotionClock.ValidTravel(1,.016f,2,4),Is.Zero);
            Assert.That(PixelLocomotionClock.ValidTravel(.03f,.016f,2,4),Is.EqualTo(.03f));
            Assert.That(PixelLocomotionClock.ValidTravel(.03f,0,2,4),Is.Zero);
            Assert.That(PixelLocomotionClock.ValidTravel(float.NaN,.02f,2,4),Is.Zero);
            var clock=new PixelLocomotionClock();float phase=clock.Advance(PixelGait.Walk,.4f,.1f,false,1.4f);
            clock.Advance(PixelGait.Idle,0,2,false,1.4f);Assert.That(clock.Advance(PixelGait.Walk,0,.1f,false,1.4f),Is.EqualTo(phase));
        }
        [Test] public void EveryWeaponHasBoundedPeriodicIdleMotionAndNoBowStanceReplacement()
        {
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))for(int d=0;d<8;d++)foreach(var gait in new[]{PixelGait.Idle,PixelGait.Walk,PixelGait.Run}){
                float amplitude=0;for(int f=0;f<64;f++){float value=WeaponHandSockets.LocomotionTilt(kind,gait,f/64f,d);Assert.That(Mathf.Abs(value),Is.LessThanOrEqualTo(4.001f));amplitude=Mathf.Max(amplitude,Mathf.Abs(value));}
                Assert.That(WeaponHandSockets.LocomotionTilt(kind,gait,0,d),Is.EqualTo(WeaponHandSockets.LocomotionTilt(kind,gait,1,d)).Within(.00001));
                if(gait==PixelGait.Idle)Assert.That(amplitude,Is.GreaterThan(.1));if(kind==WeaponKind.Bow&&gait!=PixelGait.Idle)Assert.That(amplitude,Is.Zero);
            }
        }
    }
}
#endif
