using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.Character;
using Edrath.Weapons;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Edrath.Enemies
{
    // Explicit audit only. Normal combat does not create or execute this scenario.
    public sealed class Phase4AuditScenario
    {
        [Serializable] public sealed class Check { public string name;public bool passed; }
        [Serializable] public sealed class Metric { public string name,unit,status;public double median,p95,max; }
        [Serializable] public sealed class Window { public string situation;public int repetition,samples,firstFrame,lastFrame,actors,attacks,fxPlayed,projectiles;public List<Metric> metrics=new List<Metric>(); }
        [Serializable] public sealed class Report { public string utc,mode,device,pipeline;public int width,height,vSync,targetRate;public List<Check> checks=new List<Check>();public List<Window> windows=new List<Window>();public List<string> counters=new List<string>(); }
        readonly ArenaDirector arena;readonly CombatFxDirector fx;readonly string folder;readonly Report report;readonly Action<string> capture;
        public int Checks=>report.checks.Count;
        public Phase4AuditScenario(ArenaDirector a,CombatFxDirector f,string output,string mode,Action<string> screenshot=null)
        {arena=a;fx=f;folder=output;capture=screenshot;Directory.CreateDirectory(folder);report=new Report{mode=mode,device=SystemInfo.graphicsDeviceName,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,width=Screen.width,height=Screen.height,vSync=QualitySettings.vSyncCount,targetRate=Application.targetFrameRate};}
        void CheckThat(bool value,string name){report.checks.Add(new Check{name=name,passed=value});Save();if(!value)throw new InvalidOperationException(name);}
        public void Save(){report.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(Path.Combine(folder,"audit-extra.json"),JsonUtility.ToJson(report,true));}
        static T Field<T>(object obj,string name)=>(T)obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
        static int Listeners(WeaponWorld world,string name)
        {var value=typeof(WeaponWorld).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(world) as MulticastDelegate;return value?.GetInvocationList().Length??0;}
        static int BarCount(ArenaHud hud)=>hud.Canvas.GetComponentsInChildren<RectTransform>(true).Count(r=>r.name.StartsWith("EnemyBar_",StringComparison.Ordinal));
        IEnumerator Wait(Func<bool> predicate,float seconds,string message)
        {float end=Time.realtimeSinceStartup+seconds;while(!predicate()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(message);yield return null;}}
        static IEnumerator Frames(){yield return null;yield return null;yield return null;}
        void Quiet(){foreach(var a in arena.Actors){a.Brain.enabled=false;a.Mover.Stop();a.Attack.Cancel();}}
        void Kill(EnemyActor a)=>a.Vitals.Receive(new DamageHit(99999,arena.Player.gameObject,1,point:a.Muzzle,defenseDamage:99999,kind:DamageKind.Magic));
        public IEnumerator HudRewardsAndRepeatedRestart()
        {
            CheckThat(arena.State!=ArenaState.Fighting&&arena.Restart(),"Audit begins through real restart transition");yield return Frames();
            arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);Physics.SyncTransforms();
            var hud=arena.GetComponent<ArenaHud>();CheckThat(hud!=null&&hud.Canvas!=null,"Exactly initialized combat HUD is present");
            CheckThat(Object.FindObjectsByType<ArenaHud>().Length==1,"One HUD component in the real scene");
            int listeners=Listeners(arena.HostileWorld,"Offered");
            for(int round=0;round<3;round++)
            {
                CheckThat(arena.StartNextWave(),"Restart cycle "+round+" begins real encounter");Quiet();yield return Frames();
                CheckThat(BarCount(hud)==2,"Two real common-enemy HUD bars created in cycle "+round);
                var target=arena.Actors.First();target.Vitals.Receive(new DamageHit(7,arena.Player.gameObject,1,point:target.Muzzle));yield return Frames();
                var bars=Field<System.Collections.IDictionary>(hud,"bars");var bar=bars[target];var fill=(Image)bar.GetType().GetField("Fill").GetValue(bar);
                CheckThat(Mathf.Abs(fill.rectTransform.anchorMax.x-target.Vitals.Health.Fraction)<.001f,"Enemy health fill reads actual health in cycle "+round);
                arena.Player.GetComponent<CharacterActions>().ResetActions();arena.PlayerVitals.Receive(new DamageHit(13,sourceTeam:2,point:arena.PlayerCombat.Muzzle));yield return Frames();
                CheckThat(Mathf.Abs(Field<Image>(hud,"life").rectTransform.anchorMax.x-arena.PlayerVitals.Health.Fraction)<.001f,"Player health fill follows accepted damage in cycle "+round);
                CheckThat(Field<Text>(hud,"resources").text.Contains(arena.PlayerVitals.Health.Value.ToString("0")),"HUD health label matches real resource in cycle "+round);
                foreach(var actor in arena.Actors.ToArray())Kill(actor);yield return Frames();
                CheckThat(arena.State==ArenaState.Intermission&&arena.Rewards.Coins==16,"Wave death and rewards are real and single in cycle "+round);
                CheckThat(Field<Text>(hud,"rewards").text.Contains("16"),"Reward HUD updates from session ledger in cycle "+round);
                foreach(var actor in arena.Actors.ToArray())Kill(actor);
                CheckThat(arena.Rewards.Coins==16,"Repeated corpse hit cannot duplicate reward in cycle "+round);
                CheckThat(arena.Restart(),"Completed encounter restarts through production API in cycle "+round);yield return Frames();
                CheckThat(BarCount(hud)==0&&bars.Count==0,"Restart releases retired HUD bars and references in cycle "+round);
                CheckThat(Listeners(arena.HostileWorld,"Offered")==listeners,"Enemy world subscription count returns to baseline in cycle "+round);
                CheckThat(arena.HostileWorld.ActiveShots==0&&arena.PlayerCombat.World.ActiveShots==0&&arena.PlayerCombat.World.ActiveTraps==0,"Restart clears hostile/player projectiles and traps in cycle "+round);
                CheckThat(fx.Pool.Active==0&&fx.Pool.LiveParticles==0,"Restart clears all pooled Cartoon FX in cycle "+round);
                CheckThat(arena.Rewards.Coins==0&&arena.EnemiesAlive==0,"Restart clears session rewards and actors in cycle "+round);
            }
            // Use production HUD actions for the complete four-wave and boss progression.
            for(int wave=0;wave<4;wave++)
            {
                var next=Field<Button>(hud,"next");CheckThat(next.interactable,"HUD next encounter enabled for sector "+wave);next.onClick.Invoke();yield return Frames();Quiet();
                CheckThat(arena.State==ArenaState.Fighting&&!next.interactable&&!Field<Button>(hud,"prepare").interactable,"HUD prevents encounter/resource reentry in combat "+wave);
                if(wave==3)
                {
                    var boss=arena.Actors.Single();CheckThat(Field<RectTransform>(hud,"bossPanel").gameObject.activeSelf,"Boss HUD replaces common enemy bar");
                    boss.Vitals.Receive(new DamageHit(boss.Vitals.Health.Maximum*.65f/boss.Definition.MagicMultiplier,arena.Player.gameObject,1,point:boss.Muzzle,defenseDamage:99999,kind:DamageKind.Magic));boss.Brain.Tick();yield return Frames();
                    CheckThat(boss.Brain.Phase==2&&Field<Text>(hud,"bossText").text.Contains("2 / 2"),"Boss phase label reads actual phase transition");
                    CheckThat(Mathf.Abs(Field<Image>(hud,"bossLife").rectTransform.anchorMax.x-boss.Vitals.Health.Fraction)<.001f,"Boss life HUD tracks actual resisted damage");
                }
                foreach(var actor in arena.Actors.ToArray())Kill(actor);yield return Frames();
            }
            CheckThat(arena.State==ArenaState.Victory&&arena.Rewards.Coins==128&&arena.Rewards.Basic==8&&arena.Rewards.Elite==1&&arena.Rewards.Boss==1,"Four HUD-started encounters deliver exact existing reward ledger");
            CheckThat(!Field<Button>(hud,"next").interactable&&Field<Button>(hud,"restart").interactable,"Victory HUD offers restart and no extra encounter");
            Field<Button>(hud,"restart").onClick.Invoke();yield return Frames();
            CheckThat(arena.State==ArenaState.Ready&&BarCount(hud)==0,"HUD restart button restores ready state without retired bars");
            foreach(var graphic in hud.Canvas.GetComponentsInChildren<Graphic>(true))
                if(graphic.GetComponentInParent<Button>()==null)CheckThat(!graphic.raycastTarget,"Decorative HUD graphic does not intercept combat: "+graphic.name);
            arena.PlayerVitals.Receive(new DamageHit(99999,sourceTeam:2));yield return Frames();
            CheckThat(arena.State==ArenaState.Defeated&&Field<Button>(hud,"restart").interactable&&!Field<Button>(hud,"prepare").interactable,"Death HUD permits restart and rejects preparation");
            Field<Button>(hud,"restart").onClick.Invoke();yield return Frames();CheckThat(arena.PlayerVitals.Alive&&arena.State==ArenaState.Ready,"Death restart restores protagonist through existing binding");
        }
        public IEnumerator DuePoisonPauseBoundary()
        {
            var status=arena.Player.GetComponent<CombatStatusReceiver>();arena.PlayerVitals.RestoreAtRest();
            status.ApplyPoison(null,2,3,2);
            typeof(CombatStatusReceiver).GetField("nextPoison",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(status,Time.time);
            int ticks=status.PoisonTicks;float health=arena.PlayerVitals.Health.Value;Time.timeScale=0;
            yield return new WaitForSecondsRealtime(.1f);
            CheckThat(status.PoisonTicks==ticks,"A due poison tick waits at the exact pause boundary");
            CheckThat(arena.PlayerVitals.Health.Value==health,"Poison never changes health while paused at due tick");Time.timeScale=1;
            yield return Wait(()=>status.PoisonTicks>ticks,2,"Due poison did not resume");
            CheckThat(status.PoisonTicks==ticks+1&&arena.PlayerVitals.Health.Value<health,"Resume delivers exactly one real pending poison tick");arena.PlayerVitals.RestoreAtRest();
        }
        public IEnumerator LivePerformance()
        {
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var names=new[]{"Main Thread","Render Thread","GC Allocated In Frame","Total Used Memory","Draw Calls Count","Triangles Count"};
            var available=handles.Select(ProfilerRecorderHandle.GetDescription).Where(d=>names.Contains(d.Name)).ToArray();
            foreach(var d in available)report.counters.Add(d.Category.Name+"/"+d.Name+"/"+d.UnitType);
            foreach(var name in names)if(!available.Any(d=>d.Name==name))report.counters.Add("unavailable/"+name);
            var recorders=new List<ProfilerRecorder>();foreach(var d in available)recorders.Add(ProfilerRecorder.StartNew(d.Category,d.Name,1));
            int originalRate=Application.targetFrameRate;Application.targetFrameRate=60;report.targetRate=60;
            try
            {
                for(int situation=0;situation<3;situation++)
                {
                    CheckThat(arena.Restart(),"Performance stage resets through arena API");yield return Frames();
                    int wave=situation==0?0:situation==1?1:3;
                    for(int i=0;i<=wave;i++)
                    {
                        CheckThat(arena.StartNextWave(),"Performance starts configured wave "+i);
                        if(i<wave){Quiet();foreach(var a in arena.Actors.ToArray())Kill(a);yield return Frames();}
                    }
                    arena.Player.GetComponent<CharacterActions>().ResetActions();arena.Player.BindInput(null,null);
                    arena.Player.Teleport(situation==1?new Vector3(0,.05f,-1):new Vector3(0,.05f,0),Quaternion.identity);Physics.SyncTransforms();
                    if(situation==2)
                    {var boss=arena.Actors.Single();boss.Vitals.Receive(new DamageHit(boss.Vitals.Health.Maximum*.65f/boss.Definition.MagicMultiplier,sourceTeam:1,defenseDamage:99999,kind:DamageKind.Magic));boss.Brain.Tick();CheckThat(boss.Brain.Phase==2,"Performance observes the actual second boss phase");}
                    for(int repetition=0;repetition<3;repetition++)
                    {
                        for(int warm=0;warm<30;warm++){if(!arena.PlayerVitals.Alive)throw new InvalidOperationException("Performance actor died");arena.PlayerVitals.Health.Restore(100);yield return null;}
                        var values=available.Select(_=>new List<double>()).ToArray();var dt=new List<double>();int starts=arena.Actors.Sum(a=>a.Attack.AttacksStarted),played=fx.Pool.Played,shots=arena.HostileWorld.Launched;
                        var window=new Window{situation=situation==0?"normal-armored":situation==1?"ranged-poison-support":"custodian-phase-two",repetition=repetition,samples=90,firstFrame=Time.frameCount,actors=arena.EnemiesAlive};
                        for(int sample=0;sample<90;sample++)
                        {
                            arena.PlayerVitals.Health.Restore(100);yield return null;dt.Add(Time.unscaledDeltaTime*1000);
                            for(int j=0;j<recorders.Count;j++)values[j].Add(recorders[j].Valid?recorders[j].LastValue:0);
                            CheckBounds();
                        }
                        window.lastFrame=Time.frameCount;window.attacks=arena.Actors.Sum(a=>a.Attack.AttacksStarted)-starts;window.fxPlayed=fx.Pool.Played-played;window.projectiles=arena.HostileWorld.Launched-shots;
                        window.metrics.Add(Summarize("frame interval","ms",dt,"available"));
                        for(int j=0;j<available.Length;j++)window.metrics.Add(Summarize(available[j].Name,available[j].UnitType.ToString(),values[j],!recorders[j].Valid?"unavailable":values[j].All(v=>v==0)?"zero-all":"available"));
                        report.windows.Add(window);Save();
                    }
                    CheckThat(arena.Actors.Any(a=>a.Attack.AttacksStarted>0),"Live AI actually started attacks during measured situation "+situation);
                    capture?.Invoke("live-"+situation);
                    Quiet();foreach(var a in arena.Actors.ToArray())Kill(a);yield return Frames();
                }
                CheckThat(report.windows.Count==9,"Nine live integration windows sampled with actual scene and AI");
                CheckThat(arena.Restart(),"Performance restores arena ready state");yield return Frames();
            }
            finally{Application.targetFrameRate=originalRate;foreach(var recorder in recorders)recorder.Dispose();Save();}
        }
        void CheckBounds(){if(fx.Pool.Active>12||fx.Pool.Reserved>256||fx.Pool.Created>40)throw new InvalidOperationException("Feedback budget exceeded in live scene");}
        static Metric Summarize(string name,string unit,List<double> values,string status){values.Sort();return new Metric{name=name,unit=unit,status=status,median=values[values.Count/2],p95=values[(int)Math.Ceiling(values.Count*.95)-1],max=values[values.Count-1]};}
    }
}
