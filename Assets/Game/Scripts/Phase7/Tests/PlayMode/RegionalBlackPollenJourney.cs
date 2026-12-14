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
    public sealed class RegionalBlackPollenJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var result=Press;Press=InputCommand.None;return result;}
        }
        [Serializable]sealed class Sample{public float time,health;public string stage;public Vector3 position;public int cleared,sectors;}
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
            root=Path.GetFullPath((System.Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??"Docs/Phase9/Evidence")+"/BlackPollenPlay/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            // Entrance placement in the expanded exterior is not implemented yet. Explicit test setup uses the real campaign loader.
            var snapshot=Host.CaptureSnapshot();snapshot.canonicalVeldrath.EnableRegionalCampaign();snapshot.sceneId=PhaseSevenScenes.LocalDungeonId(2);snapshot.restPointId=PhaseSevenScenes.LocalRestId(2);
            snapshot.referenceWorld=new ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=0};
            Assert.That(boot.TravelCampaign(snapshot),Is.True);yield return WorldReady(PhaseSevenScenes.BlackPollen);
            File.WriteAllText(root+"/scope.txt","Editor PlayMode. Test setup enters Catacombs through real campaign loader; exterior doorway pending. Real motor traversal and weapon/AI combat, scripted input; no direct damage, forced deaths or checkpoint victories. Not native build/human approval.");
        }
        IEnumerator WorldReady(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},"World "+path);
            C.AutomaticEncounters=false;Host.Arena.Binding.OrbitControl.UsePreviousMode(false);Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);Host.Arena.Binding.OrbitControl.ResumeWorld();Host.Arena.Binding.OrbitControl.enabled=false;
            Host.Arena.Player.BindInput(driver,null);driver.Move=Vector2.zero;driver.Press=InputCommand.None;yield return null;
        }
        void Trace(string stage)
        {
            var pattern=Host.Arena.Actors.Where(a=>a!=null).Select(a=>a.GetComponent<SepultureroSectorPattern>()).FirstOrDefault(p=>p!=null);
            samples.Add(new Sample{time=Time.time,health=Host.Arena.PlayerVitals.Health.Value,stage=stage,position=Host.Actor.transform.position,cleared=C.Completed,sectors=pattern?.ActiveSectors??0});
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
            float nextPhysicalTrace=Time.realtimeSinceStartup+2;
            foreach(var corner in path.corners.Skip(1))
                while(Vector3.ProjectOnPlane(Host.Actor.transform.position-corner,Vector3.up).sqrMagnitude>.25f)
                {
                    Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Motor traversal to "+destination+" actual "+Host.Actor.transform.position);
                    var delta=corner-Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                    Assert.That(Host.Actor.transform.position.y,Is.GreaterThan(-.1f),"Actor cannot fall through level");
                    if(Time.realtimeSinceStartup>=nextPhysicalTrace)
                    {
                        nextPhysicalTrace=Time.realtimeSinceStartup+2;var p=Host.Actor.transform.position;
                        File.AppendAllText(root+"/physical-route.txt","position="+p+" requested="+Host.Arena.Player.RequestedPlanarVelocity+" target="+corner+"\n"+string.Join("\n",Physics.OverlapSphere(p+Vector3.up*.8f,2).Select(c=>c.name+" parent="+c.transform.parent?.name+" trigger="+c.isTrigger+" bounds="+c.bounds))+"\n");
                    }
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
        IEnumerator Shot(string name)
        {
            name=(++shotNumber).ToString("D2")+"-"+name;
            Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();
            var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);
            VeldrathCapture.Render(Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        IEnumerator Fight(int index,bool requireSectors=false)
        {
            yield return Wait(()=>Host.Arena.State==ArenaState.Fighting&&Host.Arena.WaveIndex==index,"Automatic encounter "+index);
            float until=Time.realtimeSinceStartup+180,nextAttack=0,nextTrace=0,angle=0;int observedPatterns=0;bool capturedSectors=false;
            while(Host.Arena.State==ArenaState.Fighting)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Real fight timed out");Assert.That(Host.Arena.PlayerVitals.Alive,Is.True,"Player survives real AI");
                var target=Host.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>(a.transform.position-Host.Actor.transform.position).sqrMagnitude).FirstOrDefault();
                if(target==null){yield return null;continue;}
                var pattern=target.GetComponent<SepultureroSectorPattern>();if(pattern!=null)observedPatterns=Math.Max(observedPatterns,pattern.CompletedPatterns);
                Vector3 aim=Vector3.ProjectOnPlane(target.transform.position-Host.Actor.transform.position,Vector3.up);driver.Aim=aim.normalized;
                angle+=Time.deltaTime*.22f;var centre=index==0?new Vector3(0,0,28):index==1?new Vector3(0,0,60):new Vector3(0,0,124);
                // Enter the actual pattern range before kiting at a distance.
                float orbit=index==2&&observedPatterns==0?3.8f:6.5f;
                var goal=centre+new Vector3(Mathf.Sin(angle)*orbit,0,-Mathf.Cos(angle)*orbit);
                var move=Vector3.ProjectOnPlane(goal-Host.Actor.transform.position,Vector3.up);driver.Move=move.magnitude>.5f?new Vector2(move.x,move.z).normalized:Vector2.zero;
                if(aim.magnitude>(index==2&&observedPatterns==0?4.25f:11f))driver.Move=new Vector2(aim.x,aim.z).normalized;
                if(Time.time>=nextAttack&&aim.magnitude<13&&(!requireSectors||observedPatterns>0)){driver.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                if(requireSectors&&pattern!=null&&pattern.ActiveSectors>0&&!capturedSectors){capturedSectors=true;yield return Shot("live-infected-sectors");}
                if(Time.time>=nextTrace){nextTrace=Time.time+.3f;Trace("fight-"+index);}
                yield return null;
            }
            driver.Move=Vector2.zero;driver.Press=InputCommand.None;
            yield return Wait(()=>!Host.Arena.Player.GetComponent<CharacterActions>().Busy,"Combat recovery");yield return null;
            Assert.That(C.Completed,Is.EqualTo(index+1));Assert.That(Host.Arena.PlayerVitals.Alive,Is.True);
            if(requireSectors){Assert.That(observedPatterns,Is.GreaterThan(0),"Sepulturero sectors execute on real attack clock");Assert.That(capturedSectors,Is.True);}
            yield return Shot("fight-"+index+"-victory");
        }
        IEnumerator Valve(int index)
        {
            yield return Walk(C.TotemPositions[index]+Vector3.back*1.3f);Assert.That(C.InteractSpecial(),Is.True);
        }
        IEnumerator Rest(int index)
        {
            yield return Walk(world.RestPoints[index].transform.position);Assert.That(world.TryRest(world.RestPoints[index],out var error),Is.True,error);
        }
        [UnityTest]public IEnumerator RealPoisonPauseRefugeAndValveFixtureDoesNotClaimGuardianVictory()
        {
            File.WriteAllText(root+"/scope.txt","Exposure/mechanism fixture: actual poison, pause/refuge and valve adapters. Encounter checkpoint2 is injected only to unlock valves; no combat completion or guardian victory is claimed. Isolated fresh campaign.");
            var status=Host.Actor.GetComponent<CombatStatusReceiver>();float health=Host.Arena.PlayerVitals.Health.Value;
            Host.Arena.Player.Teleport(new Vector3(0,.04f,31),Quaternion.identity);Trace("exposure-enter");yield return Wait(()=>status.PoisonTicks>0,"Real poison tick",5);Trace("exposure-real-tick");
            Assert.That(Host.Arena.PlayerVitals.Health.Value,Is.LessThan(health));Assert.That(status.Poisoned,Is.True);
            float pausedHealth=Host.Arena.PlayerVitals.Health.Value;int pausedTicks=status.PoisonTicks;Time.timeScale=0;
            float until=Time.realtimeSinceStartup+1.2f;while(Time.realtimeSinceStartup<until)yield return null;
            Assert.That(Host.Arena.PlayerVitals.Health.Value,Is.EqualTo(pausedHealth));Assert.That(status.PoisonTicks,Is.EqualTo(pausedTicks));
            Trace("paused-no-catchup");
            Time.timeScale=1;Host.Arena.Player.Teleport(new Vector3(0,.04f,4),Quaternion.identity);yield return Wait(()=>!status.Poisoned,"Lingering poison ends in refuge",4);
            health=Host.Arena.PlayerVitals.Health.Value;float end=Time.time+1.5f;yield return Wait(()=>Time.time>=end,"Refuge sample",4);Assert.That(Host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health));Trace("refuge-no-new-exposure");
            Assert.That(Host.Arena.RestoreEncounterCheckpoint(2),Is.True);yield return null;
            foreach(int index in new[]{0,1,1,2}){Host.Arena.Player.Teleport(C.TotemPositions[index]+Vector3.back*1.3f+Vector3.up*.04f,Quaternion.identity);yield return null;Assert.That(C.InteractSpecial(),Is.True);}
            Assert.That(C.Facts.Regional.airflowMask,Is.EqualTo(5));Assert.That(C.Facts.Regional.airflowTouchedMask,Is.EqualTo(7));
            Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(3));Assert.That(C.Facts.PreviousDungeonsCompleted,Is.Zero);
            Assert.That(Object.FindObjectsByType<PollenExposureVolume>().All(z=>!z.Toxic),Is.True);
            Host.Arena.Player.Teleport(new Vector3(0,.04f,31),Quaternion.identity);end=Time.time+2;yield return Wait(()=>Time.time>=end,"Ventilated chamber sample",4);Assert.That(status.Poisoned,Is.False);
            Trace("ventilated-chamber-safe");
        }
        [UnityTest,Timeout(300000)]public IEnumerator CatacombsRealCombatAirflowSecretSaveAndReturn()
        {
            Assert.That(C.LocalDungeonIndex,Is.EqualTo(2));C.AutomaticEncounters=true;
            yield return Walk(new Vector3(0,0,19));yield return Fight(0);
            yield return Walk(new Vector3(-12,0,26.95f));yield return Wait(()=>C.InteractSpecial(),"Read the air duct mural",3);yield return Shot("airflow-guide");
            Canvas.ForceUpdateCanvases();var guide=Object.FindObjectsByType<UnityEngine.UI.Text>().Single(t=>t.text.StartsWith("CATACUMBAS DEL POLEN NEGRO\n\n"));
            Assert.That(guide.preferredHeight,Is.LessThanOrEqualTo(guide.rectTransform.rect.height+.1f),"Entire airflow guide must fit");Host.Panel.Close();
            yield return Valve(0);Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(1));yield return Rest(0);Assert.That(world.LoadSaved(),Is.True);
            Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(1));Assert.That(C.Completed,Is.EqualTo(1));
            yield return Walk(new Vector3(0,0,51));yield return Fight(1);
            yield return Valve(1);Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(1),"Wrong flow is recoverable");
            yield return Valve(1);Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(2));yield return Rest(0);
            yield return Valve(2);Assert.That(C.Facts.Regional.mechanismProgress[2],Is.EqualTo(3));
            yield return Walk(new Vector3(8,0,90.7f));Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.InteractSpecial(),Is.False);
            yield return Rest(1);yield return Walk(new Vector3(0,0,112));yield return Fight(2,true);
            Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(1));Assert.That(C.Facts.coreClaimed,Is.False);Assert.That(C.Facts.NivoriaUnlocked,Is.False);
            Assert.That(Object.FindObjectsByType<Transform>().Any(t=>t.name.StartsWith("InfectedArenaSector")),Is.False);
            yield return Rest(1);Assert.That(Host.Saves.Load().Data.exploration.completedDungeons,Does.Contain("veldrath.dungeon.3"));
            yield return Walk(C.PortalPosition+Vector3.forward*1.2f);Assert.That(C.InteractSpecial(),Is.True);yield return WorldReady(PhaseSevenScenes.Reference);
            Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(1));Assert.That(Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);yield return Shot("return-to-cumulative-world");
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
