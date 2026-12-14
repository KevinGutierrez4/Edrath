using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalWhisperPlaybackJourney
    {
        [Serializable]sealed class Sample{public string clue;public int advancedSamples,listeners,sources;public float mixedPeak,sourcePeak;}
        [Serializable]sealed class Receipt{public bool passed;public string scope;public Sample[] samples;}
        string root,priorRoot,priorAppearance;Bootstrap boot;VeldrathWorldDirector world;GameObject owner;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=40)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/WhisperPlayback/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root+"/Campaign");
            File.Copy(System.Environment.GetEnvironmentVariable("EDRATH_VOICE_TEST_SOURCE")??"Docs/Phase9/Evidence/Audit_20261119_01/baseline-campaign-01/isolated-campaign/Campaign/campaign.json",root+"/Campaign/campaign.json");
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");boot=Bootstrap.Instance;
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Existing campaign");
            world.Canonical.AutomaticEncounters=false;
            owner=new GameObject("WhisperPlaybackTestOwner");SceneManager.MoveGameObjectToScene(owner,world.gameObject.scene);
        }
        [UnityTest]public IEnumerator SixVoicesAdvanceAndReachMixerWithoutChangingCampaignAndAlwaysStop()
        {
            var bank=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers");Assert.That(bank,Is.Not.Null);
            var playback=owner.AddComponent<GroveWhisperPlayback>();playback.Bind(bank);playback.Bind(bank);
            Assert.That(owner.GetComponents<AudioSource>().Length,Is.EqualTo(1),"Rebinding does not duplicate audio sources");
            var bytes=File.ReadAllBytes(boot.CampaignSaves.FilePath);var facts=JsonUtility.ToJson(world.Canonical.Facts);
            float health=world.Host.Arena.PlayerVitals.Health.Value;var results=new List<Sample>();
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(l=>l.isActiveAndEnabled),Is.EqualTo(1));
            Assert.That(AudioListener.pause,Is.False);Assert.That(AudioListener.volume,Is.GreaterThan(0));
            foreach(var hint in bank.Hints)
            {
                Assert.That(playback.Play(hint.Crossing,hint.Route),Is.SameAs(hint));
                var source=owner.GetComponent<AudioSource>();float peak=0,sourcePeak=0;int advanced=0;var output=new float[1024];var direct=new float[1024];
                yield return Wait(()=>
                {
                    AudioListener.GetOutputData(output,0);foreach(float v in output)peak=Mathf.Max(peak,Mathf.Abs(v));
                    source.GetOutputData(direct,0);foreach(float v in direct)sourcePeak=Mathf.Max(sourcePeak,Mathf.Abs(v));
                    advanced=Mathf.Max(advanced,source.timeSamples);return source.isPlaying&&advanced>4096&&peak>.01f&&sourcePeak>.01f;
                },"Actual digital voice output "+hint.Id,4);
                results.Add(new Sample{clue=hint.Id,advancedSamples=advanced,mixedPeak=peak,sourcePeak=sourcePeak,listeners=1,sources=owner.GetComponents<AudioSource>().Length});
                playback.Stop();Assert.That(source.isPlaying,Is.False);Assert.That(source.clip,Is.Null);Assert.That(playback.CurrentHint,Is.Null);
            }
            Assert.That(playback.Play(-1,0),Is.Null);Assert.That(playback.IsPlaying,Is.False);
            playback.Play(0,1);owner.SetActive(false);Assert.That(playback.IsPlaying,Is.False);Assert.That(playback.CurrentHint,Is.Null);
            owner.SetActive(true);Assert.That(playback.IsPlaying,Is.False,"No automatic restart");
            Assert.That(JsonUtility.ToJson(world.Canonical.Facts),Is.EqualTo(facts),"Listening is not a mechanism action or victory");
            Assert.That(File.ReadAllBytes(boot.CampaignSaves.FilePath),Is.EqualTo(bytes));Assert.That(world.Host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health));
            playback.Play(0,1);Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading,"Unload campaign");
            Assert.That(owner==null,Is.True,"Scene-owned speech must unload with its scene");
            File.WriteAllText(root+"/result.json",JsonUtility.ToJson(new Receipt{passed=true,samples=results.ToArray(),scope="Six actual clips, advancing DSP playback and nonzero digital mixed output in existing campaign. Does not certify physical speakers, human listening, Grove scene or clue UI."},true));
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            if(owner!=null)Object.Destroy(owner);Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
