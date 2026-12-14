using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Audio;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class NpcConversationCampaignJourney
    {
        private string previousPersistence,previousAppearance;
        private VeldrathWorldDirector world;
        private IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+65;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),label);yield return null;}}
        [UnityTest] public IEnumerator ExistingCampaignInteractionsPlayDistinctVoicesAndCloseWithoutChangingRewards()
        {
            previousPersistence=Bootstrap.TestPersistenceRoot;previousAppearance=AppearanceProfileStore.TestRoot;
            string path=Path.GetFullPath("Docs/CharacterPolish/20261202_01/CampaignSaves/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);
            Bootstrap.TestPersistenceRoot=path;AppearanceProfileStore.TestRoot=path;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Boot -> menu");
            Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Normal cumulative campaign");
            var host=world.Host;var canonical=world.Canonical;canonical.AutomaticEncounters=false;
            var orbit=host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();
            yield return Wait(()=>Time.timeScale>0&&!host.Arena.Player.InputSuspended&&!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Logical control readiness; no foreground change");
            int xp=host.Actor.Session.Experience;
            host.Arena.Player.Teleport(canonical.ApothecaryPosition+Vector3.back*1.4f,Quaternion.identity);yield return null;
            Assert.That(canonical.TalkToApothecary(),Is.True);yield return null;
            var voice=host.GetComponent<NpcConversationAudio>();Assert.That(voice,Is.Not.Null);Assert.That(voice.Speaker,Is.EqualTo(1));Assert.That(voice.SyllablesPlayed,Is.GreaterThan(0));
            host.Panel.Close();yield return null;Assert.That(voice.IsSpeaking,Is.False);Assert.That(host.Actor.Session.Experience,Is.EqualTo(xp));
            yield return Wait(()=>!host.Arena.Player.InputSuspended&&!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Boticario releases modal");
            host.Arena.Player.Teleport(canonical.ExplorerPosition+new Vector3(-1.6f,.035f,-1.3f),Quaternion.identity);yield return null;
            int count=voice.SyllablesPlayed;Assert.That(canonical.TalkToExplorer(),Is.True);yield return null;
            Assert.That(voice.Speaker,Is.EqualTo(0));Assert.That(voice.SyllablesPlayed,Is.GreaterThan(count));host.Panel.Close();yield return null;Assert.That(voice.IsSpeaking,Is.False);
            yield return Wait(()=>!host.Arena.Player.InputSuspended&&!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Explorer releases modal");
            foreach(var kind in new[]{ResourceSourceKind.Merchant,ResourceSourceKind.Blacksmith}){
            yield return Wait(()=>!host.Arena.Player.InputSuspended&&!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Station releases modal");
            var merchant=host.Sources.First(s=>s!=null&&s.Kind==kind);bool reachable=false;
            for(int i=0;i<8;i++){
                var offset=Quaternion.Euler(0,45*i,0)*Vector3.back*1.4f;host.Arena.Player.Teleport(merchant.transform.position+offset,Quaternion.identity);yield return null;
                if(host.Nearest()==merchant){reachable=true;break;}
            }
            Assert.That(reachable,Is.True,"Explicit isolated setup around actual merchant");count=voice.SyllablesPlayed;Assert.That(host.Interact(),Is.True);yield return null;
            Assert.That(voice.Speaker,Is.EqualTo(kind==ResourceSourceKind.Blacksmith?3:2));Assert.That(voice.SyllablesPlayed,Is.GreaterThan(count));host.Panel.Close();yield return null;Assert.That(voice.IsSpeaking,Is.False);
            }
            File.WriteAllText(path+"/Result.json","{\"success\":true,\"normalCampaign\":true,\"speakers\":4,\"setupTeleports\":true,\"foregroundActivation\":false}");
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}
            Bootstrap.TestPersistenceRoot=previousPersistence;AppearanceProfileStore.TestRoot=previousAppearance;
        }
    }
}
