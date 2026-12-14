using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Mandate;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Phase5
{
    // Inert in normal play. Opt-in executable checks use an isolated persistence directory.
    public sealed class MandateNativeVerification : MonoBehaviour
    {
        [Serializable]public sealed class Check{public string name;public bool passed;}
        [Serializable]public sealed class Result{public string utc,error,graphics;public bool completed;public int passed,failed;public List<Check> checks=new List<Check>();}
        string output;Result result=new Result();MandateDemoHost host;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-phase5-verify");if(index<0)return;
            if(index+1>=args.Length)throw new ArgumentException("Fresh evidence directory required.");
            string output=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(output);
            if(File.Exists(Path.Combine(output,"result.json")))throw new IOException("Do not overwrite native evidence.");
            Bootstrap.PersistenceRootOverride=Path.Combine(output,"campaign-test");
            MandateDemoHost.TrialPersistenceRootOverride=Path.Combine(output,"trial-test");
            var runner=new GameObject("Phase5NativeVerification");Object.DontDestroyOnLoad(runner);
            runner.AddComponent<MandateNativeVerification>().output=output;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;
            result.utc=DateTime.UtcNow.ToString("O");result.graphics=SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());
            while(stack.Count>0)
            {
                object current=null;bool moved=false;
                try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}
                catch(Exception e){result.error=e.ToString();result.failed++;Debug.LogException(e);break;}
                if(!moved){stack.Pop();continue;}
                if(current is IEnumerator nested){stack.Push(nested);continue;}
                yield return current;
            }
            result.completed=result.error==null;Time.timeScale=1;
            File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(result,true));
            Application.Quit(result.failed==0&&result.completed?0:1);
        }
        void CheckThat(bool pass,string name){result.checks.Add(new Check{name=name,passed=pass});if(pass)result.passed++;else result.failed++;Debug.Log("[MANDATE-CHECK] "+pass+" "+name);}
        IEnumerator Wait(Func<bool> ready,string name,float seconds=15)
        {float deadline=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException(name);yield return null;}}
        IEnumerator Idle()
        {yield return Wait(()=>!host.Arena.Player.GetComponent<CharacterActions>().Busy&&host.Arena.PlayerCombat.World.ActiveShots==0,"Action/projectile completion");}
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu&&!Bootstrap.Instance.Scenes.IsLoading,"Boot menu");
            var boot=Bootstrap.Instance;string campaign=JsonUtility.ToJson(boot.Mandate.Capture());
            CheckThat(Array.Exists(Object.FindObjectsByType<UnityEngine.UI.Button>(),b=>b.name=="StartMandateDemo"),"Main menu exposes Mandate demo");
            CheckThat(boot.BeginMandateDemo(),"Additive demo entry accepted");
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();return host!=null&&host.Ready;},"Demo ready");
            var arena=host.Arena;var actor=host.Actor;var session=actor.Session;var vitals=actor.Vitals;
            var combat=arena.PlayerCombat;var actions=arena.Player.GetComponent<CharacterActions>();
            if(arena.Binding.OrbitControl!=null)arena.Binding.OrbitControl.enabled=false;
            arena.Player.BindInput(null,null);
            yield return Wait(()=>arena.Player.Motor.Grounded,"Player grounded");
            CheckThat(session.Rules.Provisional,"P0 balance explicitly marked");
            CheckThat(!host.Cause(CurseEffect.NumbHands),"Fragment is required before curse");
            CheckThat(host.AcquireFragment()&&!host.AcquireFragment(),"Fragment acquired exactly once");
            var pristine=session.Capture();
            CheckThat(actor.Notify("native-warning","ENSAYO · advertencia del Mandato",8)&&session.CurrentMessage.Priority==8,"Narrative warnings preempt lower priority messages");
            foreach(CurseEffect effect in Enum.GetValues(typeof(CurseEffect)))
            {
                CheckThat(host.Cause(effect)&&session.Has(effect),effect+" active on real player");
                yield return null;
            }
            yield return Idle();yield return Wait(()=>HudContains(MandateRules.Label(CurseEffect.BrokenVision)),"HUD displays current six effects");Capture("01-six-effects");
            float remaining=session.Remaining(CurseEffect.ForcedExhaustion),voice=session.CurrentMessage.Remaining;
            Time.timeScale=0;yield return null;yield return null;
            CheckThat(session.Remaining(CurseEffect.ForcedExhaustion)==remaining&&session.CurrentMessage.Remaining==voice,"Pause freezes effects and voice");
            CheckThat(!host.Cause(CurseEffect.ObediencePain),"Pause prevents new punishment");Time.timeScale=1;
            session.Restore(pristine);vitals.RestoreAtRest();
            float health=vitals.Health.Value;int damages=vitals.DamageEvents;
            CheckThat(host.Cause(CurseEffect.ObediencePain)&&vitals.Health.Value<health&&vitals.DamageEvents==damages+1,"Pain causes one real health event");
            CheckThat(host.SaveTrial(),"Trial save succeeds");health=vitals.Health.Value;damages=vitals.DamageEvents;
            vitals.Health.Restore(999);CheckThat(host.LoadTrial()&&Mathf.Abs(vitals.Health.Value-health)<.001f&&vitals.DamageEvents==damages,"Load restores health without replaying pain");
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(host.Order(true)&&actor.Decide(MandateChoice.Resist),"Mandatory order accepts resistance with consequence");
            CheckThat(session.PendingOrder!=null&&session.AlreadyResisted&&!actor.Decide(MandateChoice.Resist),"Resistance cannot discard or repeatedly punish same order");
            yield return Idle();Capture("02-mandatory-decision");
            CheckThat(host.SaveTrial()&&host.LoadTrial()&&session.PendingOrder!=null&&session.AlreadyResisted,"Pending mandatory decision persists");
            CheckThat(actor.Decide(MandateChoice.Obey)&&session.PendingOrder==null,"Obedience resolves mandatory order");
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(host.Order(false)&&actor.Decide(MandateChoice.Resist)&&session.HasConsequence("explorer-information-obtained")&&session.Has(CurseEffect.NumbHands),"Explorer simulation trades information for debuff");
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(host.Order(false)&&actor.Decide(MandateChoice.Obey)&&session.HasConsequence("explorer-information-missed")&&!session.Has(CurseEffect.NumbHands),"Explorer obedience avoids debuff but misses information");
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(actor.Apply("dedup",30)&&!actor.Apply("dedup",30)&&session.Accumulation==30&&session.Has(CurseEffect.NumbHands),"Threshold and event deduplication work in player");
            CheckThat(actor.Purify("purifier")&&session.Accumulation==10&&session.FragmentReceived,"Purifier reduces accumulation without removing Fragment");
            CheckThat(actor.Mitigate("progress",1)&&session.Mitigation<1,"Mitigation cannot completely eliminate curse");
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(combat.TryEquip(WeaponKind.Staff)&&combat.BeginCharge(Vector3.forward,Time.time),"Staff prepares charge normally");
            host.Cause(CurseEffect.ArcaneSilence);yield return Wait(()=>!combat.IsCharging,"Silence cancellation");
            float mana=vitals.Mana.Value;int activations=combat.Activations;
            CheckThat(!combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time)&&vitals.Mana.Value==mana&&combat.Activations==activations,"Silence cancels charge and rejects spell before payment");
            foreach(WeaponKind kind in new[]{WeaponKind.Axe,WeaponKind.Rapier,WeaponKind.Bow})
            {
                yield return Idle();vitals.Stamina.Fill();
                CheckThat(combat.TryEquip(kind)&&combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),kind+" basic remains available during Silence");yield return Idle();
            }
            session.Restore(pristine);vitals.RestoreAtRest();
            CheckThat(combat.TryEquip(WeaponKind.Staff)&&combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Staff restored after effect removal");yield return Idle();
            CheckThat(combat.TryEquip(WeaponKind.Axe),"Axe equipped for exhaustion");host.Cause(CurseEffect.ForcedExhaustion);host.Cause(CurseEffect.NumbHands);
            float stamina=vitals.Stamina.Value;var rules=combat.Progression.Resolve(combat.Definition,WeaponMove.Basic);
            CheckThat(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time)&&Mathf.Abs(stamina-vitals.Stamina.Value-rules.Stamina*session.StaminaMultiplier)<.001f,"Exhaustion modifies real atomic attack payment");yield return Idle();
            yield return Wait(()=>arena.Player.Motor.Grounded,"Dodge grounded");vitals.Stamina.Fill();stamina=vitals.Stamina.Value;
            CheckThat(actions.TryDodge(Vector2.zero,Time.time)&&Mathf.Abs(stamina-vitals.Stamina.Value-vitals.Profile.DodgeCost*actions.DodgeCostMultiplier*session.StaminaMultiplier)<.001f,"Exhaustion modifies actual dodge cost");
            yield return Wait(()=>actions.Invulnerable,"Dodge protection window",3);
            health=vitals.Health.Value;CheckThat(!vitals.Receive(new DamageHit(8,null,2))&&vitals.Health.Value==health,"Dodge still avoids incoming weapon damage");yield return Idle();
            session.Restore(pristine);vitals.RestoreAtRest();host.Cause(CurseEffect.ExposedMark);
            var source=new GameObject("NativeCursedSource");source.transform.position=arena.Player.transform.position+Vector3.forward;
            health=vitals.Health.Value;vitals.ReceiveAt(new DamageHit(4,source,2),Time.time+10);float normal=health-vitals.Health.Value;
            source.AddComponent<CursedDamageSource>();health=vitals.Health.Value;vitals.ReceiveAt(new DamageHit(4,source,2),Time.time+20);
            CheckThat(vitals.Health.Value<health-normal,"Mark amplifies only explicitly cursed incoming source");
            yield return Idle();vitals.RestoreAtRest();host.Cause(CurseEffect.ForcedExhaustion);
            combat.TryEquip(WeaponKind.Rapier);int parries=combat.Parries;health=vitals.Health.Value;stamina=vitals.Stamina.Value;
            var frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block);actions.CommandHandler(InputCommand.Block,frame,Time.time);
            CheckThat(!vitals.Receive(new DamageHit(10,source,2))&&combat.Parries==parries+1&&vitals.Health.Value==health,"Perfect block still parries a cursed attacker");
            float blockCost=vitals.StaminaCost(combat.Catalogue.BlockBaseCost+10*combat.Catalogue.BlockCostPerDamage);
            CheckThat(Mathf.Abs(stamina-vitals.Stamina.Value-blockCost)<.001f,"Exhaustion modifies actual block stamina payment");
            actions.CommandHandler(InputCommand.None,new GameplayInputFrame(),Time.time);Object.Destroy(source);
            actor.Apply("death-effect",0,CurseEffect.ForcedExhaustion);remaining=session.Remaining(CurseEffect.ForcedExhaustion);
            vitals.ApplyInternalDamage(9999,Time.time);yield return null;yield return null;
            CheckThat(!vitals.Alive&&session.Remaining(CurseEffect.ForcedExhaustion)==remaining&&!host.Cause(CurseEffect.ObediencePain),"Death freezes curse and rejects new actions");
            host.Recover();yield return Wait(()=>vitals.Alive,"Recovery");
            CheckThat(session.FragmentReceived&&session.Has(CurseEffect.ForcedExhaustion),"Recovery retains Fragment and remaining curse");
            actor.Configure(session,true);actor.Configure(session,true);health=vitals.Health.Value;host.Cause(CurseEffect.ObediencePain);
            CheckThat(Mathf.Abs(health-vitals.Health.Value-session.Rules.Get(CurseEffect.ObediencePain).Intensity)<.001f,"Rebinding does not duplicate pain subscriptions");
            session.Restore(pristine);vitals.RestoreAtRest();host.Cause(CurseEffect.BrokenVision);yield return Wait(()=>HudContains(MandateRules.Label(CurseEffect.BrokenVision)),"HUD displays fractured vision");Capture("03-fractured-vision");
            var graphic=Object.FindAnyObjectByType<FracturedVisionGraphic>();CheckThat(graphic!=null&&graphic.Intensity>0&&!graphic.raycastTarget,"Vision changes screen edges without intercepting controls");
            CheckThat(boot.Scenes.TryLoadMenu(),"Return to menu accepted");
            yield return Wait(()=>boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu&&!boot.Scenes.IsLoading,"Menu returned");yield return null;
            CheckThat(Object.FindAnyObjectByType<MandateActorBinding>()==null&&Object.FindAnyObjectByType<MandateHud>()==null,"Demo actor and HUD cleaned on scene exit");
            CheckThat(JsonUtility.ToJson(boot.Mandate.Capture())==campaign&&!boot.InCombatDemo,"Demo does not mutate campaign curse or weapon sandbox state");
            CheckThat(boot.BeginPrototype(),"Normal prototype still loads");
            yield return Wait(()=>boot.Scenes.CurrentContentPath==PhaseOneScenes.PrototypeRoom&&!boot.Scenes.IsLoading,"Prototype ready");yield return null;
            var binding=Object.FindAnyObjectByType<MandateActorBinding>();CheckThat(binding!=null&&ReferenceEquals(binding.Session,boot.Mandate),"Normal prototype uses campaign session adapter");
            CheckThat(binding.ReceiveFragment("campaign-fragment")&&binding.Apply("campaign-effect",30,CurseEffect.ArcaneSilence),"Campaign adapter accepts Fragment and active effects");
            var rest=Object.FindAnyObjectByType<Edrath.Persistence.RestPoint>();
            CheckThat(rest!=null&&rest.TryRest(out _),"Existing rest point saves curse in isolated campaign store");
            var stored=boot.Saves.Load();CheckThat(stored.Success&&stored.Data.mandate!=null&&stored.Data.mandate.fragmentReceived&&stored.Data.mandate.accumulation==30,"Campaign rest save contains actual curse state");
            CheckThat(boot.Scenes.TryLoadMenu(),"Prototype returns to menu");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Final menu");
            CheckThat(boot.TryContinue(),"Continue accepts campaign save with curse");
            yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.PrototypeRoom,"Continue ready");
            binding=Object.FindAnyObjectByType<MandateActorBinding>();
            CheckThat(binding!=null&&binding.Session.FragmentReceived&&binding.Session.Accumulation==30&&binding.Session.Has(CurseEffect.ArcaneSilence)&&binding.Vitals.Health.Fraction==1,"Continue restores active curse without replaying damage");
        }
        bool HudContains(string label)
        {
            var hud=Object.FindAnyObjectByType<MandateHud>();if(hud==null)return false;
            foreach(var text in hud.GetComponentsInChildren<UnityEngine.UI.Text>())if(text.name=="Status"&&text.text.Contains(label))return true;
            return false;
        }
        void Capture(string name)
        {
            var camera=host.Arena.Binding.CameraRig.Output;var canvases=Object.FindObjectsByType<Canvas>();
            var pixelPresentation=camera.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>();
            var modes=new RenderMode[canvases.Length];var cameras=new Camera[canvases.Length];var distances=new float[canvases.Length];
            var old=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);Texture2D texture=null;
            try
            {
                for(int i=0;i<canvases.Length;i++){var c=canvases[i];modes[i]=c.renderMode;cameras[i]=c.worldCamera;distances[i]=c.planeDistance;if(c.renderMode==RenderMode.ScreenSpaceOverlay&&(pixelPresentation==null||c!=pixelPresentation.PresentationCanvas)){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+1;}}
                Canvas.ForceUpdateCanvases();camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),texture.EncodeToPNG());
                var pixels=texture.GetPixels32();int worldSamples=0;
                for(int y=220;y<500;y+=2)for(int x=350;x<950;x+=2){var p=pixels[y*1280+x];if(p.r>15||p.g>15||p.b>15)worldSamples++;}
                CheckThat(worldSamples>1000,"Rendered world is visible in "+name);
            }
            finally
            {
                for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}
                camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(texture!=null)Object.Destroy(texture);
            }
        }
    }
}
