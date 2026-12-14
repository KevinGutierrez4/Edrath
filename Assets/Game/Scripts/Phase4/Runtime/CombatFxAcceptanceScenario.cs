using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Enemies
{
    // Opt-in driven acceptance, shared by PlayMode and the Windows executable. It never
    // runs during normal play and never writes definitions, scenes, saves or camera settings.
    public sealed class CombatFxAcceptanceScenario
    {
        [Serializable] public sealed class Check{public string name;public bool passed;}
        [Serializable] public sealed class Window{public string mode;public int requested,repetition,frames,peakParticles,peakInstances,dropped;public double medianMs,p95Ms,maxMs;}
        [Serializable] public sealed class Report{public string utc,mode;public List<Check> checks=new List<Check>();public List<Window> windows=new List<Window>();}
        readonly ArenaDirector arena;readonly CombatFxDirector fx;readonly string output;readonly Report report;
        readonly CharacterActions actions;ulong sequence=800000;
        public int Checks=>report.checks.Count;
        public CombatFxAcceptanceScenario(ArenaDirector a,CombatFxDirector f,string destination,string mode)
        {arena=a;fx=f;output=destination;report=new Report{mode=mode};actions=a.Player.GetComponent<CharacterActions>();Directory.CreateDirectory(output);}
        void CheckThat(bool condition,string name)
        {report.checks.Add(new Check{name=name,passed=condition});Save();if(!condition)throw new InvalidOperationException(name);UnityEngine.Debug.Log("[CFX-COMBAT] "+name);}
        public void Save(){report.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(Path.Combine(output,"checks.json"),JsonUtility.ToJson(report,true));}
        IEnumerator Wait(Func<bool> ready,float seconds,string message)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(message);yield return null;}}
        EnemyActor Spawn(EnemyRole role,Vector3? at=null)
        {var enemy=arena.Spawn(arena.Profiles.Single(p=>p.Role==role),at??new Vector3(0,0,-4.55f),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();return enemy;}
        void Retire(EnemyActor e){e.gameObject.SetActive(false);Object.Destroy(e.gameObject);}
        IEnumerator ResetPlayer()
        {
            arena.PlayerVitals.RestoreAtRest();arena.PlayerCombat.World.ClearTransients();arena.HostileWorld.ClearTransients();
            arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;arena.Player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);Physics.SyncTransforms();
            actions.CommandHandler(InputCommand.None,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None),Time.time);
            yield return Wait(()=>!actions.Busy,5,"Player recovery");
            float end=Time.realtimeSinceStartup+2;while(!arena.Player.Motor.Grounded){arena.Player.Step(Vector2.zero,.02f);if(Time.realtimeSinceStartup>end)throw new TimeoutException("Grounded actor required");yield return null;}
            yield return null;
        }
        public IEnumerator Weapons()
        {
            yield return ResetPlayer();
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            foreach(var move in new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special})
            {
                yield return ResetPlayer();
                Vector3 target=new Vector3(.9f,0,-4.9f);
                if(kind==WeaponKind.Bow&&move==WeaponMove.Special){float range=arena.PlayerCombat.Catalogue.RainDistance;target=new Vector3(.9f,0,-6+Mathf.Sqrt(range*range-.81f));}
                var enemy=Spawn(EnemyRole.Normal,target);yield return null;
                var direction=Vector3.ProjectOnPlane(enemy.transform.position-arena.Player.transform.position,Vector3.up).normalized;
                CheckThat(arena.Equip(kind),kind+" equip "+move);arena.PlayerCombat.Ammunition.Add(99);
                if(kind==WeaponKind.Rapier&&move==WeaponMove.Special)
                {
                    actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
                    arena.PlayerVitals.Receive(new DamageHit(1,enemy.gameObject,2,++sequence,Vector3.back,arena.PlayerCombat.Muzzle));
                    CheckThat(arena.PlayerCombat.CounterAvailable,"Rapier special unlocked by real parry");
                }
                fx.Clear();int releases=fx.ReleaseSignals,damage=fx.DamageSignals,effects=fx.DamageEffects;
                if(move==WeaponMove.Strong&&arena.PlayerCombat.Definition.ChargesStrong)
                {
                    CheckThat(arena.PlayerCombat.BeginCharge(direction,Time.time),kind+" begins real charge");
                    yield return new WaitForSeconds(arena.PlayerCombat.Definition.Strong.ChargeMinimum+.06f);
                    CheckThat(arena.PlayerCombat.ReleaseCharge(Time.time),kind+" releases charged attack");
                }
                else CheckThat(arena.PlayerCombat.TryUse(move,direction,Time.time),kind+" starts "+move+": "+arena.PlayerCombat.LastMessage);
                CheckThat(fx.ReleaseSignals==releases,kind+" "+move+" has no premature release effect");
                yield return Wait(()=>fx.ReleaseSignals>releases,5,kind+" release event");
                CheckThat(fx.ReleaseSignals==releases+1,kind+" "+move+" one release signal");
                yield return Wait(()=>enemy.Vitals.DamageEvents>0,5,kind+" "+move+" collision damage");
                CheckThat(fx.DamageSignals>damage,kind+" "+move+" accepted damage produces contact feedback");
                CheckThat(fx.DamageEffects>effects&&Vector3.Distance(fx.LastDamagePosition,enemy.Muzzle)<enemy.Definition.Height,kind+" "+move+" approved contact effect actually plays at the collision");
                CheckThat(enemy.Vitals.DamageEvents==1,kind+" "+move+" no duplicate damage across hurtboxes");
                yield return new WaitForSeconds(.08f);CheckThat(fx.Pool.LiveParticles>0,kind+" "+move+" has live particles after contact");CapturePair(kind+"-"+move);
                yield return Wait(()=>!arena.PlayerCombat.ActiveAttack,5,"Recovery "+kind);
                Retire(enemy);yield return null;
            }
        }
        public IEnumerator Reactions()
        {
            yield return ResetPlayer();var enemy=Spawn(EnemyRole.Armored);yield return null;
            int defenses=fx.DefenseSignals,damages=fx.DamageSignals;float health=arena.PlayerVitals.Health.Value;
            var attack=enemy.Definition.Attacks.First(a=>a.MinimumPhase==1&&a.Delivery==EnemyDelivery.Melee);
            CheckThat(enemy.Attack.TryBegin(attack,arena.Player.transform.position),"Real melee preparation before parry");
            yield return new WaitForSeconds(attack.Windup-.06f);
            actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);
            yield return new WaitForSeconds(.085f);enemy.Attack.Tick();
            CheckThat(fx.DefenseSignals==defenses+1&&arena.PlayerVitals.Health.Value==health&&fx.LastEffect==CombatFxIds.Parry,"Parry has one silver cue and no health damage");
            yield return new WaitForSeconds(.08f);CapturePair("parry");
            enemy.Attack.Cancel();yield return Wait(()=>enemy.Attack.Ready,3,"Heavy attack cooldown");
            CheckThat(enemy.Attack.TryBegin(attack,arena.Player.transform.position),"Real melee preparation before held guard");
            yield return new WaitForSeconds(attack.Windup+.025f);
            int beforePlayed=fx.Pool.Played;enemy.Attack.Tick();
            CheckThat(fx.DefenseSignals==defenses+2&&fx.DamageSignals==damages&&fx.Pool.Played==beforePlayed+1,"Guard chip damage has one block cue, no duplicate hit effect");
            CheckThat(arena.PlayerVitals.Health.Value<health&&arena.PlayerVitals.Health.Value>health-attack.Damage,"Guard retains its existing damage reduction");
            yield return new WaitForSeconds(.08f);CapturePair("block");
            enemy.Attack.Cancel();
            yield return ResetPlayer();CheckThat(arena.Equip(WeaponKind.Rapier),"Equip for dodge critical");
            CheckThat(actions.TryDodge(Vector2.zero,Time.time),"Real dodge begins");
            damages=fx.DamageSignals;health=arena.PlayerVitals.Health.Value;
            yield return Wait(()=>actions.Invulnerable,1,"Dodge iframe");
            arena.PlayerVitals.Receive(new DamageHit(5,enemy.gameObject,2,++sequence,Vector3.back,arena.PlayerCombat.Muzzle));
            CheckThat(arena.PlayerVitals.Health.Value==health&&fx.DamageSignals==damages,"Evaded hit causes no damage effect");
            yield return Wait(()=>actions.CanBeginAttack(Time.time),2,"Dodge completion and recovery");int criticals=arena.PlayerCombat.CriticalHits;
            arena.Player.Teleport(enemy.transform.position+Vector3.back*1.25f,Quaternion.identity);Physics.SyncTransforms();
            CheckThat(arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Riposte after actual dodge");
            yield return Wait(()=>arena.PlayerCombat.CriticalHits>criticals,3,"Critical contact");
            CheckThat(fx.EventCounts.ContainsKey("critical")&&fx.EffectCounts.ContainsKey(CombatFxIds.Critical),"Actual dodge critical signals a brief gold contact");
            yield return new WaitForSeconds(.08f);Capture("critical");
            yield return Wait(()=>!arena.PlayerCombat.ActiveAttack,3,"Critical recovery");
            fx.Clear();var status=enemy.Status;int statuses=fx.StatusSignals;
            status.ApplyPoison(arena.Player.gameObject,1,2,1);CheckThat(status.Poisoned&&fx.StatusSignals==statuses+1,"Existing poison application produces floor-level cue");
            yield return new WaitForSeconds(.2f);Capture("poison");
            status.Clear();enemy.Vitals.Receive(new DamageHit(1,arena.Player.gameObject,1,++sequence,Vector3.forward,enemy.Muzzle,kind:DamageKind.Trap,staggerSeconds:1));
            CheckThat(status.Rooted&&fx.EventCounts.ContainsKey("root"),"Existing trap root has arcane residue cue");
            status.Clear();enemy.Vitals.Receive(new DamageHit(1,arena.Player.gameObject,1,++sequence,Vector3.forward,enemy.Muzzle,staggerSeconds:1));
            CheckThat(status.Staggered&&fx.EventCounts.ContainsKey("stagger"),"Existing stagger has a bounded application cue");
            fx.Clear();int death=fx.DeathSignals;enemy.Vitals.Receive(new DamageHit(99999,arena.Player.gameObject,1,++sequence,point:enemy.Muzzle));
            CheckThat(fx.DeathSignals==death+1&&!enemy.Vitals.Alive,"Death observed once and combat actually stops");
            yield return new WaitForSeconds(.3f);Capture("death");Retire(enemy);yield return null;
        }
        public IEnumerator EnemyAttacks()
        {
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                yield return ResetPlayer();var enemy=Spawn(role);EnemyActor ally=null;
                var attack=enemy.Definition.Attacks.First(a=>a.MinimumPhase==1&&(role!=EnemyRole.Support||a.Delivery==EnemyDelivery.HealAllies));
                if(role==EnemyRole.Support){ally=Spawn(EnemyRole.Normal,enemy.transform.position+Vector3.right*1.3f);ally.Vitals.Receive(new DamageHit(15,sourceTeam:1,point:ally.Muzzle));}
                float distance=Mathf.Min(attack.Range-.05f,Mathf.Max(1.4f,attack.MinimumRange+.5f));
                arena.Player.Teleport(enemy.transform.position+Vector3.left*distance+Vector3.up*.05f,Quaternion.Euler(0,90,0));Physics.SyncTransforms();yield return null;
                fx.Clear();int release=fx.ReleaseSignals,damage=arena.PlayerVitals.DamageEvents,poison=fx.StatusSignals,heals=arena.SupportPulses;
                CheckThat(enemy.Attack.TryBegin(attack,arena.Player.transform.position),role+" begins existing configured attack");
                CheckThat(fx.ReleaseSignals==release,role+" preparation does not fake execution");
                yield return new WaitForSeconds(attack.Windup+.025f);enemy.Attack.Tick();yield return null;
                CheckThat(fx.ReleaseSignals==release+1,role+" emits exactly one actual execution signal");
                if(role==EnemyRole.Support)CheckThat(arena.SupportPulses==heals+1,"Support cue accompanies actual ally healing");
                else{yield return Wait(()=>arena.PlayerVitals.DamageEvents>damage,4,role+" actual attack contact");CheckThat(arena.PlayerVitals.DamageEvents==damage+1,role+" damage remains single across hurtboxes");}
                if(role==EnemyRole.Afflicter)CheckThat(arena.Player.GetComponent<CombatStatusReceiver>().Poisoned&&fx.StatusSignals>poison,"Venom projectile applies real poison and its cue after contact");
                yield return new WaitForSeconds(.08f);CapturePair("enemy-"+role);enemy.Attack.Cancel();Retire(enemy);if(ally!=null)Retire(ally);yield return null;
            }
        }
        public IEnumerator Lifecycle()
        {
            yield return ResetPlayer();var enemy=Spawn(EnemyRole.Normal);yield return null;
            var attack=enemy.Definition.Attacks.First();int released=fx.ReleaseSignals;
            CheckThat(enemy.Attack.TryBegin(attack,arena.Player.transform.position),"Enemy preparation begins");
            Time.timeScale=0;float clock=fx.Pool.SimulationClock,elapsed=enemy.Attack.Elapsed;yield return new WaitForSecondsRealtime(.1f);
            CheckThat(fx.Pool.SimulationClock==clock&&enemy.Attack.Elapsed==elapsed&&fx.ReleaseSignals==released,"Pause freezes preparation and feedback clock");Time.timeScale=1;
            enemy.Attack.Cancel();CheckThat(fx.ReleaseSignals==released,"Cancelled preparation never emits execution cue");
            fx.Clear();
            CheckThat(fx.Emit(CombatFxIds.Parry,enemy.Muzzle,enemy.gameObject,3)&&fx.Emit(CombatFxIds.Motes,enemy.Muzzle,enemy.gameObject,0,attackCue:true),"Independent hit response and cast cue coexist");
            arena.HostileWorld.CancelSource(enemy.gameObject);
            CheckThat(fx.Pool.Active==1,"Cancelling a caster clears its cast without erasing received-hit feedback");
            fx.Clear();CheckThat(fx.Emit(CombatFxIds.Parry,enemy.Muzzle,enemy.gameObject,3),"Approved active cue starts");
            yield return new WaitForSeconds(.08f);CheckThat(fx.Pool.LiveParticles>0,"Active cue has visible simulated particles");
            Time.timeScale=0;clock=fx.Pool.SimulationClock;int particles=fx.Pool.LiveParticles;yield return new WaitForSecondsRealtime(.1f);
            CheckThat(fx.Pool.SimulationClock==clock&&fx.Pool.LiveParticles==particles,"Pause freezes active particles exactly");Time.timeScale=1;
            // Resuming a coroutine can precede the pool's LateUpdate in a long frame.
            // Observe real simulation progress, with a wall-clock timeout, instead of
            // assuming that a short scaled sleep includes a subsequent presentation tick.
            yield return Wait(()=>fx.Pool.SimulationClock>clock,3,"Feedback did not resume within three real seconds");
            CheckThat(fx.Pool.SimulationClock>clock,"Feedback resumes with gameplay clock");
            yield return Wait(()=>enemy.Attack.Ready,3,"Enemy cooldown before death interruption");
            CheckThat(enemy.Attack.TryBegin(attack,arena.Player.transform.position),"New real preparation before death interruption");
            enemy.Vitals.Receive(new DamageHit(99999,sourceTeam:1,point:enemy.Muzzle));enemy.Attack.Tick();CheckThat(fx.ReleaseSignals==released&&enemy.Attack.Stage==EnemyAttackStage.Idle,"Death during actual preparation cancels attack and owned cues");
            yield return new WaitForSeconds(2);CheckThat(fx.Pool.Active==0&&fx.Pool.LiveParticles==0,"Death feedback drains without orphaned effects");Retire(enemy);yield return null;
            int created=fx.Pool.Created;
            for(int i=0;i<6;i++){fx.Clear();yield return null;CheckThat(fx.Emit(CombatFxIds.Parry,arena.PlayerCombat.Muzzle,arena.Player.gameObject,3),"Reuse burst "+i);}
            CheckThat(fx.Pool.Created==created,"Repeated same effect reuses a prewarmed hierarchy");fx.Clear();
            CheckThat(fx.Pool.Active==0&&fx.Pool.LiveParticles==0,"Explicit reset clears all pooled particles");
        }
        public IEnumerator Encounters()
        {
            CheckThat(arena.Restart(),"Clear earlier training actors and rewards before encounter journey");
            yield return ResetPlayer();
            for(int wave=0;wave<4;wave++)
            {
                CheckThat(arena.StartNextWave(),"Start real encounter "+(wave+1));yield return null;
                foreach(var actor in arena.Actors){actor.Brain.enabled=false;actor.Mover.Stop();}
                foreach(var enemy in arena.Actors.ToArray())
                {
                    fx.Clear();int damages=fx.DamageSignals;
                    enemy.Vitals.Receive(new DamageHit(1,arena.Player.gameObject,1,++sequence,Vector3.forward,enemy.Muzzle));
                    CheckThat(fx.DamageSignals==damages+1,enemy.Definition.Role+" receives a real accepted hit and feedback");
                    if(enemy.Definition.Role==EnemyRole.Boss)
                    {
                        arena.Player.Teleport(enemy.transform.position+Vector3.left*1.4f+Vector3.up*.05f,Quaternion.Euler(0,90,0));Physics.SyncTransforms();
                        var first=enemy.Definition.Attacks.First(a=>a.MinimumPhase==1&&a.Delivery==EnemyDelivery.Melee);
                        int release=fx.ReleaseSignals;CheckThat(enemy.Attack.TryBegin(first,arena.Player.transform.position),"Custodio phase one pattern begins");
                        yield return new WaitForSeconds(first.Windup+.025f);enemy.Attack.Tick();yield return null;
                        CheckThat(fx.ReleaseSignals==release+1,"Custodio phase one cue follows actual execution");yield return new WaitForSeconds(.08f);Capture("boss-phase-one");enemy.Attack.Cancel();
                        enemy.Vitals.Receive(new DamageHit(enemy.Vitals.Health.Maximum*.65f/enemy.Definition.MagicMultiplier,arena.Player.gameObject,1,++sequence,point:enemy.Muzzle,defenseDamage:999,kind:DamageKind.Magic));enemy.Brain.Tick();yield return null;
                        CheckThat(enemy.Brain.Phase==2&&fx.BossPhaseSignals>0,"Existing boss health threshold emits one phase transition");
                        yield return new WaitForSeconds(.2f);Capture("boss-transition");yield return new WaitForSeconds(enemy.Definition.PhaseChangeSeconds);
                        arena.PlayerVitals.RestoreAtRest();
                        // Keep the scripted observer clear of the arena's existing pillars. Let
                        // the unchanged camera follow naturally, then verify the capture framing.
                        arena.Player.Teleport(enemy.transform.position+new Vector3(-1.5f,.05f,-4),Quaternion.identity);Physics.SyncTransforms();
                        var camera=arena.Binding.CameraRig.Output;
                        Func<bool> framed=()=>
                        {
                            var point=camera.WorldToViewportPoint(enemy.Muzzle);
                            return point.z>camera.nearClipPlane&&point.x>.08f&&point.x<.92f&&point.y>.08f&&point.y<.92f&&Vector3.Distance(camera.transform.position,arena.Player.transform.position)>2;
                        };
                        yield return Wait(framed,4,"Unchanged camera must frame the phase-two boss after the scripted relocation");
                        CheckThat(framed(),"Phase-two capture waits for real camera framing without moving the camera");
                        var second=enemy.Definition.Attacks.First(a=>a.MinimumPhase==2);release=fx.ReleaseSignals;
                        CheckThat(enemy.Attack.TryBegin(second,arena.Player.transform.position),"Custodio phase two pattern begins");
                        yield return new WaitForSeconds(second.Windup+.02f);enemy.Attack.Tick();yield return null;
                        CheckThat(fx.ReleaseSignals==release+1&&enemy.Attack.ProjectilesLaunched==second.ProjectileCount,"Phase two cue and actual radial projectiles execute once");
                        yield return new WaitForSeconds(.08f);Capture("boss-phase-two");
                        yield return new WaitForSeconds(second.ActiveSeconds+.04f);enemy.Attack.Tick();yield return null;
                        CheckThat(enemy.Defense.RecoveryVulnerable&&fx.EventCounts.ContainsKey("boss/recovery"),"Existing recovery vulnerability has an event cue");enemy.Attack.Cancel();
                    }
                    int deaths=fx.DeathSignals;enemy.Vitals.Receive(new DamageHit(99999,arena.Player.gameObject,1,++sequence,point:enemy.Muzzle,kind:DamageKind.Magic));
                    CheckThat(!enemy.Vitals.Alive&&fx.DeathSignals==deaths+1,enemy.Definition.Role+" dies once with feedback");yield return null;
                }
                CheckThat(arena.EnemiesAlive==0,"Encounter "+(wave+1)+" is complete");
            }
            CheckThat(arena.State==ArenaState.Victory&&arena.Rewards.Claims==8&&arena.Rewards.Boss==1,"Four encounters, eight roles and boss reward remain functional");
            yield return new WaitForSeconds(.3f);Capture("victory");
            CheckThat(arena.Restart(),"Existing encounter restart succeeds");yield return null;
            CheckThat(arena.State==ArenaState.Ready&&fx.Pool.Active==0&&fx.Pool.LiveParticles==0,"Restart clears feedback and resets the encounter");
        }
        public IEnumerator Performance()
        {
            fx.Clear();fx.Pool.enabled=false;
            try
            {
                foreach(int requested in new[]{0,1,8,16})for(int repetition=0;repetition<3;repetition++)
                {
                    fx.Clear();int dropped=fx.Pool.Dropped;var samples=new List<double>();int peak=0,instances=0;
                    for(int frame=0;frame<120;frame++)
                    {
                        if(frame%20==0)for(int i=0;i<requested;i++)fx.Pool.Play(CombatFxIds.Critical,arena.PlayerCombat.Muzzle+Vector3.right*(i%4)*.2f,arena.Player.gameObject,1);
                        var timer=Stopwatch.StartNew();fx.Pool.Tick(1f/60);timer.Stop();if(frame>=30)samples.Add(timer.Elapsed.TotalMilliseconds);
                        peak=Mathf.Max(peak,fx.Pool.LiveParticles);instances=Mathf.Max(instances,fx.Pool.Active);
                        yield return null;
                    }
                    samples.Sort();report.windows.Add(new Window{mode=report.mode+" manual particle CPU only; no render/GPU/FPS",requested=requested,repetition=repetition,frames=samples.Count,medianMs=samples[45],p95Ms=samples[85],maxMs=samples[89],peakParticles=peak,peakInstances=instances,dropped=fx.Pool.Dropped-dropped});Save();
                    CheckThat(peak<=fx.Pool.Limit&&instances<=12,"Bounded simultaneous feedback "+requested+" / repetition "+repetition);
                }
            }
            finally{fx.Pool.Clear();fx.Pool.enabled=true;}
        }
        public void CapturePair(string name)
        {
            var renderers=fx.Pool.GetComponentsInChildren<Renderer>(true);var enabled=renderers.Select(r=>r.enabled).ToArray();
            try{foreach(var r in renderers)r.enabled=false;Capture(name+"-without-cfx");}
            finally{for(int i=0;i<renderers.Length;i++)renderers[i].enabled=enabled[i];}
            Capture(name+"-with-cfx");
        }
        public void Capture(string name)
        {
            var camera=arena.Binding.CameraRig.Output;var previous=camera.targetTexture;var active=RenderTexture.active;
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);Texture2D texture=null;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());
                File.WriteAllText(Path.Combine(output,name+".json"),JsonUtility.ToJson(new Shot{frame=Time.frameCount,clock=Time.time,active=fx.Pool.Active,particles=fx.Pool.LiveParticles,lastEffect=fx.LastEffect,position=fx.LastPosition},true));
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(texture!=null)Object.Destroy(texture);}
        }
        [Serializable]class Shot{public int frame,active,particles;public float clock;public string lastEffect;public Vector3 position;}
    }
}
