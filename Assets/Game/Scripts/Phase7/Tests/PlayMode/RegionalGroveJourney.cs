using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalGroveJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var result=Press;Press=InputCommand.None;return result;}
        }
        [Serializable]sealed class Sample{public float time,health,timeScale;public bool focus,orbitPaused;public string stage;public Vector3 position;public int cleared,copies;}
        readonly List<Sample> samples=new List<Sample>();
        int walkNumber,shotNumber;
        string lastRouteBlock;
        readonly Driver driver=new Driver();
        string root,priorSaveRoot,priorAppearanceRoot;Bootstrap boot;VeldrathWorldDirector world;
        InventoryDemoHost Host=>world.Host;CanonicalVeldrathDirector C=>world.Canonical;
        IEnumerator Wait(Func<bool> ready,string label,float timeout=40)
        {float until=Time.realtimeSinceStartup+timeout;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();walkNumber=shotNumber=0;lastRouteBlock=null;world=null;driver.Move=Vector2.zero;driver.Aim=Vector3.forward;driver.Press=InputCommand.None;
            priorSaveRoot=Bootstrap.TestPersistenceRoot;priorAppearanceRoot=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/WhisperGrovePlay/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            // Entrance placement in the expanded exterior is not implemented yet. Explicit test setup uses the real campaign loader.
            var snapshot=Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=PhaseSevenScenes.LocalDungeonId(1);snapshot.restPointId=PhaseSevenScenes.LocalRestId(1);
            snapshot.referenceWorld=new ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};
            Assert.That(boot.TravelCampaign(snapshot),Is.True);yield return WorldReady(PhaseSevenScenes.WhisperGrove);
            File.WriteAllText(root+"/scope.txt","Editor PlayMode. Setup enters Grove through real campaign loader; exterior doorway pending. Existing automatic-follow camera mode isolates content from free-orbit focus pause; no physical focus/AltTab claim or serialized camera changes. Real motor and weapon/AI combat, scripted input; no direct damage, forced deaths or checkpoint victories. Not native build/human approval.");
        }
        IEnumerator WorldReady(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},"World "+path);
            C.AutomaticEncounters=false;Host.Arena.Binding.OrbitControl.UsePreviousMode(false);Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);Host.Arena.Binding.OrbitControl.ResumeWorld();Host.Arena.Binding.OrbitControl.enabled=false;
            Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;driver.Press=InputCommand.None;yield return null;
        }
        void Trace(string stage)
        {
            var pattern=Host.Arena.Actors.Where(a=>a!=null).Select(a=>a.GetComponent<ViudaIllusionPattern>()).FirstOrDefault(p=>p!=null);
            samples.Add(new Sample{time=Time.time,timeScale=Time.timeScale,focus=Application.isFocused,orbitPaused=Host.Arena.Binding.OrbitControl.IsPaused,health=Host.Arena.PlayerVitals.Health.Value,stage=stage,position=Host.Actor.transform.position,cleared=C.Completed,copies=pattern?.ActiveCopies??0});
        }
        IEnumerator Walk(Vector3 destination)
        {
            var path=new NavMeshPath();
            float nextNavigationTrace=0;
            yield return Wait(()=>
            {
                bool calculated=NavMesh.CalculatePath(Host.Actor.transform.position,destination,NavMesh.AllAreas,path);
                var corners=path.corners;
                bool physicallyClear=RouteClear(corners);
                bool ready=calculated&&path.status==NavMeshPathStatus.PathComplete&&corners.Length>0&&Vector3.ProjectOnPlane(corners.Last()-destination,Vector3.up).magnitude<1&&physicallyClear;
                if(!ready&&Time.realtimeSinceStartup>=nextNavigationTrace)
                {
                    nextNavigationTrace=Time.realtimeSinceStartup+.1f;
                    bool sourceFound=NavMesh.SamplePosition(Host.Actor.transform.position,out var sourceHit,2,NavMesh.AllAreas);
                    bool targetFound=NavMesh.SamplePosition(destination,out var targetHit,2,NavMesh.AllAreas);
                    File.AppendAllText(root+"/navigation-readiness.txt","t="+Time.time+" calculated="+calculated+" status="+path.status+" corners="+corners.Length+" clear="+physicallyClear+" block="+lastRouteBlock+" source="+sourceFound+":"+sourceHit.position+" target="+targetFound+":"+targetHit.position+"\n");
                }
                return ready;
            },"Navigable path to "+destination);
            File.WriteAllText(root+"/walk-"+(++walkNumber)+".json",JsonUtility.ToJson(new WalkTrace{start=Host.Actor.transform.position,destination=destination,corners=path.corners},true));
            Assert.That(path.corners.Length,Is.GreaterThanOrEqualTo(1),"Navigation must provide a route");
            Assert.That(Vector3.ProjectOnPlane(path.corners.Last()-destination,Vector3.up).magnitude,Is.LessThan(1),"Navigation may not claim arrival at another point");
            float until=Time.realtimeSinceStartup+path.corners.Zip(path.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum()/2+15;
            foreach(var corner in path.corners.Skip(1))
                while(Vector3.ProjectOnPlane(Host.Actor.transform.position-corner,Vector3.up).sqrMagnitude>.25f)
                {
                    Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Motor traversal to "+destination+" actual "+Host.Actor.transform.position);
                    Assert.That(Time.timeScale,Is.GreaterThan(0),"Journey clock paused; this is not a collision/pathfinding verdict");
                    var delta=corner-Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                    Assert.That(Host.Actor.transform.position.y,Is.GreaterThan(-.1f),"Actor cannot fall through level");
                    Trace("walk");yield return null;
                }
            driver.Move=Vector2.zero;yield return Wait(()=>Host.Arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Movement release");
            Assert.That(Vector3.ProjectOnPlane(Host.Actor.transform.position-destination,Vector3.up).magnitude,Is.LessThan(.9f),"Actual motor arrival");
        }
        bool RouteClear(Vector3[] corners)
        {
            lastRouteBlock="none";
            for(int i=1;i<corners.Length;i++)
            {
                var delta=Vector3.ProjectOnPlane(corners[i]-corners[i-1],Vector3.up);if(delta.magnitude<.01f)continue;
                var hits=Physics.CapsuleCastAll(corners[i-1]+Vector3.up*.45f,corners[i-1]+Vector3.up*1.35f,Host.Arena.Player.Settings.Radius-.02f,delta.normalized,delta.magnitude,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
                foreach(var hit in hits)if(!Edrath.Weapons.WeaponCollisionQueries.IsOwner(hit.collider,Host.Actor.gameObject)&&Edrath.Weapons.WeaponCollisionQueries.Receiver(hit.collider)==null)
                {
                    // Sculpted ground is support, not a flat-world wall. Tall props and
                    // every other solid retain the original strict readiness check.
                    var ground=Object.FindAnyObjectByType<GroveGroundPresentation>();
                    if(ground!=null&&hit.collider==ground.TerrainCollider&&hit.normal.y>=Mathf.Cos(Host.Arena.Player.Settings.SlopeLimit*Mathf.Deg2Rad))continue;
                    if(ground!=null&&hit.collider==ground.LowRootCollider&&ground.TerrainCollider.Raycast(new Ray(hit.point+Vector3.up*2,Vector3.down),out var support,4)&&hit.point.y-support.point.y<=Host.Arena.Player.Settings.StepHeight+.02f)continue;
                    lastRouteBlock=hit.collider.name+" parent="+hit.collider.transform.parent?.name+" bounds="+hit.collider.bounds+" point="+hit.point+" segment="+corners[i-1]+" -> "+corners[i];return false;
                }
            }
            return true;
        }
        IEnumerator Shot(string name)
        {
            name=(++shotNumber).ToString("D2")+"-"+name;
            Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        IEnumerator Fight(int index,bool requireIllusions=false)
        {
            yield return Wait(()=>Host.Arena.State==ArenaState.Fighting&&Host.Arena.WaveIndex==index,"Automatic encounter "+index);
            float until=Time.realtimeSinceStartup+180,nextAttack=0,nextTrace=0,angle=0;int observedPatterns=0;bool capturedIllusions=false;
            while(Host.Arena.State==ArenaState.Fighting)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Real fight timed out");Assert.That(Host.Arena.PlayerVitals.Alive,Is.True,"Player survives real AI");
                var target=Host.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-Host.Actor.transform.position).sqrMagnitude).FirstOrDefault();
                if(target==null){yield return null;continue;}
                var pattern=target.GetComponent<ViudaIllusionPattern>();if(pattern!=null)observedPatterns=Math.Max(observedPatterns,pattern.CompletedPatterns);
                Vector3 aim=Vector3.ProjectOnPlane(target.transform.position-Host.Actor.transform.position,Vector3.up);driver.Aim=aim.normalized;
                angle+=Time.deltaTime*.22f;var centre=index==0?new Vector3(0,0,28):index==1?new Vector3(24,0,61):new Vector3(16,0,130);
                // Enter the actual pattern range before kiting at a distance.
                float orbit=index==2&&observedPatterns==0?3.8f:6.5f;
                var goal=centre+new Vector3(Mathf.Sin(angle)*orbit,0,-Mathf.Cos(angle)*orbit);
                var move=Vector3.ProjectOnPlane(goal-Host.Actor.transform.position,Vector3.up);driver.Move=move.magnitude>.5f?new Vector2(move.x,move.z).normalized:Vector2.zero;
                if(aim.magnitude>(index==2&&observedPatterns==0?4.25f:11f))driver.Move=new Vector2(aim.x,aim.z).normalized;
                if(Time.time>=nextAttack&&aim.magnitude<13&&(!requireIllusions||observedPatterns>0)){driver.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                if(requireIllusions&&pattern!=null&&pattern.ActiveCopies>0&&!capturedIllusions)
                {
                    capturedIllusions=true;
                    foreach(var copy in Object.FindObjectsByType<SpriteRenderer>().Where(r=>r.name.StartsWith("ViudaVisualIllusion")))
                    {Assert.That(copy.GetComponentsInChildren<Collider>().Length,Is.Zero);Assert.That(copy.GetComponent<EnemyActor>(),Is.Null);}
                    yield return Shot("live-viuda-illusions");
                }
                if(Time.time>=nextTrace){nextTrace=Time.time+.3f;Trace("fight-"+index);}
                yield return null;
            }
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;
            yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Combat recovery");yield return null;
            Assert.That(C.Completed,Is.EqualTo(index+1));Assert.That(Host.Arena.PlayerVitals.Alive,Is.True);
            if(requireIllusions){Assert.That(observedPatterns,Is.GreaterThan(0),"Viuda visual copies must execute on the real attack clock");Assert.That(capturedIllusions,Is.True,"Capture actual copies before guardian death");}
            yield return Shot("fight-"+index+"-victory");
        }
        IEnumerator Hint(int crossing,int route,bool follow,bool expected)
        {
            yield return Walk(C.TotemPositions[crossing*2+route]+Vector3.back*1.3f);
            int before=C.Facts.Regional.mechanismProgress[1];
            Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.DialogueOpen,Is.True);Assert.That(C.CurrentWhisper,Is.Not.Null);
            Assert.That(C.Facts.Regional.mechanismProgress[1],Is.EqualTo(before),"Hearing never chooses a route");
            Canvas.ForceUpdateCanvases();
            var clue=Object.FindObjectsByType<UnityEngine.UI.Text>().Single(t=>t.text.StartsWith("SUSURRO · CRUCE"));
            Assert.That(clue.preferredHeight,Is.LessThanOrEqualTo(clue.rectTransform.rect.height+.1f),"Entire visual alternative must fit");
            yield return Shot("clue-"+crossing+"-"+route);
            if(follow)Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="FollowWhisper").onClick.Invoke();else Host.Panel.Close();
            Assert.That(C.DialogueOpen,Is.False);Assert.That(Object.FindAnyObjectByType<GroveWhisperPlayback>().IsPlaying,Is.False);
            Assert.That(C.Facts.Regional.mechanismProgress[1],Is.EqualTo(before+(follow&&expected?1:0)));
        }
        [UnityTest,Timeout(420000)]public IEnumerator GroveRealCombatWhispersHiddenPathsSecretSaveAndReturn()
        {
            Assert.That(C.LocalDungeonIndex,Is.EqualTo(1));C.AutomaticEncounters=true;
            yield return Walk(new Vector3(0,0,19));yield return Fight(0);
            yield return Hint(0,0,false,false);yield return Hint(0,0,true,false);yield return Hint(0,1,true,true);
            yield return Walk(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);
            Assert.That(world.LoadSaved(),Is.True);Assert.That(C.Facts.Regional.mechanismProgress[1],Is.EqualTo(1));Assert.That(C.Completed,Is.EqualTo(1));
            yield return Walk(new Vector3(24,0,54));yield return Fight(1);
            yield return Hint(1,1,true,false);yield return Hint(1,0,true,true);
            yield return Hint(2,0,true,false);yield return Hint(2,1,true,true);
            Assert.That(Object.FindObjectsByType<GroveHiddenPath>().All(p=>p.GetComponent<Renderer>().enabled),Is.True);
            yield return Walk(new Vector3(-8,0,90.7f));Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.InteractSpecial(),Is.False,"Secret reward once");
            yield return Walk(world.RestPoints[1].transform.position);Assert.That(world.TryRest(world.RestPoints[1],out error),Is.True,error);
            yield return Walk(new Vector3(16,0,117));yield return Fight(2,true);
            Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(1));Assert.That(C.Facts.coreClaimed,Is.False);Assert.That(C.Facts.NivoriaUnlocked,Is.False);
            Assert.That(Object.FindObjectsByType<Transform>().Any(t=>t.name.StartsWith("ViudaVisualIllusion")),Is.False,"Illusions clear on guardian death");
            yield return Walk(world.RestPoints[1].transform.position);Assert.That(world.TryRest(world.RestPoints[1],out error),Is.True,error);
            Assert.That(Host.Saves.Load().Data.exploration.completedDungeons,Does.Contain("veldrath.dungeon.2"));
            yield return Walk(C.PortalPosition+Vector3.forward*1.2f);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(1));Assert.That(Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            yield return Shot("return-to-cumulative-world");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;
            if(root!=null)File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{entries=samples},true));
            Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            Bootstrap.TestPersistenceRoot=priorSaveRoot;AppearanceProfileStore.TestRoot=priorAppearanceRoot;
        }
        [Serializable]sealed class Timeline{public List<Sample> entries;}
        [Serializable]sealed class WalkTrace{public Vector3 start,destination;public Vector3[] corners;}
    }
}
