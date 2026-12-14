#if UNITY_EDITOR
using System;
using System.Collections;
using Edrath.Enemies;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed partial class RepertoireCombatJourney
 {
  [UnityTest,Timeout(120000)]public IEnumerator AdvancedAttackArtClearsOnCancelDisableAndDeathWithoutChangingDamageRules()
  {
   arena.AutoStartAtDemoThreshold=false;Time.captureDeltaTime=1f/30;
   foreach(string id in new[]{"veldrath:lobo-corrupto","veldrath:druida-marchito","xalkora:devorarramas"})
   {
    var home=new Vector3(-7,.05f,-5);arena.PlayerVitals.RestoreAtRest();var profile=ArtProfile(id);
    var enemy=id.StartsWith("xalkora:")?Edrath.Xalkora.XalkoraCast.Spawn(profile,arena.transform,home,arena,90000,camera):arena.Spawn(profile,home,Quaternion.identity);
    enemy.Brain.enabled=false;enemy.Mover.Stop();var life=enemy.GetComponent<Edrath.Xalkora.XalkoraEnemyLife>();if(life!=null)life.enabled=false;var a=enemy.Definition.Attacks[0];typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,a.MinimumPhase);
    var target=home+Vector3.forward*Mathf.Min(a.Range*.7f,4);arena.Player.Teleport(target,Quaternion.identity);yield return null;Physics.SyncTransforms();string before=JsonUtility.ToJson(a);var art=enemy.GetComponent<EnemyAttackArt3D>();Assert.NotNull(art);
    Assert.True(enemy.Attack.TryBegin(a,target));float until=Time.realtimeSinceStartup+8;while(!art.Visible){enemy.Attack.Tick();yield return null;Assert.Less(Time.realtimeSinceStartup,until);}
    enemy.Attack.Cancel();yield return null;yield return null;Assert.False(art.Visible,id+" cancelled art remains");Assert.AreEqual(before,JsonUtility.ToJson(a));
    enemy.gameObject.SetActive(false);Assert.False(art.Visible);enemy.gameObject.SetActive(true);yield return null;yield return null;Assert.False(art.Visible,id+" stale art on reenable");
    enemy.Vitals.Receive(new DamageHit(10000,sourceTeam:1,attackId:999991,kind:DamageKind.Magic));yield return null;Assert.False(enemy.Vitals.Alive);Assert.False(art.Visible,id+" art after death");Object.Destroy(enemy.gameObject);yield return null;
   }
   LogAssert.NoUnexpectedReceived();
  }
 }
}
#endif