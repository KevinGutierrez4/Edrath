using System;
using System.Collections;
using System.IO;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Enemies
{
    public sealed class CombatFxNativeJourney:MonoBehaviour
    {
        string output;float deadline;bool finished;CombatFxAcceptanceScenario scenario;
        [Serializable]class Result{public bool success;public string utc,error;public int checks;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void IsolatePersistence()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-cfx-verify");if(i>=0&&i+1<args.Length)Bootstrap.PersistenceRootOverride=Path.Combine(Path.GetFullPath(args[i+1]),"persistent");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-cfx-verify");if(i<0||i+1>=args.Length)return;
            string directory=Path.GetFullPath(args[i+1]);if(!Directory.Exists(directory)||File.Exists(Path.Combine(directory,"result.json")))throw new IOException("Fresh existing native evidence directory required.");
            var go=new GameObject("CombatFX_NativeAcceptance");DontDestroyOnLoad(go);var run=go.AddComponent<CombatFxNativeJourney>();run.output=directory;run.deadline=Time.realtimeSinceStartup+300;Application.runInBackground=true;Application.logMessageReceived+=run.Log;SceneManager.sceneLoaded+=run.Loaded;run.StartCoroutine(run.Run());
        }
        void Loaded(Scene scene,LoadSceneMode mode){var arena=FindAnyObjectByType<ArenaDirector>();if(arena?.Binding?.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;}
        void Log(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception)Finish(false,message+"\n"+trace);}
        void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Native acceptance timeout");}
        void Finish(bool success,string error="")
        {
            if(finished)return;finished=true;Application.logMessageReceived-=Log;SceneManager.sceneLoaded-=Loaded;scenario?.Save();File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(new Result{success=success,utc=DateTime.UtcNow.ToString("O"),checks=scenario!=null?scenario.Checks:0,error=error},true));Application.Quit(success?0:2);
        }
        IEnumerator Run()
        {
            while(Bootstrap.Instance==null||Bootstrap.Instance.Scenes.IsLoading||Bootstrap.Instance.Scenes.CurrentContentPath!=PhaseOneScenes.MainMenu)yield return null;
            var boot=Bootstrap.Instance;string saved=JsonUtility.ToJson(boot.WeaponState);
            if(!boot.BeginCombatDemo())throw new InvalidOperationException("Combat demo start failed.");
            while(boot.Scenes.IsLoading||FindAnyObjectByType<CombatFxDirector>()==null)yield return null;yield return null;yield return null;
            var arena=FindAnyObjectByType<ArenaDirector>();if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;Time.timeScale=1;
            var fx=FindAnyObjectByType<CombatFxDirector>();scenario=new CombatFxAcceptanceScenario(arena,fx,output,"Windows native real scene");
            yield return scenario.Weapons();yield return scenario.Reactions();yield return scenario.EnemyAttacks();yield return scenario.Lifecycle();yield return scenario.Encounters();yield return scenario.Performance();
            if(!boot.Scenes.TryLoadMenu())throw new InvalidOperationException("Return to menu failed.");while(boot.Scenes.IsLoading)yield return null;yield return null;
            if(FindAnyObjectByType<CombatFxPool>()!=null||saved!=JsonUtility.ToJson(boot.WeaponState))throw new InvalidOperationException("Scene feedback or demo weapon state leaked into menu.");Finish(true);
        }
    }
}
