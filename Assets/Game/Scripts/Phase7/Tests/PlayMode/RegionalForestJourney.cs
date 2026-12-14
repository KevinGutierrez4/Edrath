using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalForestJourney
    {
        string root,priorRoot,priorAppearance;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+50;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            root=Path.GetFullPath("Docs/Phase9/Evidence/RegionalForest/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.That(Bootstrap.Instance.BeginCampaign(),Is.True);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign");world.Canonical.AutomaticEncounters=false;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
        }
        [UnityTest]public IEnumerator ForestDrawsCullsAndRetainsGroundedTrunksWithoutReplacingTheOriginalForest()
        {
            File.WriteAllText(root+"/scope.txt","Regional forest rendering and trunk collision fixture. Setup teleports only to existing route samples, no invented wins/discoveries/rewards. Actual motor paths tested by RegionalRoadJourney separately. Same camera follows target; no camera settings change. Human art, full region performance and native build pending.");
            var forestRoot=Object.FindObjectsByType<Transform>().Single(t=>t.name=="VeldrathRegionalForest");var batches=forestRoot.GetComponentsInChildren<VeldrathGrassBatch>();Assert.That(batches.Length,Is.EqualTo(2));var network=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var camera=world.Host.Arena.Binding.CameraRig.Output;var ground=Object.FindAnyObjectByType<VeldrathGround>();
            Assert.That(Object.FindObjectsByType<VeldrathPlantView>().Length,Is.GreaterThan(500),"Original F7 plants remain");
            for(int i=0;i<6;i++)
            {
                var route=network.Routes[i];world.Host.Arena.Player.Teleport(route.Points[route.Points.Length/2]+Vector3.up*.04f,Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return new WaitForEndOfFrame();
                int submitted=batches.Sum(b=>b.SubmittedInstances);Assert.That(submitted,Is.GreaterThan(0),"Actual regional batches submitted at route "+i);Assert.That(submitted,Is.LessThan(batches.Sum(b=>b.TotalInstances)),"Distance/frustum culling does work");
                File.AppendAllText(root+"/submission.jsonl","{\"route\":"+i+",\"instances\":"+submitted+",\"batches\":"+batches.Sum(b=>b.SubmittedBatches)+",\"position\":"+JsonUtility.ToJson(world.Host.Arena.Player.transform.position)+"}\n");
                var frame=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(root+"/route-"+i+"-window.png",frame.EncodeToPNG());Object.Destroy(frame);VeldrathCapture.Render(camera,root+"/route-"+i+"-world.png");
            }
            var nearest=forestRoot.GetComponentsInChildren<CapsuleCollider>().OrderBy(c=>Vector3.Distance(c.transform.position,world.Host.Arena.Player.transform.position)).First();var p=nearest.transform.position;Assert.That(p.y,Is.EqualTo(ground.At(new Vector2(p.x,p.z)).y).Within(.001f));Assert.That(nearest.ClosestPoint(p+Vector3.up),Is.EqualTo(p+Vector3.up),"Solid trunk at its visual anchor");
            // Positive/negative camera-culling control without moving the production camera.
            var diagnostic=new GameObject("ForestCullingProbe").AddComponent<Camera>();diagnostic.enabled=false;try{diagnostic.CopyFrom(camera);diagnostic.transform.SetPositionAndRotation(new Vector3(5000,5000,5000),Quaternion.identity);foreach(var batch in batches){batch.Submit(diagnostic);Assert.That(batch.SubmittedInstances,Is.Zero,"Distant camera rejects all regional instances");}foreach(var batch in batches)batch.Bind(camera);}finally{Object.Destroy(diagnostic.gameObject);}
            Assert.That(world.Canonical.Facts.BossDefeated,Is.False);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"6 game-camera views; actual renderer submission/culling positive-negative and trunk proxy, no full journey/performance/native/human art approval\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;}
    }
}
