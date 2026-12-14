using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace Edrath.Enemies
{
    // Opt-in acceptance driver in the built executable; normal play never creates it.
    public sealed class CombatDemoNativeJourney:MonoBehaviour
    {
        [Serializable]class Check{public string name;public bool passed;}
        [Serializable]class Report{public string utc,error,scope="Phase4 native demo";public bool success;public int gameErrors;public List<Check> checks=new List<Check>();}
        static bool registered;string output;Report report=new Report();float deadline;bool finished;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-phase4-verify");
            if(registered||index<0||index+1>=args.Length)return;registered=true;
            string destination=Path.GetFullPath(args[index+1]);
            if(!Directory.Exists(destination)||File.Exists(Path.Combine(destination,"result.json")))throw new IOException("Existing fresh evidence directory required.");
            var g=new GameObject("Phase4NativeAcceptance");DontDestroyOnLoad(g);var probe=g.AddComponent<CombatDemoNativeJourney>();probe.output=destination;
            Application.runInBackground=true;probe.deadline=Time.realtimeSinceStartup+150;Application.logMessageReceived+=probe.OnLog;probe.StartCoroutine(probe.Run());
        }
        void CheckThat(bool condition,string name){report.checks.Add(new Check{name=name,passed=condition});if(!condition)throw new InvalidOperationException(name);Debug.Log("[PHASE4-NATIVE] "+name);}
        void OnLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception){report.gameErrors++;Finish(false,message+"\n"+trace);}}
        void Update(){if(!finished&&Time.realtimeSinceStartup>deadline)Finish(false,"Native journey timed out.");}
        void Finish(bool success,string message="")
        {
            if(finished)return;finished=true;report.success=success&&report.gameErrors==0;report.error=message;report.utc=DateTime.UtcNow.ToString("O");
            Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));Application.Quit(report.success?0:2);
        }
        IEnumerator Wait(Func<bool> predicate,float seconds,string name)
        {
            float until=Time.realtimeSinceStartup+seconds;
            while(!predicate()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(name);yield return null;}
        }
        IEnumerator Capture(string name)
        {
            float until=Time.realtimeSinceStartup+8;
            while(true)
            {
                yield return new WaitForEndOfFrame();var texture=ScreenCapture.CaptureScreenshotAsTexture();
                var pixels=texture.GetPixels32();int visible=0;for(int i=0;i<pixels.Length;i+=37)if(pixels[i].r+pixels[i].g+pixels[i].b>45)visible++;
                if(visible>=100){File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());Destroy(texture);yield break;}
                Destroy(texture);if(Time.realtimeSinceStartup>until)throw new TimeoutException("No rendered image ready: "+name);
                yield return null;
            }
        }
        IEnumerator Run()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,20,"Boot to menu");
            var boot=Bootstrap.Instance;string original=JsonUtility.ToJson(boot.WeaponState);
            var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).SingleOrDefault(b=>b.name=="StartPhaseFourDemo");
            CheckThat(button!=null,"Menu exposes the independent combat demonstration");button.onClick.Invoke();
            yield return Wait(()=>!boot.Scenes.IsLoading&&UnityEngine.Object.FindAnyObjectByType<ArenaDirector>()!=null,20,"Demo entry");
            var arena=UnityEngine.Object.FindAnyObjectByType<ArenaDirector>();var player=arena.Player;player.BindInput(null,null);player.InputSuspended=false;
            CheckThat(boot.InCombatDemo&&arena.State==ArenaState.Ready,"Demo entered with isolated session weapon state");
            CheckThat(arena.Balance!=null&&arena.Balance.WaitForHostileProjectiles,"Native player loads persisted encounter balance and projectile pressure guard");
            CheckThat(arena.Balance.ObservationReaction>=.2f&&arena.Balance.WaitingPriority>0,"Native player loads delayed observations and waiting priorities");
            CheckThat(arena.Profiles.Where(p=>p.MaximumDefense>0).All(p=>p.MagicArmorMultiplier>p.ArmoredDamageMultiplier&&p.RecoveryArmorMultiplier==1),"Armored native profiles retain magic and recovery counterplay");
            Screen.SetResolution(1280,720,false);yield return Wait(()=>Screen.width==1280&&Screen.height==720,5,"1280x720 render");yield return Capture("01-ready-1280x720");Screen.SetResolution(1024,768,false);yield return Wait(()=>Screen.width==1024&&Screen.height==768,5,"1024x768 render");yield return Capture("01-ready-1024x768");Screen.SetResolution(1280,720,false);yield return null;
            player.Teleport(new Vector3(0,.05f,-6),Quaternion.identity);
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                var enemy=arena.Spawn(Array.Find(arena.Profiles,p=>p.Role==EnemyRole.Normal),new Vector3(0,0,-4.7f),Quaternion.Euler(0,180,0));
                enemy.Brain.enabled=false;enemy.Mover.Stop();yield return null;Physics.SyncTransforms();
                arena.PlayerVitals.RestoreAtRest();CheckThat(arena.Equip(kind),"Equip "+kind);
                CheckThat(arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Start actual "+kind+" basic attack");
                yield return Wait(()=>!arena.PlayerCombat.ActiveAttack,5,"Player attack completion");
                yield return Wait(()=>enemy.Vitals.DamageEvents>0,3,"Actual enemy hit by "+kind);
                CheckThat(enemy.Vitals.DamageEvents==1,kind+" hits one receiver once across two hurtboxes");
                enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);yield return null;
            }
            while(arena.State!=ArenaState.Victory)
            {
                int next=arena.WaveIndex+2;CheckThat(arena.StartNextWave(),"Start encounter "+next);yield return null;
                foreach(var enemy in arena.Actors){enemy.Brain.enabled=false;enemy.Mover.Stop();}
                var boss=arena.Actors.FirstOrDefault(a=>a.Definition.Role==EnemyRole.Boss);
                if(boss!=null)
                {
                    boss.Vitals.Receive(new DamageHit(300,sourceTeam:1,defenseDamage:999,kind:DamageKind.Magic));boss.Brain.Tick();
                    CheckThat(boss.Brain.Phase==2&&boss.Brain.State==EnemyState.PhaseTransition,"Boss changes to phase two at its health threshold");
                    yield return new WaitForSeconds(boss.Definition.PhaseChangeSeconds+.1f);
                    player.Teleport(boss.transform.position+Vector3.back*6,Quaternion.identity);Physics.SyncTransforms();
                    var radial=boss.Definition.Attacks.Single(a=>a.MinimumPhase==2);
                    CheckThat(boss.Attack.TryBegin(radial,player.transform.position),"Boss starts its phase two radial attack");
                    boss.Brain.Tick(); // Synchronize the intentionally frozen test actor presentation with its attack.
                    yield return Capture("02-boss-phase-two");
                    yield return new WaitForSeconds(Mathf.Max(0,radial.Windup+.02f-boss.Attack.Elapsed));boss.Attack.Tick();
                    CheckThat(boss.Attack.ProjectilesLaunched==radial.ProjectileCount,"Boss phase two actually launches its distinct projectile pattern");
                    CheckThat(arena.OpportunitiesGranted>0&&arena.LastOpportunity==boss,"Boss obtains its real coordinated attack opportunity in the native player");
                }
                foreach(var enemy in arena.Actors.ToArray())enemy.Vitals.Receive(new DamageHit(99999,sourceTeam:1,defenseDamage:99999,kind:DamageKind.Magic));
                CheckThat(arena.EnemiesAlive==0,"Encounter "+(arena.WaveIndex+1)+" stops all enemies on death");
            }
            CheckThat(arena.Rewards.Claims==8&&arena.Rewards.Boss==1,"Four encounters yield eight unique rewards and one boss reward");
            CheckThat(arena.HostileWorld.ActiveShots==0,"Death cancels hostile projectiles");
            yield return new WaitForSeconds(.85f);
            CheckThat(arena.Actors.All(a=>a==null||!a.Vitals.Alive&&a.GetComponent<EnemyPresentation>().Motion.Pose=="Dead"),"Enemy presentation settles after death in the native player");
            var feedback=arena.GetComponent<EnemyVisualEffects>();
            CheckThat(feedback!=null&&feedback.Peak>0&&feedback.Peak<=feedback.Limit,"Hostile visual feedback runs within its declared particle pool budget");
            yield return Capture("03-victory");
            CheckThat(boot.Scenes.TryLoadMenu(),"Return from demo to menu");
            yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,15,"Return to menu");
            CheckThat(!boot.InCombatDemo&&JsonUtility.ToJson(boot.WeaponState)==original,"Original weapon state restored exactly after demo");
            Finish(true);
        }
    }
}
