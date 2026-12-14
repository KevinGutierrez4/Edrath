using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Edrath.Enemies.Editor
{
    [InitializeOnLoad] public static class AdvancedAttackTasks
    {
        private const string Key="Edrath.AdvancedAttacks.Run";
        private static readonly TestRunnerApi Api;
        static AdvancedAttackTasks()
        {
            Api=ScriptableObject.CreateInstance<TestRunnerApi>();Api.hideFlags=HideFlags.HideAndDontSave;
            Api.RegisterCallbacks(new Callbacks());
        }
        public static void Configure()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before configuring profiles.");
            var profiles=AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase4Demo"}).Select(g=>AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            if(profiles.Length!=8)throw new InvalidOperationException("Eight existing profiles required.");
            foreach(var p in profiles)
            {
                Func<string,float,float,EnemyAttackDefinition> melee=(label,damage,windup)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=1.9f,Windup=windup,Recovery=.85f,Cooldown=.6f};
                Func<string,EnemyAttackDefinition> shot=label=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.Projectile,Kind=Edrath.Character.DamageKind.Magic,Damage=8,Range=7,MinimumRange=2,Windup=1,Recovery=1,Cooldown=.9f,ProjectileSpeed=7,ProjectileRange=13,Telegraph=new Color(.75f,.55f,1)};
                switch(p.Role)
                {
                    case EnemyRole.Normal:p.Attacks=new[]{melee("Tajo anunciado",9,.7f)};break;
                    case EnemyRole.Armored:
                        var heavy=melee("Golpe pesado",18,1.1f);heavy.DefenseDamage=22;heavy.Recovery=1.5f;heavy.Cooldown=1;heavy.ArcDegrees=110;heavy.Telegraph=new Color(1,.4f,.15f);p.Attacks=new[]{heavy};break;
                    case EnemyRole.Ranged:p.Attacks=new[]{shot("Dardo anunciado"),melee("Golpe de separación",5,.6f)};p.PreferredDistance=4;break;
                    case EnemyRole.Afflicter:
                        var poison=shot("Dardo venenoso");poison.Affliction=EnemyAffliction.Poison;poison.Cooldown=1.8f;poison.Telegraph=new Color(.55f,.9f,.25f);p.Attacks=new[]{poison,melee("Defensa corta",4,.7f)};p.PreferredDistance=4.5f;break;
                    case EnemyRole.Support:
                        var heal=new EnemyAttackDefinition{Label="Restauración aliada",Delivery=EnemyDelivery.HealAllies,Damage=15,Range=7,Windup=1.2f,Recovery=1.4f,Cooldown=2.5f,Telegraph=new Color(.2f,.9f,.65f)};
                        p.Attacks=new[]{heal,shot("Dardo de apoyo"),melee("Defensa de apoyo",4,.8f)};p.PreferredDistance=5;break;
                    case EnemyRole.Flying:
                        var dive=melee("Picado y retirada",11,.85f);dive.Range=2.1f;dive.Recovery=1.1f;dive.Cooldown=1;p.Attacks=new[]{dive};break;
                    case EnemyRole.Elite:
                        var first=melee("Apertura del élite",10,.65f);first.Cooldown=.15f;first.Recovery=.4f;
                        var finish=melee("Remate del élite",15,.8f);finish.Recovery=1.2f;finish.Cooldown=.8f;finish.ArcDegrees=115;
                        var eliteShot=shot("Presión del élite");eliteShot.MinimumRange=3;eliteShot.ProjectileCount=2;p.Attacks=new[]{first,finish,eliteShot};break;
                    case EnemyRole.Boss:
                        var sweep=melee("Barrido del custodio",18,1.1f);sweep.Range=2.8f;sweep.ArcDegrees=140;sweep.ActiveSeconds=.25f;sweep.Recovery=1.4f;
                        var fan=shot("Dardos en abanico");fan.Range=9;fan.MinimumRange=3;fan.ProjectileCount=3;fan.Windup=1.25f;fan.MaximumPhase=1;
                        var crown=shot("Corona de ensayo");crown.Delivery=EnemyDelivery.Radial;crown.MinimumRange=3;crown.Range=9;crown.ProjectileCount=10;crown.MinimumPhase=2;crown.Windup=1.5f;crown.Recovery=1.6f;crown.Cooldown=1;crown.Damage=12;crown.ProjectileSpeed=6;crown.Telegraph=new Color(.9f,.35f,.85f);
                        // Keep one phase-two-only pattern for existing phase regression consumers.
                        sweep.Telegraph=new Color(1,.55f,.2f);p.Attacks=new[]{sweep,fan,crown};break;
                }
                p.Validate();EditorUtility.SetDirty(p);
            }
            AssetDatabase.SaveAssets();Debug.Log("[ADVANCED-ATTACKS] Eight existing profiles configured; scene/navigation/player untouched.");
        }
        public static void Tests(bool play,string id,bool focused=false)
        {
            if(SessionState.GetString(Key,"").Length>0)throw new InvalidOperationException("Attack test run already active.");
            string dir="Docs/Phase4/Evidence/AdvancedAttacks";Directory.CreateDirectory(dir);
            if(File.Exists(dir+"/"+id+".xml"))throw new IOException("Fresh test id required.");
            SessionState.SetString(Key,id);
            Api.Execute(new ExecutionSettings(new Filter{testMode=play?TestMode.PlayMode:TestMode.EditMode,
                groupNames=focused?new[]{"^Edrath.Enemies.Tests.EnemyAttackJourneyTests"}:play?new[]{"^Edrath.Enemies.Tests.","^Edrath.Tests.WeaponCollisionJourneyTests","^Edrath.Tests.WeaponInputJourneyTests","^Edrath.Tests.PhaseOneJourneyTests"}:new[]{"^Edrath.Enemies.Tests."}}));
        }
        private sealed class Callbacks:ICallbacks
        {
            public void RunStarted(ITestAdaptor test){} public void TestStarted(ITestAdaptor test){} public void TestFinished(ITestResultAdaptor result){}
            public void RunFinished(ITestResultAdaptor result)
            {
                string id=SessionState.GetString(Key,"");if(id.Length==0)return;
                TestRunnerApi.SaveResultToFile(result,Path.GetFullPath("Docs/Phase4/Evidence/AdvancedAttacks/"+id+".xml"));
                SessionState.EraseString(Key);Debug.Log("[ADVANCED-ATTACKS] "+id+" passed="+result.PassCount+" failed="+result.FailCount);
            }
        }
    }
}