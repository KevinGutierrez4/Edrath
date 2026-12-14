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
    public sealed class RegionalFirstLamentJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var result=Press;Press=InputCommand.None;return result;}
        }
        [Serializable]sealed class Sample{public float time,health;public string stage;public Vector3 position;public int cleared,walls;}
        readonly List<Sample> samples=new List<Sample>();
        int walkNumber;
        string lastRouteBlock;
        readonly Driver driver=new Driver();
        string root,priorSaveRoot,priorAppearanceRoot;Bootstrap boot;VeldrathWorldDirector world;
        InventoryDemoHost Host=>world.Host;CanonicalVeldrathDirector C=>world.Canonical;
        IEnumerator Wait(Func<bool> ready,string label,float timeout=40)
        {float until=Time.realtimeSinceStartup+timeout;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();walkNumber=0;lastRouteBlock=null;world=null;driver.Move=Vector2.zero;driver.Aim=Vector3.forward;driver.Press=InputCommand.None;
            priorSaveRoot=Bootstrap.TestPersistenceRoot;priorAppearanceRoot=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/FirstLamentPlay/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            // Entrance placement in the expanded exterior is not implemented yet. Explicit test setup uses the real campaign loader.
            var snapshot=Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=PhaseSevenScenes.LocalDungeonId(0);snapshot.restPointId=PhaseSevenScenes.LocalRestId(0);
            snapshot.referenceWorld=new ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};
            Assert.That(boot.TravelCampaign(snapshot),Is.True);yield return WorldReady(PhaseSevenScenes.FirstLament);
            File.WriteAllText(root+"/scope.txt","Editor PlayMode. Test setup enters first local dungeon through real campaign loader; exterior doorway pending. Real motor traversal and weapon/AI combat, scripted input; no direct damage, forced deaths or checkpoint victories. Not native build/human approval.");
        }
        IEnumerator WorldReady(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},"World "+path);
            C.AutomaticEncounters=false;Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);Host.Arena.Binding.OrbitControl.ResumeWorld();Host.Arena.Binding.OrbitControl.enabled=false;
            Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;driver.Press=InputCommand.None;yield return null;
        }
        void Trace(string stage)
        {
            var pattern=Host.Arena.Actors.Where(a=>a!=null).Select(a=>a.GetComponent<VigiaRootWallPattern>()).FirstOrDefault(p=>p!=null);
            samples.Add(new Sample{time=Time.time,health=Host.Arena.PlayerVitals.Health.Value,stage=stage,position=Host.Actor.transform.position,cleared=C.Completed,walls=pattern?.ActiveWalls??0});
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
                {lastRouteBlock=hit.collider.name+" parent="+hit.collider.transform.parent?.name+" bounds="+hit.collider.bounds+" point="+hit.point+" segment="+corners[i-1]+" -> "+corners[i];return false;}
            }
            return true;
        }
        [UnityTest]public IEnumerator InspectNavigationAfterSecretActivation()
        {
            File.WriteAllText(root+"/scope.txt","Navigation-only diagnostic fixture: the first encounter checkpoint and solved mechanism are injected solely to expose the secret's carved navigation. No combat completion or guardian verification is claimed.");
            Assert.That(Host.Arena.RestoreEncounterCheckpoint(1),Is.True);C.Facts.Regional.mechanismProgress[0]=3;
            yield return Wait(()=>Object.FindObjectsByType<Transform>().Any(t=>t.name=="FirstLamentSecret"),"Active secret");
            Host.Arena.Player.Teleport(new Vector3(-20,.04f,33.3f),Quaternion.identity);
            var chest=Object.FindObjectsByType<Transform>().First(t=>t.name=="FirstLamentSecret");var obstacle=chest.GetComponent<NavMeshObstacle>();
            var oldSize=obstacle.size;var oldCentre=obstacle.center;var navSettings=NavMesh.GetSettingsByID(0);
            File.WriteAllText(root+"/obstacle-control.txt","originalSize="+oldSize+" centre="+oldCentre+" carving="+obstacle.carving+" enabled="+obstacle.enabled+" stationary="+obstacle.carveOnlyStationary+" delay="+obstacle.carvingTimeToStationary+" navClimb="+navSettings.agentClimb+" motorStep="+Host.Arena.Player.Settings.StepHeight+" navHeight="+navSettings.agentHeight);
            yield return Wait(()=>!NavMesh.SamplePosition(new Vector3(-20,0,32),out var hit,.15f,NavMesh.AllAreas),"Chest carving reaches navigation");
            File.AppendAllText(root+"/obstacle-control.txt","\nauthoredCentreCarves=True");
            obstacle.center=new Vector3(-chest.position.x,oldCentre.y,-chest.position.z);
            yield return Wait(()=>NavMesh.SamplePosition(new Vector3(-20,0,32),out var hit,.15f,NavMesh.AllAreas),"Reproduced stale-bounds centre leaves chest navigable");
            File.AppendAllText(root+"/obstacle-control.txt","\nstaleBoundsCentreCarves=False");
            obstacle.center=oldCentre;
            yield return Wait(()=>!NavMesh.SamplePosition(new Vector3(-20,0,32),out var hit,.15f,NavMesh.AllAreas),"Authored centre carves again");
            var nav=new NavMeshPath();Assert.That(NavMesh.CalculatePath(Host.Actor.transform.position,world.RestPoints[0].transform.position,NavMesh.AllAreas,nav),Is.True);
            bool clear=RouteClear(nav.corners);
            File.WriteAllText(root+"/navigation-probe.json",JsonUtility.ToJson(new WalkTrace{start=Host.Actor.transform.position,destination=world.RestPoints[0].transform.position,corners=nav.corners},true));
            File.WriteAllText(root+"/navigation-probe-block.txt",lastRouteBlock);
            Assert.That(clear,Is.True,lastRouteBlock);
        }
        [UnityTest]public IEnumerator LastRestLoadsAcrossExteriorAndDungeonWithoutCreatingVictories()
        {
            File.WriteAllText(root+"/scope.txt","Cross-scene checkpoint regression. Real rest, return portal and disk load through campaign services. No encounter checkpoint or victories injected.");
            yield return Walk(world.RestPoints[0].transform.position);
            Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);
            var before=File.ReadAllBytes(boot.CampaignSaves.FilePath);
            yield return Walk(C.PortalPosition+Vector3.forward*1.2f);Assert.That(C.InteractSpecial(),Is.True);
            yield return WorldReady(PhaseSevenScenes.Reference);
            Assert.That(world.LoadSaved(),Is.True,"Reload last dungeon rest while currently in exterior");
            yield return WorldReady(PhaseSevenScenes.FirstLament);
            Assert.That(C.Completed,Is.Zero);Assert.That(C.Facts.PreviousDungeonsCompleted,Is.Zero);
            Assert.That(File.ReadAllBytes(boot.CampaignSaves.FilePath),Is.EqualTo(before),"Loading never writes checkpoint");
        }
        IEnumerator Shot(string name)
        {
            Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        IEnumerator Fight(int index,bool requireWalls=false)
        {
            yield return Wait(()=>Host.Arena.State==ArenaState.Fighting&&Host.Arena.WaveIndex==index,"Automatic encounter "+index);
            float until=Time.realtimeSinceStartup+180,nextAttack=0,nextTrace=0,angle=0;int observedPatterns=0;
            while(Host.Arena.State==ArenaState.Fighting)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Real fight timed out");Assert.That(Host.Arena.PlayerVitals.Alive,Is.True,"Player survives real AI");
                var target=Host.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-Host.Actor.transform.position).sqrMagnitude).FirstOrDefault();
                if(target==null){yield return null;continue;}
                var pattern=target.GetComponent<VigiaRootWallPattern>();if(pattern!=null)observedPatterns=Math.Max(observedPatterns,pattern.CompletedPatterns);
                Vector3 aim=Vector3.ProjectOnPlane(target.transform.position-Host.Actor.transform.position,Vector3.up);driver.Aim=aim.normalized;
                angle+=Time.deltaTime*.22f;var centre=index==0?new Vector3(0,0,28):index==1?new Vector3(0,0,60):new Vector3(0,0,96);
                // Enter the actual pattern range before kiting at a distance.
                float orbit=index==2&&observedPatterns==0?3.8f:6.5f;
                var goal=centre+new Vector3(Mathf.Sin(angle)*orbit,0,-Mathf.Cos(angle)*orbit);
                var move=Vector3.ProjectOnPlane(goal-Host.Actor.transform.position,Vector3.up);driver.Move=move.magnitude>.5f?new Vector2(move.x,move.z).normalized:Vector2.zero;
                if(aim.magnitude>(index==2&&observedPatterns==0?4.25f:11f))driver.Move=new Vector2(aim.x,aim.z).normalized;
                if(Time.time>=nextAttack&&aim.magnitude<13&&(!requireWalls||observedPatterns>0)){driver.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                if(Time.time>=nextTrace){nextTrace=Time.time+.3f;Trace("fight-"+index);}
                yield return null;
            }
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;
            yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Combat recovery");yield return null;
            Assert.That(C.Completed,Is.EqualTo(index+1));Assert.That(Host.Arena.PlayerVitals.Alive,Is.True);
            if(requireWalls)Assert.That(observedPatterns,Is.GreaterThan(0),"Vigia root walls must execute on the real attack clock");
            yield return Shot("fight-"+index+"-victory");
        }
        [UnityTest]public IEnumerator CompleteFirstLamentWithMotorPuzzleActualCombatSaveAndReturn()
        {
            Assert.That(Host.IsCampaign,Is.True);Assert.That(C.LocalDungeonIndex,Is.Zero);Assert.That(C.Facts.PreviousDungeonsCompleted,Is.Zero);
            Assert.That(Host.Arena.PlayerCombat.Equipped,Is.EqualTo(Edrath.Weapons.WeaponKind.Staff));
            C.AutomaticEncounters=true;
            yield return Walk(new Vector3(0,0,19));yield return Fight(0);
            yield return Walk(new Vector3(-9,0,24.7f));Assert.That(C.InteractSpecial(),Is.True);Assert.That(Host.Panel.IsOpen,Is.True);yield return Shot("mural-clue");Host.Panel.Close();
            foreach(int index in new[]{0,1,0,2,1})
            {
                yield return Walk(C.TotemPositions[index]+Vector3.back*1.3f);
                bool accepted=C.InteractSpecial();if(index==1&&C.Facts.Regional.mechanismProgress[0]==0)Assert.That(accepted,Is.False);
            }
            Assert.That(C.Facts.Regional.mechanismProgress[0],Is.EqualTo(3));
            yield return Walk(new Vector3(-20,0,33.3f));
            var secret=Object.FindObjectsByType<Transform>().First(t=>t.name=="FirstLamentSecret");
            var from=Host.Actor.transform.position+Vector3.up;var target=secret.position+Vector3.up+Vector3.ProjectOnPlane(Host.Actor.transform.position-secret.position,Vector3.up).normalized*.65f;
            bool blocked=Physics.Linecast(from,target,out var obstruction,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
            File.WriteAllText(root+"/secret-diagnostic.txt","actor="+Host.Actor.transform.position+" target="+secret.position+" label="+C.InteractionLabel()+" blocked="+blocked+" hit="+(blocked?obstruction.collider.name:"none"));
            Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.InteractSpecial(),Is.False,"Secret cannot duplicate");
            yield return Walk(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);Assert.That(world.LoadSaved(),Is.True);
            Assert.That(C.Facts.Regional.mechanismProgress[0],Is.EqualTo(3));Assert.That(C.Completed,Is.EqualTo(1));
            yield return Walk(new Vector3(0,0,53));yield return Fight(1);
            yield return Walk(world.RestPoints[1].transform.position);Assert.That(world.TryRest(world.RestPoints[1],out error),Is.True,error);
            yield return Walk(new Vector3(0,0,86));yield return Fight(2,true);
            Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(1));Assert.That(C.Facts.coreClaimed,Is.False);Assert.That(C.Facts.NivoriaUnlocked,Is.False);
            yield return Walk(world.RestPoints[1].transform.position);Assert.That(world.TryRest(world.RestPoints[1],out error),Is.True,error);
            Assert.That(Host.Saves.Load().Data.exploration.completedDungeons,Does.Contain("veldrath.dungeon.1"));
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
