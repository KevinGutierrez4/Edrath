using System;
using System.Linq;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Tests
{
    public sealed class MenuDecorationEditTests
    {
        [Test]public void MusicMuteDoesNotMuteEffectsOrChangeTheirBaseGain()
        {
            string previous=EdrathOptionsSettings.KeyPrefix;float master=AudioListener.volume;EdrathOptionsSettings.KeyPrefix="Edrath.MenuMix.Test."+Guid.NewGuid()+".";
            var music=new GameObject("Music");var effects=new GameObject("Effects");
            try
            {
                var m=music.AddComponent<AudioSource>();m.volume=.4f;EdrathAudioChannel.RegisterMusic(m);var e=effects.AddComponent<AudioSource>();e.volume=.6f;EdrathAudioChannel.Register(e);
                EdrathOptionsSettings.SetVolume("Music",0);Assert.That(m.volume,Is.Zero);Assert.That(e.volume,Is.EqualTo(.6f).Within(.001f));
                EdrathOptionsSettings.SetVolume("Effects",.5f);EdrathOptionsSettings.SetVolume("Music",.5f);EdrathOptionsSettings.Apply();
                Assert.That(m.volume,Is.EqualTo(.2f).Within(.001f));Assert.That(e.volume,Is.EqualTo(.3f).Within(.001f));
                Assert.That(EdrathAudioChannel.BaseVolume(e),Is.EqualTo(.6f).Within(.001f));
            }
            finally{UnityEngine.Object.DestroyImmediate(music);UnityEngine.Object.DestroyImmediate(effects);foreach(string c in new[]{"Music","Effects"})PlayerPrefs.DeleteKey(EdrathOptionsSettings.KeyPrefix+c);EdrathOptionsSettings.KeyPrefix=previous;AudioListener.volume=master;}
        }
        [Test]public void MenuSynthesisHasFiniteHeadroomAndShapedEndpoints()
        {
            var clips=Enumerable.Range(0,4).Select(CinematicMenuAudio.SynthesizeBed).Concat(new[]{CinematicMenuAudio.SynthesizeMotif(),CinematicMenuAudio.SynthesizeTone(.14f,660,false),CinematicMenuAudio.SynthesizeTone(.36f,440,false),CinematicMenuAudio.SynthesizeTone(4,55,true)});
            foreach(var clip in clips)
            {
                Assert.That(clip.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v)),Is.True);Assert.That(clip.Max(v=>Mathf.Abs(v)),Is.InRange(.001f,.8f));Assert.That(Mathf.Abs(clip[0]),Is.LessThan(.0001f));Assert.That(Mathf.Abs(clip[clip.Length-1]),Is.LessThan(.0001f));
                Assert.That(Enumerable.Range(1,clip.Length-1).Max(i=>Mathf.Abs(clip[i]-clip[i-1])),Is.LessThan(.15f),"No hard amplitude step");
            }
        }
        [Test]public void ControllerHintsUseTheCorrectButtonFamily()
        {
            Assert.That(EdrathMenuInputHints.ForGamepadLayout("DualSenseGamepadHID"),Does.Contain("EQUIS").And.Contain("CÍRCULO"));
            Assert.That(EdrathMenuInputHints.ForGamepadLayout("XInputControllerWindows"),Does.Contain("A  ACEPTAR").And.Contain("B  VOLVER"));
            Assert.That(EdrathMenuInputHints.KeyboardHint,Does.Contain("INTRO"));
        }
    }
}
