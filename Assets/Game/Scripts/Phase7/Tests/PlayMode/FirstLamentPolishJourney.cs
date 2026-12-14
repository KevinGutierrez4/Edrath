using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.InputSystem;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class FirstLamentPolishJourney
    {
        const string Evidence="Docs/Phase9/FirstLamentPolish_20261129_01";
        string priorSave,priorAppearance,folder;
        VeldrathWorldDirector world;
        sealed class IdleDriver:IGameplayInputSource
        {public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        readonly IdleDriver driver=new IdleDriver();
        IEnumerator Wait(Func<bool> ready,string label)
        {float end=Time.realtimeSinceStartup+50;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=Evidence+"/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            priorSave=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);Time.timeScale=1;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");
            Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{var w=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();return w!=null&&w.Ready&&w.Canonical!=null&&w.gameObject.scene.path==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading;},"Exterior");
            world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();
            var snapshot=world.Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=PhaseSevenScenes.LocalDungeonId(0);snapshot.restPointId=PhaseSevenScenes.LocalRestId(0);
            snapshot.referenceWorld=new Edrath.Persistence.ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};
            Assert.IsTrue(Bootstrap.Instance.TravelCampaign(snapshot));
            yield return Wait(()=>Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.FirstLament&&!Bootstrap.Instance.Scenes.IsLoading,"First dungeon");
            yield return Wait(()=>{var w=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();return w!=null&&w.Ready&&w.Canonical!=null&&w.gameObject.scene.path==PhaseSevenScenes.FirstLament;},"Dungeon owner");
            world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();world.Canonical.AutomaticEncounters=false;
            world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.ResumeWorld();world.Host.Arena.Binding.OrbitControl.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);
            yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<FirstLamentFinish>()?.Ready==true,"Finish owner");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            Time.timeScale=1;AudioListener.pause=false;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Return to menu");}
            Bootstrap.TestPersistenceRoot=priorSave;AppearanceProfileStore.TestRoot=priorAppearance;
        }
        [Serializable]sealed class RayRow{public Vector2 viewport;public string mesh;public Vector3 point;public float distance;public Color pixel;}
        [Serializable]sealed class Probe{public string utc;public Vector3 camera;public float fov,aspect;public RayRow[] rays;}
        [UnityTest,Timeout(180000)]public IEnumerator ProductionEntryProbe()
        {
            var rig=world.Host.Arena.Binding.CameraRig;world.Host.Arena.Player.Teleport(new Vector3(0,.04f,6),Quaternion.identity);rig.SetOrbitAngles(0,17);
            for(int i=0;i<5;i++)yield return null;
            string image=folder+"/Entry-production.png";VeldrathCapture.RenderInteger(rig.Output,image,1600,900);
            var frame=new Texture2D(2,2);frame.LoadImage(File.ReadAllBytes(image));
            var filters=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshFilter>()).Where(f=>f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
            var rows=new[]{new Vector2(.95f,.9f),new Vector2(.95f,.55f),new Vector2(.75f,.9f),new Vector2(.5f,.5f)}.Select(uv=>
            {
                var ray=rig.Output.ViewportPointToRay(uv);float nearest=float.MaxValue;string name="NO_MESH";var point=Vector3.zero;
                foreach(var f in filters)
                {
                    if(!f.GetComponent<Renderer>().bounds.IntersectRay(ray))continue;
                    var vertices=f.sharedMesh.vertices;var tri=f.sharedMesh.triangles;var origin=f.transform.InverseTransformPoint(ray.origin);var direction=f.transform.InverseTransformVector(ray.direction);
                    for(int j=0;j<tri.Length;j+=3)
                    {
                        var a=vertices[tri[j]];var e1=vertices[tri[j+1]]-a;var e2=vertices[tri[j+2]]-a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<.000001f)continue;
                        var s=origin-a;float u=Vector3.Dot(s,h)/det;if(u<0||u>1)continue;var q=Vector3.Cross(s,e1);float v=Vector3.Dot(direction,q)/det;if(v<0||u+v>1)continue;float t=Vector3.Dot(e2,q)/det;if(t<0)continue;
                        var p=f.transform.TransformPoint(origin+direction*t);float d=Vector3.Distance(ray.origin,p);if(d<nearest){nearest=d;point=p;name=f.name;}
                    }
                }
                return new RayRow{viewport=uv,mesh=name,point=point,distance=nearest==float.MaxValue?-1:nearest,pixel=frame.GetPixelBilinear(uv.x,uv.y)};
            }).ToArray();
            File.WriteAllText(folder+"/Entry-rays.json",JsonUtility.ToJson(new Probe{utc=DateTime.UtcNow.ToString("O"),camera=rig.Output.transform.position,fov=rig.Output.fieldOfView,aspect=rig.Output.aspect,rays=rows},true));
            UnityEngine.Object.Destroy(frame);Assert.IsTrue(File.Exists(image));
            if(UnityEngine.Object.FindAnyObjectByType<FirstLamentFinish>().PolishRevision>0)
                Assert.IsTrue(rows.Take(3).All(r=>r.mesh!="RootArchPillar"||r.distance>2),"Return arch no longer occupies the near camera corner rays");
        }
        [Serializable]sealed class VisitWitness{public float active,combat,panel,traversal;public float[] rooms;public int feedback,errors,gateSignals;public bool pausedClockHeld,portalPhysicsPreserved;}
        [UnityTest,Timeout(180000)]public IEnumerator ActualTotemOutcomesDriveFeedbackPauseRecoveryAndSecretClosure()
        {
            var finish=UnityEngine.Object.FindAnyObjectByType<FirstLamentFinish>();var c=world.Canonical;var host=world.Host;
            Assert.IsTrue(finish.PolishRevision>0&&finish.FeedbackBound);
            var portal=world.gameObject.scene.GetRootGameObjects().Single(g=>g.name=="ReturnToVeldrath");
            var colliders=portal.GetComponentsInChildren<Collider>();Assert.That(colliders.Length,Is.EqualTo(2));var colliderJson=colliders.Select(x=>UnityEditor.EditorJsonUtility.ToJson(x)).ToArray();
            // Explicit encounter-complete fixture; the separate existing journeys prove actual combat.
            c.Facts.Regional.clearedEncounters[0]=1;c.Facts.Regional.mechanismProgress[0]=0;host.Arena.RestoreEncounterCheckpoint(1);
            Assert.IsTrue(host.Arena.StartNextWave());
            float mixUntil=Time.realtimeSinceStartup+.8f;while(Time.realtimeSinceStartup<mixUntil)yield return null;
            Assert.That(finish.CombatVisitSeconds,Is.GreaterThan(0));
            for(int i=0;i<finish.Ambience.Length;i++)Assert.That(finish.Ambience[i].volume,Is.LessThanOrEqualTo(finish.BaseVolumes[i]*.31f+.001f),"Actual fighting state ducks source "+i);
            host.Arena.RestoreEncounterCheckpoint(1);
            host.Arena.Player.Teleport(c.TotemPositions[2]+Vector3.back*1.1f,Quaternion.identity);Assert.IsFalse(c.InteractSpecial());
            Assert.That(c.Facts.Regional.mechanismProgress[0],Is.Zero);Assert.That(finish.TotemFeedbackEvents,Is.EqualTo(1));Assert.That(finish.IncorrectTotemAttempts,Is.EqualTo(1));
            float feedback=finish.FeedbackRemaining,clock=finish.ActiveVisitSeconds;Time.timeScale=0;
            float end=Time.realtimeSinceStartup+.2f;while(Time.realtimeSinceStartup<end)yield return null;
            bool pausedClockHeld=Mathf.Abs(finish.FeedbackRemaining-feedback)<.0001f&&Mathf.Abs(finish.ActiveVisitSeconds-clock)<.0001f;Assert.IsTrue(pausedClockHeld);
            Time.timeScale=1;yield return null;
            foreach(int index in new[]{0,2,1}){host.Arena.Player.Teleport(c.TotemPositions[index]+Vector3.back*1.1f,Quaternion.identity);Assert.IsTrue(c.InteractSpecial());yield return null;}
            Assert.That(c.Facts.Regional.mechanismProgress[0],Is.EqualTo(3));Assert.That(finish.TotemFeedbackEvents,Is.EqualTo(4));Assert.That(finish.GateOpeningSignals,Is.EqualTo(1));Assert.IsTrue(finish.SecretGuideAvailable);
            var definition=VeldrathDungeonDefinition.Load(0);host.Arena.Player.Teleport(definition.MuralPosition,Quaternion.identity);Assert.IsTrue(c.InteractSpecial());yield return null;
            Assert.IsTrue(host.Panel.IsOpen);mixUntil=Time.realtimeSinceStartup+.8f;while(Time.realtimeSinceStartup<mixUntil)yield return null;
            for(int i=0;i<finish.Ambience.Length;i++)Assert.That(finish.Ambience[i].volume,Is.LessThanOrEqualTo(finish.BaseVolumes[i]*.52f+.001f),"Actual mural panel ducks source "+i);
            host.Panel.Close();yield return null;
            host.Arena.Player.Teleport(definition.SecretPosition+Vector3.back*1.1f,Quaternion.identity);Assert.IsTrue(c.InteractSpecial());yield return null;Assert.IsFalse(finish.SecretGuideAvailable);
            int count=finish.TotemFeedbackEvents;finish.enabled=false;Assert.IsFalse(finish.FeedbackBound);
            c.Facts.Regional.mechanismProgress[0]=0;host.Arena.Player.Teleport(c.TotemPositions[0]+Vector3.back*1.1f,Quaternion.identity);Assert.IsTrue(c.InteractSpecial());Assert.That(finish.TotemFeedbackEvents,Is.EqualTo(count));
            finish.enabled=true;yield return null;Assert.IsTrue(finish.FeedbackBound);Assert.IsFalse(c.InteractSpecial());Assert.That(finish.TotemFeedbackEvents,Is.EqualTo(count+1));
            bool physics=colliders.Select(x=>UnityEditor.EditorJsonUtility.ToJson(x)).SequenceEqual(colliderJson);Assert.IsTrue(physics,"Portal collider serialization stays exact while only mesh/material references change");
            File.WriteAllText(folder+"/VisitMetrics.json",JsonUtility.ToJson(new VisitWitness{active=finish.ActiveVisitSeconds,combat=finish.CombatVisitSeconds,panel=finish.PanelVisitSeconds,traversal=finish.TraversalVisitSeconds,rooms=finish.RoomVisitSeconds,feedback=finish.TotemFeedbackEvents,errors=finish.IncorrectTotemAttempts,gateSignals=finish.GateOpeningSignals,pausedClockHeld=pausedClockHeld,portalPhysicsPreserved=physics},true));
            Assert.That(finish.ActiveVisitSeconds,Is.GreaterThan(0));Assert.That(finish.RoomVisitSeconds.Sum(),Is.EqualTo(finish.ActiveVisitSeconds).Within(.01f));
        }
    }
}
