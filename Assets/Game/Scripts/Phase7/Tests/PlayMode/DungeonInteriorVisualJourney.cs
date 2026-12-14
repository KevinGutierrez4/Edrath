using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class DungeonInteriorVisualJourney
    {
        string prior,appearance;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label)
        {float until=Time.realtimeSinceStartup+90;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator Ready(string scene)
        {
            yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==scene);return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},scene);
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;
            var control=world.Host.Arena.Binding.OrbitControl;control.ApplyApplicationFocus(true);control.ResumeWorld();control.enabled=false;
            var art=Object.FindObjectsByType<DungeonInteriorPresentation>().FirstOrDefault(a=>a.gameObject.scene==world.gameObject.scene);
            if(art!=null)yield return Wait(()=>art.GatesReady,"Presentation follows existing gates");
        }
        [UnityTest,Timeout(240000)]public IEnumerator FourCampaignDungeonsRenderThroughTheirExistingCamera()
        {
            string phase=Environment.GetEnvironmentVariable("EDRATH_DUNGEON_PASS")??(File.Exists("Docs/Phase9/DungeonInteriors_20261203_01/Applied.json")?"after":"before");
            string folder="Docs/Phase9/DungeonInteriors_20261203_01/Captures/"+phase+"-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            prior=Bootstrap.TestPersistenceRoot;appearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/IsolatedSave");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu loaded");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True,"Normal campaign entry from ready menu");yield return Ready(PhaseSevenScenes.Reference);
            var scenes=new[]{PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
            var sites=new[]{new[]{new Vector3(0,0,7),new Vector3(0,0,29),new Vector3(0,0,94)},new[]{new Vector3(0,0,8),new Vector3(24,0,62),new Vector3(16,0,128)},new[]{new Vector3(0,0,8),new Vector3(0,0,60),new Vector3(0,0,124)},new[]{new Vector3(0,0,8),new Vector3(0,0,36),new Vector3(0,0,65)}};
            for(int dungeon=0;dungeon<4;dungeon++)
            {
                var save=world.Host.CaptureSnapshot();save.canonicalVeldrath.EnableRegionalCampaign();save.sceneId=dungeon<3?PhaseSevenScenes.LocalDungeonId(dungeon):PhaseSevenScenes.SanctuaryId;
                save.restPointId=dungeon<3?PhaseSevenScenes.LocalRestId(dungeon):"sanctuary-entry";save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=0};
                Assert.That(Bootstrap.Instance.TravelCampaign(save),Is.True);yield return Ready(scenes[dungeon]);
                var rig=world.Host.Arena.Binding.CameraRig;var actor=world.Host.Actor.transform;var capsule=actor.GetComponent<CharacterController>();
                for(int site=0;site<3;site++)
                {
                    Assert.That(NavMesh.SamplePosition(sites[dungeon][site],out var point,4,NavMesh.AllAreas),Is.True,"Capture site on retained navigation");
                    bool was=capsule.enabled;capsule.enabled=false;actor.position=point.position+Vector3.up*.04f;capsule.enabled=was;Physics.SyncTransforms();
                    foreach(float yaw in new[]{0f,90f,180f})
                    {
                        rig.SetOrbitAngles(yaw,28);yield return new WaitForSecondsRealtime(.45f);
                        string shot=folder+"/D"+(dungeon+1)+"-S"+site+"-Y"+yaw+".png";VeldrathCapture.RenderInteger(rig.Output,shot,1280,720);
                    }
                }
            }
            File.WriteAllText(folder+"/Scope.txt","Four registered campaign scenes through Boot/Begin/TravelCampaign. Isolated persistence. Diagnostic player relocation for fixed capture sites, not proof of walking, entrance unlocks or combat. Actual existing camera renders 1280x720 at three yaws; no camera settings authored. Full functional regression is recorded separately.");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();while(Bootstrap.Instance.Scenes.IsLoading)yield return null;}
            Bootstrap.TestPersistenceRoot=prior;AppearanceProfileStore.TestRoot=appearance;
        }
    }
}
