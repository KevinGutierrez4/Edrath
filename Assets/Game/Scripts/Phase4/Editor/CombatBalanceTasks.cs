using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Edrath.Enemies.Editor
{
    [InitializeOnLoad] public static class CombatBalanceTasks
    {
        const string Key="Edrath.CombatBalance.Run",Output="Docs/Phase4/Evidence/CombatBalance";
        static string OutputFor(string id)=>id.StartsWith("phase4-coordination")?"Docs/Phase4/Evidence/AdvancedCoordination":Output;
        static readonly TestRunnerApi Api;
        static CombatBalanceTasks(){Api=ScriptableObject.CreateInstance<TestRunnerApi>();Api.hideFlags=HideFlags.HideAndDontSave;Api.RegisterCallbacks(new Callbacks());EditorApplication.update+=KeepScriptedFocus;if(Environment.GetCommandLineArgs().Contains("-edrath-balance-tests"))EditorApplication.delayCall+=FocusGameView;}
        static void FocusGameView(){if(!Application.isBatchMode)EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();}
        static void KeepScriptedFocus()
        {
            if(!EditorApplication.isPlaying||(SessionState.GetString(Key,"").Length==0&&!Environment.GetCommandLineArgs().Contains("-edrath-balance-tests")))return;
            FocusGameView();
            var arena=UnityEngine.Object.FindAnyObjectByType<ArenaDirector>();var control=arena!=null?arena.Binding?.OrbitControl:null;
            // Tests exercise virtual input and explicit pause. OS focus is outside this suite's scope.
            if(control!=null&&!control.HasApplicationFocus){control.ApplyApplicationFocus(true);control.ResumeWorld();}
        }
        public static void Configure()
        {
            const string path="Assets/Game/Resources/CombatBalanceP0.asset";
            if(EditorApplication.isPlayingOrWillChangePlaymode||File.Exists(path))throw new InvalidOperationException("Fresh balance setup in stopped Editor required.");
            Directory.CreateDirectory(Output);
            var profiles=AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase4Demo"}).Select(g=>AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(p=>p.Role).ToArray();
            if(profiles.Length!=8)throw new InvalidOperationException("Eight existing profiles required.");
            foreach(var p in profiles)
            {
                File.WriteAllText(Output+"/before-"+p.Role+".json",JsonUtility.ToJson(p,true));
                File.WriteAllText(Output+"/before-"+p.Role+"-vitals.json",JsonUtility.ToJson(p.Vitals,true));
                switch(p.Role)
                {
                    case EnemyRole.Armored:p.MagicArmorMultiplier=.65f;p.RecoveryArmorMultiplier=1;p.PreciseRecoveryMultiplier=1.25f;break;
                    case EnemyRole.Ranged:p.Vitals.MaximumHealth=55;break;
                    case EnemyRole.Afflicter:p.Vitals.MaximumHealth=55;p.Attacks[0].Damage=6;break;
                    case EnemyRole.Support:
                        p.Vitals.MaximumHealth=50;var heal=p.Attacks.Single(a=>a.Delivery==EnemyDelivery.HealAllies);heal.Damage=10;heal.Range=5;heal.Cooldown=4;
                        p.Attacks.Single(a=>a.Delivery==EnemyDelivery.Projectile).Damage=5;break;
                    case EnemyRole.Flying:p.Vitals.MaximumHealth=55;break;
                    case EnemyRole.Elite:
                        p.Vitals.MaximumHealth=135;p.MaximumDefense=25;p.MagicArmorMultiplier=.7f;p.RecoveryArmorMultiplier=1;p.PreciseRecoveryMultiplier=1.25f;
                        p.Attacks[0].Recovery=.55f;p.Attacks[0].Cooldown=.25f;break;
                    case EnemyRole.Boss:
                        p.MagicArmorMultiplier=.6f;p.RecoveryArmorMultiplier=1;p.PreciseRecoveryMultiplier=1.25f;p.PhaseChangeSeconds=1.4f;
                        var crown=p.Attacks.Single(a=>a.MinimumPhase==2);crown.Damage=10;crown.Recovery=2;break;
                }
                p.Validate();EditorUtility.SetDirty(p);EditorUtility.SetDirty(p.Vitals);
            }
            var settings=ScriptableObject.CreateInstance<CombatBalanceSettings>();settings.Validate();AssetDatabase.CreateAsset(settings,path);AssetDatabase.SaveAssets();
            foreach(var p in profiles){File.WriteAllText(Output+"/after-"+p.Role+".json",JsonUtility.ToJson(p,true));File.WriteAllText(Output+"/after-"+p.Role+"-vitals.json",JsonUtility.ToJson(p.Vitals,true));}
            Debug.Log("[COMBAT-BALANCE] Persisted encounter pacing and existing profile changes. No weapons, scene or AI routes rewritten.");
        }
        public static void Tests(string mode,string id)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before starting a balance test run.");
            if(SessionState.GetString(Key,"").Length>0)throw new InvalidOperationException("Balance tests already active.");
            string output=OutputFor(id);Directory.CreateDirectory(output);if(File.Exists(output+"/"+id+".xml"))throw new IOException("Fresh run id required.");SessionState.SetString(Key,id);
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            bool edit=mode=="edit";
            Api.Execute(new ExecutionSettings(new Filter{testMode=edit?TestMode.EditMode:TestMode.PlayMode,
                groupNames=mode=="coordination"?new[]{"^Edrath.Enemies.Tests.EnemyCoordinationJourneyTests"}:mode=="focused"?new[]{"^Edrath.Enemies.Tests.CombatBalanceJourneyTests"}:edit?new[]{"^Edrath.Enemies.Tests."}:new[]{"^Edrath.Enemies.Tests.","^Edrath.Tests.WeaponCollisionJourneyTests","^Edrath.Tests.WeaponInputJourneyTests","^Edrath.Tests.PhaseOneJourneyTests"}}));
        }
        sealed class Callbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor t){} public void TestStarted(ITestAdaptor t){} public void TestFinished(ITestResultAdaptor r){}
            public void RunFinished(ITestResultAdaptor result){string id=SessionState.GetString(Key,"");if(id.Length==0)return;TestRunnerApi.SaveResultToFile(result,Path.GetFullPath(OutputFor(id)+"/"+id+".xml"));SessionState.EraseString(Key);Debug.Log("[COMBAT-BALANCE] "+id+" passed="+result.PassCount+" failed="+result.FailCount);}
        }
    }
}
