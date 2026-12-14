#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    [Explicit("Process-isolated difficulty measurements; real campaign actors, controlled encounters, no user saves")]
    public sealed class EnemyDifficultyJourney
    {
        [Serializable]sealed class Measurement
        {
            public string caseId,weapon;public int playerLevel,starts,executions,missedWindows,playerHits,enemiesAlive,maxCommitted,maxProjectilePreparations;
            public float seconds,playerDamage,enemyDamage,minimumWindup,minimumStartGap;public bool playerAlive;
        }
        sealed class Driver:IGameplayInputSource
        {
            public Vector3 Aim=Vector3.forward;public Vector2 Move;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var value=Press;Press=InputCommand.None;return value;}
        }
        string folder,oldSave,oldAppearance;VeldrathWorldDirector world;readonly Driver input=new Driver();readonly List<Measurement> results=new List<Measurement>();
        IEnumerator Wait(Func<bool> condition,string label){float end=Time.realtimeSinceStartup+180;while(!condition()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        IEnumerator ProjectileSafety(ArenaDirector arena,VeldrathEnemyCatalogue catalogue,Vector3 centre)
        {
            Assert.True(arena.RestoreEncounterCheckpoint(0));arena.PlayerVitals.RestoreAtRest();arena.Player.Teleport(centre+Vector3.up*.03f,Quaternion.identity);
            var spore=catalogue.Find("veldrath:espora-saltarina");var wolf=catalogue.Find("veldrath:lobo-corrupto");var entries=new List<EnemySpawn>();
            foreach(var at in new[]{centre+new Vector3(-2,0,2.5f),centre+new Vector3(2,0,2.5f),centre+new Vector3(0,0,-1.2f)}){Assert.True(NavMesh.SamplePosition(at,out var hit,1,NavMesh.AllAreas));var p=entries.Count<2?spore:wolf;entries.Add(new EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=hit.position,Yaw=180});}
            arena.Waves=new[]{new ArenaWave{Label="Projectile lane safety fixture",Enemies=entries.ToArray()}};Assert.True(arena.StartNextWave());var actors=arena.Actors.ToArray();foreach(var e in actors){e.Brain.enabled=false;e.Mover.Stop();}
            var first=actors[0].Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.Projectile||a.Delivery==EnemyDelivery.Radial);var second=actors[1].Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.Projectile||a.Delivery==EnemyDelivery.Radial);first.Windup=1.2f;second.Windup=1.2f;
            Assert.True(actors[0].Attack.TryBegin(first,arena.Player.transform.position));float until=Time.time+.81f;while(Time.time<until){foreach(var e in actors)e.Attack.Tick();yield return null;}
            Assert.That(actors[0].Attack.Stage,Is.EqualTo(EnemyAttackStage.Windup));Assert.False(actors[1].Attack.TryBegin(second,arena.Player.transform.position),"A second physical volley cannot queue behind the first windup");
            var bite=actors[2].Definition.Attacks.First(a=>a.Delivery==EnemyDelivery.Melee);Assert.True(actors[2].Attack.TryBegin(bite,arena.Player.transform.position),"A waiting projectile intent cannot starve a legal melee slot");
            Time.timeScale=0;Assert.False(arena.TryReserveAttack(actors[1],second,arena.Player.transform.position),"Pause closes reservations");Time.timeScale=1;
            actors[1].Vitals.Receive(new DamageHit(10000,arena.Player.gameObject,1,999991,kind:DamageKind.Physical));Assert.False(arena.TryReserveAttack(actors[1],second,arena.Player.transform.position),"Dead enemy cannot reserve");
            File.WriteAllText(folder+"/ProjectileSafety.json","{\"success\":true,\"pendingVolleyCap\":1,\"meleeNotStarved\":true,\"pauseDenied\":true,\"deadDenied\":true,\"privateWindupFixtureSeconds\":1.2}");Assert.True(arena.RestoreEncounterCheckpoint(0));yield return null;
        }
        [UnityTest,Timeout(480000)]public IEnumerator MeasureCampaignPressure()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_DIFFICULTY_OUTPUT");Assert.That(folder,Is.Not.Null.And.Not.Empty);Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=folder+"/Save";AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            try
            {
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
                yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());
                yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign");
                world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var host=world.Host;var arena=host.Arena;
                var orbit=arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;arena.Player.BindInput(input,null);
                yield return Wait(()=>!arena.Player.InputSuspended,"Campaign controls");
                Assert.That(world.InteractionMarker.GetComponentInChildren<UnityEngine.UI.Button>(true).navigation.mode,Is.EqualTo(UnityEngine.UI.Navigation.Mode.None));
                var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");Assert.NotNull(catalogue);catalogue.Validate();arena.Profiles=catalogue.Profiles;arena.RewardSink=(a,t)=>true;
                var inventory=host.Actor.Session.Capture();var weapons=arena.PlayerCombat.CaptureState(Time.time);
                var centre=world.Canonical.ExteriorContent.Zones[1].Centre;Assert.True(NavMesh.SamplePosition(centre,out var ground,3,NavMesh.AllAreas));centre=ground.position;
                bool verification=Environment.GetEnvironmentVariable("EDRATH_DIFFICULTY_VERIFY")=="1";
                if(verification)yield return ProjectileSafety(arena,catalogue,centre);
                var cases=verification?new[]{"wolf-passive","wolf-axe","bark-axe","beast-axe","spore-passive","pack-passive","pack-dodge","spores-passive","boss-pack-passive"}:new[]{"wolf-passive","wolf-axe","bark-axe","beast-axe","spore-passive","pack-passive"};
                foreach(var id in cases)
                {
                    input.Move=Vector2.zero;input.Press=InputCommand.None;Assert.True(arena.RestoreEncounterCheckpoint(0));host.Actor.Session.Restore(inventory);arena.PlayerCombat.RestoreState(weapons,Time.time);arena.PlayerVitals.RestoreAtRest();arena.Player.GetComponent<CombatStatusReceiver>()?.Clear();
                    var ids=id.StartsWith("wolf")?new[]{"veldrath:lobo-corrupto"}:id.StartsWith("bark")?new[]{"veldrath:guardian-corteza"}:id.StartsWith("beast")?new[]{"veldrath:bestia-savia"}:id.StartsWith("spore")?new[]{"veldrath:espora-saltarina"}:new[]{"veldrath:lobo-corrupto","veldrath:lobo-corrupto","veldrath:espora-saltarina"};
                    if(id=="spores-passive")ids=new[]{"veldrath:espora-saltarina","veldrath:espora-saltarina"};
                    if(id=="boss-pack-passive")
                    {
                        var boss=UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/Phase7Canonical/ciervo-mil-raices.asset");Assert.NotNull(boss);arena.Profiles=catalogue.Profiles.Concat(new[]{boss}).ToArray();ids=new[]{"veldrath:lobo-corrupto",boss.Id};
                    }
                    else arena.Profiles=catalogue.Profiles;
                    var spawns=new List<EnemySpawn>();
                    for(int i=0;i<ids.Length;i++)
                    {
                        var profile=arena.Profiles.First(p=>p.Id==ids[i]);var p=centre+new Vector3((i-(ids.Length-1)*.5f)*2,0,3);
                        Assert.True(NavMesh.SamplePosition(p,out var hit,2,NavMesh.AllAreas));spawns.Add(new EnemySpawn{DefinitionId=profile.Id,Role=profile.Role,Position=hit.position,Yaw=180});
                    }
                    arena.Waves=new[]{new ArenaWave{Label="Difficulty audit "+id,Enemies=spawns.ToArray()}};arena.Player.Teleport(centre+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();
                    arena.PlayerCombat.UnlockForTraining(WeaponKind.Axe);Assert.True(arena.PlayerCombat.TryEquip(WeaponKind.Axe));Assert.True(arena.StartNextWave());yield return null;
                    var actors=arena.Actors.ToArray();var row=new Measurement{caseId=id,weapon=id.EndsWith("axe")?"Axe basic, no defense":"No attacks or defense",playerLevel=host.Actor.Session.Level,minimumWindup=actors.Min(e=>e.Definition.Attacks.Min(a=>a.Windup))};
                    foreach(var e in actors)e.Attack.Executed+=a=>row.executions++;
                    float initialHealth=arena.PlayerVitals.Health.Value,initialEnemy=actors.Sum(e=>e.Vitals.Health.Value),began=Time.time,stop=Time.time+14,next=0;int beforeHits=arena.PlayerCombat.World.AcceptedHits;var starts=new HashSet<float>();
                    while(Time.time<stop&&arena.PlayerVitals.Alive&&arena.EnemiesAlive>0)
                    {
                        var target=actors.FirstOrDefault(e=>e!=null&&e.Vitals.Alive);if(target!=null)input.Aim=Vector3.ProjectOnPlane(target.transform.position-arena.Player.transform.position,Vector3.up).normalized;
                        if(id.EndsWith("axe")&&Time.time>=next){input.Press=InputCommand.AttackBasic;next=Time.time+.82f;}
                        if(id=="pack-dodge")
                        {
                            var goal=centre+Quaternion.Euler(0,(Time.time-began)*35,0)*Vector3.forward*4;var delta=Vector3.ProjectOnPlane(goal-arena.Player.transform.position,Vector3.up).normalized;input.Move=new Vector2(delta.x,delta.z);
                            if(Time.time>=next){input.Press=InputCommand.Dodge;next=Time.time+1.1f;}
                        }
                        int committed=actors.Count(e=>e.Vitals.Alive&&(e.Attack.Stage==EnemyAttackStage.Windup||e.Attack.Stage==EnemyAttackStage.Active)&&e.Attack.Current.Delivery!=EnemyDelivery.HealAllies);
                        row.maxCommitted=Mathf.Max(row.maxCommitted,committed);row.maxProjectilePreparations=Mathf.Max(row.maxProjectilePreparations,actors.Count(e=>e.Vitals.Alive&&e.Attack.Stage==EnemyAttackStage.Windup&&(e.Attack.Current.Delivery==EnemyDelivery.Projectile||e.Attack.Current.Delivery==EnemyDelivery.Radial)));
                        foreach(var e in actors)if(e.Attack.AttacksStarted>0)starts.Add(e.Attack.LastStartedAt);
                        yield return null;
                    }
                    input.Press=InputCommand.None;row.seconds=Time.time-began;row.playerDamage=initialHealth-arena.PlayerVitals.Health.Value;row.enemyDamage=initialEnemy-actors.Sum(e=>e.Vitals.Health.Value);row.playerAlive=arena.PlayerVitals.Alive;row.starts=actors.Sum(e=>e.Attack.AttacksStarted);row.missedWindows=actors.Sum(e=>e.Attack.MissedWindows);row.playerHits=arena.PlayerCombat.World.AcceptedHits-beforeHits;row.enemiesAlive=arena.EnemiesAlive;results.Add(row);
                    File.WriteAllText(folder+"/"+id+".json",JsonUtility.ToJson(row,true));Debug.Log("[DIFFICULTY] "+JsonUtility.ToJson(row));Assert.Greater(row.starts,0,"AI must actually attempt attacks "+id);
                    if(starts.Count>1){var sorted=starts.OrderBy(t=>t).ToArray();row.minimumStartGap=Enumerable.Range(1,sorted.Length-1).Min(i=>sorted[i]-sorted[i-1]);}
                    if(verification&&id.StartsWith("pack")){Assert.LessOrEqual(row.maxCommitted,2);Assert.That(row.minimumStartGap,Is.GreaterThanOrEqualTo(.74f));}
                    if(verification&&id=="pack-passive")Assert.That(row.maxCommitted,Is.EqualTo(2),"Pack pressure actually reaches two staggered commitments");
                    if(verification&&id=="spores-passive")Assert.LessOrEqual(row.maxProjectilePreparations,1,"One pending physical volley");
                    if(verification&&id=="boss-pack-passive")Assert.LessOrEqual(row.maxCommitted,1,"Boss keeps serial choreography");
                    if(verification&&id=="pack-dodge")Assert.True(row.playerAlive,"Movement and dodge remain a viable escape");
                    input.Move=Vector2.zero;
                    arena.RestoreEncounterCheckpoint(0);yield return null;
                }
                File.WriteAllText(folder+"/Measurements.json","["+string.Join(",",results.Select(r=>JsonUtility.ToJson(r)))+"]");
                Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");
            }
            finally{Time.timeScale=1;Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
        }
    }
}
#endif
