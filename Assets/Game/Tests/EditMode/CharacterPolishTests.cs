using Edrath.Audio;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class CharacterPolishTests
    {
        [Test] public void ImportedGameSoundBankContainsEveryWeaponEnemyAndNpcCueWithoutClipping()
        {
            int count=0;
            for(int k=0;k<4;k++)for(int m=0;m<(k==3?4:3);m++)for(int v=0;v<3;v++)Check(GameAudioBank.Cue("weapon_"+k+"_"+m,3,v),ref count);
            foreach(string kind in new[]{"attack","hurt","death"})for(int role=0;role<8;role++)for(int v=0;v<3;v++)Check(GameAudioBank.Cue("enemy_"+kind+"_"+role,3,v),ref count);
            for(int speaker=0;speaker<4;speaker++)for(int v=0;v<8;v++)Check(GameAudioBank.Cue("npc_"+speaker,8,v),ref count);
            Assert.That(count,Is.EqualTo(143));
        }
        private static void Check(AudioClip clip,ref int count)
        {
            Assert.That(clip,Is.Not.Null);Assert.That(clip.channels,Is.EqualTo(1));Assert.That(clip.frequency,Is.EqualTo(44100));
            Assert.That(clip.length,Is.InRange(.08f,1));var samples=new float[clip.samples];Assert.That(clip.GetData(samples,0),Is.True);
            float peak=0;double energy=0;foreach(float sample in samples){Assert.That(float.IsNaN(sample)||float.IsInfinity(sample),Is.False);peak=Mathf.Max(peak,Mathf.Abs(sample));energy+=sample*sample;}
            Assert.That(peak,Is.InRange(.01f,.9f));Assert.That(energy/samples.Length,Is.GreaterThan(.00001));
            // Short authored cues are imported losslessly: no codec ringing at the seam.
            Assert.That(samples[0],Is.EqualTo(0).Within(.0001));Assert.That(samples[samples.Length-1],Is.EqualTo(0).Within(.0001));count++;
        }
        [Test] public void CapeCycleHasNoMultiTexelJumpsIncludingItsLoopSeam()
        {
            foreach(string gait in new[]{"Idle_Front_","Walk_Front_","Run_Front_"})for(int f=0;f<8;f++){
                float a=CosmeticSpriteCache.CapeSway(gait+f,f),b=CosmeticSpriteCache.CapeSway(gait+((f+1)%8),(f+1)%8);
                Assert.That(Mathf.Abs(a-b),Is.LessThanOrEqualTo(1),gait+f);Assert.That(a,Is.EqualTo(Mathf.Round(a)));
            }
        }
        [Test] public void FingerOcclusionKeepsAllRegisteredGripPointsInsideTheSourceRectangle()
        {
            var library=Resources.Load<WeaponGripLibrary>("WeaponGripLibrary");Assert.That(library,Is.Not.Null);
            foreach(var frame in library.Frames)foreach(var point in new[]{frame.Left,frame.Right}){
                var rect=WeaponHandSockets.PatchRect(frame.Sprite,point);Assert.That(rect.Contains(point),Is.True,frame.Sprite.name);
                Assert.That(rect.width*rect.height,Is.LessThanOrEqualTo(20));Assert.That(rect.xMin,Is.GreaterThanOrEqualTo(0));Assert.That(rect.yMax,Is.LessThanOrEqualTo(frame.Sprite.rect.height));
            }
        }
    }
}
