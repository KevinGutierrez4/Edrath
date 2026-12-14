using Edrath.ArtTests;
using Edrath.Audio;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class ApprovedAudioAnimationTests
    {
        [Test] public void EveryApprovedRecordingIsImportedLosslesslyAndEveryWeaponHasReleaseAndContact()
        {
            var clips=Resources.LoadAll<AudioClip>("GameAudio_r02");Assert.That(clips.Length,Is.EqualTo(16));
            foreach(var clip in clips){
                Assert.That(clip.channels,Is.EqualTo(1));Assert.That(clip.frequency,Is.EqualTo(44100));
                var data=new float[clip.samples];Assert.That(clip.GetData(data,0),Is.True);
                double energy=0;float peak=0;foreach(var value in data){Assert.That(float.IsNaN(value)||float.IsInfinity(value),Is.False);peak=Mathf.Max(peak,Mathf.Abs(value));energy+=value*value;}
                Assert.That(peak,Is.InRange(.01f,.9f));Assert.That(energy/data.Length,Is.GreaterThan(.000001));
                Assert.That(data[0],Is.EqualTo(0).Within(.0001));Assert.That(data[data.Length-1],Is.EqualTo(0).Within(.0001));
            }
            foreach(WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))){Assert.That(GameAudioBank.WeaponRelease(kind),Is.Not.Null);Assert.That(GameAudioBank.WeaponContact(kind),Is.Not.Null);Assert.That(GameAudioBank.WeaponRelease(kind),Is.Not.SameAs(GameAudioBank.WeaponContact(kind)));}
            for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)Assert.That(GameAudioBank.Conversation(i),Is.Not.SameAs(GameAudioBank.Conversation(j)));
        }
        [Test] public void StrideResumesSameLegAfterIdleAndAfterDodgeWithoutHiddenTravel()
        {
            var clock=new PixelLocomotionClock();float moving=clock.Advance(PixelGait.Walk,.42f,.1f,false,1.4f);
            Assert.That(moving,Is.EqualTo(.3f).Within(.0001));
            clock.Advance(PixelGait.Idle,0,.8f,false,1.4f);
            Assert.That(clock.Advance(PixelGait.Walk,0,.1f,false,1.4f),Is.EqualTo(moving).Within(.0001));
            Assert.That(clock.Advance(PixelGait.Run,2,.4f,true,2),Is.EqualTo(moving).Within(.0001));
            Assert.That(clock.StrideMeters,Is.EqualTo(1.4f).Within(.0001));
            Assert.That(clock.Advance(PixelGait.Walk,0,.1f,false,1.4f),Is.EqualTo(moving).Within(.0001));
        }
        [Test] public void WalkRunCadenceChangesGraduallyAndZeroDeltaDoesNotAdvanceEitherClock()
        {
            var clock=new PixelLocomotionClock();clock.Advance(PixelGait.Walk,.14f,.1f,false,1.4f);
            float phase=clock.StridePhase;clock.Advance(PixelGait.Run,0,.02f,false,2);
            Assert.That(clock.StrideMeters,Is.InRange(1.401f,1.6f));Assert.That(clock.StridePhase,Is.EqualTo(phase));
            Assert.That(clock.Advance(PixelGait.Run,10,0,false,2),Is.EqualTo(phase));
            clock.Advance(PixelGait.Idle,0,.2f,false,1.4f);float idle=clock.IdlePhase;
            Assert.That(clock.Advance(PixelGait.Idle,0,0,false,1.4f),Is.EqualTo(idle));
        }
    }
}
