using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Inventory;
using Edrath.Learning;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Inert during ordinary play. Disposable save root; no player save or preference changes.
    public sealed class VeldrathQuestPolishNative:MonoBehaviour
    {
        static string output;readonly List<string> checks=new List<string>(),errors=new List<string>();bool saveFixtureTeleport;
        [Serializable]sealed class SaveFixture{public string restId,scope;public Vector3 from,to;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Entry()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--veldrath-quest-polish-smoke");if(i<0||i+1>=args.Length)return;
            output=Path.GetFullPath(args[i+1]);if(Directory.Exists(output))throw new IOException("Preserve prior native evidence");Directory.CreateDirectory(output);
            Bootstrap.PersistenceRootOverride=Path.Combine(output,"Saves");Application.runInBackground=true;var go=new GameObject("Quest integration native verification");DontDestroyOnLoad(go);go.AddComponent<VeldrathQuestPolishNative>();
        }
        void Start(){Application.logMessageReceived+=ConsoleMessage;StartCoroutine(Guard(Verify()));}
        void ConsoleMessage(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message+"\n"+stack);}
        void OnDestroy(){Application.logMessageReceived-=ConsoleMessage;}
        IEnumerator Guard(IEnumerator task)
        {
            var stack=new Stack<IEnumerator>();stack.Push(task);
            while(stack.Count>0)
            {
                object current=null;bool next=false;Exception failure=null;try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}catch(Exception e){failure=e;}
                if(failure!=null){File.WriteAllText(output+"/Failure.txt",failure.ToString());Finish(false);yield break;}
                if(!next){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;
            }
            Finish(true);
        }
        void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);checks.Add(label);File.WriteAllLines(output+"/Checks.txt",checks);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=180)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        IEnumerator GameplayReady(VeldrathWorldDirector world,string label)
        {
            var orbit=world.Host.Arena.Binding.OrbitControl;
            // The real controller reacquires input over two frames after a modal.
            // Observe its readiness; do not force input, change camera mode or focus a window.
            yield return Wait(()=>orbit.WorldControlReady&&!world.Host.Arena.Player.InputSuspended&&Time.timeScale>0,label,10);
        }
        void Finish(bool success){File.WriteAllLines(output+"/ConsoleErrors.txt",errors);success&=errors.Count==0;File.WriteAllText(output+"/Result.json","{\"success\":"+(success?"true":"false")+",\"checks\":"+checks.Count+",\"saveFixtureTeleport\":"+(saveFixtureTeleport?"true":"false")+",\"scope\":\"Native startup, real campaign UI, save/Continue at an explicitly positioned real checkpoint, pause and motion banks. Not a physical route from spawn.\"}");Application.Quit(success?0:1);}
        void Capture(Camera camera,string name)
        {
            var canvases=FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();
            try{VeldrathCapture.Render(camera,output+"/"+name+".png",1440,900);}finally{foreach(var c in canvases)if(c!=null){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}}
        }
        IEnumerator Verify()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==Edrath.Core.PhaseOneScenes.MainMenu,"Native Boot/menu");Check(true,"Native Boot and normal menu");Check(Path.GetFullPath(Bootstrap.Instance.CampaignSaves.FilePath).StartsWith(Path.GetFullPath(output)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Native campaign uses isolated save folder");Check(Bootstrap.Instance.BeginCampaign(),"Existing cumulative campaign entry");
            VeldrathWorldDirector world=null;VeldrathQuestWorld quests=null;
            yield return Wait(()=>{world=FindAnyObjectByType<VeldrathWorldDirector>();quests=FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading&&PlayerLearningDirector.Current?.Binding!=null;},"Native cumulative campaign");
            var h=world.Host;h.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);h.Arena.Binding.OrbitControl.ResumeWorld();
            yield return GameplayReady(world,"Initial world control acquisition");
            Check(world.gameObject.scene.path==Edrath.Core.PhaseSevenScenes.Reference,"Main cumulative scene preserved");Check(quests.Catalogue.quests.Length==70,"All 70 quests included in player data");
            var tempo=Resources.Load<Edrath.Enemies.CombatBalanceSettings>("CombatBalanceP0");
            Check(tempo!=null&&Mathf.Approximately(tempo.PreparationMultiplier,.8f)&&Mathf.Approximately(tempo.ExecutionMultiplier,.85f)&&Mathf.Approximately(tempo.ProjectileSpeedMultiplier,1.15f),"Faster approved enemy attack tempo shipped");
            var motions=Resources.Load<VeldrathNpcMotionLibrary>("VeldrathQuests/NpcMotion_v002");Check(motions!=null&&motions.Idle.All(b=>b!=null&&b.Complete),"Nine complete NPC idle banks shipped");Check(motions.Walk[1].Complete&&motions.Walk[4].Complete,"Both rescue walk banks shipped");
            var q=quests.Catalogue.quests.First(x=>x.type=="Secundaria"&&x.requires.Length==0);Check(quests.Session.TrackVeldrathQuest(q),"Track available side quest without granting progress");string tracked=q.id;Check(!quests.Session.QuestAccepted(q.id),"Tracking does not accept a quest");
            Check(quests.OpenJournal(),"Native journal opens through actual campaign modal");yield return null;Check(Cursor.visible&&h.Arena.Player.InputSuspended,"Journal releases pointer and suspends gameplay");Capture(h.Arena.Binding.CameraRig.Output,"Journal");h.Panel.Close();yield return GameplayReady(world,"Journal control reacquisition");Check(!h.Arena.Player.InputSuspended,"Journal returns gameplay input");
            var guide=PlayerGuideView.Open();yield return null;Check(guide!=null&&Time.timeScale==0,"Integrated player guide pauses actual campaign");Capture(h.Arena.Binding.CameraRig.Output,"PlayerGuide");guide.Close();yield return GameplayReady(world,"Guide control reacquisition");Check(Time.timeScale>0,"Guide resumes campaign");
            var rest=world.RestPoints!=null?world.RestPoints.FirstOrDefault(p=>p!=null&&p.gameObject.scene==world.gameObject.scene):null;Check(rest!=null,"Existing real campaign checkpoint selected");
            var fixture=new SaveFixture{restId=rest.Id,from=h.Arena.Player.transform.position,to=rest.transform.position+Vector3.up*.035f,scope="Checkpoint save/Continue fixture only; teleport is not a traversal or spawn-near-rest assertion"};
            saveFixtureTeleport=true;File.WriteAllText(output+"/SaveFixture.json",JsonUtility.ToJson(fixture,true));h.Arena.Player.Teleport(fixture.to,Quaternion.identity);h.Arena.Binding.CameraRig.SnapToTarget();Physics.SyncTransforms();yield return null;yield return null;yield return GameplayReady(world,"Checkpoint fixture control");
            Check(world.NearestRest()==rest,"Fixture enters actual rest range and line of sight");Check(world.TryRest(rest,out var error),"Real checkpoint saves tracking: "+error);var saved=Bootstrap.Instance.CampaignSaves.Load();Check(saved.Success&&saved.Data.inventory.trackedVeldrathQuest==tracked,"Existing atomic save contains selected quest");int xp=quests.Session.Experience;
            Check(Bootstrap.Instance.Scenes.TryLoadMenu(),"Return through normal menu flow");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==Edrath.Core.PhaseOneScenes.MainMenu,"Menu");Check(Bootstrap.Instance.ContinueCampaign(),"Continue real saved campaign");
            yield return Wait(()=>{world=FindAnyObjectByType<VeldrathWorldDirector>();quests=FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Continue binding");var resumed=world.Host.Arena.Binding.OrbitControl;resumed.ApplyApplicationFocus(true);resumed.ResumeWorld();yield return GameplayReady(world,"Continued world control acquisition");Check(quests.TrackedQuestId==tracked,"Tracked side quest survives native cold scene recreation");Check(quests.Session.Experience==xp,"Continue duplicates no mission XP");Check(world.Canonical.AutomaticEncounters,"Production encounters remain automatic");Capture(world.Host.Arena.Binding.CameraRig.Output,"ContinuedCampaign");
        }
    }
}
