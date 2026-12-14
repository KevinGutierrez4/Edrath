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
    public sealed class FirstLamentEntranceJourney
    {
        const string Evidence="Docs/Phase9/FirstLamentEntranceImplementation_20261129_02";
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
        float NearestEntrance(Camera camera,Vector2 uv,FirstLamentEntrancePresentation entrance)
        {
            var ray=camera.ViewportPointToRay(uv);float nearest=float.MaxValue;
            foreach(var f in entrance.GetComponentsInChildren<MeshFilter>())
            {
                if(!f.GetComponent<Renderer>().enabled||!f.GetComponent<Renderer>().bounds.IntersectRay(ray))continue;
                var authored=UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(f);var mesh=authored!=null?authored.sharedMesh:UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9FirstLamentEntrance_v002/"+f.name+".asset");Assert.IsNotNull(mesh,"Authored source mesh for static-batched renderer");var vertices=mesh.vertices;var tri=mesh.triangles;var origin=f.transform.InverseTransformPoint(ray.origin);var direction=f.transform.InverseTransformVector(ray.direction);
                for(int j=0;j<tri.Length;j+=3)
                {
                    var a=vertices[tri[j]];var e1=vertices[tri[j+1]]-a;var e2=vertices[tri[j+2]]-a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<.000001f)continue;
                    var s=origin-a;float u=Vector3.Dot(s,h)/det;if(u<0||u>1)continue;var q=Vector3.Cross(s,e1);float v=Vector3.Dot(direction,q)/det;if(v<0||u+v>1)continue;float t=Vector3.Dot(e2,q)/det;if(t<0)continue;
                    nearest=Mathf.Min(nearest,Vector3.Distance(ray.origin,f.transform.TransformPoint(origin+direction*t)));
                }
            }
            return nearest;
        }
        [UnityTest,Timeout(180000)]public IEnumerator DungeonHelpFitsDynamicBindingsWithoutPausingOrCoveringInventory()
        {
            var art=UnityEngine.Object.FindAnyObjectByType<FirstLamentRoomArt>();
            yield return Wait(()=>art!=null&&art.Ready,"Room help ready");
            var toggle=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.transform.parent.name=="DungeonHelpToggle");
            var canvas=toggle.GetComponentInParent<Canvas>();var panel=canvas.transform.Find("Controls").GetComponent<RectTransform>();
            var label=panel.GetComponentInChildren<UnityEngine.UI.Text>(true);
            var inventory=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="OpenInventory");
            Rect Bounds(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return Rect.MinMaxRect(corners.Min(c=>c.x),corners.Min(c=>c.y),corners.Max(c=>c.x),corners.Max(c=>c.y));}
            string current=EdrathControlPreferences.ControlsSummary;
            var measurements=new System.Text.StringBuilder();
            for(int sample=0;sample<3;sample++){
                label.text=sample==0?current:sample==1?"CONTROLES\nI / View: mochila\nE / A: interactuar\nWASD / stick: mover\nClic / RT: básico\nDerecho / LT: fuerte\nQ / RB: especial\nEspacio / B: esquiva\nMayús / LB: parada\nR / Y: trampa\nEsc / Start: pausa":current.Replace(" / "," + Modificador / ");
                Assert.IsFalse(panel.gameObject.activeSelf);toggle.onClick.Invoke();Canvas.ForceUpdateCanvases();
                Assert.IsTrue(panel.gameObject.activeSelf);Assert.IsFalse(world.Host.Arena.Player.InputSuspended);Assert.Greater(Time.timeScale,0);
                float required=label.preferredHeight;
                Assert.LessOrEqual(required,label.rectTransform.rect.height+.1f);
                Assert.IsFalse(Bounds(panel).Overlaps(Bounds(inventory.GetComponent<RectTransform>())));
                Assert.GreaterOrEqual(Bounds(panel).yMin,Bounds(canvas.GetComponent<RectTransform>()).yMin);
                Assert.LessOrEqual(Bounds(panel).yMax,Bounds(canvas.GetComponent<RectTransform>()).yMax);
                CaptureHelp(canvas,folder+"/Help-"+sample+"-after.png");
                float fixedHeight=panel.rect.height;
                // Negative control reproduces the original 182px box with the same real text.
                panel.offsetMin=new Vector2(-182,-232);panel.offsetMax=new Vector2(-16,-50);Canvas.ForceUpdateCanvases();
                float oldRequired=label.preferredHeight;
                // Normal Editor bindings can already fit; the deliberately long case
                // is the reliable negative control, independent of the user's profile.
                if(sample==2)Assert.Greater(oldRequired,label.rectTransform.rect.height+.1f,"The former fixed box must reproduce overflow with long bindings.");
                CaptureHelp(canvas,folder+"/Help-"+sample+"-before.png");
                measurements.AppendLine(sample+": required="+required+", oldRequired="+oldRequired+", fittedPanel="+fixedHeight+", oldPanel="+panel.rect.height);
                toggle.onClick.Invoke();Assert.IsFalse(panel.gameObject.activeSelf);
            }
            label.text=current;File.WriteAllText(folder+"/HelpMeasurements.txt",measurements.ToString());
        }
        static void CaptureHelp(Canvas canvas,string path)
        {
            var mode=canvas.renderMode;var priorCamera=canvas.worldCamera;float distance=canvas.planeDistance;
            var children=canvas.GetComponentsInChildren<Transform>(true);var layers=children.Select(t=>t.gameObject.layer).ToArray();
            var root=new GameObject("IsolatedHelpCaptureCamera");var camera=root.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.03f,.04f,.05f);camera.cullingMask=1<<5;root.transform.position=new Vector3(0,0,-10);
            var target=RenderTexture.GetTemporary(1280,720,24);var priorTarget=RenderTexture.active;Texture2D image=null;
            try{
                foreach(var child in children)child.gameObject.layer=5;
                camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();camera.Render();
                RenderTexture.active=target;image=new Texture2D(1280,720,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            }finally{
                canvas.renderMode=mode;canvas.worldCamera=priorCamera;canvas.planeDistance=distance;for(int i=0;i<children.Length;i++)children[i].gameObject.layer=layers[i];
                camera.targetTexture=null;RenderTexture.active=priorTarget;if(image!=null)UnityEngine.Object.Destroy(image);RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(root);Canvas.ForceUpdateCanvases();
            }
        }
        [UnityTest,Timeout(180000)]public IEnumerator ReturnEntranceKeepsCameraClearRestoresPriorVisualsAndTravelsThroughCanonicalInteraction()
        {
            var entry=UnityEngine.Object.FindAnyObjectByType<FirstLamentEntrancePresentation>();yield return Wait(()=>entry!=null&&entry.Bound,"Entrance presentation");
            var portal=world.gameObject.scene.GetRootGameObjects().Single(g=>g.name=="ReturnToVeldrath");
            var old=portal.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").ToArray();Assert.That(old.Length,Is.EqualTo(2));Assert.IsTrue(old.All(r=>!r.enabled));
            var colliders=portal.GetComponentsInChildren<Collider>();var before=colliders.Select(c=>UnityEditor.EditorJsonUtility.ToJson(c)).ToArray();
            entry.enabled=false;Assert.IsTrue(old.All(r=>r.enabled));Assert.IsFalse(entry.Architecture.activeSelf);
            entry.enabled=true;yield return null;Assert.IsTrue(entry.Bound&&entry.Architecture.activeInHierarchy&&old.All(r=>!r.enabled));
            var flames=entry.GetComponentsInChildren<ParticleSystem>();Assert.That(flames.Length,Is.EqualTo(2));
            Time.timeScale=0;yield return null;float flameClock=flames[0].time;
            float pauseEnd=Time.realtimeSinceStartup+.15f;while(Time.realtimeSinceStartup<pauseEnd)yield return null;Assert.IsTrue(entry.Bound&&entry.Architecture.activeInHierarchy);Assert.That(flames[0].time,Is.EqualTo(flameClock).Within(.0001f));Time.timeScale=1;
            var rig=world.Host.Arena.Binding.CameraRig;world.Host.Arena.Player.Teleport(new Vector3(0,.04f,6),Quaternion.identity);rig.SetOrbitAngles(0,17);for(int i=0;i<4;i++)yield return null;
            float originalAspect=rig.Output.aspect;var distances=new System.Collections.Generic.List<float>();
            try
            {
                foreach(float aspect in new[]{.75f,4f/3,16f/9,2560f/1080})
                {
                    rig.Output.aspect=aspect;rig.Output.ResetProjectionMatrix();
                    foreach(var uv in new[]{new Vector2(.95f,.9f),new Vector2(.95f,.55f),new Vector2(.75f,.9f),new Vector2(.05f,.9f)})
                    {float nearest=NearestEntrance(rig.Output,uv,entry);distances.Add(nearest);Assert.That(nearest,Is.GreaterThan(1.5f),"New entrance occludes a near entry corner at aspect "+aspect+" uv "+uv);}
                }
            }
            finally{rig.Output.aspect=originalAspect;rig.Output.ResetProjectionMatrix();}
            VeldrathCapture.RenderInteger(rig.Output,folder+"/Entry-away.png",1600,900);
            world.Host.Arena.Player.Teleport(new Vector3(0,.04f,8),Quaternion.Euler(0,180,0));rig.SetOrbitAngles(180,10);for(int i=0;i<4;i++)yield return null;
            VeldrathCapture.RenderInteger(rig.Output,folder+"/Entrance-front.png",1600,900);
            var rear=entry.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="RearMasonryClosure");
            Assert.IsTrue(rear.GetComponent<Renderer>().enabled,"Rear closure survives runtime binding and static batching");
            var view=new GameObject("TemporaryRearEvidenceCamera");
            try
            {
                var camera=view.AddComponent<Camera>();camera.CopyFrom(rig.Output);camera.enabled=false;
                camera.orthographic=true;camera.orthographicSize=3.0f;camera.nearClipPlane=.05f;camera.farClipPlane=20;
                view.transform.SetPositionAndRotation(new Vector3(0,2.65f,-5.0f),Quaternion.identity);
                VeldrathCapture.RenderInteger(camera,folder+"/Entrance-rear.png",1600,900);
            }
            finally{UnityEngine.Object.Destroy(view);}
            Assert.IsTrue(before.SequenceEqual(colliders.Select(c=>UnityEditor.EditorJsonUtility.ToJson(c))),"Original portal capsule serialization unchanged");
            File.WriteAllText(folder+"/CameraClearance.txt",string.Join("\n",distances.Select(d=>d==float.MaxValue?"clear":d.ToString("F5",System.Globalization.CultureInfo.InvariantCulture))));
            world.Host.Arena.Player.Teleport(world.Canonical.PortalPosition+Vector3.forward*1.2f,Quaternion.identity);
            Assert.IsTrue(world.Canonical.InteractSpecial(),"Actual existing E interaction returns to Veldrath");
            yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseSevenScenes.Reference,"Canonical travel to exterior");
            Assert.IsTrue(entry==null,"The original interior presentation is destroyed with the dungeon");
            Assert.IsTrue(UnityEngine.Object.FindObjectsByType<FirstLamentEntrancePresentation>().All(p=>p.Exterior),"Only exterior presentation may exist after returning to Veldrath");
        }
    }
}
