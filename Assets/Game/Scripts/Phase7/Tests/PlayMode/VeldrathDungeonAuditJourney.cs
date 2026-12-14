using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    // One doorway per fresh Editor process avoids accumulating four regional worlds.
    // Geometry relocations and D4 access are explicit fixtures, never combat victories.
    [Explicit("Process-isolated audit: use .phase-work/VeldrathDungeonsAudit runners in entry/return/arena order; does not belong in an unfiltered Run All.")]
    public sealed partial class VeldrathDungeonAuditJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);
            public InputCommand ConsumePressed()=>InputCommand.None;
        }
        [Serializable]sealed class WalkRow{public Vector3 from,to,actual;public float seconds;}
        [Serializable]sealed class Evidence
        {
            public int dungeon,visibleLegacyPillars,legacyPillars,colliders,renderers,activeRenderers,lights,walks;
            public float frameMedianMs,frameP95Ms;public long allocatedBytes;
            public string scope="Editor batch; Boot/menu and real E at one regional doorway. Teleport only to approach and independent interior geometry sites. D4 access is a synthetic legacy-access flag, not three victories. No combat completion, human art approval, gamepad or native GPU performance claim.";
            public List<WalkRow> routes=new List<WalkRow>();
            public string[] behaviours;public Vector3[] geometrySites;
        }
        readonly Driver driver=new Driver();Evidence evidence;string folder,oldSave,oldAppearance;
        Bootstrap boot;VeldrathWorldDirector world;Keyboard keyboard;InputSettings oldSettings,settings;
        static readonly string[] Paths={PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
        IEnumerator Wait(Func<bool> ready,string label,float seconds=100)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            folder=Environment.GetEnvironmentVariable("EDRATH_DUNGEON_AUDIT_OUTPUT");
            Assert.That(string.IsNullOrEmpty(folder),Is.False,"Fresh C: audit output required");
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
            Directory.CreateDirectory(Bootstrap.TestPersistenceRoot);evidence=new Evidence();Time.timeScale=1;AudioListener.pause=true;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings=settings;keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot/menu");boot=Bootstrap.Instance;
        }
        IEnumerator Ready(string path)
        {
            yield return Wait(()=>{world=Object.FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene.path==path);return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"World ready "+path,150);
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            world.Host.Arena.Player.BindInput(driver,null);yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Arrival released input");
        }
        void Relocate(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.up*.04f,Quaternion.identity);Physics.SyncTransforms();}
        IEnumerator Walk(Vector3 goal)
        {
            var actor=world.Host.Arena.Player;var path=new NavMeshPath();Vector3 start=actor.transform.position;
            yield return Wait(()=>NavMesh.CalculatePath(actor.transform.position,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0,"Complete route to "+goal,15);
            float began=Time.realtimeSinceStartup;
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(actor.transform.position-corner,Vector3.up).magnitude>.3f)
            {
                Assert.That(Time.realtimeSinceStartup-began,Is.LessThan(25),"Motor blocked at "+actor.transform.position+" toward "+goal);
                var delta=corner-actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;
                Assert.That(actor.transform.position.y,Is.GreaterThan(-.15f),"Floor collision");
            }
            driver.Move=Vector2.zero;yield return Wait(()=>actor.RequestedPlanarVelocity.sqrMagnitude<.02f,"Motor stopped",5);
            Assert.That(Vector3.ProjectOnPlane(actor.transform.position-goal,Vector3.up).magnitude,Is.LessThan(.65f),"Arrived at requested route endpoint");
            evidence.routes.Add(new WalkRow{from=start,to=goal,actual=actor.transform.position,seconds=Time.realtimeSinceStartup-began});evidence.walks++;
            Write("Partial.json");
        }
        IEnumerator PressE()
        {
            var reader=Object.FindAnyObjectByType<GameplayInputReader>();Assert.That(reader,Is.Not.Null);
            reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});
            world.Host.Arena.Player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
        }
        IEnumerator Shot(string name,float yaw=0,float pitch=24)
        {
            var rig=world.Host.Arena.Binding.CameraRig;rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(yaw,pitch);
            for(int i=0;i<5;i++)yield return null;
            var canvases=Object.FindObjectsByType<Canvas>().Where(c=>c.enabled).ToArray();
            try{foreach(var c in canvases)c.enabled=false;VeldrathCapture.RenderInteger(rig.Output,folder+"/"+name+".png",1600,900);}
            finally{foreach(var c in canvases)if(c!=null)c.enabled=true;}
        }
        Renderer[] Pillars()=>world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Where(r=>r.name=="RootArchPillar"&&(r.transform.parent.name=="ReturnToVeldrath"||r.transform.parent.name=="SanctuaryPassage"||r.transform.parent.name.StartsWith("RegionalDungeonEntrance_",StringComparison.Ordinal))).ToArray();
        void CheckPillars(bool cleaned)
        {
            var pillars=Pillars();Assert.That(pillars.Length,Is.GreaterThanOrEqualTo(2));
            Assert.That(pillars.All(r=>r.GetComponent<CapsuleCollider>()!=null&&r.GetComponent<CapsuleCollider>().enabled),Is.True,"Retain original collision proxies and technical entrance root");
            if(cleaned)Assert.That(pillars.All(r=>!r.enabled),Is.True,"No provisional marker may render, including after presentation disable");
        }
        void Write(string name)=>File.WriteAllText(folder+"/"+name,JsonUtility.ToJson(evidence,true));
        IEnumerator Entry(int index,bool cleaned)
        {
            evidence.dungeon=index+1;Assert.That(boot.BeginCampaign(),Is.True);yield return Ready(PhaseSevenScenes.Reference);
            var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();yield return Wait(()=>threshold!=null&&threshold.Ready,"Authored thresholds ready");
            if(index==3)
            {
                Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.sliceSanctuaryAccess,Is.False);
                Assert.That(threshold.SanctuaryBarrier.enabled,Is.True,"Fresh campaign Sanctuary remains locked");
                world.Canonical.Facts.sliceSanctuaryAccess=true;yield return null;yield return null;
                Assert.That(threshold.SanctuaryBarrier.enabled,Is.False,"Explicit fixture unlocks only existing access contract");
            }
            CheckPillars(cleaned);var entry=threshold.Entries[index];var ground=Object.FindAnyObjectByType<VeldrathGround>();
            Relocate(ground.At(new Vector2((entry.Portal+entry.Outward*8).x,(entry.Portal+entry.Outward*8).z)));
            yield return Walk(entry.Portal+entry.Outward*1.4f);
            yield return Shot("D"+(index+1)+"-exterior",Mathf.Atan2(-entry.Outward.x,-entry.Outward.z)*Mathf.Rad2Deg,16);
            if(index==0){var presentation=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);presentation.enabled=false;CheckPillars(cleaned);presentation.enabled=true;}
            else{var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==index);sector.enabled=false;CheckPillars(cleaned);sector.enabled=true;}
            Assert.That(world.Canonical.InteractionLabel(),Does.Contain(VeldrathRegionalLocations.DungeonName(index)));
            var inventory=world.Host.Actor.Session.Capture();string before=JsonUtility.ToJson(inventory);
            yield return PressE();yield return Ready(Paths[index]);world.Host.Arena.Player.BindInput(driver,null);
            Assert.That(world.Canonical.Completed,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            var after=world.Host.Actor.Session.Capture();
            File.WriteAllText(folder+"/InventoryBefore.json",before);File.WriteAllText(folder+"/InventoryAfter.json",JsonUtility.ToJson(after));
            // The existing quest adapter legitimately records discovery on entry.
            CollectionAssert.AreEquivalent(new[]{"veldrath:story:enter"+index},after.questFlags.Except(inventory.questFlags).ToArray());
            Assert.That(inventory.questFlags.Except(after.questFlags),Is.Empty,"Prior story facts preserved");
            if(index<3)CollectionAssert.AreEquivalent(new[]{"campaign:f9:dungeon:"+(index+1)},after.acceptedQuests.Except(inventory.acceptedQuests).ToArray());
            after.questFlags=inventory.questFlags;after.acceptedQuests=inventory.acceptedQuests;
            Assert.That(JsonUtility.ToJson(after),Is.EqualTo(before),"Entry cannot give items, currency or victories");
            CheckPillars(cleaned);var art=Object.FindAnyObjectByType<DungeonCompositionPresentation>();yield return Wait(()=>art.Ready,"Interior composition bound");
            if(Environment.GetEnvironmentVariable("EDRATH_DUNGEON_POLISH_VALIDATE")=="1")yield return InspectProductionDressing(index,art);
            var rest=world.RestPoints[0];Relocate(rest.transform.position);yield return null;
            Assert.That(world.TryRest(rest,out var error),Is.True,error);Assert.That(Bootstrap.CanResumeCampaign(boot.CampaignSaves.Load()),Is.True,"Real entry rest produces resumable save");
            string receipt=Path.GetDirectoryName(Path.GetDirectoryName(folder))+"/D"+(index+1)+"-EntrySave.txt";
            if(cleaned)File.WriteAllText(receipt,boot.CampaignSaves.FilePath);
            // The save above precedes all visual relocations. No fixture reaches production saves.
            yield return Shot("D"+(index+1)+"-entrance-interior",0,20);
            var pillars=Pillars();evidence.legacyPillars=pillars.Length;evidence.visibleLegacyPillars=pillars.Count(r=>r.enabled);
            var all=world.gameObject.scene.GetRootGameObjects();var renderers=all.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).ToArray();
            evidence.renderers=renderers.Length;evidence.activeRenderers=renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy);
            evidence.colliders=all.SelectMany(g=>g.GetComponentsInChildren<Collider>(true)).Count();evidence.lights=all.SelectMany(g=>g.GetComponentsInChildren<Light>(true)).Count();
            evidence.behaviours=all.SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>(true)).Where(b=>b!=null).Select(b=>b.GetType().Name).Distinct().OrderBy(s=>s).ToArray();
            // D1 and D2 intentionally have no composition WalkSites: audit their real rooms
            // explicitly instead of treating an empty loop as a successful traversal.
            var sites=art.WalkSites;
            if(index==0)sites=VeldrathDungeonDefinition.Load(0).EncounterTriggers.SelectMany(p=>new[]{p+Vector3.back*3,p+Vector3.forward*3}).ToArray();
            else if(index==1)sites=GroveGroundLayout.Rooms.SelectMany(p=>new[]{p+Vector3.back*3,p+Vector3.forward*3}).ToArray();
            Assert.That(sites.Length,Is.GreaterThanOrEqualTo(2));Assert.That(sites.Length%2,Is.Zero);
            evidence.geometrySites=sites;
            var volumes=Object.FindObjectsByType<PollenExposureVolume>().Where(v=>v.enabled).ToArray();foreach(var v in volumes)v.enabled=false;
            try
            {
                for(int n=0;n<sites.Length;n+=2)
                {
                    Assert.That(NavMesh.SamplePosition(sites[n],out var from,.7f,NavMesh.AllAreas),Is.True);
                    Assert.That(NavMesh.SamplePosition(sites[n+1],out var to,.7f,NavMesh.AllAreas),Is.True);
                    Relocate(from.position);yield return Walk(to.position);yield return Walk(from.position);
                    if(n<6)yield return Shot("D"+(index+1)+"-room-"+(n/2+1),n==2?45:0,28);
                }
            }
            finally{foreach(var v in volumes)if(v!=null)v.enabled=true;}
            // Isolated Editor frame intervals, not standalone/GPU certification.
            var times=new List<float>();for(int n=0;n<90;n++){yield return null;times.Add(Time.unscaledDeltaTime*1000);}times.Sort();
            evidence.frameMedianMs=times[45];evidence.frameP95Ms=times[85];evidence.allocatedBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            var pausedAt=world.Host.Actor.transform.position;Time.timeScale=0;driver.Move=Vector2.up;
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Vector3.Distance(pausedAt,world.Host.Actor.transform.position),Is.LessThan(.001f));
            CheckPillars(cleaned);driver.Move=Vector2.zero;Time.timeScale=1;yield return null;Write("Audit.json");
        }
        IEnumerator Return(int index)
        {
            evidence.dungeon=index+1;string receipt=Path.GetDirectoryName(Path.GetDirectoryName(folder))+"/D"+(index+1)+"-EntrySave.txt";
            Assert.That(File.Exists(receipt),Is.True,"Prior successful entry process save required");string source=File.ReadAllText(receipt);
            Assert.That(source.StartsWith(Path.GetFullPath((Environment.GetEnvironmentVariable("EDRATH_DUNGEON_AUDIT_ROOT")??".phase-evidence/VeldrathDungeonsAudit_20261210")+"/Runs"),StringComparison.OrdinalIgnoreCase),Is.True);
            Directory.CreateDirectory(Path.GetDirectoryName(boot.CampaignSaves.FilePath));File.Copy(source,boot.CampaignSaves.FilePath,false);
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(Paths[index]);CheckPillars(true);
            var inventory=world.Host.Actor.Session.Capture();string before=JsonUtility.ToJson(inventory);
            yield return Walk(world.Canonical.PortalPosition+Vector3.forward*1.3f);yield return PressE();yield return Ready(PhaseSevenScenes.Reference);
            Assert.That(Vector3.Distance(world.Host.Actor.transform.position,world.Canonical.RegionalEntranceRestPosition(index)),Is.LessThan(.25f),"Return uses its matching exterior rest");
            Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(before),"Return preserves inventory exactly");CheckPillars(true);Write("Audit.json");
        }
        IEnumerator MechanismAndArena(int index)
        {
            evidence.dungeon=index+1;
            evidence.scope="Editor batch, Continue from the real prior entry rest. Explicit encounter-checkpoint 2 fixture unlocks mechanisms; no combat wins. Real mechanism adapters, secret claim/save/reload, then actual guardian spawn frozen for art inspection. Guardian pattern binding is not pattern execution or boss balance certification.";
            string receipt=Path.GetDirectoryName(Path.GetDirectoryName(folder))+"/D"+(index+1)+"-EntrySave.txt";
            string source=File.ReadAllText(receipt);Directory.CreateDirectory(Path.GetDirectoryName(boot.CampaignSaves.FilePath));File.Copy(source,boot.CampaignSaves.FilePath,false);
            Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready(Paths[index]);CheckPillars(true);
            var c=world.Canonical;var arena=world.Host.Arena;
            Assert.That(c.Completed,Is.Zero);Assert.That(c.CompletedDungeonExitAvailable,Is.False);
            Assert.That(arena.RestoreEncounterCheckpoint(2),Is.True);yield return null;
            if(index==0)
            {
                var definition=VeldrathDungeonDefinition.Load(0);
                int step=0;bool[] expected={true,false,true,true,true};
                foreach(int t in new[]{0,1,0,2,1})
                {
                    Relocate(definition.MechanismPositions[t]+Vector3.back*1.3f);yield return null;
                    Assert.That(c.InteractSpecial(),Is.EqualTo(expected[step++]),"Mural accepts I/III/II and rejects the premature II");
                }
                Assert.That(c.Facts.Regional.mechanismProgress[0],Is.EqualTo(3));
                Assert.That(world.gameObject.scene.GetRootGameObjects().Single(g=>g.name=="MuralSequenceGate").activeSelf,Is.False);
            }
            else if(index==1)
            {
                for(int crossing=0;crossing<3;crossing++)foreach(bool correct in new[]{false,true})
                {
                    int route=Edrath.Exploration.VeldrathDungeonRules.TrueWhisper(crossing);if(!correct)route=1-route;
                    Relocate(c.TotemPositions[crossing*2+route]+Vector3.back*1.3f);yield return null;
                    Assert.That(c.InteractSpecial(),Is.True);Assert.That(c.DialogueOpen,Is.True);
                    Assert.That(c.FollowCurrentWhisper(),Is.EqualTo(correct));
                    Assert.That(c.Facts.Regional.mechanismProgress[1],Is.EqualTo(crossing+(correct?1:0)));
                }
                Assert.That(Object.FindObjectsByType<GroveHiddenPath>().All(p=>p.GetComponent<Renderer>().enabled),Is.True);
            }
            else if(index==2)
            {
                Relocate(new Vector3(0,0,31));yield return Shot("D3-contamination-active",0,28);
                foreach(int valve in new[]{0,1,1,2})
                {Relocate(c.TotemPositions[valve]+Vector3.back*1.3f);yield return null;Assert.That(c.InteractSpecial(),Is.True);}
                Assert.That(c.Facts.Regional.mechanismProgress[2],Is.EqualTo(3));
                Assert.That(c.Facts.Regional.airflowMask,Is.EqualTo(5));Assert.That(c.Facts.Regional.airflowTouchedMask,Is.EqualTo(7));
                Assert.That(Object.FindObjectsByType<PollenExposureVolume>().All(v=>!v.Toxic),Is.True);
            }
            else
            {
                for(int t=0;t<3;t++){Relocate(c.TotemPositions[t]+Vector3.back*1.3f);yield return null;Assert.That(c.ActivateTotem(t),Is.True);}
                Assert.That(c.Facts.totemMask,Is.EqualTo(7));
                Relocate(c.SanctuaryMemoryPosition+Vector3.back*1.3f);yield return null;
                Assert.That(c.ExamineSanctuaryMemory(),Is.True);Assert.That(c.Facts.Regional.sanctuaryMemoryRevealed,Is.True);world.Host.Panel.Close();
                var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();quests.SyncExistingCampaign();
                Relocate(quests.NodePositions["s.will"]+Vector3.back*1.3f);yield return null;
                Assert.That(quests.OpenNode("s.will"),Is.True);Assert.That(quests.Choose(0),Is.True);world.Host.Panel.Close();
                Assert.That(world.Host.Actor.Session.VeldrathFact("s.secret"),Is.True,"Existing will decision opens the voluntary chamber");
                Assert.That(c.ClaimCore(),Is.False,"Solving seals and memory does not defeat the guardian or grant its core");
            }
            if(index<3)
            {
                Relocate(VeldrathDungeonDefinition.Load(index).SecretPosition+Vector3.back*1.3f);yield return null;
                Assert.That(c.InteractSpecial(),Is.True,"Real secret claim");Assert.That(c.InteractSpecial(),Is.False,"No duplicate secret reward");
            }
            Assert.That(c.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Host.Actor.Session.Count("quest.nucleus_sap"),Is.Zero);
            Relocate(world.RestPoints[0].transform.position);yield return null;
            Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);Assert.That(world.LoadSaved(),Is.True);
            Assert.That(c.Completed,Is.EqualTo(2));if(index<3){Assert.That(c.Facts.Regional.mechanismProgress[index],Is.EqualTo(3));Assert.That(c.LocalSecretRecovered,Is.True);}else{Assert.That(c.Facts.totemMask,Is.EqualTo(7));Assert.That(c.Facts.Regional.sanctuaryMemoryRevealed,Is.True);}
            Assert.That(c.CompletedDungeonExitAvailable,Is.False,"Guardian exit stays sealed after puzzle fixture");
            if(index==3)
            {
                var living=Object.FindAnyObjectByType<LivingDungeonAmbience>();yield return Wait(()=>living.Ready,"Sanctuary geometry binding");
                var altar=living.CollisionRoot.GetComponentsInChildren<BoxCollider>().Single(b=>b.name=="AltarProxy");
                var model=living.GetComponentsInChildren<MeshRenderer>().Single(r=>r.GetComponentsInParent<Transform>().Any(t=>t.name=="Env_15_RootAltar"));
                Physics.SyncTransforms();var covered=altar.bounds;covered.Expand(.002f);
                Assert.That(covered.Contains(model.bounds.min)&&covered.Contains(model.bounds.max),Is.True,"Collision covers the real altar, including the previously exposed depth");
                Assert.That(altar.GetComponents<NavMeshObstacle>().Length,Is.EqualTo(1));Assert.That(altar.GetComponent<NavMeshObstacle>().carving,Is.True);
                yield return Wait(()=>!NavMesh.SamplePosition(new Vector3(0,0,75.5f),out var _,.2f,NavMesh.AllAreas),"Stationary carve excludes the altar mesh",10);
                Relocate(new Vector3(0,0,70));yield return Walk(new Vector3(0,0,78));yield return Walk(new Vector3(0,0,70));
                Relocate(new Vector3(0,0,78));driver.Move=Vector2.down;float until=Time.time+1.2f;while(Time.time<until)yield return null;driver.Move=Vector2.zero;
                yield return Wait(()=>arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Release collision probe");
                Assert.That(arena.Player.transform.position.z,Is.GreaterThanOrEqualTo(model.bounds.max.z+arena.Player.Settings.Radius-.08f),"Real motor stops before entering the visible altar");
                File.WriteAllText(folder+"/AltarCollision.json",JsonUtility.ToJson(new WalkRow{from=altar.bounds.min,to=altar.bounds.max,actual=arena.Player.transform.position},true));
            }
            // Use the approach to the final chamber, clear of its rear altar and props.
            Vector3 centre=index==0?new Vector3(0,0,94):index==1?GroveGroundLayout.Rooms[3]:index==2?BlackPollenLayout.ArenaCenter:new Vector3(0,0,64);
            Assert.That(NavMesh.SamplePosition(centre,out var point,2,NavMesh.AllAreas),Is.True);Relocate(point.position);
            yield return Shot("D"+(index+1)+"-guardian-arena",0,28);
            File.WriteAllLines(folder+"/RenderInventory.txt",world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).Select(r=>{
                var t=r.transform;string name=t.name;while(t.parent!=null){t=t.parent;name=t.name+"/"+name;}
                return name+" | enabled="+r.enabled+" active="+r.gameObject.activeInHierarchy+" | bounds="+r.bounds+" | "+string.Join(";",r.sharedMaterials.Select(m=>m!=null?UnityEditor.AssetDatabase.GetAssetPath(m)+":"+m.shader.name:"NULL"));}));
            Assert.That(arena.StartNextWave(),Is.True);yield return Wait(()=>arena.Actors.Count(a=>a!=null&&a.Vitals.Alive)==1,"Canonical guardian spawned");
            var guardian=arena.Actors.Single(a=>a!=null&&a.Vitals.Alive);string[] ids={"veldrath:vigia-corteza","veldrath:viuda-musgosa","veldrath:sepulturero-micelar","veldrath:ciervo-mil-raices"};Assert.That(guardian.Definition.Id,Is.EqualTo(ids[index]));
            yield return null;
            if(index==0)Assert.That(guardian.GetComponent<VigiaRootWallPattern>(),Is.Not.Null);
            if(index==1)Assert.That(guardian.GetComponent<ViudaIllusionPattern>(),Is.Not.Null);
            if(index==2)Assert.That(guardian.GetComponent<SepultureroSectorPattern>(),Is.Not.Null);
            var at=guardian.transform.position+Vector3.back*7;if(NavMesh.SamplePosition(at,out var view,2,NavMesh.AllAreas))Relocate(view.position);
            Time.timeScale=0;yield return Shot("D"+(index+1)+"-guardian-live-frozen",0,24);CheckPillars(true);
            File.WriteAllText(folder+"/Guardian.json","{\"id\":\""+guardian.Definition.Id+"\",\"alive\":true,\"frozenForCapture\":true,\"combatVictoryClaimed\":false}");
            Write("Audit.json");
        }
        [UnityTest,Timeout(240000)]public IEnumerator ArenaD1()=>MechanismAndArena(0);
        [UnityTest,Timeout(240000)]public IEnumerator ArenaD2()=>MechanismAndArena(1);
        [UnityTest,Timeout(240000)]public IEnumerator ArenaD3()=>MechanismAndArena(2);
        [UnityTest,Timeout(240000)]public IEnumerator ArenaD4()=>MechanismAndArena(3);

        [UnityTest,Timeout(420000)]public IEnumerator BaselineD2()=>Entry(1,false);
        [UnityTest,Timeout(420000)]public IEnumerator EntryD1()=>Entry(0,true);
        [UnityTest,Timeout(420000)]public IEnumerator EntryD2()=>Entry(1,true);
        [UnityTest,Timeout(420000)]public IEnumerator EntryD3()=>Entry(2,true);
        [UnityTest,Timeout(420000)]public IEnumerator EntryD4()=>Entry(3,true);
        [UnityTest,Timeout(240000)]public IEnumerator ReturnD1()=>Return(0);
        [UnityTest,Timeout(240000)]public IEnumerator ReturnD2()=>Return(1);
        [UnityTest,Timeout(240000)]public IEnumerator ReturnD3()=>Return(2);
        [UnityTest,Timeout(240000)]public IEnumerator ReturnD4()=>Return(3);
        [UnityTearDown]public IEnumerator Cleanup()
        {
            driver.Move=Vector2.zero;Time.timeScale=1;if(evidence!=null&&folder!=null)Write("LastState.json");
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");}
            if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            if(oldSettings!=null)UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);
            Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;AudioListener.pause=false;
        }
    }
}
