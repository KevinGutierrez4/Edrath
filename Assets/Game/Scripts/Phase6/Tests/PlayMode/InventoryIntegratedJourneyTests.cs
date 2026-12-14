#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Phase6.Tests
{
    public sealed class InventoryIntegratedJourneyTests
    {
        InventoryDemoHost host;
        IEnumerator Wait(Func<bool> ready){float until=Time.realtimeSinceStartup+18;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,"Readiness deadline");yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;InventoryDemoHost.PersistenceRootOverride=Path.GetFullPath("Docs/Phase6/Evidence/PlaySaves/"+Guid.NewGuid().ToString("N"));var previous=SceneManager.GetActiveScene().handle;
            EditorSceneManager.LoadSceneInPlayMode(PhaseSixScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>{host=Object.FindAnyObjectByType<InventoryDemoHost>();return host!=null&&host.gameObject.scene.handle!=previous&&host.Ready;});
            if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;host.Arena.Player.BindInput(null,null);host.Arena.Player.InputSuspended=false;host.Arena.Player.GetComponent<CharacterActions>().ResetActions();yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;InventoryDemoHost.PersistenceRootOverride=null;yield return null;}
        EnemyActor Spawn(EnemyRole role=EnemyRole.Normal)
        {var profile=Array.Find(host.Arena.Profiles,p=>p.Role==role);var enemy=host.Arena.Spawn(profile,host.Actor.transform.position+Vector3.forward*3,Quaternion.identity);enemy.Brain.enabled=false;enemy.Mover.Stop();host.Actor.transform.rotation=Quaternion.identity;Physics.SyncTransforms();return enemy;}
        [UnityTest]public IEnumerator MenuInventorySupportsSelectionAndBlocksCombatWhileOpen()
        {Assert.That(host.Panel.Open(),Is.True);host.Panel.Select("potion.health");Assert.That(host.Panel.Selected,Is.EqualTo("potion.health"));Assert.That(host.Arena.Player.InputSuspended,Is.True);Assert.That(host.Arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),Is.False);host.Panel.Close();Assert.That(host.Arena.Player.InputSuspended,Is.False);yield return null;}
        [UnityTest]public IEnumerator SaveLoadRestoresSharedMoneyCraftingArmorAndNonRepeatableSource()
        {
            Assert.That(host.Actor.Session.Craft("potion.health"),Is.True);host.Actor.Session.EquipArmor("armor.travel");host.Actor.Session.Claim("trial:test-source",300,new[]{new ItemStack("material.coins",20)});int money=host.Actor.Session.Count("material.coins");Assert.That(host.SaveTrial(),Is.True);host.Actor.Session.Buy("potion.health",1);Assert.That(host.LoadTrial(),Is.True);Assert.That(host.Actor.Session.Count("material.coins"),Is.EqualTo(money));Assert.That(host.Actor.Session.HasClaimed("trial:test-source"),Is.True);Assert.That(host.Actor.Session.EquippedArmor,Is.EqualTo("armor.travel"));yield return null;
        }
        [UnityTest]public IEnumerator ScrollIceRootsAndArcaneRuptureWeakensRealEnemyDefense()
        {var enemy=Spawn(EnemyRole.Armored);Assert.That(host.Spells.Cast(ItemEffect.IcePrison),Is.True);Assert.That(enemy.Status.Rooted,Is.True);float health=enemy.Vitals.Health.Value;Assert.That(enemy.Vitals.ReceiveAt(new DamageHit(20,host.Actor.gameObject,1,kind:DamageKind.Magic),Time.time),Is.True);float protectedDamage=health-enemy.Vitals.Health.Value;Assert.That(host.Spells.Cast(ItemEffect.ArcaneRupture),Is.True);Assert.That(enemy.Defense.MagicShieldWeakened,Is.True);health=enemy.Vitals.Health.Value;Assert.That(enemy.Vitals.ReceiveAt(new DamageHit(20,host.Actor.gameObject,1,kind:DamageKind.Magic),Time.time+1),Is.True);Assert.That(health-enemy.Vitals.Health.Value,Is.GreaterThan(protectedDamage));yield return null;}
        [UnityTest]public IEnumerator ArcaneRuptureRefusesTargetWithoutShieldBeforeConsumingScroll()
        {Spawn(EnemyRole.Normal);int quantity=host.Actor.Session.Count("scroll.rupture");Assert.That(host.Actor.Use.TryUse("scroll.rupture"),Is.False);Assert.That(host.Actor.Session.Count("scroll.rupture"),Is.EqualTo(quantity));yield return null;}
        [UnityTest]public IEnumerator FireLanceTravelsAndHitsExactlyOnce()
        {var enemy=Spawn();float health=enemy.Vitals.Health.Value;Assert.That(host.Spells.Cast(ItemEffect.FireLance),Is.True);yield return Wait(()=>enemy.Vitals.DamageEvents>0);Assert.That(enemy.Vitals.Health.Value,Is.LessThan(health));Assert.That(enemy.Vitals.DamageEvents,Is.EqualTo(1));yield return null;}
        [UnityTest]public IEnumerator VoidRequiresFragmentThenDealsDamageAndAddsCurse()
        {var enemy=Spawn(EnemyRole.Armored);Assert.That(host.Spells.CanCast(ItemEffect.VoidCall),Is.False);Assert.That(host.Mandate.ReceiveFragment("test:fragment"),Is.True);float health=enemy.Vitals.Health.Value;Assert.That(host.Spells.Cast(ItemEffect.VoidCall),Is.True);Assert.That(host.Mandate.Session.Accumulation,Is.EqualTo(15));Assert.That(enemy.Vitals.Health.Value,Is.LessThan(health));yield return null;}
        [UnityTest]public IEnumerator HealingCircleOnlyHealsInsideItsRealArea()
        {var v=host.Arena.PlayerVitals;v.Health.Drain(50,Time.time);Assert.That(host.Spells.Cast(ItemEffect.HealingCircle),Is.True);yield return Wait(()=>v.Health.Value>50);Assert.That(host.Spells.Heals,Is.GreaterThan(0));var point=host.Actor.transform.position;host.Arena.Player.Motor.Teleport(point+Vector3.right*4,Quaternion.identity);float before=v.Health.Value;yield return new WaitForSeconds(.4f);Assert.That(v.Health.Value,Is.EqualTo(before));}
        [UnityTest]public IEnumerator ConsumableAntidoteOnlyRemovesPoisonAndThermalProtectsTaggedDamage()
        {var status=host.Actor.GetComponent<CombatStatusReceiver>();status.ApplyPoison(null,2,8,2);status.ApplyRoot(3);Assert.That(host.Actor.Use.TryUse("potion.antidote"),Is.True);host.Actor.Use.Tick(.36f);Assert.That(status.Poisoned,Is.False);Assert.That(status.Rooted,Is.True);host.Actor.Use.Cancel();host.Actor.Session.CommitUse(ItemEffect.Thermal);float health=host.Arena.PlayerVitals.Health.Value;Assert.That(host.Arena.PlayerVitals.Receive(new DamageHit(20,sourceTeam:2,kind:DamageKind.Cold)),Is.True);Assert.That(health-host.Arena.PlayerVitals.Health.Value,Is.EqualTo(10));yield return null;}
        [UnityTest]public IEnumerator ConcentrationCorrectsSmallAimErrorButRefusesOccludedTarget()
        {var enemy=Spawn();host.Actor.Session.CommitUse(ItemEffect.Concentration);Vector3 intended=Quaternion.Euler(0,4,0)*Vector3.forward;Vector3 corrected=host.Actor.ResolveAim(intended,host.Arena.PlayerCombat.Muzzle,12);Assert.That(Vector3.Angle(corrected,Vector3.forward),Is.LessThan(1));var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=(host.Actor.transform.position+enemy.transform.position)*.5f+Vector3.up;wall.transform.localScale=new Vector3(2,3,.3f);Physics.SyncTransforms();Assert.That(host.Actor.ResolveAim(intended,host.Arena.PlayerCombat.Muzzle,12),Is.EqualTo(intended));Object.Destroy(wall);yield return null;}
        [UnityTest]public IEnumerator AttributeAndArmorModifiersAreAppliedWithoutResettingHealthFraction()
        {var v=host.Arena.PlayerVitals;v.Health.Drain(50,Time.time);host.Actor.Session.Claim("test:xp",100,Array.Empty<ItemStack>());Assert.That(host.Actor.Session.SkillPoints,Is.Zero);Assert.That(host.Actor.Session.Allocate(0),Is.False);Assert.That(v.Health.Maximum,Is.EqualTo(103));Assert.That(v.Health.Fraction,Is.EqualTo(.5f).Within(.001));host.Actor.Session.EquipArmor("armor.travel");Assert.That(host.Actor.Incoming(new DamageHit(20),20),Is.EqualTo(18.4f).Within(.001));Assert.That(host.Actor.Session.UpgradeArmor("armor.travel",host.Arena.PlayerCombat.Progression),Is.True);float health=v.Health.Value;Assert.That(v.Receive(new DamageHit(20,sourceTeam:2)),Is.True);Assert.That(health-v.Health.Value,Is.EqualTo(18).Within(.001));yield return null;}
        [UnityTest]public IEnumerator ShadowVeilChangesDetectionRangeWithoutChangingEnemyProfile()
        {host.Arena.Player.Teleport(new Vector3(-6,0,-7),Quaternion.identity);var profile=Array.Find(host.Arena.Profiles,p=>p.Role==EnemyRole.Normal);float range=profile.SightRange;var enemy=host.Arena.Spawn(profile,host.Actor.transform.position+Vector3.forward*(range*.9f),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();Physics.SyncTransforms();yield return Wait(()=>{enemy.Senses.Sample(enemy.Home);return enemy.Senses.Visible;});host.Actor.Session.CommitUse(ItemEffect.ShadowVeil);yield return Wait(()=>{enemy.Senses.Sample(enemy.Home);return !enemy.Senses.Visible;});Assert.That(host.Actor.DetectionMultiplier,Is.EqualTo(.5f));Assert.That(enemy.Senses.SightReason,Is.EqualTo("OutsideRange"));Assert.That(enemy.Definition.SightRange,Is.EqualTo(range));}
        [UnityTest]public IEnumerator SourcesRefuseAtDistanceAndRepeatCollectionAfterSaveLoad()
        {var source=host.Sources.Find(s=>s.Kind==ResourceSourceKind.Chest);host.Arena.Player.Motor.Teleport(source.transform.position+Vector3.back*.9f,Quaternion.identity);Assert.That(host.Stations.Open(source),Is.True);Assert.That(host.Actor.Session.Transfer(source.PersistentId,"material.coins",80,false),Is.True);Assert.That(host.SaveTrial(),Is.True);Assert.That(host.LoadTrial(),Is.True);Assert.That(host.Actor.Session.Transfer(source.PersistentId,"material.coins",1,false),Is.False);host.Arena.Player.Motor.Teleport(source.transform.position+Vector3.back*6,Quaternion.identity);Assert.That(source.InReach(host.Actor),Is.False);yield return null;}
        [UnityTest]public IEnumerator ExistingDirectorOwnsOnePoolWithApprovedAndAdditionalEntries()
        {var director=Object.FindAnyObjectByType<CombatFxDirector>();Assert.That(director,Is.Not.Null);Assert.That(director.Pool.Limit,Is.EqualTo(256));Assert.That(director.GetComponent<Phase234FxBinding>(),Is.Not.Null);Assert.That(Object.FindObjectsByType<CombatFxPool>(FindObjectsSortMode.None).Length,Is.EqualTo(1));yield return null;}
        [UnityTest]public IEnumerator ExistingFiftyMoteCurseCueUsesSharedPoolInNewSceneWithoutDuplication()
        {Assert.That(host.Mandate.ReceiveFragment("test:c1:fragment"),Is.True);var cues=host.Mandate.GetComponent<Edrath.Phase5.MandateCueBinding>();Assert.That(cues,Is.Not.Null);Assert.That(host.Mandate.Apply("test:c1:effect",0,CurseEffect.NumbHands),Is.True);yield return Wait(()=>cues.Accepted==1&&cues.Pool.LiveParticles>0);Assert.That(cues.Pool.LiveParticles,Is.EqualTo(50));Assert.That(cues.Pool,Is.SameAs(Object.FindAnyObjectByType<CombatFxDirector>().Pool));Assert.That(Object.FindObjectsByType<CombatFxPool>(FindObjectsSortMode.None).Length,Is.EqualTo(1));}
    }
}
#endif
