using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Phase6
{
    // Opt-in native acceptance only; no real campaign writes or window activation.
    public sealed partial class InventoryNativeVerification:MonoBehaviour
    {
        sealed class IdleInput:IGameplayInputSource{public InputCommand Held;public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None,held:Held);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Check{public string name;public bool passed;}
        [Serializable]sealed class Report{public string utc,error,graphics;public bool completed;public int passed,failed,runtimeErrors;public float loadSeconds;public long memoryBytes;public List<Check> checks=new List<Check>();public List<Measure> performance=new List<Measure>();}
        [Serializable]sealed class Measure{public int requested,active,reserved,particles,slots,accepted,rejected,cacheRecycles;public double medianMs,p95Ms,maxMs;public long managedBytes;}
        [Serializable]sealed class Shot{public string phase,name;public int frame,active,reserved,particles,accepted,rejected,level;public float clock,scale;}
        string output;Report report=new Report();InventoryDemoHost host;CombatFxDirector fx;Phase234FxBinding cues;
        public bool Finished{get;private set;}
        public bool Success=>Finished&&report.completed&&report.failed==0&&report.runtimeErrors==0;
#if UNITY_EDITOR
        public void ConfigureEditorVerification(string directory)
        {output=Path.GetFullPath(directory);Directory.CreateDirectory(output);if(File.Exists(Path.Combine(output,"result.json")))throw new IOException("Fresh editor evidence required.");}
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-phase6-verify");if(at<0)return;if(at+1>=args.Length)throw new ArgumentException("Fresh output required.");string path=Path.GetFullPath(args[at+1]);Directory.CreateDirectory(path);if(File.Exists(Path.Combine(path,"result.json")))throw new IOException("Evidence must be fresh.");
            Bootstrap.PersistenceRootOverride=Path.Combine(path,"campaign-isolated");InventoryDemoHost.PersistenceRootOverride=Path.Combine(path,"trial-isolated");var go=new GameObject("InventoryNativeVerification");DontDestroyOnLoad(go);go.AddComponent<InventoryNativeVerification>().output=path;
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;Application.targetFrameRate=60;report.utc=DateTime.UtcNow.ToString("O");report.graphics=SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName;Application.logMessageReceived+=Log;
            var stack=new Stack<IEnumerator>();stack.Push(Journey());while(stack.Count>0){object current=null;bool moved=false;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception error){report.error=error.ToString();report.failed++;UnityEngine.Debug.LogException(error);break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator nested){stack.Push(nested);continue;}yield return current;}
            report.completed=report.error==null;report.memoryBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();Time.timeScale=1;Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"result.json"),JsonUtility.ToJson(report,true));Finished=true;
#if !UNITY_EDITOR
            Application.Quit(Success?0:1);
#endif
        }
        void Log(string text,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)report.runtimeErrors++;}
        void CheckThat(bool value,string name)
        {
            report.checks.Add(new Check{name=name,passed=value});if(value){report.passed++;return;}report.failed++;
            if(host!=null&&host.Ready){var state=Edrath.Persistence.SaveData.AtRestPoint("phase6-diagnostic","failure");state.inventory=host.Actor.Session.Capture();state.weapons=host.Arena.PlayerCombat.CaptureState(Time.time);File.WriteAllText(Path.Combine(output,"failure-state.json"),JsonUtility.ToJson(state,true));name+=" | UI: "+host.Panel.LastResult;}
            throw new InvalidOperationException(name);
        }
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+20;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        void ResetUse(){host.Actor.Use.Cancel();host.Arena.Player.GetComponent<CharacterActions>().ResetActions();host.Actor.Session.Tick(2);}
        bool Use(string id){ResetUse();int n=host.Actor.Session.Count(id);bool started=host.Actor.Use.TryUse(id);if(started)host.Actor.Use.Tick(.36f);return started&&host.Actor.Session.Count(id)==n-1;}
        void Click(string name)
        {name=name=="BuySelected"?"BuyProduct":name=="SellSelected"?"SellProduct":name=="CraftSelected"?"CraftRecipe":name=="Upgrade0"?"UpgradeBranch0":name;var button=Array.Find(host.Stations.ActiveKind.HasValue?host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>():host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>(true),b=>b.name==name);CheckThat(button!=null&&button.gameObject.activeInHierarchy&&button.interactable,"Actual inventory button available: "+name);button.onClick.Invoke();}
        void SelectItem(string id){if(host.Stations.ActiveKind.HasValue)host.Stations.Select(id);else host.Panel.Select(id);}
        EnemyActor Spawn(EnemyRole role=EnemyRole.Armored)
        {
            var profile=Array.Find(host.Arena.Profiles,p=>p.Role==role);var enemy=host.Arena.Spawn(profile,host.Actor.transform.position+Vector3.forward*3,Quaternion.identity);enemy.Brain.enabled=false;enemy.Mover.Stop();host.Actor.transform.rotation=Quaternion.identity;Physics.SyncTransforms();return enemy;
        }
        IEnumerator Journey()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");var boot=Bootstrap.Instance;string originalInventory=JsonUtility.ToJson(boot.InventoryState);string originalMandate=JsonUtility.ToJson(boot.Mandate.Capture());
            CheckThat(Array.Exists(Object.FindObjectsByType<UnityEngine.UI.Button>(),b=>b.name=="BeginInventoryDemo"),"F6 entry exists in actual main menu");float start=Time.realtimeSinceStartup;CheckThat(boot.BeginInventoryDemo(),"Registered F6 scene loads additively");
            yield return Wait(()=>{host=Object.FindAnyObjectByType<InventoryDemoHost>();return host!=null&&host.Ready;},"F6 ready");report.loadSeconds=Time.realtimeSinceStartup-start;
            if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;var idle=new IdleInput();host.Arena.Player.BindInput(idle,null);yield return Wait(()=>host.Arena.Player.Motor.Grounded,"Grounded actor");
            fx=Object.FindAnyObjectByType<CombatFxDirector>();cues=fx.GetComponent<Phase234FxBinding>();CheckThat(fx!=null&&Object.FindObjectsByType<CombatFxPool>().Length==1,"One existing scene pool reused");CheckThat(host.Actor.Session.Capacity==32&&host.Actor.Session.UsedSlots<=32,"Starter inventory fits actual capacity");
            CheckThat(host.Panel.Open(),"Inventory panel opens");SelectItem("potion.health");yield return null;Capture("Phase6","inventory-potions");host.Panel.Close();
            foreach(var source in host.Sources){var renderers=source.GetComponentsInChildren<Renderer>(true);bool valid=renderers.Length>0;foreach(var renderer in renderers)foreach(var material in renderer.sharedMaterials)valid&=material!=null&&material.shader!=null&&material.shader.isSupported&&material.shader.name.StartsWith("Universal Render Pipeline/",StringComparison.Ordinal);CheckThat(valid,"URP authored prop materials supported: "+source.Kind);}
            CheckThat(Array.Exists(host.Arena.GetComponent<ArenaHud>().Canvas.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text.StartsWith("PROGRESIÓN · Nv.",StringComparison.Ordinal)&&t.text.Contains("Monedas "+host.Actor.Session.Count("material.coins"))),"Trial HUD reads actual shared wallet and progression");
            Vector3 startPosition=host.Actor.transform.position;foreach(var source in host.Sources){host.Arena.Player.Teleport(source.transform.position+new Vector3(-.9f,0,-2),Quaternion.identity);yield return new WaitForSeconds(.65f);Capture("Props",source.Kind.ToString());}host.Arena.Player.Teleport(startPosition,Quaternion.identity);yield return new WaitForSeconds(.5f);
            yield return ContextJourney();
            int coins=host.Actor.Session.Count("material.coins");CheckThat(host.Actor.Session.Buy("potion.health",1)&&host.Actor.Session.Count("material.coins")==coins-25,"Merchant transaction spends shared weapon coins");CheckThat(host.Actor.Session.Sell("potion.health",1),"Selling consumes owned quantity");CheckThat(host.Actor.Session.Craft("scroll.ice"),"Scroll recipe consumes plants and coins");CheckThat(host.Actor.Session.EquipArmor("armor.travel"),"Armor selection applied");
            CheckThat(host.Actor.Session.Claim("native:reward",300,new[]{new ItemStack("material.coins",10)})&&!host.Actor.Session.Claim("native:reward",300,new[]{new ItemStack("material.coins",10)}),"Stable reward and experience claimed once");CheckThat(host.Actor.Session.SkillPoints==0&&host.Actor.Session.Attribute(0)>0,"Level applies automatic attribute growth");
            CheckThat(host.SaveTrial(),"Real SaveStore writes complete inventory/weapon/curse envelope");int savedCoins=host.Actor.Session.Count("material.coins");host.Actor.Session.Buy("potion.mana",1);CheckThat(host.LoadTrial()&&host.Actor.Session.Count("material.coins")==savedCoins&&host.Actor.Session.HasClaimed("native:reward"),"Real load restores quantities and reward facts");
            var v=host.Arena.PlayerVitals;v.Health.Drain(60,Time.time);CheckThat(Use("potion.health"),"Health potion consumes one after preparation");v.Stamina.Drain(70,Time.time);CheckThat(Use("potion.stamina"),"Stamina potion consumed");v.Mana.Drain(60,Time.time);CheckThat(Use("potion.mana"),"Mana elixir consumed");
            var status=host.Actor.GetComponent<CombatStatusReceiver>();status.ApplyPoison(null,2,8,2);CheckThat(Use("potion.antidote")&&!status.Poisoned,"Antidote removes actual poison");CheckThat(Use("potion.thermal")&&host.Actor.Session.Thermal,"Thermal tonic enables cold/heat protection");CheckThat(Use("potion.focus")&&host.Actor.Session.Focused,"Concentration enables bounded aim assistance");CheckThat(host.Mandate.ReceiveFragment("native:fragment"),"Fragment acquired for curse costs");host.Mandate.Apply("native:curse",30);CheckThat(Use("potion.purifier")&&host.Mandate.Session.Accumulation<30,"Purifier reduces actual accumulation");v.Health.Drain(30,Time.time);CheckThat(Use("ration.explorer"),"Explorer ration works outside encounters");
            ResetUse();host.Arena.Player.Teleport(new Vector3(-6,0,-7),Quaternion.identity);var enemy=Spawn();yield return null;CheckThat(Use("scroll.ice")&&enemy.Status.Rooted,"Ice scroll applies real root and consumes quantity");ResetUse();CheckThat(Use("scroll.rupture")&&enemy.Defense.MagicShieldWeakened,"Arcane rupture weakens magic shield");CheckThat(Use("scroll.shadow")&&host.Actor.Session.Hidden,"Shadow veil reduces detection range");
            v.Health.Drain(30,Time.time);CheckThat(Use("scroll.heal"),"Healing circle scroll starts actual area");yield return Wait(()=>host.Spells.Heals>0,"Area healing tick");CheckThat(host.Spells.Heals>0,"Area has actual health restoration");ResetUse();int damages=enemy.Vitals.DamageEvents;CheckThat(Use("scroll.fire"),"Fire lance consumes scroll and launches pooled projectile");yield return Wait(()=>enemy.Vitals.DamageEvents>damages,"Fire projectile contact");CheckThat(enemy.Vitals.DamageEvents==damages+1,"One fire projectile creates one accepted damage event");
            yield return new WaitForSeconds(.55f);float curse=host.Mandate.Session.Accumulation;CheckThat(Use("scroll.void")&&host.Mandate.Session.Accumulation>curse,"Void deals damage and raises curse once");ResetUse();if(!enemy.Vitals.Alive)enemy=Spawn();CheckThat(Use("scroll.repulsion"),"Repulsion scroll executed");Vector3 before=enemy.transform.position;yield return new WaitForSeconds(.2f);CheckThat(Vector3.Distance(before,enemy.transform.position)>.05f,"Repulsion moves enemy through navigation owner");
            fx.Clear();ResetUse();host.Arena.Player.Teleport(new Vector3(-8,0,-7),Quaternion.identity);yield return new WaitForSeconds(.55f);int played=fx.Pool.Played;CheckThat(host.Arena.Player.GetComponent<CharacterActions>().TryDodge(Vector2.up,Time.time),"Existing dodge remains usable");yield return new WaitForSeconds(.12f);CheckThat(cues.DodgeSignals>0&&fx.Pool.Played>played,"P2 dodge cue follows actual dodge event");CapturePair("Phase2","dodge");
            yield return new WaitForSeconds(.6f);ResetUse();host.Arena.PlayerCombat.TryEquip(WeaponKind.Staff);idle.Held=InputCommand.AttackStrong;CheckThat(host.Arena.PlayerCombat.BeginCharge(Vector3.forward,Time.time),"Staff charge begins through existing weapon controller");yield return new WaitForSeconds(.1f);CapturePair("Phase3","staff-charge");host.Arena.Player.GetComponent<CharacterActions>().CancelCharge(Time.time);idle.Held=InputCommand.None;int trailBefore=cues.TrailSignals;CheckThat(host.Arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Staff basic still executes");yield return Wait(()=>cues.TrailSignals>trailBefore,"Actual new projectile trail");yield return new WaitForSeconds(.1f);CapturePair("Phase3","staff-projectile");
            yield return new WaitForSeconds(1);ResetUse();var support=Spawn(EnemyRole.Support);var ally=Spawn(EnemyRole.Normal);ally.Vitals.Health.Drain(10,Time.time);host.Arena.HealAllies(support,10,5);yield return null;CheckThat(cues.HealSignals>0,"P4 heal cue emitted only after actual ally restoration");CapturePair("Phase4","confirmed-heal");
            float clock=fx.Pool.SimulationClock;Time.timeScale=0;yield return null;yield return null;CheckThat(fx.Pool.SimulationClock==clock,"Shared VFX pool freezes on pause");CheckThat(!host.Actor.Use.TryUse("potion.health"),"Pause rejects item use");Capture("Phase6","paused");Time.timeScale=1;
            host.Arena.Restart();ResetUse();int beforeEnemyXp=host.Actor.Session.Experience,beforeEnemyCoins=host.Actor.Session.Count("material.coins"),expectedEnemyXp=0,expectedEnemyCoins=0,expectedClaims=0;for(int wave=0;wave<host.Arena.Waves.Length;wave++)
            {
                foreach(var spawn in host.Arena.Waves[wave].Enemies){var profile=Array.Find(host.Arena.Profiles,p=>p.Role==spawn.Role);expectedEnemyXp+=profile.Role==EnemyRole.Boss?200:30+(int)profile.Role*8;expectedEnemyCoins+=profile.Coins;expectedClaims++;}
                CheckThat(host.Arena.StartNextWave(),"Existing encounter "+(wave+1)+" starts");yield return null;int living=host.Arena.EnemiesAlive;CheckThat(living>0,"Encounter has original enemies "+wave);
                foreach(var a in host.Arena.Actors)if(a!=null){a.Brain.enabled=false;a.Mover.Stop();a.Vitals.ReceiveAt(new DamageHit(100000,host.Actor.gameObject,1,0x6000000000000000+(ulong)wave,Vector3.forward,a.Muzzle,kind:DamageKind.Magic),Time.time+2);yield return null;}
                CheckThat(host.Arena.EnemiesAlive==0,"Encounter "+(wave+1)+" resolves via real death transitions");
            }
            CheckThat(host.Arena.State==ArenaState.Victory,"All four encounters and Custodio preserved");CheckThat(host.Actor.Session.Experience-beforeEnemyXp==expectedEnemyXp&&host.Actor.Session.Count("material.coins")-beforeEnemyCoins==expectedEnemyCoins,"Every ground and flying enemy grants exactly its XP and coins");int claims=0;foreach(string id in host.Actor.Session.Capture().claimedRewards)if(id.StartsWith("trial:enemy:",StringComparison.Ordinal))claims++;CheckThat(claims==expectedClaims,"One durable reward identity per original encounter spawn");
            var chest=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Chest);var chestView=chest.GetComponent<InventoryPropView>();
            CheckThat(Quaternion.Angle(chestView.Lid.localRotation,Quaternion.Euler(chestView.LidClosedEuler))<.01f,"Imported user chest starts closed");
            host.Arena.Player.Teleport(chest.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.Stations.Open(chest)&&host.Actor.Session.Transfer(chest.PersistentId,"relic.ancient",1,false)&&host.Actor.Session.Transfer(chest.PersistentId,"material.coins",80,false)&&host.Actor.Session.Count("relic.ancient")==1,"Physical chest grants protected relic and coins once");CheckThat(!chest.TryCollect(host.Actor),"Same chest cannot mint another reward");
            yield return Wait(()=>!chestView.IsOpening,"chest opening");CheckThat(Quaternion.Angle(chestView.Lid.localRotation,Quaternion.Euler(chestView.LidOpenEuler))<.01f,"User chest reaches its open hinge pose");Capture("Props","Chest-open");host.Panel.Close();yield return new WaitForSeconds(.8f);
            var merchant=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Merchant);host.Arena.Player.Teleport(merchant.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.Interact(),"Merchant station inventory opens");SelectItem("potion.health");yield return null;Capture("Phase6","merchant");int money=host.Actor.Session.Count("material.coins");Click("BuySelected");CheckThat(host.Actor.Session.Count("material.coins")==money-25,"Real purchase button requires reachable merchant and spends coins");money=host.Actor.Session.Count("material.coins");SelectItem("scroll.void");Click("SellSelected");SelectItem("scroll.rupture");Click("SellSelected");CheckThat(host.Actor.Session.Count("material.coins")==money+54,"Actual merchant buttons sell two remaining scrolls to finance equipment without fixture grants");host.Panel.Close();
            var plant=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Plant);host.Arena.Player.Teleport(plant.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(plant.TryCollect(host.Actor),"Physical plant source grants exclusive regional material once");var workbench=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Workbench);host.Arena.Player.Teleport(workbench.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.Interact(),"Workbench panel opens");SelectItem("material.region.1");yield return null;Capture("Phase6","crafting");int biome=host.Actor.Session.Count("material.biome");Click("CraftSelected");CheckThat(host.Actor.Session.Count("material.biome")==biome+1,"Actual crafting button refines region material into shared upgrade bank");host.Panel.Close();
            var smith=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Blacksmith);host.Arena.Player.Teleport(smith.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.Interact(),"Blacksmith panel opens");for(int i=0;i<3;i++)Click("Upgrade0");CheckThat(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive)==3,"Real blacksmith buttons pay common specialized and exceptional tiers");yield return null;Capture("Phase6","blacksmith");money=host.Actor.Session.Count("material.coins");CheckThat(!Array.Find(host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name=="UpgradeBranch0").interactable,"Uncertified legendary button disabled");CheckThat(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive)==3&&host.Actor.Session.Count("material.coins")==money,"Legendary upgrade rejected without certified quest and no partial charge");host.Panel.Close();
            var quest=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Quest);host.Arena.Player.Teleport(quest.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.Actor.Session.AcceptQuest("trial:legendary-certification")&&quest.TryCollect(host.Actor),"Quest proof acquired through stable world source");host.Arena.Player.Teleport(smith.transform.position+Vector3.back*.8f,Quaternion.identity);CheckThat(host.CompleteTrialQuest(),"Controlled quest delivery certifies existing legendary gate");CheckThat(!host.CompleteTrialQuest(),"Quest delivery cannot repeat");CheckThat(host.Interact(),"Certified blacksmith panel opens");Click("Upgrade0");CheckThat(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive)==4&&host.Actor.Session.Count("material.core")==0,"Legendary tier consumes one real core after quest delivery");host.Panel.Close();
            CheckThat(host.SaveTrial()&&host.LoadTrial()&&host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive)==4&&host.Actor.Session.QuestComplete("trial:legendary-certification"),"Complete upgrade and delivered quest survive real save/load");
            CheckThat(host.Interact(),"Equipment upgrade panel opens");SelectItem("armor.travel");Click("UpgradeArmor");CheckThat(host.Actor.Session.ArmorLevel("armor.travel")==1,"Real equipment button improves owned armor using same resource bank");host.Panel.Close();CheckThat(host.SaveTrial()&&host.LoadTrial()&&host.Actor.Session.ArmorLevel("armor.travel")==1,"Equipment improvement survives same atomic save/load");
            CheckThat(host.Panel.Open(),"Inventory reopens after encounters");SelectItem("material.core");yield return null;Capture("Phase6","inventory-progression");host.Panel.Close();
            yield return Performance();if(!Application.isEditor)yield return Edrath.Phase5.MandateCuePerformance.Run(host.Mandate.GetComponent<Edrath.Phase5.MandateCueBinding>(),output,CheckThat);fx.Clear();host.Actor.Use.Cancel();CheckThat(host.SaveTrial(),"Final trial save succeeds");CheckThat(boot.Scenes.TryLoadMenu(),"Return to menu accepted");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Final menu");yield return null;
            CheckThat(Object.FindAnyObjectByType<CombatFxPool>()==null&&Object.FindAnyObjectByType<InventoryRuntimeBinding>()==null,"Scene pool and inventory actors cleaned on scene exit");CheckThat(JsonUtility.ToJson(boot.InventoryState)==originalInventory&&JsonUtility.ToJson(boot.Mandate.Capture())==originalMandate,"Isolated trial preserves campaign inventory and Mandate");
            yield return CampaignContextJourney();
        }
        IEnumerator Performance()
        {
            fx.Pool.enabled=false;
            try{
            foreach(int requested in new[]{0,1,8,16})
            {
                fx.Clear();yield return null;int accepted=fx.Pool.Played,dropped=fx.Pool.Dropped;
                var values=new List<double>(90);int peak=0,active=0,reserved=0,recycles=fx.Pool.CacheRecycles;var timer=new Stopwatch();
                for(int i=0;i<120;i++){if(i%15==0)for(int n=0;n<requested;n++)fx.Pool.Play(Phase234FxLibrary.Heal,host.Actor.transform.position,host.Actor.gameObject);timer.Restart();fx.Pool.Tick(1/60f);timer.Stop();if(i>=30)values.Add(timer.Elapsed.TotalMilliseconds);peak=Math.Max(peak,fx.Pool.LiveParticles);active=Math.Max(active,fx.Pool.Active);reserved=Math.Max(reserved,fx.Pool.Reserved);yield return null;}
                values.Sort();report.performance.Add(new Measure{requested=requested,active=active,reserved=reserved,particles=peak,slots=fx.Pool.Created,accepted=fx.Pool.Played-accepted,rejected=fx.Pool.Dropped-dropped,cacheRecycles=fx.Pool.CacheRecycles-recycles,medianMs=values[values.Count/2],p95Ms=values[(int)(values.Count*.95f)],maxMs=values[values.Count-1],managedBytes=GC.GetTotalMemory(false)});CheckThat(active<=12&&reserved<=256&&fx.Pool.Created<=40,"Unchanged pool budgets for "+requested+" requests");
            }
            }finally{fx.Pool.Clear();fx.Pool.enabled=true;}
        }
        void CapturePair(string phase,string name)
        {
            string title=name=="dodge"?"P2_DodgeMotes":name=="staff-charge"?"P3_ChargeMotes":name=="staff-projectile"?"P3_MagicTrail":"P4_ConfirmedHealing";
            var chosen=new List<ParticleSystemRenderer>();foreach(var renderer in fx.Pool.GetComponentsInChildren<ParticleSystemRenderer>()){var root=renderer.transform;while(root.parent!=null&&root.parent!=fx.Pool.transform)root=root.parent;if(root.name=="CombatFX_"+title)chosen.Add(renderer);}
            CheckThat(chosen.Count>0&&fx.Pool.LiveParticles>0,phase+"/"+name+" has a live matching emitter at capture");var enabled=new bool[chosen.Count];Color32[] control,baseline;
            for(int i=0;i<chosen.Count;i++){enabled[i]=chosen[i].enabled;chosen[i].enabled=false;}try{control=Capture(phase,name+"-control-without-effects");baseline=Capture(phase,name+"-without-effects");}finally{for(int i=0;i<chosen.Count;i++)if(chosen[i]!=null)chosen[i].enabled=enabled[i];}var with=Capture(phase,name+"-with-effects");int noise=0,changed=0;for(int i=0;i<control.Length;i++)noise=Math.Max(noise,Difference(control[i],baseline[i]));int threshold=Math.Min(255,noise+8);for(int i=0;i<with.Length;i++)if(Difference(with[i],baseline[i])>threshold)changed++;File.WriteAllText(Path.Combine(output,phase,name+"-pair.json"),"{\"changedPixels\":"+changed+",\"controlMaxNoise\":"+noise+",\"threshold\":"+threshold+"}");CheckThat(changed>=3,phase+"/"+name+" produces visible pixels above capture noise");
        }
        static int Difference(Color32 a,Color32 b)=>Math.Max(Math.Abs(a.r-b.r),Math.Max(Math.Abs(a.g-b.g),Math.Abs(a.b-b.b)));
        Color32[] Capture(string phase,string name)
        {
            string directory=Path.Combine(output,phase);Directory.CreateDirectory(directory);var camera=host.Arena.Binding.CameraRig.Output;var pixel=camera.GetComponent<IntegerPixelPresentation>();var canvases=Object.FindObjectsByType<Canvas>();var modes=new RenderMode[canvases.Length];var cameras=new Camera[canvases.Length];var distances=new float[canvases.Length];var old=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);Texture2D texture=null;
            try{camera.targetTexture=target;for(int i=0;i<canvases.Length;i++){var c=canvases[i];modes[i]=c.renderMode;cameras[i]=c.worldCamera;distances[i]=c.planeDistance;if(c.renderMode==RenderMode.ScreenSpaceOverlay&&(pixel==null||c!=pixel.PresentationCanvas)){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+1;}}Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(directory,name+".png"),texture.EncodeToPNG());File.WriteAllText(Path.Combine(directory,name+".json"),JsonUtility.ToJson(new Shot{phase=phase,name=name,frame=Time.frameCount,clock=fx.Pool.SimulationClock,scale=Time.timeScale,active=fx.Pool.Active,reserved=fx.Pool.Reserved,particles=fx.Pool.LiveParticles,accepted=fx.Pool.Played,rejected=fx.Pool.Dropped,level=host.Actor.Session.Level},true));return texture.GetPixels32();}
            finally{for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null){canvases[i].renderMode=modes[i];canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(texture!=null)Object.Destroy(texture);}
        }
    }
}
