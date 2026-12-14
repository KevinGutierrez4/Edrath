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
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Opt-in acceptance driver. Uses the actual controller, weapon/AI clocks and campaign UI.
    // Travel between sampled sites is explicit; no forced damage or artificial enemy death in this journey.
    public sealed class CanonicalAcceptanceJourney
    {
        sealed class Driver:IGameplayInputSource
        {
            public Vector2 Move;public Vector3 Aim=Vector3.forward;public InputCommand Press;
            public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Aim,Press);
            public InputCommand ConsumePressed(){var value=Press;Press=InputCommand.None;return value;}
        }
        [Serializable]public sealed class Sample{public string stage,enemy,action;public float time,health,enemyHealth;public Vector3 position;public int phase;}
        readonly List<Sample> timeline=new List<Sample>();
        readonly Driver input=new Driver();readonly string folder;readonly Action<bool,string> check;readonly bool historicalSlice;
        Bootstrap boot;VeldrathWorldDirector world;InventoryDemoHost host;CanonicalVeldrathDirector canonical;
        public CanonicalAcceptanceJourney(string output,Action<bool,string> assert,bool historicalSliceFixture=false){folder=output;check=assert;historicalSlice=historicalSliceFixture;Directory.CreateDirectory(folder);}
        IEnumerator Wait(Func<bool> ready,string name,float seconds=40){float until=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(name);yield return null;}}
        IEnumerator World(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},"World ready "+path);
            host=world.Host;canonical=world.Canonical;canonical.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(input,null);input.Move=Vector2.zero;input.Press=InputCommand.None;yield return null;
        }
        void At(Vector3 position){input.Move=Vector2.zero;input.Press=InputCommand.None;host.Arena.Player.Teleport(position+Vector3.up*.035f,Quaternion.identity);host.Arena.Binding.CameraRig.SnapToTarget();Physics.SyncTransforms();}
        IEnumerator Shot(string name)
        {
            for(int i=0;i<4;i++)yield return null;yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(Path.Combine(folder,name+(Application.isBatchMode?"-camera-batch.png":"-window.png")),image.EncodeToPNG());Object.Destroy(image);VeldrathCapture.Render(host.Arena.Binding.CameraRig.Output,Path.Combine(folder,name+"-world.png"));
            if(name=="02-explorer-freed"||name=="05-sanctuary-entry"||name=="10-ciervo-phase2")foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(host.Arena.Binding.CameraRig.Output,Path.Combine(folder,name+"-integer-"+size.x+"x"+size.y+".png"),size.x,size.y);
        }
        public IEnumerator Run()
        {
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Main menu");boot=Bootstrap.Instance;
            Object.FindAnyObjectByType<MainMenuView>().BeginButton.onClick.Invoke();yield return null;
            var creator=Object.FindAnyObjectByType<CharacterCreatorView>();check(creator!=null&&creator.LaunchCampaign,"Main menu opens existing campaign creator");creator.ConfirmButton.onClick.Invoke();yield return World(PhaseSevenScenes.Reference);
            if(historicalSlice){canonical.Facts.sliceSanctuaryAccess=true;File.WriteAllText(Path.Combine(folder,"scope-historical-slice.txt"),"Explicit F7 D1-A slice-access fixture for retained regression only. No local dungeon wins or rewards granted. New F9 campaigns require the three local dungeons; this journey does not certify F9 completion.");}
            check(host.IsCampaign&&boot.IsWorldCampaign&&!boot.InCombatDemo,"Normal campaign, no training arsenal");check(host.Arena.PlayerCombat.Equipped==WeaponKind.Staff,"Initial staff chosen through creator");
            check(Object.FindObjectsByType<Bootstrap>().Length==1&&Object.FindObjectsByType<CombatFxPool>().Length==1,"Single Boot and shared CFX/C1/C2 pool");
            var preservedSources=host.Scenario.Sources.Select(s=>s.Id).Concat(new[]{"campaign:merchant:entry","campaign:blacksmith:entry"}).ToArray();
            check(preservedSources.Length==14&&preservedSources.All(id=>host.Sources.Any(s=>s.PersistentId==id))&&host.Sources.Select(s=>s.PersistentId).Distinct().Count()==host.Sources.Count,"All14 original gathering/chest/services preserved without duplicate IDs; regional additions allowed");
            At(canonical.ExplorerPosition+Vector3.back*1.3f);yield return null;
            check(world.Interact(),"Physical explorer interaction");check(host.Actor.Session.QuestAccepted(CanonicalVeldrathDirector.ExplorerQuest),"Explorer quest starts");check(host.Panel.IsOpen&&host.Arena.Player.InputSuspended,"Dialogue owns existing modal input lease");yield return Shot("01-explorer-choice");
            check(canonical.ChooseExplorer(1),"Help branch commits real Mandate decision");yield return Wait(()=>!host.Arena.Player.GetComponent<CharacterActions>().Busy,"Curse recovery");
            check(canonical.FreeExplorer(),"Second interaction physically frees explorer");check(host.Mandate.Session.Has(Edrath.Mandate.CurseEffect.NumbHands),"Help applies Numb Hands");
            check(host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ExplorerQuest)&&canonical.Facts.informationReceived,"Quest concludes with information reward");check(!canonical.FreeExplorer(),"Explorer reward cannot repeat");yield return Shot("02-explorer-freed");
            At(world.RestPoints[0].transform.position);yield return null;check(world.TryRest(world.RestPoints[0],out var restError),"Save at exterior rest: "+restError);
            check(world.LoadSaved()&&canonical.Facts.informationReceived,"Explorer decision survives actual disk load");
            // Existing world resource/service APIs are exercised through their normal interaction panels.
            var herb=host.Sources.First(s=>s.Kind==ResourceSourceKind.Plant);At(herb.transform.position+Vector3.back*.8f);yield return null;check(host.Interact(),"Gather real herb in cumulative campaign");
            foreach(var kind in new[]{ResourceSourceKind.Merchant,ResourceSourceKind.Blacksmith}){var id=kind==ResourceSourceKind.Merchant?"campaign:merchant:entry":"campaign:blacksmith:entry";var source=host.Sources.Single(s=>s.PersistentId==id);At(source.transform.position+Vector3.back*.9f);yield return null;check(host.Interact()&&host.Panel.IsOpen,"Open existing "+kind);host.Panel.Close();}
            yield return Fight(0,"03-exterior-wolves");yield return Fight(1,"04-exterior-corteza");
            At(canonical.PortalPosition+Vector3.back*1.3f);yield return null;check(canonical.Travel(),"Enter separate Sanctuary scene");yield return World(PhaseSevenScenes.Sanctuary);
            check(canonical.Facts.exteriorCleared==2&&canonical.Facts.informationReceived,"Travel preserves exterior and quest progress");check(Object.FindObjectsByType<CombatFxPool>().Length==1,"Dungeon reuses single shared effects pool");yield return Shot("05-sanctuary-entry");
            At(world.RestPoints[0].transform.position);yield return null;check(world.Interact()&&world.RestPanel.Opened,"Entry alcove opens rest rather than exit portal");
            Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="WorldRestSave").onClick.Invoke();check(host.Saves.Load().Success&&host.Saves.Load().Data.sceneId==PhaseSevenScenes.SanctuaryId,"Actual rest button saves Sanctuary checkpoint");host.Panel.Close();
            // Walk the actual motor to the first root gate, including a negative collision control.
            At(new Vector3(0,0,20));input.Move=Vector2.up;yield return new WaitForSeconds(1.5f);input.Move=Vector2.zero;check(host.Actor.transform.position.z<24,"Closed root barrier blocks actual player motor");
            yield return Fight(0,"06-sanctuary-wolves");At(canonical.TotemPositions[0]+Vector3.back*1.1f);yield return null;check(canonical.ActivateTotem(0),"First room releases first root seal");check(!canonical.ActivateTotem(0),"No duplicate totem use");yield return Shot("07-first-seal");
            At(new Vector3(0,0,21));input.Move=Vector2.up;yield return new WaitForSeconds(1.5f);input.Move=Vector2.zero;check(host.Actor.transform.position.z>24,"Open root gate admits same player motor");
            yield return Fight(1,"08-sanctuary-corteza");
            for(int i=1;i<3;i++){At(canonical.TotemPositions[i]+Vector3.back*1.1f);yield return null;check(canonical.ActivateTotem(i),"Root seal "+(i+1));}
            At(world.RestPoints[1].transform.position);yield return null;check(world.TryRest(world.RestPoints[1],out restError),"Save Sanctuary threshold: "+restError);yield return Shot("09-sanctuary-threshold");
            check(world.LoadSaved()&&canonical.Facts.totemMask==7&&canonical.Completed==2,"Disk restore preserves rooms and all seals");
            yield return Fight(2,"10-ciervo");check(canonical.Facts.BossDefeated,"Ciervo victory follows actual weapon impacts and AI combat");
            At(new Vector3(0,0,63));yield return null;check(canonical.ClaimCore(),"Collect unique Núcleo de Savia after victory");check(!canonical.ClaimCore()&&host.Actor.Session.Count("quest.nucleus_sap")==1,"Core is protected against repeated collection");check(host.Actor.Session.QuestComplete("campaign:f7:sanctuary"),"Sanctuary objective is completed");yield return Shot("11-sap-core");
            check(host.Panel.Open(),"Open real inventory after guardian reward");host.Panel.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name=="Category5").onClick.Invoke();yield return Shot("11b-core-inventory");host.Panel.Close();
            At(world.RestPoints[1].transform.position);yield return null;check(world.TryRest(world.RestPoints[1],out restError),"Save victory and core: "+restError);
            check(boot.Scenes.TryLoadMenu(),"Return to main menu");yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu after victory");yield return null;
            check(Object.FindAnyObjectByType<MainMenuView>().ContinueButton.interactable,"Continue recognizes Sanctuary checkpoint");Object.FindAnyObjectByType<MainMenuView>().ContinueButton.onClick.Invoke();yield return World(PhaseSevenScenes.Sanctuary);
            check(canonical.Facts.coreClaimed&&canonical.Facts.BossDefeated&&host.Actor.Session.Count("quest.nucleus_sap")==1,"Menu/Continue retains canonical victory and unique inventory reward");check(!host.Arena.StartNextWave(),"Completed guardian does not respawn");
            At(canonical.PortalPosition+Vector3.forward*1.2f);yield return null;check(canonical.Travel(),"Leave dungeon through return passage");yield return World(PhaseSevenScenes.Reference);
            check(canonical.Facts.coreClaimed&&canonical.Completed==2&&host.Actor.Session.Count("quest.nucleus_sap")==1,"Exterior return preserves cumulative world and inventory");check(canonical.Facts.PreviousDungeonsCompleted==0&&!canonical.Facts.NivoriaUnlocked,"D1 scope never completes prior three dungeons or opens Nivoria");yield return Shot("12-return-to-veldrath");
            File.WriteAllText(Path.Combine(folder,"combat-timeline.json"),JsonUtility.ToJson(new Timeline{samples=timeline},true));
        }
        public IEnumerator Resume()
        {
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Cold main menu");boot=Bootstrap.Instance;
            byte[] saved=File.ReadAllBytes(boot.CampaignSaves.FilePath);check(boot.CampaignSaves.Load().Success,"Fresh process reads canonical campaign");
            check(Object.FindAnyObjectByType<MainMenuView>().ContinueButton.interactable,"Fresh-process Continue is available");Object.FindAnyObjectByType<MainMenuView>().ContinueButton.onClick.Invoke();yield return World(PhaseSevenScenes.Sanctuary);
            check(canonical.Facts.BossDefeated&&canonical.Facts.coreClaimed,"Cold resume restores guardian/core facts");check(host.Actor.Session.Count("quest.nucleus_sap")==1,"Cold resume keeps exactly one Núcleo");check(canonical.Facts.explorerChoice==1&&canonical.Facts.informationReceived,"Cold resume keeps explorer branch");check(host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ExplorerQuest)&&host.Actor.Session.QuestComplete("campaign:f7:sanctuary"),"Cold resume retains both mission completions");check(!host.Arena.StartNextWave(),"Cold completed boss cannot repeat");check(Object.FindObjectsByType<CombatFxPool>().Length==1,"Cold resume has one shared pool");
            check(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(saved),"Continue does not write saved bytes");yield return Shot("01-cold-sanctuary");At(canonical.PortalPosition+Vector3.forward*1.2f);yield return null;check(canonical.Travel(),"Cold resume can leave Sanctuary");yield return World(PhaseSevenScenes.Reference);
            check(canonical.Completed==2&&canonical.Facts.coreClaimed,"Cold exit retains exterior progress");check(!canonical.Facts.NivoriaUnlocked&&canonical.Facts.PreviousDungeonsCompleted==0,"Cold resume preserves D1 scope");check(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(saved),"Travel does not silently overwrite checkpoint");yield return Shot("02-cold-exterior");
        }
        [Serializable]sealed class Timeline{public string method="Injected controller commands; AI and damage enabled. Teleports only between named sites, no forced damage/kills, no weapon upgrades or free resource refills during combat.";public List<Sample> samples;}
        IEnumerator Fight(int wave,string label)
        {
            var spawn=host.Arena.Waves[wave].Enemies[0].Position;At(spawn+Vector3.back*7);yield return null;
            check(host.Arena.StartNextWave(),"Start actual encounter "+label);
            float until=Time.realtimeSinceStartup+180,nextAttack=0,nextSample=0,angle=0;bool phaseSeen=false;int impactsBefore=0;foreach(var enemy in host.Arena.Actors)impactsBefore+=enemy.Vitals.DamageEvents;
            while(host.Arena.State==ArenaState.Fighting)
            {
                if(Time.realtimeSinceStartup>until)throw new TimeoutException("Combat "+label+" playerHP="+host.Arena.PlayerVitals.Health.Value);
                checkAlive();var target=host.Arena.Actors.Where(e=>e!=null&&e.Vitals.Alive).OrderBy(e=>(e.transform.position-host.Actor.transform.position).sqrMagnitude).FirstOrDefault();if(target==null){yield return null;continue;}
                Vector3 aim=Vector3.ProjectOnPlane(target.transform.position-host.Actor.transform.position,Vector3.up);float distance=aim.magnitude;input.Aim=aim.normalized;
                // Move along a local orbit, keeping attacks within the staff's authored range.
                angle+=Time.deltaTime*.22f;Vector3 center=host.Arena.Waves[wave].Enemies[0].Position;
                Vector3 goal=center+new Vector3(Mathf.Sin(angle)*6.8f,0,-Mathf.Cos(angle)*6.8f);
                var move=Vector3.ProjectOnPlane(goal-host.Actor.transform.position,Vector3.up);input.Move=move.magnitude>.5f?new Vector2(move.x,move.z).normalized:Vector2.zero;
                if(distance>11){input.Move=new Vector2(aim.x,aim.z).normalized;}
                if(Time.time>=nextAttack&&distance<13){input.Press|=InputCommand.AttackBasic;nextAttack=Time.time+.19f;}
                if(target.Brain.Phase==2&&!phaseSeen){phaseSeen=true;yield return Shot(label+"-phase2");}
                if(Time.time>=nextSample){nextSample=Time.time+.3f;timeline.Add(new Sample{stage=label,time=Time.time,enemy=target.Definition.Id,phase=target.Brain.Phase,action=target.Attack.Stage+":"+target.Attack.Current?.Label,health=host.Arena.PlayerVitals.Health.Value,enemyHealth=target.Vitals.Health.Value,position=host.Actor.transform.position});}
                yield return null;
            }
            input.Move=Vector2.zero;input.Press=InputCommand.None;check(host.Arena.PlayerVitals.Alive,"Player survives "+label);yield return Wait(()=>!host.Arena.Player.GetComponent<CharacterActions>().Busy,"End encounter recovery");yield return null;
            check(canonical.Completed==wave+1,"Encounter progression "+label);if(wave==2&&canonical.InSanctuary)check(phaseSeen,"Ciervo second phase observed");yield return Shot(label+"-victory");
        }
        void checkAlive(){if(!host.Arena.PlayerVitals.Alive)throw new InvalidOperationException("Acceptance player died during combat; no forced refill used.");}
    }
}
