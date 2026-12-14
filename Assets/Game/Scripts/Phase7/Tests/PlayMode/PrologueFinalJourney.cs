#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueFinalJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class NavigationReference{public string assetPath;}
        static IEnumerator Wait(Func<bool> ready,string context,float timeout=100)
        {float deadline=Time.realtimeSinceStartup+timeout;while(!ready()){yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,context);}}
        static void Shot(Camera camera,string path)
        {
            var canvases=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.1f;}
            Canvas.ForceUpdateCanvases();try{VeldrathCapture.Render(camera,path,1280,720);}finally{foreach(var c in canvases)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}}
        }
        static IEnumerator Walk(ProtagonistController actor,Driver input,Vector3 target,PrologueContactDirector contact=null)
        {
            Assert.True(NavMesh.SamplePosition(actor.transform.position,out var from,1.5f,NavMesh.AllAreas));Assert.True(NavMesh.SamplePosition(target,out var goal,2,NavMesh.AllAreas));var route=new NavMeshPath();NavMesh.CalculatePath(from.position,goal.position,NavMesh.AllAreas,route);Assert.AreEqual(NavMeshPathStatus.PathComplete,route.status);
            float deadline=Time.realtimeSinceStartup+30;
            foreach(var point in route.corners.Skip(1))while(Vector3.ProjectOnPlane(point-actor.transform.position,Vector3.up).magnitude>.25f)
            {
                if(contact!=null&&contact.Started){input.Move=Vector2.zero;yield break;}
                var delta=Vector3.ProjectOnPlane(point-actor.transform.position,Vector3.up);var move=delta.normalized*Mathf.Clamp01(delta.magnitude/.8f);input.Move=new Vector2(move.x,move.z);yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,"Walk blocked at "+actor.transform.position);Assert.Greater(actor.transform.position.y,-7);
            }
            input.Move=Vector2.zero;for(int i=0;i<5;i++)yield return null;
        }
        static IEnumerator FocusOrbit(PrologueExplorationBinding binding)
        {
            // Headless Editor focus is not a player's focused game window. Feed
            // the existing focus seam before driving the route through its motor.
            if(binding.OrbitControl==null)yield break;
            binding.OrbitControl.ApplyApplicationFocus(true);binding.OrbitControl.ResumeWorld();
            yield return Wait(()=>binding.OrbitControl.WorldControlReady,"Focused exploration camera");
        }
        [UnityTest,Timeout(300000)]
        public IEnumerator ContactMovie()
        {
            var output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            if(string.IsNullOrEmpty(output))Assert.Ignore("Requires a dedicated capture folder");
            var folder=Path.Combine(output,"Fragmento");Directory.CreateDirectory(folder);
            var old=Bootstrap.TestPersistenceRoot;var dt=Time.captureDeltaTime;
            Bootstrap.TestPersistenceRoot=Path.Combine(folder,"Isolated");
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{
                Time.captureDeltaTime=1f/24;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Ruins,new LoadSceneParameters(LoadSceneMode.Single));
                for(int i=0;i<15;i++)yield return null;
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();
                var director=UnityEngine.Object.FindAnyObjectByType<PrologueContactDirector>();
                var interact=UnityEngine.Object.FindAnyObjectByType<PrologueInteractionDirector>();
                yield return FocusOrbit(binding);
                Time.timeScale=1;
                interact.RestoreFacts(new PrologueExplorationFacts{mechanismActivated=true});
                yield return null;
                binding.Player.Teleport(director.Approach.position,Quaternion.LookRotation(Vector3.back));
                binding.CameraRig.SnapToTarget();
                Assert.True(director.Begin()||director.Started,$"ready={binding.Ready} mechanism={interact.MechanismActivated} time={Time.timeScale} dist={Vector3.Distance(binding.Player.transform.position,director.Approach.position)}");
                var camera=binding.View;
                using(var log=new StreamWriter(Path.Combine(folder,"timing.csv"))){
                    for(int i=0;i<456;i++){
                        yield return null;
                        if(i==5)Assert.True(director.Started);
                        if(i==200)Assert.True(director.Acquired);
                        log.WriteLine(i+","+director.Clock.ToString(System.Globalization.CultureInfo.InvariantCulture)+","+Vector3.Distance(binding.Player.transform.position,director.ContactFoot).ToString(System.Globalization.CultureInfo.InvariantCulture));
                        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>())if(canvas.renderMode==RenderMode.ScreenSpaceOverlay){
                           canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.1f;
                        }
                        Canvas.ForceUpdateCanvases();
                        var previous=RenderTexture.active;var original=camera.targetTexture;
                        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
                            File.WriteAllBytes(Path.Combine(folder,i.ToString("D4")+".jpg"),tex.EncodeToJPG(96));}
                        finally{camera.targetTexture=original;RenderTexture.active=previous;}
                    }
                }
                Assert.Less(director.Dialogue.BlackOpacity,.35f);
                Assert.Greater(Vector3.Distance(binding.Player.transform.position,director.ContactFoot),.23f);
            }finally{Bootstrap.TestPersistenceRoot=old;Time.captureDeltaTime=dt;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(tex);}
        }
        [UnityTest,Timeout(600000)]
        public IEnumerator NewGameTraversesPrologueNarrationContactMandateAndSavedCampaign()
        {
            var root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/FinalReview","FinalPrologue");Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);
            string priorLook=Edrath.Character.AppearanceProfileStore.TestRoot;Edrath.Character.AppearanceProfileStore.TestRoot=root+"/Saves";string oldRoot=Bootstrap.TestPersistenceRoot;float oldTime=Time.captureDeltaTime;NavMeshDataInstance navigation=default;Bootstrap.TestPersistenceRoot=root+"/Saves";Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");
                var boot=Bootstrap.Instance;boot.SetStartingWeapon(Edrath.Weapons.WeaponKind.Rapier);
                var previous=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");previous.referenceWorld=new ReferenceWorldState{sceneId=previous.sceneId};previous.character=new Edrath.Character.CharacterIdentity{Name="Partida anterior"};boot.CampaignSaves.Save(previous);byte[] prior=File.ReadAllBytes(boot.CampaignSaves.FilePath);
                Assert.True(boot.BeginPrologue());yield return Wait(()=>UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>()!=null&&!boot.Scenes.IsLoading,"Village");for(int i=0;i<3;i++)yield return null;
                var opening=UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();var avatar=opening.Actor.GetComponent<PixelMotionAvatar>();Assert.True(avatar.PreserveWorldScale);Assert.False(opening.Actor.enabled);Assert.True(opening.Actor.InputSuspended);
                var content=UnityEngine.Object.FindAnyObjectByType<PrologueSoundscape>().Content;Assert.AreEqual(18,content.lines.Length);foreach(var line in content.lines)Assert.AreEqual("Assets/Game/Editor/OvertureVoices/"+line.id+".wav",AssetDatabase.GetAssetPath(line.clip));Assert.True(content.lines.All(l=>l.clip!=null&&l.clip.length>0));
                bool nine=false,home=false,threshold=false;int arrivals=0;var introLines=new HashSet<string>();float deadline=Time.realtimeSinceStartup+180;
                while(boot.Scenes.CurrentContentPath!=PrologueScenes.Ruins||boot.Scenes.IsLoading||PrologueTransitionHost.InProgress)
                {
                    yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,"Opening transition");
                    if(opening!=null)
                    {
                        arrivals=opening.Arrivals;Assert.That(avatar.Portrait.transform.lossyScale.y/avatar.Portrait.sprite.pixelsPerUnit,Is.EqualTo(.01551724f).Within(.00002f));
                        var sound=UnityEngine.Object.FindAnyObjectByType<PrologueSoundscape>();if(sound?.Dialogue.CurrentLine!=null)introLines.Add(sound.Dialogue.CurrentLine);
                        if(!nine&&opening.Timeline.time>=9){Shot(avatar.View,root+"/01-home-exterior-09.png");Assert.False(Physics.CheckSphere(avatar.View.transform.position,.25f,opening.Actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore));nine=true;}
                        if(!home&&opening.Timeline.time>=21){Shot(avatar.View,root+"/02-home-interior.png");home=true;}
                        if(!threshold&&opening.Timeline.time>=76){Shot(avatar.View,root+"/03-threshold.png");threshold=true;}
                    }
                }
                Assert.AreEqual(8,arrivals);Assert.True(nine&&home&&threshold);Assert.AreEqual(6,introLines.Count);
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();yield return Wait(()=>binding.Ready,"Explorer ready");var actor=binding.Player;var contact=UnityEngine.Object.FindAnyObjectByType<PrologueContactDirector>();var interactions=UnityEngine.Object.FindAnyObjectByType<PrologueInteractionDirector>();var progress=UnityEngine.Object.FindAnyObjectByType<PrologueCheckpoint>();
                yield return null;Assert.True(boot.CampaignSaves.Load().Success);Assert.True(Bootstrap.IsPrologueSnapshot(boot.CampaignSaves.Load().Data));Assert.True(Directory.GetFiles(Path.GetDirectoryName(boot.CampaignSaves.FilePath),"*.before-prologue-*.json").Any(f=>File.ReadAllBytes(f).SequenceEqual(prior)));
                var rig=UnityEngine.Object.FindAnyObjectByType<ThirdPersonCameraRig>();Assert.AreEqual(5.6f,rig.Settings.Distance,.001f);Assert.AreEqual(43,rig.Settings.VerticalFieldOfView,.001f);
                float projectedHeight=Mathf.Abs(binding.View.WorldToViewportPoint(actor.transform.position+Vector3.up*1.8f).y-binding.View.WorldToViewportPoint(actor.transform.position).y);Assert.That(projectedHeight,Is.InRange(.15f,.65f));Shot(binding.View,root+"/04-ruins-scale.png");
                Assert.True(actor.GetComponent<Edrath.Character.CharacterAppearance>().Identity.IsDefault);Assert.IsNull(actor.GetComponent<Edrath.Weapons.WeaponCombat>());Assert.IsNull(actor.GetComponent<Edrath.Character.CharacterActions>());
                var reference=JsonUtility.FromJson<NavigationReference>(File.ReadAllText(".phase-evidence/PrologueProduction_20261208/RuinsNavigationQuery.json"));navigation=NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(reference.assetPath));Assert.True(navigation.valid);
                var driver=new Driver();yield return FocusOrbit(binding);actor.BindInput(driver,null);
                var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToArray();Assert.AreEqual(20,points.Length);
                for(int n=0;n<points.Length;n++)
                {
                    yield return Walk(actor,driver,points[n],contact);
                    if(n==14)
                    {
                        var lever=interactions.Targets.Single(t=>t.Kind==PrologueInteractionKind.Mechanism);yield return Walk(actor,driver,lever.Approach.position);
                        deadline=Time.realtimeSinceStartup+5;while(Vector3.Dot(actor.transform.forward,Vector3.ProjectOnPlane(lever.Anchor.position-actor.transform.position,Vector3.up).normalized)<.97f){var face=Vector3.ProjectOnPlane(lever.Anchor.position-actor.transform.position,Vector3.up).normalized;driver.Move=new Vector2(face.x,face.z)*.1f;yield return null;Assert.Less(Time.realtimeSinceStartup,deadline);}
                        driver.Move=Vector2.zero;for(int i=0;i<5;i++)yield return null;interactions.Rescan();Assert.AreEqual(lever,interactions.Selected);
                        yield return null;
                        var hint=UnityEngine.Object.FindAnyObjectByType<ProloguePromptView>();
                        Assert.IsTrue(hint.PromptText.Contains("Interactuar")&&hint.PromptText.Contains("[ "));
                        interactions.QueueInteraction();yield return Wait(()=>interactions.Gate.Phase==PrologueGatePhase.Open,"Ancient mechanism",10);Assert.AreEqual(1,interactions.Gate.OpenCount);
                        var checkpointBytes=File.ReadAllBytes(boot.CampaignSaves.FilePath);Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Mid-prologue menu");Assert.True(boot.ContinueCampaign());yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PrologueScenes.Ruins,"Resume exploration");
                        binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();progress=UnityEngine.Object.FindAnyObjectByType<PrologueCheckpoint>();yield return Wait(()=>binding.Ready&&progress.Ready,"Restore prologue checkpoint");actor=binding.Player;interactions=UnityEngine.Object.FindAnyObjectByType<PrologueInteractionDirector>();contact=UnityEngine.Object.FindAnyObjectByType<PrologueContactDirector>();yield return FocusOrbit(binding);actor.BindInput(driver,null);Assert.True(interactions.MechanismActivated);Assert.AreEqual(PrologueGatePhase.Open,interactions.Gate.Phase);Assert.True(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(checkpointBytes),"Continue exploration must not rewrite a checkpoint");Shot(binding.View,root+"/Restored-exploration.png");

                    }
                    if(n==8||n==16)Shot(binding.View,root+"/Exploration-"+n+".png");
                }
                yield return Walk(actor,driver,contact.Approach.position,contact);yield return Wait(()=>contact.Started,"First contact",10);Assert.False(actor.enabled);Assert.True(actor.InputSuspended);Assert.True(binding.Input.GameplayBlocked);
                var poses=new HashSet<Sprite>();var spoken=new HashSet<string>();var mandate=new HashSet<string>();bool touch=false,mark=false,refusal=false;deadline=Time.realtimeSinceStartup+150;
                while(!boot.IsWorldCampaign||boot.Scenes.IsLoading||PrologueTransitionHost.InProgress)
                {
                    yield return null;Assert.Less(Time.realtimeSinceStartup,deadline,"Contact or final handoff stalled");
                    if(contact!=null&&contact.isActiveAndEnabled&&actor!=null)
                    {
                        var sprite=actor.GetComponent<PixelMotionAvatar>().Portrait.sprite;if(UnityEngine.Object.FindAnyObjectByType<PrologueSoundscape>().Content.contactFrames.Contains(sprite))poses.Add(sprite);string id=contact.Dialogue.CurrentLine;if(id!=null)spoken.Add(id);
                        if(!touch&&contact.Clock>=7.55f){Assert.True(contact.Acquired);Assert.Less(Vector3.Distance(actor.transform.position,contact.ContactFoot),.2f);Shot(binding.View,root+"/05-contact.png");touch=true;}
                        if(!mark&&contact.Clock>=9.2f){Assert.Greater(Vector3.Distance(actor.transform.position,contact.ContactFoot),.23f);Assert.NotNull(actor.GetComponent<PrologueMarkPresentation>());Shot(binding.View,root+"/06-mark.png");mark=true;}
                        if(id!=null&&id.StartsWith("mandate")&&contact.Dialogue.MandateVisibleCharacters>=contact.Dialogue.CurrentLineLength&&mandate.Add(id))
                        {
                            var color=contact.Dialogue.MandateColor;Assert.Greater(color.b,color.r);Assert.Greater(color.r,color.g);Assert.Less(contact.Dialogue.BlackOpacity,.35f);Assert.True(UnityEngine.Object.FindAnyObjectByType<PrologueSoundscape>().AmbienceSilenced);Assert.NotNull(contact.Dialogue.MandatePanel);Shot(binding.View,root+"/"+id+".png");
                        }
                        if(!refusal&&id=="refusal"){Shot(binding.View,root+"/Refusal.png");refusal=true;}
                    }
                }
                Assert.True(touch&&mark&&refusal);Assert.GreaterOrEqual(poses.Count,16);Assert.AreEqual(4,mandate.Count);Assert.AreEqual(9,spoken.Count,"All discovery, contact, pain, four orders, refusal and ending lines must be scheduled");
                Assert.IsNull(PrologueTransitionHost.LastError);Assert.AreEqual(PhaseSevenScenes.Reference,boot.Scenes.CurrentContentPath);Assert.True(boot.Mandate.FragmentReceived);Assert.AreEqual(2,boot.PrologueState.stage);
                IPrologueCampaignCheckpoint host=null;yield return Wait(()=>{host=UnityEngine.Object.FindObjectsByType<MonoBehaviour>().OfType<IPrologueCampaignCheckpoint>().FirstOrDefault(h=>h.Ready&&h.IsCampaign);return host!=null;},"Campaign ready");
                var saved=boot.CampaignSaves.Load();Assert.True(saved.Success,saved.Detail);Assert.True(Bootstrap.IsWorldSnapshot(saved.Data),"Invalid campaign checkpoint scene="+saved.Data.sceneId+" rest="+saved.Data.restPointId);Assert.AreEqual(2,saved.Data.prologue.stage);Assert.True(saved.Data.mandate.fragmentReceived);Assert.AreEqual((int)Edrath.Weapons.WeaponKind.Rapier,saved.Data.weapons.Equipped);
                Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<ProtagonistController>().Length);Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>().Count(a=>a.isActiveAndEnabled));Assert.NotNull(UnityEngine.Object.FindAnyObjectByType<PrologueMarkPresentation>());
                var worldActor=UnityEngine.Object.FindAnyObjectByType<ProtagonistController>();Shot(worldActor.GetComponent<PixelMotionAvatar>().View,root+"/07-campaign.png");
                byte[] final=File.ReadAllBytes(boot.CampaignSaves.FilePath);Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Return menu");Assert.True(boot.ContinueCampaign());yield return Wait(()=>boot.IsWorldCampaign&&!boot.Scenes.IsLoading,"Continue after prologue");Assert.True(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(final),"Continue must not rewrite the checkpoint");Assert.True(boot.Mandate.FragmentReceived);Assert.AreEqual(2,boot.PrologueState.stage);
                File.WriteAllText(root+"/Result.json","{\"openingHomeShotClear\":true,\"originalWardrobe\":true,\"ruinsScaleReadable\":true,\"openingNarrationLines\":6,\"explorationWaypoints\":20,\"newContactPosesObserved\":"+poses.Count+",\"mandatePurpleLines\":4,\"markVisible\":true,\"campaignHandoff\":true,\"saveAndContinue\":true,\"priorCampaignArchived\":true}");
            }
            finally
            {
                if(navigation.valid)navigation.Remove();Time.timeScale=1;Time.captureDeltaTime=oldTime;Bootstrap.TestPersistenceRoot=oldRoot;Edrath.Character.AppearanceProfileStore.TestRoot=priorLook;
                if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);
            }
        }
    }
}
#endif
