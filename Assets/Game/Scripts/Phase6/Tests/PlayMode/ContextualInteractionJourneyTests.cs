#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Inventory;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase6.Tests
{
    public sealed class ContextualInteractionJourneyTests
    {
        InventoryDemoHost host;
        IEnumerator Wait(Func<bool> f){float end=Time.realtimeSinceStartup+65;while(!f()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(end));yield return null;}}
        [UnitySetUp]public IEnumerator Setup(){Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Docs/Phase6/Evidence/ModelIntegration-20261115-01/TestSaves/"+Guid.NewGuid().ToString("N"));var previous=SceneManager.GetActiveScene().handle;EditorSceneManager.LoadSceneInPlayMode(PhaseSixScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>{host=Object.FindAnyObjectByType<InventoryDemoHost>();return host!=null&&host.gameObject.scene.handle!=previous&&host.Ready&&host.Stations!=null;});host.Arena.Binding.OrbitControl.enabled=false;yield return null;}
        InventoryWorldSource Near(ResourceSourceKind kind){host.Panel.Close();var s=host.Sources.Find(x=>x.Kind==kind);host.Arena.Player.Teleport(s.transform.position+Vector3.back*1.2f,Quaternion.identity);host.Arena.Player.GetComponent<CharacterActions>().ResetActions();Physics.SyncTransforms();return s;}
        UnityEngine.UI.Button Button(string id)=>host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name==id);
        [UnityTest]public IEnumerator EachStationOpensItsOwnWindowAndClosingRestoresControl()
        {
            foreach(var kind in new[]{ResourceSourceKind.Chest,ResourceSourceKind.Workbench,ResourceSourceKind.Blacksmith,ResourceSourceKind.Merchant,ResourceSourceKind.Quest})
            {
                var source=Near(kind);Assert.That(host.Stations.Open(source));yield return null;
                Assert.That(host.Panel.IsOpen);Assert.That(host.Arena.Player.InputSuspended);Assert.That(host.Stations.ActiveKind,Is.EqualTo(kind));
                Assert.That(host.Panel.transform.Find("InventoryPanel").gameObject.activeInHierarchy,Is.False);
                Assert.That(host.Stations.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf),Is.EqualTo(1));
                Assert.That(host.Stations.Open(source),Is.False);Button("CloseStation").onClick.Invoke();yield return null;
                Assert.That(host.Panel.IsOpen,Is.False);Assert.That(host.Arena.Player.InputSuspended,Is.False);Assert.That(host.Stations.ActiveKind,Is.Null);Assert.That(Time.timeScale,Is.EqualTo(1));
            }
        }
        [UnityTest]public IEnumerator ChestTransfersPersistAndLidClosesWithoutRecreatingLoot()
        {
            var source=Near(ResourceSourceKind.Chest);var view=source.GetComponent<InventoryPropView>();int coins=host.Actor.Session.Count("material.coins");
            Assert.That(host.Stations.Open(source));yield return new WaitForSeconds(.8f);Assert.That(Quaternion.Angle(view.Lid.localRotation,Quaternion.Euler(view.LidOpenEuler)),Is.LessThan(.1f));
            Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(coins),"Opening does not withdraw loot");
            Button("Withdraw_material.coins").onClick.Invoke();Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(coins+1));
            Assert.That(host.Actor.Session.Transfer(source.PersistentId,"material.coins",10,true));host.Stations.Close();yield return new WaitForSeconds(.8f);Assert.That(Quaternion.Angle(view.Lid.localRotation,Quaternion.Euler(view.LidClosedEuler)),Is.LessThan(.1f));
            Assert.That(host.SaveTrial());int stored=Array.Find(host.Actor.Session.Stored(source.PersistentId),x=>x.id=="material.coins").count;
            Assert.That(host.Actor.Session.Transfer(source.PersistentId,"material.coins",1,false));Assert.That(host.LoadTrial());Assert.That(Array.Find(host.Actor.Session.Stored(source.PersistentId),x=>x.id=="material.coins").count,Is.EqualTo(stored));
            Assert.That(host.Stations.Open(source));Assert.That(Array.Find(host.Actor.Session.Stored(source.PersistentId),x=>x.id=="material.coins").count,Is.EqualTo(stored));
        }
        [UnityTest]public IEnumerator CraftShopSmithExecuteRealCostsAndNoCrossStationControls()
        {
            host.Stations.Open(Near(ResourceSourceKind.Workbench));int before=host.Actor.Session.Count("potion.health");Button("Recipe_potion.health").onClick.Invoke();Button("CraftRecipe").onClick.Invoke();Assert.That(host.Actor.Session.Count("potion.health"),Is.EqualTo(before+1));Assert.That(host.Stations.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="BuyProduct"),Is.False);
            host.Stations.Open(Near(ResourceSourceKind.Merchant));Button("Product_potion.health").onClick.Invoke();int money=host.Actor.Session.Count("material.coins");Button("BuyProduct").onClick.Invoke();Assert.That(host.Actor.Session.Count("material.coins"),Is.LessThan(money));Button("SellProduct").onClick.Invoke();
            host.Stations.Open(Near(ResourceSourceKind.Blacksmith));Button("SmithItem_weapon.staff").onClick.Invoke();int level=host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive);Button("UpgradeBranch0").onClick.Invoke();Assert.That(host.Arena.PlayerCombat.Progression.Level(WeaponKind.Staff,UpgradeBranch.Offensive),Is.EqualTo(level+1));yield return null;
        }
        [UnityTest]public IEnumerator MissingMaterialsDisableCraftAndUpgrades()
        {
            host.Actor.Session.Consume("material.plant",host.Actor.Session.Count("material.plant"));host.Actor.Session.Consume("material.coins",host.Actor.Session.Count("material.coins"));host.Stations.Open(Near(ResourceSourceKind.Workbench));Button("Recipe_potion.health").onClick.Invoke();Assert.That(Button("CraftRecipe").interactable,Is.False);
            host.Stations.Open(Near(ResourceSourceKind.Blacksmith));Assert.That(Button("UpgradeBranch0").interactable,Is.False);yield return null;
        }
        [UnityTest]public IEnumerator GatheringExhaustsRegeneratesAndSurvivesSaveLoad()
        {
            foreach(var kind in new[]{ResourceSourceKind.Mineral,ResourceSourceKind.Plant}){var s=Near(kind);Assert.That(s.TryCollect(host.Actor));Assert.That(s.TryCollect(host.Actor),Is.False);Assert.That(s.Exhausted(host.Actor));Assert.That(host.SaveTrial());host.Actor.Session.Tick(31);Assert.That(s.Exhausted(host.Actor),Is.False);Assert.That(host.LoadTrial());Assert.That(s.Exhausted(host.Actor));host.Actor.Session.Tick(31);Assert.That(s.TryCollect(host.Actor));}yield return null;
        }
        [UnityTest]public IEnumerator QuestAcceptCollectDeliverIsPersistentAndIdempotent()
        {
            var s=Near(ResourceSourceKind.Quest);host.Stations.Open(s);Assert.That(Button("DeliverQuest").interactable,Is.False);Button("AcceptQuest").onClick.Invoke();Button("CollectQuestProof").onClick.Invoke();Button("DeliverQuest").onClick.Invoke();Assert.That(host.Actor.Session.QuestComplete("trial:legendary-certification"));Assert.That(Button("DeliverQuest").interactable,Is.False);host.Panel.Close();Assert.That(host.SaveTrial());Assert.That(host.LoadTrial());Assert.That(host.CompleteTrialQuest(),Is.False);yield return null;
        }
        [UnityTest]public IEnumerator InventoryListsOnlyOwnedItemsAndHasIndependentAllCategory()
        {
            Assert.That(host.Panel.Open());host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="AllItems").onClick.Invoke();Assert.That(host.Panel.Mode,Is.EqualTo("Inventario"));Assert.That(host.Stations.ActiveKind,Is.Null);Assert.That(host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="Mode1"),Is.False);host.Panel.Close();yield return null;
        }
        [UnityTest]public IEnumerator ExistingPlayerMotorCanWalkTheGapBetweenStations()
        {
            var player=host.Arena.Player;var previous=player.InputSource;player.enabled=false;player.BindInput(previous,null);player.Teleport(new Vector3(0,0,-6.7f),Quaternion.identity);
            try{for(int i=0;i<100&&player.transform.position.z< -4.3f;i++){player.Step(Vector2.up,1/60f);if(i%10==0)yield return null;}Assert.That(player.transform.position.z,Is.GreaterThan(-4.4f),"Actual motor/capsule must clear the station gap");Assert.That(Mathf.Abs(player.transform.position.x),Is.LessThan(.15f));}
            finally{player.BindInput(previous,host.Arena.Binding.CameraRig.Output.transform);player.enabled=true;}
        }
        [UnityTearDown]public IEnumerator Teardown(){if(host!=null&&host.Panel!=null)host.Panel.Close();InventoryDemoHost.PersistenceRootOverride=null;Time.timeScale=1;yield return null;}
    }
}
#endif
