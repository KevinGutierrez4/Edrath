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
        [Test] public void AnatomicalShouldersDoNotExchangeSidesWhenHandsCrossTheChest()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int samples=0;
            foreach(var source in library.Sources.Where(s=>s.Sprite.name.StartsWith("Walk_")||s.Sprite.name.StartsWith("Run_"))){
                var left=CosmeticSpriteCache.RegisteredShoulder(source,true);var right=CosmeticSpriteCache.RegisteredShoulder(source,false);
                var oldLeft=source.LeftHand;var oldRight=source.RightHand;
                try{source.LeftHand=new Vector2(source.Neck.x-50,source.Neck.y);source.RightHand=new Vector2(source.Neck.x+50,source.Neck.y);
                    Assert.That(CosmeticSpriteCache.RegisteredShoulder(source,true),Is.EqualTo(left));Assert.That(CosmeticSpriteCache.RegisteredShoulder(source,false),Is.EqualTo(right));
                    Assert.That(Vector2.Distance(left,right),Is.GreaterThan(5));samples++;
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
