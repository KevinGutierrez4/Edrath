using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class VeldrathFullCampaignJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press,Held,Released;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press,Held,Released);public InputCommand ConsumePressed(){var p=Press;Press=InputCommand.None;return p;}}
        readonly Driver input=new Driver();readonly HashSet<string> visited=new HashSet<string>();readonly List<string> errors=new List<string>();
        [Serializable]sealed class NavigationReference{public string assetPath;}
        NavMeshDataInstance prologueQuery;
        [Serializable]sealed class FightRecord{public string scene;public string[] enemies,attacks,playerImpacts;public int parries;public float seconds,wallSeconds,damage;public int uses;public bool boss,phaseTwo;}
        [Serializable]sealed class TownRecord{public int visit,level,xp,coins,basic,offense,mainQuests,sideQuests,secrets;public float gameTime,wallTime;}
        [Serializable]sealed class QuestRecord{public string id,name,status;public int completedObjectives,totalObjectives;}
        [Serializable]sealed class QuestRecords{public List<QuestRecord> quests=new List<QuestRecord>();}
        [Serializable]sealed class Measurements{public List<FightRecord> fights=new List<FightRecord>();public List<TownRecord> towns=new List<TownRecord>();public int committedUses,healthPotions,manaPotions,antidotes;public float damage,walkedMetres;public List<string> weaponImpacts=new List<string>();public bool fixtureProgress=false;}
        Measurements measurements=new Measurements();readonly HashSet<string> attackNames=new HashSet<string>();
        Edrath.Weapons.WeaponWorld measuredWorld;Edrath.Weapons.WeaponCombat measuredCombat;
        readonly Dictionary<ulong,string> playerMoves=new Dictionary<ulong,string>();
        void Released(Edrath.Weapons.WeaponCombat c){playerMoves[c.AttackId]=c.Move.ToString();}
        void PlayerLaunch(Edrath.Character.DamageHit hit,Edrath.Weapons.WeaponKind weapon){if(hit.Source==H.Arena.Player.gameObject)playerMoves[hit.AttackId]=measuredCombat.Move.ToString();}
        void Contact(Edrath.Character.IDamageReceiver r,Edrath.Character.DamageHit h,bool accepted){if(accepted&&h.Source==H.Arena.Player.gameObject)measurements.weaponImpacts.Add(quests.SceneCode+"\t"+testWeapon+"\t"+(playerMoves.TryGetValue(h.AttackId,out var move)?move:"projectile-child")+"\toffer="+h.Amount+"\tapplied="+((r as Component)?.GetComponent<EnemyActor>()?.LastDamage??0)+"\ttarget="+((r as Component)?.GetComponent<EnemyActor>()?.Definition.Id??"world"));}
        CharacterVitals measuredVitals;InventoryUseController measuredUse;float damageAtFight,nextDodge;VeldrathJourneyAudioProbe audio;int sceneVisits,firstDungeon;bool resume,resumeSanctuary,resumeCompletedDungeon,initialArrivalVerified;SaveData resumedSnapshot;
        void Damaged(DamageHit hit,float amount){measurements.damage+=amount;}
        void Used(ItemEffect effect){measurements.committedUses++;if(effect==ItemEffect.Health)measurements.healthPotions++;if(effect==ItemEffect.Mana)measurements.manaPotions++;if(effect==ItemEffect.Antidote)measurements.antidotes++;}
        void SaveMeasurements(){measurements.walkedMetres=walked;File.WriteAllText(root+"/Measurements.json",JsonUtility.ToJson(measurements,true));}
        IEnumerator BuyBranchWeapon()
        {
            string id=InventoryRuntimeBinding.WeaponId(testWeapon);var bag=H.Actor.Session;
            if(bag.Count(id)==0){
                var source=H.Sources.First(s=>s!=null&&s.Kind==Edrath.Phase6.ResourceSourceKind.Merchant&&s.PersistentId.StartsWith("campaign:f9:town0:",StringComparison.Ordinal));yield return Walk(source.transform.position,2);Assert.True(H.Stations.Open(source));yield return null;H.Stations.Select(id);yield return null;
                var buy=H.Stations.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="BuyProduct"&&b.gameObject.activeInHierarchy);Assert.True(buy.interactable,"The inherited campaign must actually afford its weapon");int coins=bag.Count("material.coins"),xp=bag.Experience;buy.onClick.Invoke();yield return null;Assert.That(bag.Count(id),Is.EqualTo(1));Assert.That(bag.Count("material.coins"),Is.EqualTo(coins-ItemCatalogue.Get(id).Price));Assert.That(bag.Experience,Is.EqualTo(xp));Log("actual-branch-weapon-purchase "+id);H.Panel.Close();yield return null;
            }
            Assert.True(H.Actor.EquipWeapon(testWeapon),"Only owned weapons are equipped");yield return TownServices(firstDungeon);
        }
        void RecordTown(int visit)
        {measurements.towns.Add(new TownRecord{visit=visit,gameTime=Time.time,wallTime=Time.realtimeSinceStartup,level=H.Actor.Session.Level,xp=H.Actor.Session.Experience,coins=H.Actor.Session.Count("material.coins"),basic=H.Actor.Session.Count("material.basic"),offense=H.Arena.PlayerCombat.Progression.Level(testWeapon,Edrath.Weapons.UpgradeBranch.Offensive),mainQuests=quests.Catalogue.quests.Count(q=>q.type=="Principal"&&H.Actor.Session.QuestComplete(q.id)),sideQuests=quests.Catalogue.quests.Count(q=>q.type=="Secundaria"&&H.Actor.Session.QuestComplete(q.id)),secrets=quests.Catalogue.quests.Count(q=>q.type=="Secreto"&&H.Actor.Session.QuestComplete(q.id))});}
        void CheckTracking(string prior)
        {
            var previousQuest=quests.Catalogue.Find(prior);var priorStatus=previousQuest!=null?quests.Session.VeldrathQuestStatus(previousQuest):CampaignQuestStatus.Completed;
            if(priorStatus==CampaignQuestStatus.Active||priorStatus==CampaignQuestStatus.Ready||priorStatus==CampaignQuestStatus.Available)Assert.That(quests.TrackedQuestId,Is.EqualTo(prior),"A still-pending manual selection survives");
            else {var current=quests.Catalogue.Find(quests.TrackedQuestId);Assert.That(current,Is.Not.Null,"Completed tracking advances to a real quest");Assert.That(quests.Session.VeldrathQuestStatus(current),Is.EqualTo(CampaignQuestStatus.Active).Or.EqualTo(CampaignQuestStatus.Ready).Or.EqualTo(CampaignQuestStatus.Available));}
        }
        void Snapshot(string label){var state=H.Actor.Session.Capture();File.WriteAllText(root+"/Inventory-"+label+".json",JsonUtility.ToJson(state,true));File.WriteAllText(root+"/Weapons-"+label+".json",JsonUtility.ToJson(H.Arena.PlayerCombat.CaptureState(Time.time),true));var records=new QuestRecords();foreach(var q in quests.Catalogue.quests)records.quests.Add(new QuestRecord{id=q.id,name=q.name,status=H.Actor.Session.VeldrathQuestStatus(q).ToString(),completedObjectives=q.objectives.Count(o=>H.Actor.Session.VeldrathObjectiveComplete(o)),totalObjectives=q.objectives.Length});File.WriteAllText(root+"/Quests-"+label+".json",JsonUtility.ToJson(records,true));SaveMeasurements();}
        void Capture(string name)
        {
            var camera=H.Arena.Binding.CameraRig.Output;var canvases=Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();
            var presentation=camera.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>()?.PresentationCanvas;bool shown=presentation!=null&&presentation.gameObject.activeSelf;if(shown)presentation.gameObject.SetActive(false);
            canvases=canvases.Where(c=>c!=presentation).ToArray();
            var priorCameras=canvases.Select(c=>c.worldCamera).ToArray();var planes=canvases.Select(c=>c.planeDistance).ToArray();
            try{foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=camera.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();VeldrathCapture.Render(camera,root+"/"+name+".png",1440,900);}
            finally{for(int i=0;i<canvases.Length;i++)if(canvases[i]!=null){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=priorCameras[i];canvases[i].planeDistance=planes[i];}if(shown)presentation.gameObject.SetActive(true);}
        }
        VeldrathWorldDirector world;VeldrathQuestWorld quests;string root,priorRoot,priorAppearance;float walked,nextSample;Vector3 previous;int fights;bool diagnostic;bool adventure;bool masterFull;bool branchOnly;Edrath.Weapons.WeaponKind testWeapon;int completedDungeons;
        CanonicalVeldrathDirector C=>world.Canonical;
        Edrath.Phase6.InventoryDemoHost H=>world.Host;
        void Log(string action)
        {File.AppendAllText(root+"/Journey.tsv",Time.realtimeSinceStartup.ToString("F2")+"\t"+(quests!=null?quests.SceneCode:"prologue")+"\t"+action+"\t"+(quests!=null?quests.Session.Experience:0)+"\t"+(world!=null?H.Actor.transform.position.ToString():"")+"\n");}
        void ConsoleLog(string m,string s,LogType t){if(t==LogType.Exception||t==LogType.Error||t==LogType.Assert)errors.Add(m+"\n"+s);}
        IEnumerator Wait(Func<bool> condition,string name,float seconds=180)
        {float deadline=Time.realtimeSinceStartup+seconds;while(!condition()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),name);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            branchOnly=Environment.GetEnvironmentVariable("EDRATH_MASTER_SINGLE_DUNGEON")=="1";masterFull=Environment.GetEnvironmentVariable("EDRATH_MASTER_FULL")=="1";testWeapon=Enum.TryParse(Environment.GetEnvironmentVariable("EDRATH_MASTER_WEAPON"),out Edrath.Weapons.WeaponKind requested)?requested:Edrath.Weapons.WeaponKind.Staff;
            adventure=Environment.GetEnvironmentVariable("EDRATH_ADVENTURE")=="1";diagnostic=TestContext.CurrentContext.Test.Name.StartsWith("ExteriorEncounterDiagnostic",StringComparison.Ordinal);
            root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_VELDRATH_QUEST_EVIDENCE")??".phase-evidence/VeldrathQuestPolish_20261209",diagnostic?"ExteriorDiagnostic":"FullJourney");
            var caseName=TestContext.CurrentContext.Test.Name;
            bool movie=caseName.StartsWith("Film",StringComparison.Ordinal);
            if(movie){
                if(Environment.GetEnvironmentVariable("EDRATH_PILGRIM")!="1")Assert.Ignore("Local campaign checkpoints and encoder required");
                measurements=new Measurements();visited.Clear();attackNames.Clear();errors.Clear();walked=0;nextDodge=0;nextSample=0;
                firstDungeon=int.Parse(caseName.Substring(4));root+="/"+caseName;adventure=true;
            }
            Directory.CreateDirectory(root);
            priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=root+"/Save";AppearanceProfileStore.TestRoot=root+"/Appearance";
            var savedSource=Environment.GetEnvironmentVariable("EDRATH_ADVENTURE_RESUME_SAVE");if(movie)savedSource=".phase-evidence/WeaponFinish_20261213/Runs/art-replay-Staff-"+firstDungeon+"/Journey/FullJourney/BeforeDungeon-"+firstDungeon+".json";
            resume=!string.IsNullOrEmpty(savedSource);
            if(resume)
            {
                Assert.That(adventure,Is.True);if(!movie)Assert.That(int.TryParse(Environment.GetEnvironmentVariable("EDRATH_ADVENTURE_FIRST_DUNGEON"),out firstDungeon)&&firstDungeon>=0&&firstDungeon<4,Is.True);
                Assert.That(Path.GetFullPath(savedSource).StartsWith(Path.GetFullPath(".phase-evidence")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),Is.True,"Only the authenticated local QA checkpoint is copied");
                string destination=root+"/Save/Campaign/campaign.json";Assert.That(File.Exists(destination),Is.False);Directory.CreateDirectory(Path.GetDirectoryName(destination));var bytes=File.ReadAllBytes(savedSource);File.WriteAllBytes(destination,bytes);Assert.That(File.ReadAllBytes(destination),Is.EqualTo(bytes));
                var loaded=new SaveStore(destination).Load();Assert.That(loaded.Success,Is.True,loaded.Detail);resumedSnapshot=loaded.Data;resumeSanctuary=Environment.GetEnvironmentVariable("EDRATH_ADVENTURE_FINISH_SANCTUARY")=="1";
                if(resumeSanctuary){Assert.That(firstDungeon,Is.EqualTo(3));Assert.That(resumedSnapshot.sceneId,Is.EqualTo(PhaseSevenScenes.SanctuaryId));Assert.That(resumedSnapshot.restPointId,Is.EqualTo("sanctuary-threshold"));Assert.That(resumedSnapshot.canonicalVeldrath.sanctuaryCleared,Is.EqualTo(3));Assert.That(resumedSnapshot.canonicalVeldrath.totemMask,Is.EqualTo(7));Assert.That(resumedSnapshot.canonicalVeldrath.coreClaimed,Is.False);}
                else if(firstDungeon>0&&resumedSnapshot.sceneId==PhaseSevenScenes.LocalDungeonId(firstDungeon-1)){resumeCompletedDungeon=true;Assert.That(resumedSnapshot.restPointId,Is.EqualTo(PhaseSevenScenes.LocalRestId(firstDungeon-1,true)));}
                else{Assert.That(resumedSnapshot.sceneId,Is.EqualTo(PhaseSevenScenes.ReferenceId));if(!branchOnly)Assert.That(resumedSnapshot.restPointId,Is.EqualTo("veldrath-town-plaza").Or.EqualTo(VeldrathRegionalLocations.EntranceRestId(firstDungeon)));Assert.True(Bootstrap.CanResumeCampaign(loaded),"An actual supported checkpoint, never edited progress");}
                for(int d=0;d<firstDungeon;d++)Assert.That(resumedSnapshot.canonicalVeldrath.Regional.clearedEncounters[d],Is.EqualTo(3),"A carried victory must come from the actual save");
                File.WriteAllText(root+"/ResumeSource.txt",Path.GetFullPath(savedSource)+"\nUnmodified copy of the actual prior play run; no edited progress fields.\n");
            }
            Application.logMessageReceived+=ConsoleLog;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<Edrath.UI.MainMenuView>()!=null,"Normal Boot/menu");
            if(masterFull&&!resume){var menu=Object.FindAnyObjectByType<Edrath.UI.MainMenuView>();menu.BeginButton.onClick.Invoke();yield return null;var difficulty=Object.FindAnyObjectByType<Edrath.UI.CampaignDifficultyView>();difficulty.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="DifficultyIntermediate").onClick.Invoke();yield return null;var creator=Object.FindAnyObjectByType<Edrath.UI.CharacterCreatorView>();creator.NameInput.text="Viaje "+testWeapon;var choice=creator.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="ChooseWeapon");for(int n=0;n<(int)testWeapon;n++)choice.onClick.Invoke();creator.SelectCompleteOutfit("original");creator.ConfirmButton.onClick.Invoke();Assert.True(Bootstrap.Instance.IsPrologue);}
            else {if(!resume)Bootstrap.Instance.SetStartingWeapon(testWeapon);Assert.That(resume?Bootstrap.Instance.ContinueCampaign():diagnostic||adventure?Bootstrap.Instance.BeginCampaign():Bootstrap.Instance.BeginPrologue(),Is.True);}Log(masterFull&&!resume?"normal-ui-new-game-with-difficulty-and-prologue":resume?"normal-continue-authentic-town-checkpoint":diagnostic?"diagnostic-existing-campaign-entry-not-full-intro":adventure?"adventure-existing-campaign-entry-no-prologue":"normal-new-game");
        }
        IEnumerator BindWorld(string scene)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();return world!=null&&world.Ready&&quests!=null&&quests.Ready&&!Bootstrap.Instance.Scenes.IsLoading&&world.gameObject.scene.path==scene;},"Campaign binding "+scene);
            var arrival=Object.FindAnyObjectByType<VeldrathCityArrival>();if(arrival!=null&&arrival.Prepared&&!arrival.Completed){float deadline=Time.realtimeSinceStartup+150;while(!arrival.Completed){arrival.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);Assert.Less(Time.realtimeSinceStartup,deadline,"Natural city arrival timeline");yield return null;}Assert.False(arrival.Skipped,"Do not bypass the arrival");Assert.That(arrival.WalkingFallbacks,Is.EqualTo(0));Log("arrival-complete voices="+arrival.NarrationLinesPlayed+" cart="+arrival.CartTravelled+" walk="+arrival.WalkTravelled);}
            if(masterFull&&!resume&&!initialArrivalVerified&&scene==PhaseSevenScenes.Reference){Assert.NotNull(arrival);Assert.True(arrival.Completed);Assert.False(arrival.Skipped);Assert.That(arrival.WalkingFallbacks,Is.EqualTo(0));initialArrivalVerified=true;Log("arrival-natural-complete voices="+arrival.NarrationLinesPlayed+" walk="+arrival.WalkTravelled);}
            H.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);H.Arena.Binding.OrbitControl.ResumeWorld();yield return Wait(()=>H.Arena.Player.enabled&&!H.Arena.Player.InputSuspended,"Cinematic releases normal controls",15);
            Assert.That(C.AutomaticEncounters,Is.True,"Production automatic encounters remain enabled");
            if(measuredVitals!=null)measuredVitals.Damaged-=Damaged;if(measuredUse!=null)measuredUse.Committed-=Used;
            if(measuredWorld!=null){measuredWorld.Offered-=Contact;measuredWorld.ProjectileLaunched-=PlayerLaunch;}if(measuredCombat!=null)measuredCombat.AttackReleased-=Released;measuredWorld=H.Arena.PlayerCombat.World;measuredCombat=H.Arena.PlayerCombat;measuredWorld.Offered+=Contact;measuredWorld.ProjectileLaunched+=PlayerLaunch;measuredCombat.AttackReleased+=Released;
            measuredVitals=H.Arena.PlayerVitals;measuredUse=H.Actor.Use;measuredVitals.Damaged+=Damaged;measuredUse.Committed+=Used;
            var listener=Object.FindObjectsByType<AudioListener>().FirstOrDefault(a=>a.isActiveAndEnabled);if(listener!=null){audio=listener.GetComponent<VeldrathJourneyAudioProbe>()??listener.gameObject.AddComponent<VeldrathJourneyAudioProbe>();audio.Arm(root+"/Audio-"+quests.SceneCode+"-"+(sceneVisits++)+".wav");}
            H.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);H.Arena.Binding.OrbitControl.UsePreviousMode(false);H.Arena.Binding.OrbitControl.ResumeWorld();H.Arena.Player.BindInput(input,null);input.Move=Vector2.zero;input.Press=InputCommand.None;previous=H.Actor.transform.position;Log("scene-ready");
        }
        void Move(ProtagonistController actor,Vector3 goal)
        {var delta=Vector3.ProjectOnPlane(goal-actor.transform.position,Vector3.up);var move=delta.normalized*Mathf.Clamp01(delta.magnitude/.6f);input.Move=new Vector2(move.x,move.z);}
        Vector2 AvoidWall(Vector3 goal,Vector3 finalGoal)
        {
            var actor=H.Arena.Player;var s=actor.Settings;var start=actor.transform.position;
            var desired=Vector3.ProjectOnPlane(goal-start,Vector3.up).normalized;var toward=Vector3.ProjectOnPlane(finalGoal-start,Vector3.up).normalized;
            bool Clear(Vector3 direction)
            {
                var bottom=start+Vector3.up*(s.Radius+s.StepHeight+s.SkinWidth);var top=start+Vector3.up*(s.Height-s.Radius+s.StepHeight);
                foreach(var hit in Physics.CapsuleCastAll(bottom,top,s.Radius-.02f,direction,.85f,s.GroundLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.collider.transform.IsChildOf(actor.transform)&&hit.normal.y<Mathf.Cos(s.SlopeLimit*Mathf.Deg2Rad))return false;
                return true;
            }
            if(desired.sqrMagnitude<.01f)return Vector2.zero;if(Clear(desired))return new Vector2(desired.x,desired.z);
            Vector3 best=Vector3.zero;float score=float.NegativeInfinity;
            foreach(float angle in new[]{35f,-35f,70f,-70f,105f,-105f,140f,-140f})
            {var direction=Quaternion.Euler(0,angle,0)*desired;if(!Clear(direction))continue;float value=Vector3.Dot(direction,toward)+.2f*Vector3.Dot(direction,desired);if(value>score){score=value;best=direction;}}
            return new Vector2(best.x,best.z);
        }
        void DumpGeometry(Vector3 goal,EnemyActor enemy)
        {
            var rows=new List<string>();var actor=H.Arena.Player;rows.Add("actor="+actor.transform.position+" goal="+goal+" enemy="+enemy.transform.position+" radius="+actor.Settings.Radius+" step="+actor.Settings.StepHeight+" slope="+actor.Settings.SlopeLimit+" timeScale="+Time.timeScale);
            foreach(var p in new[]{actor.transform.position,goal,enemy.transform.position})foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,30,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
            {string hierarchy=hit.collider.name;for(var t=hit.collider.transform.parent;t!=null;t=t.parent)hierarchy=t.name+"/"+hierarchy;rows.Add("ground query="+p+" hit="+hit.point+" collider="+hierarchy+" type="+hit.collider.GetType().Name+" bounds="+hit.collider.bounds);}
            foreach(var sprite in actor.GetComponentsInChildren<SpriteRenderer>(true))rows.Add("sprite "+sprite.name+" enabled="+sprite.enabled+" active="+sprite.gameObject.activeInHierarchy+" layer="+sprite.gameObject.layer+" alpha="+sprite.color.a+" asset="+(sprite.sprite!=null?sprite.sprite.name:"null")+" bounds="+sprite.bounds);
            File.WriteAllLines(root+"/GeometryStall-"+fights+".txt",rows);
        }
        VeldrathRiverNetwork.Bridge PhysicalBridge(Vector3 p)
        {
            var net=Object.FindAnyObjectByType<VeldrathGround>()?.RegionalSurface?.RiverTerrain;
            if(net!=null)foreach(var b in net.Bridges)if(b.TryHeight(new Vector2(p.x,p.z),out _))return b;return null;
        }
        bool OnBridge()
        {var p=H.Actor.transform.position;var b=PhysicalBridge(p);return b!=null&&b.TryHeight(new Vector2(p.x,p.z),out float y)&&Mathf.Abs(p.y-y)<.3f;}
        Queue<Vector3> BridgeAccess(Vector3 target)
        {
            var b=PhysicalBridge(target);if(b==null||OnBridge())return null;
            var points=new Vector3[b.Left.Length];for(int i=0;i<points.Length;i++)points[i]=(b.Left[i]+b.Right[i])*.5f;
            int start=(Vector3.ProjectOnPlane(points[0]-H.Actor.transform.position,Vector3.up).sqrMagnitude<Vector3.ProjectOnPlane(points[points.Length-1]-H.Actor.transform.position,Vector3.up).sqrMagnitude)?0:points.Length-1;
            int goal=0;float distance=float.MaxValue;for(int i=0;i<points.Length;i++){float d=Vector3.ProjectOnPlane(points[i]-target,Vector3.up).sqrMagnitude;if(d<distance){distance=d;goal=i;}}
            int step=start==0?1:-1;var outward=Vector3.ProjectOnPlane(points[start]-points[start+step],Vector3.up).normalized;
            var entry=points[start]+outward*2.5f;entry=Object.FindAnyObjectByType<VeldrathGround>().At(new Vector2(entry.x,entry.z));
            var queue=new Queue<Vector3>();queue.Enqueue(entry);for(int i=start;;i+=step){queue.Enqueue(points[i]);if(i==goal)break;}
            Log("physical-bridge-entry "+b.Id+" start="+start+" target-section="+goal+" staging="+entry);return queue;
        }
        bool FollowBridge(Queue<Vector3> queue)
        {
            while(queue!=null&&queue.Count>0&&Vector3.ProjectOnPlane(queue.Peek()-H.Actor.transform.position,Vector3.up).magnitude<.35f&&Mathf.Abs(queue.Peek().y-H.Actor.transform.position.y)<.35f)queue.Dequeue();
            if(queue==null||queue.Count==0)return false;input.Move=AvoidWall(queue.Peek(),queue.Peek());return true;
        }
        IEnumerator PrologueWalk(ProtagonistController actor,Vector3 goal,PrologueContactDirector contact=null)
        {
            Log("prologue-walk-start "+goal);
            Assert.That(NavMesh.SamplePosition(actor.transform.position,out var from,1.5f,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(goal,out var to,2,NavMesh.AllAreas),Is.True);
            var route=new NavMeshPath();NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,route);Assert.That(route.status,Is.EqualTo(NavMeshPathStatus.PathComplete));
            float deadline=Time.realtimeSinceStartup+50;
            foreach(var point in route.corners.Skip(1))while(Vector3.ProjectOnPlane(point-actor.transform.position,Vector3.up).magnitude>.24f)
            {if(contact!=null&&contact.Started){input.Move=Vector2.zero;yield break;}Move(actor,point);Assert.That(ReferenceEquals(actor.InputSource,input),Is.True,"Prologue driver remains bound");Assert.False(actor.InputSuspended,"Unexpected prologue input suspension");Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Authored prologue walking route "+goal+" at "+actor.transform.position);yield return null;}
            input.Move=Vector2.zero;Log("prologue-walk-arrived "+actor.transform.position);yield return null;
        }
        IEnumerator Prologue()
        {
            yield return Wait(()=>Object.FindAnyObjectByType<PrologueExplorationBinding>()?.Ready==true&&!PrologueTransitionHost.InProgress&&!Bootstrap.Instance.Scenes.IsLoading,"Full opening timeline, no seeking",240);
            var binding=Object.FindAnyObjectByType<PrologueExplorationBinding>();var actor=binding.Player;Log("prologue-focus-before suspended="+actor.InputSuspended);binding.OrbitControl.ApplyApplicationFocus(true);binding.OrbitControl.UsePreviousMode(false);binding.OrbitControl.ResumeWorld();yield return Wait(()=>!actor.InputSuspended,"Prologue focus acquisition",15);actor.BindInput(input,null);Log("prologue-focus-acquired");
            // Read-only route-query mesh from the existing prologue acceptance harness.
            // It does not move the motor, alter colliders, open gates or grant progress.
            var reference=JsonUtility.FromJson<NavigationReference>(File.ReadAllText(".phase-evidence/PrologueProduction_20261208/RuinsNavigationQuery.json"));prologueQuery=NavMesh.AddNavMeshData(UnityEditor.AssetDatabase.LoadAssetAtPath<NavMeshData>(reference.assetPath));Assert.That(prologueQuery.valid,Is.True);
            var contact=Object.FindAnyObjectByType<PrologueContactDirector>();var interactions=Object.FindAnyObjectByType<PrologueInteractionDirector>();
            var points=Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToArray();Assert.That(points.Length,Is.EqualTo(20));
            for(int n=0;n<points.Length;n++)
            {
                yield return PrologueWalk(actor,points[n],contact);
                if(n==14)
                {
                    var lever=interactions.Targets.Single(t=>t.Kind==PrologueInteractionKind.Mechanism);yield return PrologueWalk(actor,lever.Approach.position);
                    float deadline=Time.realtimeSinceStartup+5;while(Vector3.Dot(actor.transform.forward,Vector3.ProjectOnPlane(lever.Anchor.position-actor.transform.position,Vector3.up).normalized)<.95f){var face=(lever.Anchor.position-actor.transform.position).normalized;input.Move=new Vector2(face.x,face.z)*.1f;Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
                    input.Move=Vector2.zero;yield return null;interactions.Rescan();Assert.That(lever.TryInteract(),Is.True);yield return Wait(()=>interactions.Gate.Phase==PrologueGatePhase.Open,"Real prologue lever",12);Log("prologue-mechanism");
                }
            }
            yield return PrologueWalk(actor,contact.Approach.position,contact);yield return Wait(()=>contact.Started,"Physical contact approach",10);
            if(prologueQuery.valid)prologueQuery.Remove(); // Do not leave the editor query mesh resident during production campaign setup.
            yield return Wait(()=>Bootstrap.Instance.IsWorldCampaign&&!Bootstrap.Instance.Scenes.IsLoading&&!PrologueTransitionHost.InProgress,"Normal contact and campaign handoff",180);Log("contact-handoff");
        }
        bool Route(Vector3 point,float radius,out Vector3 goal,out NavMeshPath route)
        {
            route=null;goal=point;if(!NavMesh.SamplePosition(H.Actor.transform.position,out var from,2,NavMesh.AllAreas))return false;
            float best=float.MaxValue,partialBest=float.MaxValue;Vector3 partialGoal=point;NavMeshPath partialRoute=null;
            var source=H.Sources.FirstOrDefault(s=>s!=null&&Vector3.Distance(s.transform.position,point)<.05f);
            for(int i=0;i<16;i++)
            {
                var desired=point+Quaternion.Euler(0,i*22.5f,0)*Vector3.back*radius;if(!NavMesh.SamplePosition(desired,out var hit,1.1f,NavMesh.AllAreas))continue;
                if(Vector3.ProjectOnPlane(hit.position-point,Vector3.up).magnitude>radius+1.1f)continue;
                var start=hit.position+Vector3.up;var end=source!=null?point+Vector3.up*.6f:point+Vector3.up+(hit.position-point).normalized*.65f;
                if(Physics.RaycastAll(start,(end-start).normalized,Vector3.Distance(start,end),H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore).Any(h=>!h.collider.transform.IsChildOf(H.Actor.transform)&&(source==null||!h.collider.transform.IsChildOf(source.transform))))continue;
                var p=new NavMeshPath();if(!NavMesh.CalculatePath(from.position,hit.position,NavMesh.AllAreas,p))continue;
                if(p.status==NavMeshPathStatus.PathPartial&&p.corners.Length>1){var last=p.corners[p.corners.Length-1];float remaining=Vector3.ProjectOnPlane(last-point,Vector3.up).magnitude,progress=Vector3.ProjectOnPlane(last-from.position,Vector3.up).magnitude;if(progress>40&&remaining<Vector3.ProjectOnPlane(point-from.position,Vector3.up).magnitude-20&&remaining<partialBest){partialBest=remaining;partialGoal=last;partialRoute=p;}continue;}
                if(p.status!=NavMeshPathStatus.PathComplete)continue;
                float length=0;for(int c=1;c<p.corners.Length;c++)length+=Vector3.Distance(p.corners[c-1],p.corners[c]);if(length>=best)continue;best=length;route=p;goal=hit.position;
            }
            if(route==null&&partialRoute!=null){route=partialRoute;goal=partialGoal;}return route!=null;
        }
        bool ArrivedOnSupportingSurface(Vector3 goal)
        {
            var here=H.Actor.transform.position;
            if(Vector3.ProjectOnPlane(goal-here,Vector3.up).magnitude>.3f)return false;
            if(Mathf.Abs(goal.y-here.y)<=.4f)return true;
            // Entrance dressing adds a real walkable ramp above the older query mesh.
            // Accept only a physically supported arrival, never a different bridge deck.
            return Physics.RaycastAll(goal+Vector3.up*1.5f,Vector3.down,3,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)
                .Any(h=>!h.collider.transform.IsChildOf(H.Actor.transform)&&h.normal.y>.6f&&Mathf.Abs(h.point.y-here.y)<.2f&&Mathf.Abs(h.point.y-goal.y)<1);
        }
        bool UseOwnedSurvivalSupply()
        {
            if(H.Actor.Use.Phase!=InventoryUsePhase.Idle)return true;
            if(H.Actor.Use.HasPoison?.Invoke()==true&&H.Actor.Session.Count("potion.antidote")>0&&H.Actor.Use.TryUse("potion.antidote"))return true;
            return H.Arena.PlayerVitals.Health.Fraction<.6f&&H.Actor.Session.Count("potion.health")>0&&H.Actor.Use.TryUse("potion.health");
        }
        IEnumerator Walk(Vector3 target,float radius=1.25f)
        {
            bool routed=Route(target,radius,out var goal,out var route);
            if(!routed){float ready=Time.realtimeSinceStartup+10;while(!routed&&Time.realtimeSinceStartup<ready){yield return null;routed=Route(target,radius,out goal,out route);}if(!routed){var lines=new List<string>{"actor="+H.Actor.transform.position+" target="+target};if(NavMesh.SamplePosition(H.Actor.transform.position,out var a,2,NavMesh.AllAreas)&&NavMesh.SamplePosition(target,out var b,2,NavMesh.AllAreas)){var p=new NavMeshPath();NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,p);lines.Add("direct path="+p.status+" corners="+string.Join(";",p.corners.Select(c=>c.ToString())));}File.WriteAllLines(root+"/RouteUnavailable.txt",lines);}}
            Assert.That(routed,Is.True,"Connected physical route to "+target+" from "+H.Actor.transform.position);Log("walk-start "+target);
            float deadline=Time.realtimeSinceStartup+900;int corner=1;float progressAt=Time.time;var progress=H.Actor.transform.position;Queue<Vector3> bridgeWalk=null;
            while(!ArrivedOnSupportingSurface(goal))
            {
                Assert.That(H.Arena.PlayerVitals.Alive,Is.True,"Player died while walking");Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Walk deadline "+target);
                UseOwnedSurvivalSupply();
                if(H.Arena.State==ArenaState.Fighting){input.Move=Vector2.zero;yield return Fight();Assert.That(Route(target,radius,out goal,out route),Is.True,"Route after genuine encounter");corner=1;bridgeWalk=null;progressAt=Time.time;progress=H.Actor.transform.position;}
                var points=route.corners;while(corner<points.Length-1&&Vector3.ProjectOnPlane(points[corner]-H.Actor.transform.position,Vector3.up).magnitude<.32f)corner++;
                var toward=corner<points.Length?points[corner]:goal;
                if(bridgeWalk==null||bridgeWalk.Count==0)bridgeWalk=BridgeAccess(toward);
                if(!FollowBridge(bridgeWalk))input.Move=AvoidWall(toward,goal);
                walked+=Vector3.ProjectOnPlane(H.Actor.transform.position-previous,Vector3.up).magnitude;previous=H.Actor.transform.position;
                if((H.Actor.transform.position-progress).sqrMagnitude>1){progress=H.Actor.transform.position;progressAt=Time.time;}
                if(Time.time-progressAt>=9){
                    var here=H.Actor.transform.position;var lines=new List<string>{"actor="+here+" goal="+goal+" corner="+toward+" input="+input.Move+" collisions="+H.Arena.Player.Motor.Collisions};
                    foreach(var c in Physics.OverlapSphere(here+Vector3.up,4,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)){
                        string hierarchy=c.name;for(var t=c.transform.parent;t!=null;t=t.parent)hierarchy=t.name+"/"+hierarchy;lines.Add(hierarchy+" "+c.GetType().Name+" "+c.bounds);}
                    File.WriteAllLines(root+"/WalkStall.txt",lines);VeldrathCapture.Render(H.Arena.Binding.CameraRig.Output,root+"/WalkStall.png",1440,900);
                }
                Assert.That(Time.time-progressAt,Is.LessThan(9),"Actual motor blocked at "+H.Actor.transform.position+" goal "+goal+" corner "+corner);
                yield return null;
            }
            input.Move=Vector2.zero;yield return null;if(H.Arena.State==ArenaState.Fighting)yield return Fight();yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Interaction recovery",15);
            if(route.status==NavMeshPathStatus.PathPartial){Log("long-query-stage-walked normally; requery target "+target);yield return Walk(target,radius);}
        }
        IEnumerator Fight()
        {
            var started=Time.time;var wallStart=Time.realtimeSinceStartup;damageAtFight=measurements.damage;int usesAtFight=measurements.committedUses,impactStart=measurements.weaponImpacts.Count,parriesBefore=H.Arena.PlayerCombat.Parries;
            attackNames.Clear();bool phaseTwo=false;var seen=new HashSet<EnemyActor>();bool bossCaptured=false,phaseCaptured=false,impactCaptured=false;
            Log("encounter-start "+H.Arena.WaveIndex);float end=Time.realtimeSinceStartup+(diagnostic?180:300),nextAttack=0,chargeUntil=0,retryStrongAfter=0,stuckAt=Time.time;var progressed=H.Actor.transform.position;bool captured=false,parryHeld=false;float parryHoldUntil=0,orbitSign=1;Queue<Vector3> bridgeWalk=null;
            while(H.Arena.State==ArenaState.Fighting)
            {
                Assert.That(H.Arena.PlayerVitals.Alive,Is.True,"Real combat defeated player; no artificial heal/kill fixture");Assert.That(Time.realtimeSinceStartup,Is.LessThan(end),"Real encounter deadline");
                bool bossLive=H.Arena.Actors.Any(a=>a!=null&&a.Vitals.Alive&&a.Definition.Role==EnemyRole.Boss);bool needCounter=testWeapon==Edrath.Weapons.WeaponKind.Rapier&&!(bossLive?measurements.weaponImpacts.Skip(impactStart):measurements.weaponImpacts).Any(h=>h.StartsWith(quests.SceneCode+"\tRapier\tSpecial\t",StringComparison.Ordinal));
                var enemy=H.Arena.Actors.Where(a=>a!=null&&a.Vitals.Alive).OrderBy(a=>needCounter?(a.Definition.Attacks.Any(x=>x.Delivery==EnemyDelivery.Melee)?0:1):a.Definition.Role==EnemyRole.Support?0:1).ThenBy(a=>(a.transform.position-H.Actor.transform.position).sqrMagnitude).FirstOrDefault();if(enemy==null){yield return null;continue;}
                foreach(var a in H.Arena.Actors.Where(a=>a!=null)){seen.Add(a);phaseTwo|=a.Brain.Phase==2;if(a.Attack.Stage!=EnemyAttackStage.Idle&&a.Attack.Current!=null)attackNames.Add(a.Definition.Id+":"+a.Attack.Current.Label);}
                if(enemy.Definition.Role==EnemyRole.Boss&&!bossCaptured){bossCaptured=true;Capture("Boss-"+quests.SceneCode+"-start");audio?.Arm(root+"/Audio-Boss-"+quests.SceneCode+".wav");}
                if(bossCaptured&&phaseTwo&&!phaseCaptured){phaseCaptured=true;Capture("Boss-"+quests.SceneCode+"-phase2");}
                if(bossCaptured&&!impactCaptured&&enemy.Attack.Stage==EnemyAttackStage.Active&&enemy.Attack.Elapsed>enemy.Attack.Current.Windup+.5f){impactCaptured=true;Capture("Boss-"+quests.SceneCode+"-active");}
                Assert.That(ReferenceEquals(H.Arena.Player.InputSource,input),Is.True,"Driver input remains bound");Assert.That(H.Arena.Player.InputSuspended,Is.False,"Unexpected gameplay modal during ordinary combat");
                var aim=Vector3.ProjectOnPlane(enemy.transform.position-H.Actor.transform.position,Vector3.up);input.Aim=aim.normalized;
                float height=enemy.transform.position.y-H.Actor.transform.position.y;
                bool clear=!Physics.Linecast(H.Arena.PlayerCombat.Muzzle,enemy.Muzzle,out var cover,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)||cover.collider.transform.IsChildOf(enemy.transform);
                var hurt=enemy.GetComponent<CapsuleCollider>().bounds;float muzzleY=H.Arena.PlayerCombat.Muzzle.y;bool verticalShot=muzzleY>=hurt.min.y&&muzzleY<=hurt.max.y+.1f;
                bool melee=testWeapon==Edrath.Weapons.WeaponKind.Axe||testWeapon==Edrath.Weapons.WeaponKind.Rapier;float standoff=melee?EnemyCollisionVolumes.Shape(enemy.Definition).HurtRadius+.72f:testWeapon==Edrath.Weapons.WeaponKind.Bow?8f:4.5f;
                bool approach=!clear||!verticalShot||aim.magnitude>(melee?standoff+.25f:standoff+3f)||Mathf.Abs(height)>.65f||Time.time-stuckAt>1.5f;
                var side=Vector3.Cross(Vector3.up,aim.normalized)*orbitSign;
                var goal=approach?enemy.transform.position-aim.normalized*(!verticalShot||Mathf.Abs(height)>.65f?1.1f:standoff):H.Actor.transform.position+side*(melee?.65f:1.5f)+(aim.magnitude<(melee?standoff-.15f:standoff)?-aim.normalized*(melee?.5f:1.8f):Vector3.zero);
                string pathState="NoSample";
                if(NavMesh.SamplePosition(H.Actor.transform.position,out var origin,1.5f,NavMesh.AllAreas)&&NavMesh.SamplePosition(goal,out var hit,1.5f,NavMesh.AllAreas))
                {var p=new NavMeshPath();NavMesh.CalculatePath(origin.position,hit.position,NavMesh.AllAreas,p);pathState=p.status.ToString();if(p.status==NavMeshPathStatus.PathComplete&&p.corners.Length>0){int corner=0;while(corner<p.corners.Length-1&&Vector3.ProjectOnPlane(p.corners[corner]-H.Actor.transform.position,Vector3.up).magnitude<.55f)corner++;goal=p.corners[corner];}else goal=H.Actor.transform.position;}
                if(bridgeWalk==null||bridgeWalk.Count==0)bridgeWalk=BridgeAccess(enemy.transform.position);
                if(!FollowBridge(bridgeWalk))input.Move=OnBridge()&&!approach?Vector2.zero:AvoidWall(goal,enemy.transform.position);
                if((H.Actor.transform.position-progressed).sqrMagnitude>.16f){progressed=H.Actor.transform.position;stuckAt=Time.time;}
                if(Time.time-stuckAt>2&&!captured){captured=true;orbitSign=-orbitSign;DumpGeometry(goal,enemy);H.Arena.Binding.CameraRig.SnapToTarget();VeldrathCapture.Render(H.Arena.Binding.CameraRig.Output,root+"/EncounterStall-"+fights+".png",1440,900);}
                input.Released=InputCommand.None;if(chargeUntil>0&&Time.time>=chargeUntil){input.Held=InputCommand.None;input.Released=InputCommand.AttackStrong;chargeUntil=0;}
                bool usingItem=UseOwnedSurvivalSupply();
                if(!usingItem&&H.Arena.PlayerVitals.Mana.Fraction<.2f&&H.Actor.Session.Count("potion.mana")>0)usingItem=H.Actor.Use.TryUse("potion.mana");
                bool defending=adventure&&!needCounter&&!usingItem&&H.Arena.Actors.Any(a=>a!=null&&a.Vitals.Alive&&a.Attack.Stage==EnemyAttackStage.Windup&&a.Attack.Current!=null&&a.Attack.Elapsed>a.Attack.Current.Windup*.55f&&Vector3.Distance(a.transform.position,H.Actor.transform.position)<10);
                if(defending){if(chargeUntil>0||H.Arena.PlayerCombat.IsCharging){input.Released|=InputCommand.AttackStrong;retryStrongAfter=Time.time+2;}input.Held=InputCommand.None;chargeUntil=0;nextAttack=Time.time+.25f;input.Move=AvoidWall(H.Actor.transform.position+side*3,enemy.transform.position);if(Time.time>=nextDodge){input.Press|=InputCommand.Dodge;nextDodge=Time.time+.08f;}}
                // Test driver seeks one legitimate counter per dungeon. It sends normal
                // block input once near the end of a real enemy windup; it never opens
                // the counter window, changes a hit or grants invulnerability itself.
                input.Held&=~InputCommand.Block;
                if(needCounter&&!H.Arena.PlayerCombat.CounterAvailable&&!usingItem&&chargeUntil<=0){
                    bool close=enemy.Attack.Current!=null&&aim.magnitude<enemy.Attack.Current.Range+.1f;
                    if(close&&!H.Arena.Player.GetComponent<CharacterActions>().Busy){
                        input.Move=new Vector2(aim.normalized.x,aim.normalized.z)*.25f;
                        float untilContact=enemy.Attack.Current.Windup-enemy.Attack.Elapsed;
                        var choreography=enemy.GetComponent<EnemyRepertoireDriver>();
                        if(enemy.Attack.Current.Delivery==EnemyDelivery.Choreography&&choreography!=null&&choreography.Running)
                            untilContact=choreography.ImpactBeats.Select(b=>enemy.Attack.Current.Windup+b.x*enemy.Attack.Current.ActiveSeconds-enemy.Attack.Elapsed).Where(t=>t>=-.04f).DefaultIfEmpty(999).Min();
                        bool imminent=untilContact>=-.04f&&untilContact<.055f;
                        bool hold=imminent||parryHeld&&Time.time<parryHoldUntil;
                        if(hold){input.Held|=InputCommand.Block;if(!parryHeld){input.Press|=InputCommand.Block;parryHoldUntil=Time.time+.14f;}}parryHeld=hold;
                    }else parryHeld=false;
                }else parryHeld=false;
                if(!usingItem&&(!needCounter||H.Arena.PlayerCombat.CounterAvailable)&&chargeUntil<=0&&clear&&verticalShot&&Mathf.Abs(height)<.8f&&Time.time>=nextAttack&&aim.magnitude<(melee?standoff+.65f:12)){var combat=H.Arena.PlayerCombat;bool specialReady=combat.CaptureState(Time.time).SpecialCooldownRemaining[(int)testWeapon]<=0;bool specialSeen=measurements.weaponImpacts.Skip(impactStart).Any(h=>h.StartsWith(quests.SceneCode+"\t"+testWeapon+"\tSpecial\t",StringComparison.Ordinal));bool specialRange=testWeapon!=Edrath.Weapons.WeaponKind.Bow||Mathf.Abs(aim.magnitude-8)<1.2f;var move=(combat.CounterAvailable||(!specialSeen||combat.Activations%7==5)&&testWeapon!=Edrath.Weapons.WeaponKind.Rapier)&&specialReady&&specialRange?InputCommand.Special:combat.Activations%5==3&&Time.time>=retryStrongAfter?InputCommand.AttackStrong:InputCommand.AttackBasic;if(move==InputCommand.AttackStrong&&combat.Definition.ChargesStrong){input.Held=InputCommand.AttackStrong;chargeUntil=Time.time+.9f;}input.Press|=move;nextAttack=Time.time+.19f;}
                if(Time.realtimeSinceStartup>=nextSample){nextSample=Time.realtimeSinceStartup+2;Log("combat hp="+H.Arena.PlayerVitals.Health.Value+" enemy="+enemy.Definition.Id+" hp="+enemy.Vitals.Health.Value+" enemyPos="+enemy.transform.position+" range="+aim.magnitude+" height="+height+" clear="+clear+" goal="+goal+" path="+pathState+" action="+H.Arena.Player.GetComponent<CharacterActions>().Action+" casts="+H.Arena.PlayerCombat.Activations+" weapon="+H.Arena.PlayerCombat.Equipped+" parries="+H.Arena.PlayerCombat.Parries+" block="+H.Arena.PlayerCombat.Blocking+" phase="+enemy.Attack.Stage+" attackTime="+enemy.Attack.Elapsed+" message="+H.Arena.PlayerCombat.LastMessage+" mana="+H.Arena.PlayerVitals.Mana.Value+" collision="+H.Arena.Player.Motor.Collisions);}
                yield return null;
            }
            input.Move=Vector2.zero;input.Press=input.Held=input.Released=InputCommand.None;Assert.True(H.Arena.PlayerVitals.Alive,"The real encounter defeated the player; no recovery or victory is granted");fights++;yield return Wait(()=>!H.Arena.Player.GetComponent<CharacterActions>().Busy,"Fight recovery",15);quests.SyncExistingCampaign();Log("encounter-complete "+H.Arena.WaveIndex);
            measurements.fights.Add(new FightRecord{scene=quests.SceneCode,playerImpacts=measurements.weaponImpacts.Skip(impactStart).ToArray(),parries=H.Arena.PlayerCombat.Parries-parriesBefore,enemies=seen.Where(a=>a!=null).Select(a=>a.Definition.Id).ToArray(),attacks=attackNames.ToArray(),seconds=Time.time-started,wallSeconds=Time.realtimeSinceStartup-wallStart,damage=measurements.damage-damageAtFight,uses=measurements.committedUses-usesAtFight,boss=bossCaptured,phaseTwo=phaseTwo});
            if(bossCaptured)Capture("Boss-"+quests.SceneCode+"-defeated");SaveMeasurements();
        }
        IEnumerator VisitNodes(int chain)
        {
            for(int pass=0;pass<5;pass++)
            {
                bool changed=false;
                foreach(var node in quests.Catalogue.nodes.Where(n=>n.scene==quests.SceneCode&&(chain<0||n.chain==chain)).OrderBy(n=>Vector3.ProjectOnPlane(quests.NodePositions[n.id]-H.Actor.transform.position,Vector3.up).sqrMagnitude))
                {
                    if(visited.Contains(node.id)||!quests.NodeAvailable(node)||node.choices.Length>0&&!quests.RequirementsMet(node.choices[0].requires)||!Route(quests.NodePositions[node.id],1.25f,out _,out _))continue;
                    // Follow the documented ventilation objective before touring optional
                    // graves in still-toxic deeper chambers. No production gate is changed.
                    if(adventure&&quests.SceneCode=="d2"&&C.Facts.Regional.mechanismProgress[2]<3&&quests.NodePositions[node.id].z>40)continue;
                    if(adventure&&quests.SceneCode=="d3"&&quests.NodePositions[node.id].z>((C.Facts.totemMask&1)==0?22:C.Facts.totemMask!=7?46:float.MaxValue))continue;
                    yield return Walk(quests.NodePositions[node.id]);
                    bool opened=quests.OpenNode(node.id);
                    if(!opened){
                        input.Move=Vector2.zero;
                        yield return new WaitForSeconds(.55f);
                        yield return Walk(quests.NodePositions[node.id],.72f);
                        yield return null;
                        opened=quests.OpenNode(node.id);
                    }
                    Assert.That(opened,Is.True,"Real dialogue range/line of sight "+node.id);
                    if(quests.Investigating)VeldrathQuestJourney.SolveTrace(quests,node.id);
            if(quests.FieldWorkPending){Assert.That(quests.Choose(0),Is.True,"Physical field operation "+node.id);yield return Wait(()=>!quests.FieldWorkBusy,"Operation commits through existing animation",10);Assert.That(quests.Session.VeldrathFact(node.eventId),Is.True,"Work really completed "+node.id);}else if(node.choices.Length>0&&!quests.Session.VeldrathFact("choice."+node.id))Assert.That(quests.Choose(0),Is.True,"Preferred positive branch "+node.id);
                    Log("read "+node.id);visited.Add(node.id);H.Panel.Close();yield return null;changed=true;
                }
                if(!changed)break;
            }
        }

        IEnumerator PrepareDungeonAccess(int chain)
        {
            yield return VisitNodes(chain);int[] mapping={1,2,4,6};int i=mapping[chain];
            if(!quests.Session.VeldrathFact("prep"+chain+".resource"))
            {
                var resource=C.ExteriorContent.Resources[i];var source=H.Sources.First(x=>x.PersistentId==resource.Id);yield return Walk(source.transform.position);Assert.That(source.TryCollect(H.Actor),Is.True,"Collect actual preparation resource "+source.PersistentId);yield return null;quests.SyncExistingCampaign();Log("preparation-resource "+chain);
            }
            if(!quests.Session.VeldrathFact("prep"+chain+".clear"))
            {
                yield return Walk(C.ExteriorContent.Zones[i].Centre,.5f);if(!quests.Session.VeldrathFact("prep"+chain+".clear")){Assert.That(C.TryStartRegionalEncounter(i),Is.True);yield return Fight();}quests.SyncExistingCampaign();
            }
            yield return VisitNodes(chain);Assert.That(C.RegionalMissionEntryAllowed(chain),Is.True,"Access earned through main and preparation quests "+chain);
        }
        IEnumerator Rest(bool force=false)
        {
            if(adventure&&!force&&H.Arena.PlayerVitals.Health.Fraction>.75f&&H.Arena.PlayerVitals.Mana.Fraction>.4f&&H.Actor.Session.SkillPoints==0)yield break;
            Edrath.Persistence.RestPoint point=null;
            yield return Wait(()=>{point=world.RestPoints.Where(p=>Route(p.transform.position,1,out _,out _)).OrderBy(p=>(p.transform.position-H.Actor.transform.position).sqrMagnitude).FirstOrDefault();return point!=null;},"Reachable real rest route after scene navigation becomes available",20);
            File.AppendAllText(root+"/RestRoutes.tsv",quests.SceneCode+"\t"+point.Id+"\t"+Vector3.Distance(point.transform.position,H.Actor.transform.position)+"\t"+string.Join(";",world.RestPoints.Select(p=>p.Id+"="+Route(p.transform.position,1,out _,out _)))+"\n");
            yield return Walk(point.transform.position,1);while(H.Actor.Session.SkillPoints>0)Assert.That(H.Actor.Session.Allocate(0),Is.True,"Spend only legitimately earned vitality points");Assert.That(world.TryRest(point,out var error),Is.True,error);Log("actual-rest "+point.Id);yield return null;
        }
        IEnumerator Encounter(int number)
        {
            if(C.Completed>=number)yield break;yield return Walk(world.EncounterTriggers[number-1],.5f);yield return Wait(()=>H.Arena.State==ArenaState.Fighting||C.Completed>=number,"Automatic encounter "+number,10);if(H.Arena.State==ArenaState.Fighting)yield return Fight();Assert.That(C.Completed,Is.GreaterThanOrEqualTo(number));
        }
        IEnumerator Mechanism(Vector3 point,Func<bool> act,string label)
        {yield return Walk(point);Assert.That(act(),Is.True,label);H.Panel.Close();yield return null;quests.SyncExistingCampaign();Log(label);}
        IEnumerator TownServices(int visit)
        {
            foreach(var kind in new[]{Edrath.Phase6.ResourceSourceKind.Merchant,Edrath.Phase6.ResourceSourceKind.Workbench,Edrath.Phase6.ResourceSourceKind.Blacksmith})
            {
                var source=H.Sources.Where(s=>s!=null&&s.Kind==kind&&s.PersistentId.StartsWith("campaign:f9:town0:",StringComparison.Ordinal)).First();
                yield return Walk(source.transform.position,2);Assert.That(H.Stations.Open(source),Is.True,"Town service reached normally "+kind);yield return null;
                string supply=H.Actor.Session.Count("potion.mana")<3?"potion.mana":"potion.health";
                string item=kind==Edrath.Phase6.ResourceSourceKind.Blacksmith?InventoryRuntimeBinding.WeaponId(testWeapon):supply;H.Stations.Select(item);yield return null;
                if(testWeapon==Edrath.Weapons.WeaponKind.Bow&&kind==Edrath.Phase6.ResourceSourceKind.Merchant)while(H.Arena.PlayerCombat.Ammunition.Count<90&&H.Actor.Session.Count("material.coins")>=5){int prior=H.Arena.PlayerCombat.Ammunition.Count,coins=H.Actor.Session.Count("material.coins");var arrowButton=H.Stations.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="BuyArrows"&&b.gameObject.activeInHierarchy);Assert.True(arrowButton.interactable,"Existing merchant ammunition action is usable");arrowButton.onClick.Invoke();yield return null;Assert.That(H.Actor.Session.Count("material.coins"),Is.EqualTo(coins-5));Assert.That(H.Arena.PlayerCombat.Ammunition.Count,Is.EqualTo(Mathf.Min(prior+10,H.Arena.PlayerCombat.Ammunition.Maximum)));Log("actual-arrow-purchase count="+(H.Arena.PlayerCombat.Ammunition.Count-prior)+" paid=5");}
                string action=kind==Edrath.Phase6.ResourceSourceKind.Blacksmith?"UpgradeBranch0":kind==Edrath.Phase6.ResourceSourceKind.Workbench?"CraftRecipe":"BuyProduct";
                var button=H.Stations.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b=>b.name==action&&b.gameObject.activeInHierarchy);
                if(button!=null&&button.interactable&&(kind!=Edrath.Phase6.ResourceSourceKind.Merchant||H.Actor.Session.Count(item)<3)){int coins=H.Actor.Session.Count("material.coins"),count=H.Actor.Session.Count(item);button.onClick.Invoke();yield return null;Assert.That(H.Stations.LastResult,Does.Contain("completada"));Log("actual-service-transaction "+kind+" item="+item+" coins-spent="+(coins-H.Actor.Session.Count("material.coins"))+" gained="+(H.Actor.Session.Count(item)-count)+" "+H.Stations.LastResult);}
                Capture("Town-"+visit+"-"+kind);H.Panel.Close();yield return null;
            }
            yield return Rest(true);Assert.That(world.LoadSaved(),Is.True,"Actual town save reload");yield return null;
            // Carving updates after the presentation disables the unlocked sanctuary veil.
            yield return new WaitForSeconds(.5f);
            if(visit==0||visit==3)for(int dungeon=0;dungeon<4;dungeon++)
            {
                var pad=world.RestPoints.Single(p=>p.Id==VeldrathRegionalLocations.EntranceRestId(dungeon));
                bool start=NavMesh.SamplePosition(H.Actor.transform.position,out var from,.8f,NavMesh.AllAreas),end=NavMesh.SamplePosition(pad.transform.position,out var to,.8f,NavMesh.AllAreas);var route=new NavMeshPath();
                bool connected=start&&end&&NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,route)&&route.status==NavMeshPathStatus.PathComplete;
                bool locked=dungeon==3&&!C.Facts.sliceSanctuaryAccess&&C.Facts.PreviousDungeonsCompleted<3;
                File.AppendAllText(root+"/ReturnPads.tsv",dungeon+"\t"+pad.transform.position+"\t"+start+"\t"+end+"\t"+connected+"\tlocked="+locked+"\n");
                if(!locked&&!connected){var lines=new List<string>{"pad="+pad.transform.position+" path="+route.status+" corners="+string.Join(";",route.corners.Select(p=>p.ToString()))};foreach(var threshold in Object.FindObjectsByType<DungeonThresholdPresentation>()){lines.Add("veil="+(threshold.SanctuaryVeil!=null&&threshold.SanctuaryVeil.activeSelf)+" barrier="+(threshold.SanctuaryBarrier!=null&&threshold.SanctuaryBarrier.enabled)+" obstacle="+(threshold.SanctuaryObstacle!=null&&threshold.SanctuaryObstacle.enabled));foreach(var entry in threshold.Entries.Where(e=>e.Index==dungeon))lines.AddRange(entry.Approach.Select(p=>"approach="+p));}File.WriteAllLines(root+"/UnconnectedPad-"+dungeon+".txt",lines);}
                Assert.That(start&&end&&Route(pad.transform.position,1,out _,out _),Is.True,"A long query may require physical stages to the return pad "+dungeon);
            }
            var life=Object.FindAnyObjectByType<UrbanLifeDirector>();Assert.That(life,Is.Not.Null);Assert.That(life.Ready,Is.True);Assert.That(life.Residents.Count,Is.GreaterThanOrEqualTo(10));
            File.AppendAllLines(root+"/TownResidents.tsv",life.Residents.Select(r=>visit+"\t"+r.name+"\t"+r.Activity+"\t"+r.DistanceTravelled+"\t"+r.CompletedStops+"\t"+r.Agent.isOnNavMesh));
            Assert.That(life.Residents.Where(r=>!r.Definition.Conversing).Any(r=>r.DistanceTravelled>1),Is.True,"Retained town routines still move around the carved furniture");
            var townRest=world.RestPoints.Single(p=>p.Id=="veldrath-town-plaza");Assert.That(world.RestPanel.Open(townRest),Is.True);yield return null;
            Assert.That(world.RestPanel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text=="Plaza del asentamiento"),Is.True);Capture("Town-"+visit+"-rest");world.RestPanel.Close();yield return null;
            RecordTown(visit);
            Snapshot("town-"+visit);Capture("Town-"+visit+"-return");Log("town-roundtrip-services "+visit);
        }
        void SeedActualVisitedFacts()
        {foreach(var node in quests.Catalogue.nodes)if(!string.IsNullOrEmpty(node.eventId)&&quests.Session.VeldrathFact(node.eventId)&&(node.choices.Length==0||quests.Session.VeldrathFact("choice."+node.id)))visited.Add(node.id);}
        [UnityTest,Timeout(900000)]public IEnumerator FinishAuthenticSanctuaryVictoryAndReturnToTown()
        {
            Assert.That(resumeSanctuary,Is.True);yield return BindWorld(PhaseSevenScenes.Sanctuary);SeedActualVisitedFacts();
            Assert.That(C.Facts.BossDefeated,Is.True);Assert.That(C.Completed,Is.EqualTo(3));Assert.That(H.Actor.Session.Experience,Is.EqualTo(resumedSnapshot.inventory.experience));Snapshot("resumed-real-sanctuary-victory");Log("saved-boss-victory-continued-no-new-fight");
            yield return Walk(new Vector3(0,.08f,63));Assert.That(C.ClaimCore(),Is.True);Assert.That(C.ClaimCore(),Is.False);quests.SyncExistingCampaign();Capture("Core-claimed");yield return VisitNodes(3);
            yield return Rest(true);Assert.That(world.LoadSaved(),Is.True);yield return null;
            yield return Walk(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);yield return BindWorld(PhaseSevenScenes.Reference);
            yield return VisitNodes(3);yield return TownServices(4);Snapshot("roundtrip-3");Log("dungeon-roundtrip-complete 3");
            yield return VisitNodes(-1);var remaining=quests.Catalogue.quests.Where(q=>(q.type=="Principal"||q.id.EndsWith(":preparation"))&&!quests.Session.QuestComplete(q.id)).Select(q=>q.id+" "+q.name).ToArray();File.WriteAllLines(root+"/Unresolved.txt",remaining);Assert.That(remaining,Is.Empty);
            Assert.That(C.Facts.RegionCompleted,Is.True);Assert.That(H.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));int xp=H.Actor.Session.Experience;quests.Session.ResolveVeldrathQuests(quests.Catalogue);Assert.That(H.Actor.Session.Experience,Is.EqualTo(xp));Snapshot("campaign-complete");
            File.WriteAllText(root+"/Result.json","{\"success\":true,\"completedDungeons\":1,\"carriedDungeons\":3,\"postVictoryContinuation\":true,\"executedBossFights\":0,\"actualSavedBossVictorySource\":\"ContinuedRun-15\",\"questCatalogue\":74,\"driverTeleports\":0,\"progressFixtures\":false,\"humanBalanceApproval\":false}");
        }
        [UnityTest,Timeout(180000)]public IEnumerator SanctuaryGateTracksAuthenticSavedProgress()
        {
            Assert.That(resume&&!resumeSanctuary,Is.True);yield return BindWorld(PhaseSevenScenes.Reference);Assert.That(resumedSnapshot.canonicalVeldrath.coreClaimed,Is.True);
            var threshold=Object.FindObjectsByType<DungeonThresholdPresentation>().Single(t=>t.gameObject.scene==world.gameObject.scene);
            yield return Wait(()=>threshold.Ready&&!threshold.SanctuaryBarrier.enabled,"Complete save opens the legitimate sanctuary gate",15);
            var earlier=new SaveStore(Path.GetFullPath(".phase-evidence/VeldrathAdventure_20261211/Checkpoints/ContinuedRun-05/Town-2.json")).Load();Assert.That(earlier.Success,Is.True);Assert.That(C.RestoreSnapshot(earlier.Data),Is.True);
            yield return Wait(()=>threshold.SanctuaryBarrier.enabled&&threshold.SanctuaryVeil.activeSelf,"Earlier real progress relocks the actual gate",15);Assert.That(H.Actor.Session.Experience,Is.EqualTo(earlier.Data.inventory.experience));Assert.That(C.Facts.PreviousDungeonsCompleted,Is.EqualTo(2));Assert.That(H.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(0));
            Assert.That(C.RestoreSnapshot(resumedSnapshot),Is.True);yield return Wait(()=>!threshold.SanctuaryBarrier.enabled&&!threshold.SanctuaryVeil.activeSelf,"Actual complete save restores access without new rewards",15);
            Assert.That(H.Actor.Session.Experience,Is.EqualTo(resumedSnapshot.inventory.experience));Assert.That(H.Actor.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Capture("Town-complete-restored");Snapshot("restored-complete");
            File.WriteAllText(root+"/SavedProgressGateResult.json","{\"success\":true,\"realCompleteSaveOpened\":true,\"realEarlierSaveRelocked\":true,\"completeSaveRestored\":true,\"experienceUnchanged\":true,\"uniqueCore\":1,\"fixtureProgress\":false}");
        }
        [UnityTest,Timeout(180000)]public IEnumerator SanctuaryAccessNavigationFromActualTownSave()
        {
            Assert.That(resume&&firstDungeon==3,Is.True);yield return BindWorld(PhaseSevenScenes.Reference);yield return new WaitForSeconds(1);
            var threshold=Object.FindObjectsByType<DungeonThresholdPresentation>().First(t=>t.gameObject.scene==world.gameObject.scene);var entry=threshold.Entries.Single(e=>e.Index==3);
            Assert.That(NavMesh.SamplePosition(H.Actor.transform.position,out var from,2,NavMesh.AllAreas),Is.True);var lines=new List<string>{"portal="+entry.Portal+" outward="+entry.Outward,"ready="+threshold.Ready+" enabled="+threshold.enabled+" active="+threshold.gameObject.activeInHierarchy};lines.AddRange(Object.FindObjectsByType<DungeonExteriorSector>().Select(s=>"sector="+s.name+" bound="+s.Bound));lines.AddRange(Object.FindObjectsByType<FirstLamentEntrancePresentation>().Select(s=>"first="+s.name+" bound="+s.Bound+" enabled="+s.enabled+" exterior="+s.Exterior));
            foreach(var point in entry.Approach){var route=new NavMeshPath();bool sampled=NavMesh.SamplePosition(point,out var to,2,NavMesh.AllAreas),ok=sampled&&NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,route)&&route.status==NavMeshPathStatus.PathComplete;lines.Add("road="+point+" nav="+to.position+" complete="+ok);if(!ok)foreach(var c in Physics.OverlapSphere(point+Vector3.up,3,H.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore)){string name=c.name;for(var t=c.transform.parent;t!=null;t=t.parent)name=t.name+"/"+name;lines.Add("  "+name+" "+c.GetType().Name+" bounds="+c.bounds);}}
            File.WriteAllLines(root+"/SanctuaryNavigationProbe.txt",lines);
        }
        [UnityTest,Timeout(900000)]public IEnumerator ExteriorEncounterDiagnosticWalksAndFightsNormally()
        {
            yield return BindWorld(PhaseSevenScenes.Reference);yield return Rest();yield return Walk(C.ApothecaryPosition);
            Assert.That(fights,Is.GreaterThan(0),"Physical route triggered and completed a real exterior fight");Log("diagnostic-route-completed fights="+fights);
            File.WriteAllText(root+"/Result.json","{\"success\":true,\"diagnosticCampaignEntry\":true,\"fullNewGameIntro\":false,\"progressFixtures\":false,\"fights\":"+fights+"}");
        }
        [UnityTest,Timeout(7200000)]public IEnumerator NewGameWalksEveryDungeonWithNormalCombatAndNoProgressFixtures()
        {
            if(branchOnly){Assert.True(resume);yield return BindWorld(PhaseSevenScenes.Reference);Assert.That(H.Actor.Session.Experience,Is.EqualTo(resumedSnapshot.inventory.experience),"No XP is granted by continuing a branch");Assert.That(firstDungeon==3?C.Facts.sanctuaryCleared:C.Facts.Regional.clearedEncounters[firstDungeon],Is.EqualTo(0),"The target dungeon has not been cleared");Assert.True(C.RegionalMissionEntryAllowed(firstDungeon),"Prerequisites were earned in the source campaign");SeedActualVisitedFacts();yield return BuyBranchWeapon();}
            if(resumeCompletedDungeon){yield return BindWorld(PhaseSevenScenes.LocalDungeonPath(firstDungeon-1));Assert.That(H.Actor.Session.Experience,Is.EqualTo(resumedSnapshot.inventory.experience),"Continue gives no artificial XP before new interactions");SeedActualVisitedFacts();Assert.That(C.Completed,Is.EqualTo(3),"Only an actual saved victory is continued");var composition=Object.FindObjectsByType<DungeonCompositionPresentation>().First(p=>p.gameObject.scene==world.gameObject.scene);yield return Walk(composition.ExitAnchor);Assert.True(C.TryUseCompletedDungeonExit());yield return BindWorld(PhaseSevenScenes.Reference);yield return VisitNodes(firstDungeon-1);yield return TownServices(firstDungeon);Log("continued-actual-dungeon-victory-returned-to-town");}
            if(!adventure||masterFull&&!resume)yield return Prologue();yield return BindWorld(PhaseSevenScenes.Reference);yield return Rest();
            string trackedId=quests.TrackedQuestId;
            if(resume){if(!resumeCompletedDungeon&&!branchOnly)Assert.That(H.Actor.Session.Experience,Is.EqualTo(resumedSnapshot.inventory.experience),"Continue gives no artificial XP");foreach(var node in quests.Catalogue.nodes)if(!string.IsNullOrEmpty(node.eventId)&&quests.Session.VeldrathFact(node.eventId)&&(node.choices.Length==0||quests.Session.VeldrathFact("choice."+node.id)))visited.Add(node.id);RecordTown(firstDungeon);Snapshot("resumed-town-"+firstDungeon);Capture("Town-"+firstDungeon+"-continued");if(firstDungeon==3&&!branchOnly&&resumedSnapshot.restPointId=="veldrath-town-plaza")yield return TownServices(3);}
            else {yield return Walk(C.ApothecaryPosition);Assert.That(C.TalkToApothecary(),Is.True);Assert.That(C.AcceptApothecaryQuest(),Is.True);H.Panel.Close();yield return null;if(adventure)yield return TownServices(0);var tracked=quests.Catalogue.quests.First(q=>q.type=="Secundaria"&&q.chain==0);Assert.That(quests.Session.TrackVeldrathQuest(tracked),Is.True);trackedId=tracked.id;}
            for(int d=firstDungeon;d<4;d++)
            {
                if(!branchOnly){if(adventure)yield return PrepareDungeonAccess(d);else yield return VisitNodes(d);}
                if(d<3&&!branchOnly&&(C.Facts.Regional.ingredientSourceMask&(1<<d))==0){var source=H.Sources.First(s=>s!=null&&s.PersistentId==CanonicalVeldrathDirector.ApothecarySourceId(d));yield return Walk(source.transform.position);Assert.That(source.TryCollect(H.Actor),Is.True);}
                yield return Rest(true);File.Copy(H.Saves.FilePath,root+"/BeforeDungeon-"+d+".json");yield return Walk(C.RegionalEntrancePosition(d));trackedId=quests.TrackedQuestId;Assert.That(C.TravelRegionalDungeon(d),Is.True);yield return BindWorld(d==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(d));CheckTracking(trackedId);yield return WalkWing();
                yield return VisitNodes(d);yield return Encounter(1);yield return VisitNodes(d);
                if(d==0)foreach(int i in new[]{0,2,1})yield return Mechanism(C.TotemPositions[i],()=>C.InteractSpecial(),"root-totem "+i);
                if(d==1)for(int crossing=0;crossing<3;crossing++){var hint=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers").Hints.First(h=>h.Crossing==crossing&&h.TrueHint);yield return Walk(C.TotemPositions[crossing*2+hint.Route]);Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.FollowCurrentWhisper(),Is.True);yield return null;quests.SyncExistingCampaign();yield return VisitNodes(d);}
                if(d==2)yield return Mechanism(C.TotemPositions[0],()=>C.InteractSpecial(),"pollen-vent0");
                if(d==3){yield return Walk(new Vector3(0,0,23),.1f);input.Move=Vector2.up;yield return new WaitForSeconds(.7f);input.Move=Vector2.zero;Assert.That(H.Arena.State,Is.Not.EqualTo(ArenaState.Fighting),"Closed seal0 door cannot start room2 combat");Log("closed-door-does-not-trigger-next-room distance="+Vector3.ProjectOnPlane(H.Actor.transform.position-world.EncounterTriggers[1],Vector3.up).magnitude);Capture("Sanctuary-first-door-closed");yield return Mechanism(C.TotemPositions[0],()=>C.ActivateTotem(0),"sanctuary-seal0");}
                yield return VisitNodes(d);yield return Rest();yield return Encounter(2);yield return VisitNodes(d);
                if(d==2){yield return Mechanism(C.TotemPositions[1],()=>C.InteractSpecial(),"pollen-vent1-extract");if((C.Facts.Regional.airflowMask&2)!=0)Assert.That(C.InteractSpecial(),Is.True);yield return Mechanism(C.TotemPositions[2],()=>C.InteractSpecial(),"pollen-vent2");}
                if(d==3){yield return Mechanism(C.TotemPositions[1],()=>C.ActivateTotem(1),"sanctuary-seal1");yield return Mechanism(C.TotemPositions[2],()=>C.ActivateTotem(2),"sanctuary-seal2");yield return Mechanism(C.SanctuaryMemoryPosition,()=>C.ExamineSanctuaryMemory(),"sanctuary-memory");}
                else yield return Mechanism(VeldrathDungeonDefinition.Load(d).SecretPosition,()=>C.InteractSpecial(),"legacy-secret");
                yield return VisitNodes(d);yield return Rest();yield return Encounter(3);yield return VisitNodes(d);
                if(d==3){yield return Walk(new Vector3(0,.08f,63));Assert.That(C.ClaimCore(),Is.True);Assert.That(C.ClaimCore(),Is.False);quests.SyncExistingCampaign();yield return VisitNodes(d);}
                trackedId=quests.TrackedQuestId;yield return Rest(true);Assert.That(world.LoadSaved(),Is.True);yield return null;CheckTracking(trackedId);
                var composition=Object.FindObjectsByType<DungeonCompositionPresentation>().FirstOrDefault(p=>p.gameObject.scene==world.gameObject.scene);
                if(adventure&&composition!=null&&C.CompletedDungeonExitAvailable){yield return Walk(composition.ExitAnchor);Assert.That(C.TryUseCompletedDungeonExit(),Is.True,"Existing guardian exit after real victory");}
                else{yield return Walk(C.PortalPosition);Assert.That(C.InteractSpecial(),Is.True);}yield return BindWorld(PhaseSevenScenes.Reference);
                // Matrix cases verify this earned target, its normal exit and a cold
                // Continue. The all-quest campaign separately verifies every town loop.
                if(adventure&&int.TryParse(Environment.GetEnvironmentVariable("EDRATH_ADVENTURE_STOP_AFTER"),out int matrixStop)&&completedDungeons+1>=matrixStop){
                    completedDungeons++;
                    quests.SyncExistingCampaign();yield return Rest(true);int matrixXp=quests.Session.Experience,matrixCoins=quests.Session.Count("material.coins");string matrixIdentity=JsonUtility.ToJson(Bootstrap.Instance.Character);var matrixDifficulty=Bootstrap.Instance.Difficulty;
                    Assert.That(d==3?C.Facts.sanctuaryCleared:C.Facts.Regional.clearedEncounters[d],Is.EqualTo(3),"Target is really cleared before cold Continue");
                    Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Matrix normal menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return BindWorld(PhaseSevenScenes.Reference);
                    Assert.That(quests.Session.Experience,Is.EqualTo(matrixXp));Assert.That(quests.Session.Count("material.coins"),Is.EqualTo(matrixCoins));Assert.That(JsonUtility.ToJson(Bootstrap.Instance.Character),Is.EqualTo(matrixIdentity));Assert.That(Bootstrap.Instance.Difficulty,Is.EqualTo(matrixDifficulty));Assert.That(H.Arena.PlayerCombat.Equipped,Is.EqualTo(testWeapon));Assert.That(d==3?C.Facts.sanctuaryCleared:C.Facts.Regional.clearedEncounters[d],Is.EqualTo(3),"Cold Continue retains the real target victory");
                    if(d==3)Assert.That(quests.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Snapshot("matrix-target-complete");Log("matrix-target-save-menu-continue "+d);
                    File.WriteAllText(root+"/Result.json","{\"success\":true,\"completedDungeons\":"+completedDungeons+",\"targetDungeon\":"+d+",\"coldContinueVerified\":true,\"driverTeleports\":0,\"fixtureProgress\":false,\"fullRegionVerified\":false}");yield break;
                }

                if(d==2){yield return Walk(C.ApothecaryPosition);Assert.That(C.TalkToApothecary(),Is.True);Assert.That(C.DeliverApothecaryIngredients(),Is.True);H.Panel.Close();yield return null;quests.SyncExistingCampaign();}
                yield return VisitNodes(d);yield return Rest();if(adventure)yield return TownServices(d+1);completedDungeons++;Snapshot("roundtrip-"+d);Log("dungeon-roundtrip-complete "+d);
                if(adventure&&int.TryParse(Environment.GetEnvironmentVariable("EDRATH_ADVENTURE_STOP_AFTER"),out int stopAfter)&&completedDungeons>=stopAfter){File.WriteAllText(root+"/Result.json","{\"success\":true,\"completedDungeons\":"+completedDungeons+",\"driverTeleports\":0,\"fullRegionVerified\":false}");yield break;}
            }
            yield return VisitNodes(-1);var remaining=quests.Catalogue.quests.Where(q=>(!adventure||q.type=="Principal"||q.id.EndsWith(":preparation"))&&!quests.Session.QuestComplete(q.id)).Select(q=>q.name+": "+string.Join(",",q.objectives.Where(o=>!quests.Session.VeldrathObjectiveComplete(o)).SelectMany(o=>o.events))).ToArray();File.WriteAllLines(root+"/Unresolved.txt",remaining);Assert.That(remaining,Is.Empty,string.Join("\n",remaining));
            Assert.That(quests.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Assert.That(C.Facts.RegionCompleted,Is.True);int xp=quests.Session.Experience;quests.Session.ResolveVeldrathQuests(quests.Catalogue);Assert.That(quests.Session.Experience,Is.EqualTo(xp));Snapshot("campaign-complete");Log("complete-current-catalogue real-fights="+fights+" metres="+walked+" level="+quests.Session.Level);yield return Rest(true);int coinsAtEnd=quests.Session.Count("material.coins");string identityAtEnd=JsonUtility.ToJson(Bootstrap.Instance.Character);var difficultyAtEnd=Bootstrap.Instance.Difficulty;Assert.True(Bootstrap.Instance.Scenes.TryLoadMenu());yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Final menu");Assert.True(Bootstrap.Instance.ContinueCampaign());yield return BindWorld(PhaseSevenScenes.Reference);Assert.That(quests.Session.Experience,Is.EqualTo(xp));Assert.That(quests.Session.Count("material.coins"),Is.EqualTo(coinsAtEnd));Assert.True(C.Facts.RegionCompleted);Assert.That(quests.Session.Count("quest.nucleus_sap"),Is.EqualTo(1));Assert.That(Bootstrap.Instance.Difficulty,Is.EqualTo(difficultyAtEnd));Assert.That(JsonUtility.ToJson(Bootstrap.Instance.Character),Is.EqualTo(identityAtEnd));Snapshot("continued-campaign-complete");Log("final-menu-continue-preserved-completed-region");
            File.WriteAllText(root+"/Result.json","{\"success\":true,\"questCatalogue\":"+quests.Catalogue.quests.Length+",\"completedDungeons\":"+completedDungeons+",\"carriedDungeons\":"+firstDungeon+",\"startedFromAuthenticTownSave\":"+resume.ToString().ToLowerInvariant()+",\"newGamePrologue\":"+(!adventure||masterFull&&!resume).ToString().ToLowerInvariant()+",\"driverTeleports\":0,\"progressFixtures\":false,\"productionSceneTravelAndCheckpointReload\":true,\"editorPrologueRouteQuery\":"+(!adventure||masterFull&&!resume).ToString().ToLowerInvariant()+", \"automaticEncounters\":true,\"humanBalanceApproval\":false,\"fights\":"+fights+",\"xp\":"+xp+"}");
        }
        [UnityTest,Timeout(240000)]public IEnumerator ControlledEntranceMotorAndSteeringProbe()
        {
            yield return BindWorld(PhaseSevenScenes.Reference);world.AutomaticEncounters=false;C.AutomaticEncounters=false;
            var actor=H.Arena.Player;var start=new Vector3(603.27f,4.97f,180.26f);var goal=new Vector3(603.55f,4.8f,178.4f);
            var rows=new List<string>{"Controlled physics fixture, not a walked campaign. Actor placed at recorded failed position; no progress or reward changes.","direction\tstart\tend\tmetres\tinputSuspended\torbitPaused\tcollisions\tcastHits"};
            foreach(var direction in new[]{new Vector3(.15f,0,-.99f),new Vector3(.69f,0,-.72f),Vector3.back,Vector3.left,Vector3.right,Vector3.forward}){
                input.Move=Vector2.zero;actor.Teleport(start,Quaternion.identity);Physics.SyncTransforms();yield return null;
                var s=actor.Settings;var hits=Physics.CapsuleCastAll(start+Vector3.up*(s.Radius+s.StepHeight+s.SkinWidth),start+Vector3.up*(s.Height-s.Radius+s.StepHeight),s.Radius-.02f,direction.normalized,.85f,s.GroundLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(actor.transform)).Select(h=>h.collider.name+" normal="+h.normal+" distance="+h.distance);
                string hitList=string.Join(";",hits);input.Aim=direction;input.Move=new Vector2(direction.x,direction.z);yield return new WaitForSeconds(1);input.Move=Vector2.zero;rows.Add(direction+"\t"+start+"\t"+actor.transform.position+"\t"+Vector3.ProjectOnPlane(actor.transform.position-start,Vector3.up).magnitude+"\t"+actor.InputSuspended+"\t"+H.Arena.Binding.OrbitControl.IsPaused+"\t"+actor.Motor.Collisions+"\t"+hitList);File.WriteAllLines(root+"/EntranceMotorProbe.tsv",rows);
            }
        }

        [UnityTearDown]public IEnumerator Cleanup()
        {
            closeMovie?.Invoke();closeMovie=null;input.Move=Vector2.zero;input.Press=InputCommand.None;Time.timeScale=1;if(world!=null)H.Panel.Close();
            if(measuredWorld!=null){measuredWorld.Offered-=Contact;measuredWorld.ProjectileLaunched-=PlayerLaunch;}if(measuredCombat!=null)measuredCombat.AttackReleased-=Released;
            if(measuredVitals!=null)measuredVitals.Damaged-=Damaged;if(measuredUse!=null)measuredUse.Committed-=Used;if(root!=null)SaveMeasurements();
            if(prologueQuery.valid)prologueQuery.Remove();
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;Application.logMessageReceived-=ConsoleLog;File.WriteAllLines(root+"/ConsoleErrors.txt",errors);Assert.That(errors,Is.Empty);
        }
    }
}
