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
using Edrath.Mandate;
using Edrath.Phase5;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathNativeVerification
    {
        // Same acceptance route can be executed in the main Editor before making
        // the single Windows milestone. All grants/teleports here are test fixtures.
        public static IEnumerator RunUnifiedInTests(string folder)
        {
            var go=new GameObject("UnifiedAcceptanceFixture");Object.DontDestroyOnLoad(go);
            var runner=go.AddComponent<VeldrathNativeVerification>();runner.enabled=false;runner.output=folder;Directory.CreateDirectory(folder);
            try{yield return runner.UnifiedJourney();CheckReport(runner);}
            finally{File.WriteAllText(Path.Combine(folder,"result.json"),JsonUtility.ToJson(runner.report,true));Object.Destroy(go);}
        }
        static void CheckReport(VeldrathNativeVerification runner){runner.report.completed=true;runner.report.utc=DateTime.UtcNow.ToString("O");}
        IEnumerator UnifiedResume()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Reopened process main menu");yield return null;var boot=Bootstrap.Instance;
            byte[] original=File.ReadAllBytes(boot.CampaignSaves.FilePath);var saved=boot.CampaignSaves.Load();CheckThat(Bootstrap.CanResumeCampaign(saved),"Reopened process reads compatible integrated checkpoint");
            var menu=Object.FindAnyObjectByType<MainMenuView>();CheckThat(menu.ContinueButton.interactable,"Reopened process enables Continue");menu.ContinueButton.onClick.Invoke();yield return UnifiedWorld(boot);
            CheckThat(world.CompletedEncounters==saved.Data.referenceWorld.completedEncounters,"Reopened process restores world encounter index");
            CheckThat(host.Arena.PlayerCombat.Equipped==(WeaponKind)saved.Data.weapons.Equipped&&host.Arena.PlayerCombat.Ammunition.Count==saved.Data.weapons.Arrows,"Reopened process restores weapon and arrows");
            CheckThat(boot.Character.Name==saved.Data.character.Name,"Reopened process restores checkpoint identity");
            foreach(var item in saved.Data.inventory.items)CheckThat(host.Actor.Session.Count(item.id)==item.count,"Reopened process inventory item "+item.id);
            CheckThat(host.Mandate.Session.FragmentReceived==saved.Data.mandate.fragmentReceived,"Reopened process restores fragment state");
            CheckThat(Object.FindObjectsByType<CombatFxPool>().Length==1,"Reopened process creates one shared pool");
            CheckThat(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(original),"Continue is read-only and preserves checkpoint bytes");yield return Shot("unified-reopened-process");
        }
        IEnumerator UnifiedWorld(Bootstrap boot)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Unified world, actor, inventory and scene loader");
            host=world.Host;ground=Object.FindAnyObjectByType<VeldrathGround>();world.AutomaticEncounters=false;host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(input,null);yield return null;
        }
        void UnifiedButton(string name)
        {
            var buttons=Object.FindObjectsByType<UnityEngine.UI.Button>().Where(b=>b.name==name&&b.gameObject.activeInHierarchy).ToArray();
            CheckThat(buttons.Length==1&&buttons[0].interactable,"One enabled UI action: "+name);buttons[0].onClick.Invoke();
        }
        IEnumerator UnifiedJourney()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Unified main menu");yield return null;var boot=Bootstrap.Instance;
            CheckThat(!boot.CampaignSaves.Load().Success,"Fresh isolated campaign slot");
            yield return Shot("unified-01-menu");Object.FindAnyObjectByType<MainMenuView>().BeginButton.onClick.Invoke();yield return null;
            var creator=Object.FindAnyObjectByType<CharacterCreatorView>();CheckThat(creator!=null&&creator.LaunchCampaign,"Main menu creator launches campaign");
            for(int i=0;i<3;i++)UnifiedButton("ChooseWeapon");CheckThat(creator.StartingWeapon==WeaponKind.Bow,"Initial bow selected through creator UI");creator.ConfirmButton.onClick.Invoke();yield return UnifiedWorld(boot);
            CheckThat(host.IsCampaign&&boot.IsWorldCampaign&&!boot.InCombatDemo,"Production route is not sandbox");
            CheckThat(host.Saves==boot.CampaignSaves&&ReferenceEquals(host.Mandate.Session,boot.Mandate),"One authoritative save and Mandate session");
            CheckThat(host.Arena.PlayerCombat.Equipped==WeaponKind.Bow&&Enum.GetValues(typeof(WeaponKind)).Cast<WeaponKind>().Count(host.Arena.PlayerCombat.Known)==1,"Only selected initial weapon unlocked");
            CheckThat(host.Actor.Session.Count("material.coins")==0&&host.Sources.Count==14,"No fixture wealth; existing resources plus two services");
            CheckThat(host.Arena.PlayerCombat.CaptureState(Time.time).LegendaryQuestCertified.All(v=>!v),"No trial legendary certification");
            CheckThat(host.Mandate.Session.FragmentReceived,"Fragment active in reference gameplay (not narrative intro)");
            var arsenalHud=host.Arena.Binding.GetComponent<WeaponPrototypeHud>();var beforeTraining=host.Actor.transform.position;arsenalHud.Arena.Enter(false);
            CheckThat(host.Actor.transform.position==beforeTraining&&!arsenalHud.Arena.RequestStrike(),"Campaign cannot enter training fixtures through retained adapters");
            arsenalHud.OpenArsenal();yield return null;var arsenal=Object.FindAnyObjectByType<WeaponArsenalView>();CheckThat(arsenal!=null,"Pause arsenal remains available in campaign");
            CheckThat(!arsenal.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="GrantTrialMaterials"||b.name=="RefillArrows"||b.name=="EnterMelee"||b.name=="EnterRanged"),"Campaign arsenal has no free training grants or teleports");arsenal.Close();yield return null;
            var fx=Object.FindAnyObjectByType<CombatFxDirector>();var cue=host.Mandate.GetComponent<MandateCueBinding>();
            CheckThat(fx!=null&&cue!=null&&cue.Ready&&cue.Pool==fx.Pool&&Object.FindObjectsByType<CombatFxPool>().Length==1,"CFX and C1/C2 share exactly one pool");
            yield return Shot("unified-02-world");
            // Existing authored chest -> real inventory transaction, not a free campaign grant.
            var chest=host.Sources.Single(s=>s.Kind==ResourceSourceKind.Chest);At(new Vector2(chest.transform.position.x,chest.transform.position.z-.8f));
            CheckThat(host.Interact()&&host.Panel.IsOpen,"World chest opens shared modal");
            CheckThat(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",20,false),"Chest transfers authored coins once");CheckThat(!host.Actor.Session.Transfer(chest.PersistentId,"material.coins",1,false),"Empty chest cannot duplicate coins");host.Stations.Close();
            // Explicit isolated fixtures fund coverage of every existing branch. Not a campaign reward.
            CheckThat(host.Actor.Session.Claim("verification:services:materials",0,new[]{new ItemStack("material.coins",1000),new ItemStack("material.basic",30),new ItemStack("material.plant",15)}),"Fixture supplies test funds, basic materials and plants");
            var merchant=host.Sources.Single(s=>s.Kind==ResourceSourceKind.Merchant);At(new Vector2(merchant.transform.position.x,merchant.transform.position.z-.9f));yield return null;
            CheckThat(host.Interact()&&host.Panel.IsOpen&&host.Arena.Player.InputSuspended,"Merchant reached in world; modal acquires input");
            host.Stations.Select("potion.health");int potions=host.Actor.Session.Count("potion.health");UnifiedButton("BuyProduct");CheckThat(host.Actor.Session.Count("potion.health")==potions+1,"Buy button pays and delivers");UnifiedButton("SellProduct");CheckThat(host.Actor.Session.Count("potion.health")==potions,"Sell button consumes and pays");
            host.Arena.PlayerCombat.Ammunition.TrySpend(12);int arrows=host.Arena.PlayerCombat.Ammunition.Count;UnifiedButton("BuyArrows");CheckThat(host.Arena.PlayerCombat.Ammunition.Count==arrows+10,"Merchant replenishes ten paid arrows");
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))if(!host.Arena.PlayerCombat.Known(kind))
            {host.Stations.Select(InventoryRuntimeBinding.WeaponId(kind));UnifiedButton("BuyProduct");CheckThat(host.Actor.Session.Count(InventoryRuntimeBinding.WeaponId(kind))==1,"Purchased weapon inventory: "+kind);CheckThat(host.Actor.EquipWeapon(kind),"Owned weapon equips: "+kind);}
            yield return Shot("unified-03-merchant");host.Stations.Close();CheckThat(!host.Arena.Player.InputSuspended,"Service closes and returns control");
            var smith=host.Sources.Single(s=>s.Kind==ResourceSourceKind.Blacksmith);At(new Vector2(smith.transform.position.x,smith.transform.position.z-.9f));yield return null;
            CheckThat(host.Interact()&&host.Panel.IsOpen,"Blacksmith reached through shared interaction");host.Stations.Select("weapon.axe");UnifiedButton("UpgradeBranch0");CheckThat(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Axe,UpgradeBranch.Offensive)==1,"Blacksmith upgrades actual independent weapon branch");yield return Shot("unified-04-blacksmith");host.Stations.Close();
            var bench=host.Sources.Single(s=>s.Kind==ResourceSourceKind.Workbench);At(new Vector2(bench.transform.position.x,bench.transform.position.z-.9f));yield return null;CheckThat(host.Interact(),"Workbench reached in same world");host.Stations.Select("potion.health");potions=host.Actor.Session.Count("potion.health");UnifiedButton("CraftRecipe");CheckThat(host.Actor.Session.Count("potion.health")==potions+1,"Craft button uses existing recipe");host.Stations.Close();
            At(new Vector2(0,-5));yield return Wait(()=>!host.Actor.GetComponent<CharacterActions>().Busy,"Input recovered after services");
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))
            {
                CheckThat(host.Actor.EquipWeapon(kind),"Equip purchased weapon for motion: "+kind);host.Arena.Player.BindInput(input,null);
                for(int n=0;n<8;n++){float angle=n*Mathf.PI/4;input.Move=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));float until=Time.realtimeSinceStartup+.15f;while(Time.realtimeSinceStartup<until)yield return null;CheckThat(host.Arena.Player.Motor.Velocity.sqrMagnitude>.01f,kind+" input funnel movement "+n);}
                input.Move=Vector2.zero;yield return Wait(()=>Vector3.ProjectOnPlane(host.Arena.Player.Motor.Velocity,Vector3.up).magnitude<.05f,"Release diagonal to rest");
                At(new Vector2(0,-5));yield return null;
                foreach(var resolution in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
                {VeldrathCapture.RenderInteger(host.Arena.Binding.CameraRig.Output,Path.Combine(output,"unified-"+kind+"-"+resolution.x+"x"+resolution.y+"-offscreen.png"),resolution.x,resolution.y);yield return null;}
            }
            yield return UnifiedWeaponContacts(fx);
            At(new Vector2(3,8));CheckThat(world.TryExplorerDecision()||host.Mandate.Session.PendingOrder!=null,"GDD example decision reachable at reference point");CheckThat(host.Mandate.Decide(MandateChoice.Resist),"Player resists through existing decision contract");yield return null;yield return null;CheckThat(host.Mandate.Session.HasConsequence("explorer-information-obtained"),"GDD reference consequence recorded");yield return Shot("unified-05-decision-c1");
            foreach(CurseEffect effect in Enum.GetValues(typeof(CurseEffect)))
            {
                host.Mandate.Session.Restore(new MandateSaveState{fragmentReceived=true});host.Arena.PlayerVitals.RestoreAtRest();yield return null;int before=cue.ActivationAccepted,expired=cue.ExpiryAccepted;
                CheckThat(host.Mandate.Apply("verification:curse:"+effect,0,effect)&&host.Mandate.Session.Has(effect),"Apply existing live curse: "+effect);yield return Wait(()=>cue.ActivationAccepted>before,"C1 cue dispatched");CheckThat(cue.ActivationAccepted==before+1,"Single C1: "+effect);
                VeldrathCapture.Render(host.Arena.Binding.CameraRig.Output,Path.Combine(output,"unified-C1-"+effect+".png"));
                float clock=cue.Pool.SimulationClock;Time.timeScale=0;yield return null;yield return null;CheckThat(cue.Pool.SimulationClock==clock,"Shared pool pauses: "+effect);Time.timeScale=1;
                bool reducible=effect==CurseEffect.NumbHands||effect==CurseEffect.ForcedExhaustion||effect==CurseEffect.BrokenVision||effect==CurseEffect.ExposedMark;int mitigated=cue.MitigationAccepted;
                CheckThat(host.Mandate.Mitigate("verification:mitigation:"+effect,.25f),"Mitigation command accepted: "+effect);yield return null;yield return null;CheckThat(cue.MitigationAccepted==mitigated+(reducible?1:0),"C2 only when existing rules reduce curse: "+effect);
                if(host.Mandate.Session.Has(effect))host.Mandate.Session.Tick(host.Mandate.Session.Remaining(effect)+.1f);yield return Wait(()=>cue.ExpiryAccepted>expired,"Expiry cue dispatched");CheckThat(!host.Mandate.Session.Has(effect)&&cue.ExpiryAccepted==expired+1,"Timer expiry delivers one C2: "+effect);
            }
            // Exercise the appended P0 encounters; lethal hits are explicitly completion
            // fixtures, not a claim that an autonomous player defeated the boss.
            host.Mandate.Session.Restore(new MandateSaveState{fragmentReceived=true});
            for(int n=0;n<host.Arena.Waves.Length;n++)
            {At(new Vector2(world.EncounterTriggers[n].x,world.EncounterTriggers[n].z));host.Arena.PlayerVitals.RestoreAtRest();CheckThat(host.Arena.StartNextWave(),"Start reference encounter "+n);yield return null;foreach(var enemy in host.Arena.Actors){enemy.Brain.enabled=false;enemy.Vitals.ReceiveAt(new DamageHit(100000,host.Actor.gameObject,1,(ulong)(950000+n)),Time.time);}yield return Wait(()=>host.Arena.State!=ArenaState.Fighting,"Deaths complete reference encounter");CheckThat(world.CompletedEncounters==n+1,"Completed encounter state "+n);}
            At(new Vector2(world.RestPoints[1].transform.position.x,world.RestPoints[1].transform.position.z));host.Arena.PlayerVitals.RestoreAtRest();yield return null;
            CheckThat(world.Interact()&&world.RestPanel.Opened,"World rest opens actual panel");UnifiedButton("WorldRestSave");var saved=host.Saves.Load();CheckThat(saved.Success&&saved.Data.referenceWorld.completedEncounters==5,"Unified atomic checkpoint contains all encounters");yield return Shot("unified-06-rest");world.RestPanel.Close();
            int savedPotions=host.Actor.Session.Count("potion.health"),savedArrows=host.Arena.PlayerCombat.Ammunition.Count;host.Actor.Session.Consume("potion.health",1);CheckThat(world.LoadSaved(),"Reload checkpoint in place");yield return null;CheckThat(host.Actor.Session.Count("potion.health")==savedPotions,"Checkpoint restores consumed inventory");
            CheckThat(boot.Scenes.TryLoadMenu(),"Return to main menu");yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Main menu return");yield return null;
            var menu=Object.FindAnyObjectByType<MainMenuView>();CheckThat(menu.ContinueButton.interactable,"Continue enabled for unified checkpoint");menu.ContinueButton.onClick.Invoke();yield return UnifiedWorld(boot);
            CheckThat(world.CompletedEncounters==5&&host.Arena.PlayerCombat.Ammunition.Count==savedArrows&&host.Actor.Session.Count("potion.health")==savedPotions,"Menu Continue restores world, ammo and inventory");CheckThat(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Axe,UpgradeBranch.Offensive)==1,"Branch upgrade persists across scene lifecycle");CheckThat(Object.FindObjectsByType<CombatFxPool>().Length==1,"Scene return does not duplicate pool");yield return Shot("unified-07-continued");
        }
        IEnumerator UnifiedWeaponContacts(CombatFxDirector fx)
        {
            var actions=host.Actor.GetComponent<CharacterActions>();ulong sequence=970000;
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))foreach(var move in new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special})
            {
                host.Arena.PlayerVitals.RestoreAtRest();host.Arena.PlayerCombat.World.ClearTransients();input.Move=Vector2.zero;input.Press=InputCommand.None;host.Arena.Player.BindInput(null,null);actions.CommandHandler(InputCommand.None,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None),Time.time);
                yield return Wait(()=>!actions.Busy,"Weapon recovery");At(new Vector2(0,-5));CheckThat(host.Actor.EquipWeapon(kind),"Equip for contact "+kind+"/"+move);
                Vector2 target=new Vector2(.7f,-3.7f);if(kind==WeaponKind.Bow&&move==WeaponMove.Special)target=new Vector2(.7f,-5+Mathf.Sqrt(Mathf.Pow(host.Arena.PlayerCombat.Catalogue.RainDistance,2)-.49f));
                var enemy=host.Arena.Spawn(host.Arena.Profiles.Single(p=>p.Role==EnemyRole.Normal),ground.At(target),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();yield return null;yield return null;
                Vector3 direction=Vector3.ProjectOnPlane(enemy.transform.position-host.Actor.transform.position,Vector3.up).normalized;
                if(kind==WeaponKind.Rapier&&move==WeaponMove.Special){actions.CommandHandler(InputCommand.Block,new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block),Time.time);host.Arena.PlayerVitals.Receive(new DamageHit(1,enemy.gameObject,2,++sequence,Vector3.back,host.Arena.PlayerCombat.Muzzle));CheckThat(host.Arena.PlayerCombat.CounterAvailable,"Counterattack requires actual parry");}
                int releases=fx.ReleaseSignals,damage=fx.DamageEffects;
                if(move==WeaponMove.Strong&&host.Arena.PlayerCombat.Definition.ChargesStrong){CheckThat(host.Arena.PlayerCombat.BeginCharge(direction,Time.time),kind+" charge begins");float until=Time.time+host.Arena.PlayerCombat.Definition.Strong.ChargeMinimum+.08f;while(Time.time<until)yield return null;CheckThat(host.Arena.PlayerCombat.ReleaseCharge(Time.time),kind+" charged release");}
                else CheckThat(host.Arena.PlayerCombat.TryUse(move,direction,Time.time),kind+" begins "+move+" "+host.Arena.PlayerCombat.LastMessage);
                yield return Wait(()=>fx.ReleaseSignals>releases,"Real release event");CheckThat(fx.ReleaseSignals==releases+1,"One release "+kind+"/"+move);
                yield return Wait(()=>enemy.Vitals.DamageEvents>0,"Actual world contact "+kind+"/"+move);CheckThat(fx.DamageEffects>damage,"CFX contact accepted "+kind+"/"+move);CheckThat(enemy.Vitals.DamageEvents==1,"No duplicate hurtbox damage "+kind+"/"+move);
                VeldrathCapture.Render(host.Arena.Binding.CameraRig.Output,Path.Combine(output,"unified-contact-"+kind+"-"+move+".png"));
                yield return Wait(()=>!actions.Busy&&!host.Arena.PlayerCombat.ActiveAttack,"Contact recovery");enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
            }
        }
    }
}
