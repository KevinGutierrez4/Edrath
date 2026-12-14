using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Nivoria
{
    // Opt-in acceptance fixture only. Ordinary campaigns never install this driver or earn fixture access.
    public sealed partial class NivoriaNativeVerification:MonoBehaviour
    {
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Result{public string utc,error;public bool completed;public int passed,failed,runtimeErrors;public List<Check> checks=new List<Check>();}
        string folder;readonly Result result=new Result();VeldrathWorldDirector world;NivoriaFrontier frontier;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-nivoria-verify");if(i<0)return;
            if(i+1>=args.Length)throw new ArgumentException("Native evidence path required");string folder=Path.GetFullPath(args[i+1]);if(Directory.Exists(folder))throw new IOException("Preserve prior native evidence");Directory.CreateDirectory(folder);
            Bootstrap.PersistenceRootOverride=Path.Combine(folder,"isolated-campaign");var go=new GameObject("NivoriaNativeVerification");DontDestroyOnLoad(go);go.AddComponent<NivoriaNativeVerification>().folder=folder;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;result.utc=DateTime.UtcNow.ToString("O");Application.logMessageReceived+=Log;var stack=new Stack<IEnumerator>();stack.Push(Journey());
            while(stack.Count>0){object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}
            result.completed=result.error==null;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(folder,"result.json"),JsonUtility.ToJson(result,true));
#if !UNITY_EDITOR
            Application.Quit(result.completed&&result.failed==0&&result.runtimeErrors==0?0:1);
#endif
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)result.runtimeErrors++;}
        void CheckThat(bool passed,string name){result.checks.Add(new Check{passed=passed,name=name});if(passed)result.passed++;else{result.failed++;throw new InvalidOperationException(name);}}
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+300;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        IEnumerator Ready()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Nivoria campaign services");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);
        }
        IEnumerator Walk(Vector3 point)
        {
            var actor=world.Host.Arena.Player;if(frontier.InGallery||frontier.CurrentRegionalDungeon>0&&!frontier.InPermafrostAscent){yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),point);yield break;}int steps=0;while(Vector3.ProjectOnPlane(actor.transform.position-point,Vector3.up).magnitude>=.65f){if(steps++>1600)throw new InvalidOperationException("Motor route blocked: "+point);var delta=point-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1f/60);if(steps%10==0)yield return null;}
        }
        IEnumerator Capture(string name){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;var stage=world.Host.Arena.GetComponent<ArenaHud>().Canvas.transform.Find("Encounter/Stage").GetComponent<UnityEngine.UI.Text>();CheckThat(stage.preferredHeight<=stage.rectTransform.rect.height+1,"Regional HUD fits: "+name);NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,Path.Combine(folder,name+".png"));}
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");CheckThat(Bootstrap.Instance.BeginCampaign(),"Normal Boot campaign entry");yield return Ready();
            var actor=world.Host.Arena.Player;actor.Teleport(frontier.GatePosition,Quaternion.identity);CheckThat(world.Interact()&&!frontier.Inside,"New campaign cannot bypass earned Nivoria access");
            // Explicit integration fixture, not a balance playthrough or ordinary game unlock.
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;
            CheckThat(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}),"Isolated earned-core fixture");f.coreClaimed=true;f.Validate();CheckThat(f.NivoriaUnlocked,"Existing regional progression predicate");
            CheckThat(world.Interact()&&frontier.Inside,"Normal interaction enters connected Nivoria");yield return null;CheckThat(frontier.Wolf!=null&&frontier.Wolf.Mover.Ready,"Frost wolf uses baked navigation");
            frontier.ColdPerSecond=.03f;frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;CheckThat(frontier.CaptureState().wolfDefeated,"Enemy death updates regional progress");if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-profile-only")>=0){yield return ProfileFinish();yield break;}
            yield return Walk(frontier.Shelter+Vector3.left*3+Vector3.back);CheckThat(world.Interact(),"Supply crate interaction");var bag=world.Host.Actor.Session;CheckThat(bag.Count("armor.nivoria")==1&&bag.Count("potion.thermal")==3,"Coat and consumables reach real inventory");CheckThat(bag.EquipArmor("armor.nivoria"),"Equip regional protection through inventory");
            float equipped=frontier.ExposureRate;CheckThat(world.Host.Actor.Use.TryUse("potion.thermal"),"Prepare real thermal consumable");yield return Wait(()=>bag.Thermal&&world.Host.Actor.Use.Phase==InventoryUsePhase.Idle&&!actor.GetComponent<CharacterActions>().Busy,"Thermal recovery");CheckThat(frontier.ExposureRate<equipped&&bag.Count("potion.thermal")==2,"Consumed thermal protection changes exposure");yield return Capture("Shelter");
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){var combat=world.Host.Arena.PlayerCombat;combat.UnlockForTraining(kind);CheckThat(combat.TryEquip(kind),"Fixture equips "+kind);CheckThat(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Existing weapon fires in Nivoria: "+kind);yield return new WaitForSeconds(2);}
            for(int i=0;i<4;i++){actor.Teleport(NivoriaFrontier.RouteMarker(i)+Vector3.back*2,Quaternion.LookRotation(i==0||i==2?Vector3.left:Vector3.forward));yield return null;yield return Capture("Exterior-route-"+i);CheckThat(frontier.Prompt!=null,"Distinct exterior approach "+i);}
            actor.Teleport(NivoriaFrontier.RouteMarker(0),Quaternion.identity);CheckThat(world.Interact()&&frontier.InGallery,"Gallery entered by campaign interaction");yield return null;yield return Capture("Gallery-entry");
            for(int i=0;i<3;i++){
                actor.Teleport(NivoriaFrontier.DrainValve(i),Quaternion.identity);CheckThat(world.Interact(),"Open drainage "+i);actor.Teleport(NivoriaFrontier.IceSeal(i),Quaternion.identity);CheckThat(world.Interact()&&frontier.MeltingIndex==i,"Begin timed melting "+i);
                if(i==0){Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);CheckThat(frontier.CaptureState().meltedMask==0,"Pause freezes environmental puzzle");Time.timeScale=1;}
                yield return Wait(()=>frontier.MeltingIndex<0,"Melt completion");CheckThat(frontier.CaptureState().meltedMask==(1<<(i+1))-1&&frontier.CaptureState().water<.7f,"Deshielo opens safe passage "+i);}
            CheckThat(frontier.Captain!=null&&frontier.Captain.Mover.Ready,"Captain spawned on gallery navigation");var boss=frontier.Captain;CheckThat(boss.Definition.DirectionalArt.SourceId=="F10_Captain_original_20261204","Original captain art is integrated");
            actor.Teleport(boss.transform.position+Vector3.back*2.2f,Quaternion.identity);float health=world.Host.Arena.PlayerVitals.Health.Value;yield return Wait(()=>boss.Attack.Stage==EnemyAttackStage.Windup,"Captain preparation");yield return new WaitForSeconds(.15f);CheckThat(world.Host.Arena.PlayerVitals.Health.Value==health,"Captain telegraph precedes impact");yield return Capture("Captain-windup");
            boss.Vitals.ApplyInternalDamage(boss.Vitals.Profile.MaximumHealth*.55f,Time.time);yield return Wait(()=>boss.Brain.Phase==2,"Captain phase two");CheckThat(boss.Brain.Phase==2,"Captain phase transition");yield return Capture("Captain-phase-two");boss.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;CheckThat(frontier.CaptureState().captainDefeated&&boss.Attack.Stage==EnemyAttackStage.Idle,"Captain death cancels attack and records clearance");
            actor.Teleport(NivoriaFrontier.GalleryRewardPoint,Quaternion.identity);CheckThat(world.Interact()&&bag.HasClaimed("campaign:f10:gallery:captain"),"Captain reward reaches inventory");int count=bag.Count("material.region.2");CheckThat(world.Interact()&&bag.Count("material.region.2")==count,"Repeated reward cannot duplicate loot");
            actor.Teleport(NivoriaFrontier.GalleryHearth+Vector3.back*1.4f,Quaternion.identity);CheckThat(frontier.SaveShelter(),"Actual gallery rest saves shared campaign");CheckThat(world.Host.Saves.Load().Success,"Atomic save reads back");
            CheckThat(Bootstrap.Instance.Scenes.TryLoadMenu(),"Return to menu");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu loaded");CheckThat(Bootstrap.Instance.ContinueCampaign(),"Normal Continue");yield return Ready();yield return Wait(()=>frontier.InGallery&&Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.GalleryEntry)<1,"Restore gallery position");
            CheckThat(frontier.CaptureState().captainDefeated&&frontier.Captain==null&&world.Host.Actor.Session.Count("material.region.2")==count,"Continue preserves puzzle, dead boss and unique loot");
            actor=world.Host.Arena.Player;actor.Teleport(NivoriaFrontier.GalleryEntry,Quaternion.identity);CheckThat(world.Interact()&&!frontier.InGallery,"Gallery exit preserves continent");actor.Teleport(frontier.Arrival,Quaternion.identity);CheckThat(world.Interact()&&!frontier.Inside,"Veldrath round trip preserves cumulative campaign");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-regional-content")>=0)yield return RegionalJourney();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-finish")>=0)yield return FinishJourney();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-expeditions")>=0)yield return ExpeditionJourney();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-nivoria-play-review-profile")>=0)yield return ProfileFinish();
        }
    }
}
