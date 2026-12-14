using System;
using System.Collections;
using System.IO;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Enemies
{
    // Activated only by a fresh local audit invocation. Keeps normal game and saves intact.
    public sealed class Phase4FullAuditNativeJourney:MonoBehaviour
    {
        string output;float deadline;bool finished;CombatFxAcceptanceScenario combat;Phase4AuditScenario audit;
        const string Flag="-edrath-phase4-audit";
        [Serializable]class Result{public bool success;public string utc,error;public int checks,combatChecks,auditChecks;}
        static string Argument(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,Flag);return i>=0&&i+1<args.Length?Path.GetFullPath(args[i+1]):null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Isolate(){string path=Argument();if(path!=null)Bootstrap.PersistenceRootOverride=Path.Combine(path,"persistent");}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch()
        {
            string path=Argument();if(path==null)return;if(!Directory.Exists(path)||File.Exists(Path.Combine(path,"result.json")))throw new IOException("Existing fresh audit folder required.");
            var go=new GameObject("Phase4_FullAudit_OptIn");DontDestroyOnLoad(go);var run=go.AddComponent<Phase4FullAuditNativeJourney>();run.output=path;run.deadline=Time.realtimeSinceStartup+600;
            Application.runInBackground=true;Application.logMessageReceived+=run.Log;run.StartCoroutine(run.Run());
        }
        void Update()
        {
            if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Native full audit timeout");
            var arena=FindAnyObjectByType<ArenaDirector>();if(arena?.Binding?.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;
        }
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception)Finish(false,message+"\n"+trace);}
        void Finish(bool success,string error="")
        {
            if(finished)return;finished=true;Application.logMessageReceived-=Log;combat?.Save();audit?.Save();
            int c=combat?.Checks??0,a=audit?.Checks??0;File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(new Result{success=success,error=error,utc=DateTime.UtcNow.ToString("O"),combatChecks=c,auditChecks=a,checks=c+a},true));Application.Quit(success?0:2);
        }
        IEnumerator Run()
        {
            while(Bootstrap.Instance==null||Bootstrap.Instance.Scenes.IsLoading||Bootstrap.Instance.Scenes.CurrentContentPath!=PhaseOneScenes.MainMenu)yield return null;
            var boot=Bootstrap.Instance;string original=JsonUtility.ToJson(boot.WeaponState);
            if(!boot.BeginCombatDemo())throw new InvalidOperationException("Existing combat menu transition rejected");
            while(boot.Scenes.IsLoading||FindAnyObjectByType<CombatFxDirector>()==null)yield return null;yield return null;yield return null;
            var arena=FindAnyObjectByType<ArenaDirector>();if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            var fx=FindAnyObjectByType<CombatFxDirector>();combat=new CombatFxAcceptanceScenario(arena,fx,output,"Windows full Phase4 audit");
            yield return combat.Weapons();yield return combat.Reactions();yield return combat.EnemyAttacks();yield return combat.Lifecycle();yield return combat.Encounters();yield return combat.Performance();
            audit=new Phase4AuditScenario(arena,fx,output,"Windows batchmode development player, full live scene",combat.Capture);
            yield return audit.HudRewardsAndRepeatedRestart();yield return audit.DuePoisonPauseBoundary();yield return audit.LivePerformance();
            if(!boot.Scenes.TryLoadMenu())throw new InvalidOperationException("Existing menu transition rejected");while(boot.Scenes.IsLoading)yield return null;yield return null;yield return null;
            if(FindAnyObjectByType<CombatFxPool>()!=null||FindAnyObjectByType<ArenaHud>()!=null||JsonUtility.ToJson(boot.WeaponState)!=original)throw new InvalidOperationException("Combat resources or isolated arsenal leaked into menu");Finish(true);
        }
    }
}
