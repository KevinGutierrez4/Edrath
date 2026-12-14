using System;
using Edrath.InputSystem;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class CharacterOptionsEditTests
    {
        string key,prefix;float master;InputActionAsset source,clone;
        [SetUp]public void Setup()
        {
            key=EdrathControlPreferences.StorageKey;prefix=EdrathOptionsSettings.KeyPrefix;master=AudioListener.volume;
            EdrathControlPreferences.StorageKey="Edrath.Test."+Guid.NewGuid();EdrathOptionsSettings.KeyPrefix=EdrathControlPreferences.StorageKey+".";
            source=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");clone=Object.Instantiate(source);EdrathControlPreferences.EnsureOptional(clone);
        }
        [TearDown]public void Cleanup()
        {
            PlayerPrefs.DeleteKey(EdrathControlPreferences.StorageKey);foreach(string c in new[]{"Master","Voices","Effects"})PlayerPrefs.DeleteKey(EdrathOptionsSettings.KeyPrefix+c);
            EdrathControlPreferences.StorageKey=key;EdrathOptionsSettings.KeyPrefix=prefix;AudioListener.volume=master;if(clone!=null)Object.DestroyImmediate(clone);
        }
        [Test]public void OverridesRoundTripWithoutChangingSourceIdsOrPaths()
        {
            string before=source.ToJson();var a=clone.FindActionMap(GameplayInputReader.MapName)["Interact"];a.ApplyBindingOverride(0,"<Keyboard>/f");EdrathControlPreferences.Save(clone);
            var other=Object.Instantiate(source);try{EdrathControlPreferences.Apply(other);Assert.That(other.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/f"));Assert.That(source.ToJson(),Is.EqualTo(before));}finally{Object.DestroyImmediate(other);}
        }
        [Test]public void OptionalBindingsSurviveNewRuntimeIdsWithoutDuplication()
        {
            var a=clone.FindActionMap(GameplayInputReader.MapName)["Atlas"];a.ApplyBindingOverride(0,"<Keyboard>/n");EdrathControlPreferences.Save(clone);
            var other=Object.Instantiate(source);try{EdrathControlPreferences.EnsureOptional(other);EdrathControlPreferences.EnsureOptional(other);EdrathControlPreferences.Apply(other);var b=other.FindActionMap(GameplayInputReader.MapName)["Atlas"];Assert.That(b.bindings.Count,Is.EqualTo(2));Assert.That(b.bindings[0].effectivePath,Is.EqualTo("<Keyboard>/n"));}finally{Object.DestroyImmediate(other);}
        }
        [Test]public void ResetKeyboardPreservesGamepadOverrides()
        {
            var a=clone.FindActionMap(GameplayInputReader.MapName)["Special"];a.ApplyBindingOverride(0,"<Keyboard>/t");a.ApplyBindingOverride(1,"<Gamepad>/buttonWest");EdrathControlPreferences.ResetDevice(clone,false);
            Assert.That(a.bindings[0].overridePath,Is.Null);Assert.That(a.bindings[1].overridePath,Is.EqualTo("<Gamepad>/buttonWest"));
        }
        [Test]public void ConflictDetectionIncludesOtherActionsAndCompositeParts()
        {
            var a=clone.FindActionMap(GameplayInputReader.MapName)["Special"];Assert.That(EdrathControlPreferences.HasConflict(clone,a,0,"<Keyboard>/e"),Is.True);Assert.That(EdrathControlPreferences.HasConflict(clone,a,0,"<Keyboard>/w"),Is.True);Assert.That(EdrathControlPreferences.HasConflict(clone,a,0,"<Keyboard>/t"),Is.False);
        }
        [Test]public void MalformedPreferencesDoNotBreakDefaults()
        {
            PlayerPrefs.SetString(EdrathControlPreferences.StorageKey,"invalid json");Assert.DoesNotThrow(()=>EdrathControlPreferences.Apply(clone));Assert.That(clone.FindActionMap(GameplayInputReader.MapName)["Interact"].bindings[0].effectivePath,Is.EqualTo("<Keyboard>/e"));
        }
        [Test]public void VolumeGainsAreIndependentAndNeverCompound()
        {
            var effect=new GameObject("Effect");var voice=new GameObject("Voice");try
            {
                var e=effect.AddComponent<AudioSource>();e.volume=.8f;EdrathAudioChannel.Register(e);
                var v=voice.AddComponent<AudioSource>();v.volume=.6f;EdrathAudioChannel.Register(v,true);
                EdrathOptionsSettings.SetVolume("Effects",.5f);EdrathOptionsSettings.SetVolume("Voices",.25f);EdrathOptionsSettings.SetVolume("Master",.4f);EdrathOptionsSettings.Apply();
                Assert.That(e.volume,Is.EqualTo(.4f).Within(.001));Assert.That(v.volume,Is.EqualTo(.15f).Within(.001));Assert.That(AudioListener.volume,Is.EqualTo(.4f).Within(.001));
                EdrathAudioChannel.SetBaseVolume(e,.2f);Assert.That(e.volume,Is.EqualTo(.1f).Within(.001));EdrathOptionsSettings.SetVolume("Effects",1);Assert.That(e.volume,Is.EqualTo(.2f).Within(.001));
            }finally{Object.DestroyImmediate(effect);Object.DestroyImmediate(voice);}
        }
    }
}
