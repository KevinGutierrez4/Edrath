#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Edrath.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed partial class RepertoireCombatJourney
 {
  [UnityTest,Timeout(900000)]
  public IEnumerator ForestAttackParticles()
  {
   int actors=0,missing=0;
   foreach(var subject in EnemyRepertoireCatalogue.Board.items.Where(x=>x.id.StartsWith("veldrath:"))){
    actors++;
    var target=new Vector3(-7,.05f,-5);
    foreach(var move in subject.actions){
     arena.Player.Teleport(target,Quaternion.identity);arena.PlayerVitals.RestoreAtRest();
     var enemy=arena.Spawn(Profile(subject.id),target+Vector3.forward*(move.pattern=="new_auto_wolf_roar"?3:5),Quaternion.Euler(0,180,0));
     enemy.Brain.enabled=false;enemy.Mover.Stop();
     typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,move.phase);
     enemy.GetComponent<EnemyPresentation>().BodyRenderer.sharedMaterial=arena.SpriteMaterial;
     yield return null;Physics.SyncTransforms();
     var a=enemy.Definition.Attacks.Single(x=>x.RepertoireId==move.pattern);
     var fx=enemy.GetComponent<EnemyAttackArt3D>();
     Assert.True(enemy.Attack.TryBegin(a,target),move.pattern);
     // Once the emergence point is locked, inspect the attack with the target stepping aside.
     if(move.pattern=="new_auto_stalker_burrow"||move.pattern=="new_auto_stag_boundstorm"){
      arena.Player.Teleport(target+Vector3.right*1.12f,Quaternion.identity);Physics.SyncTransforms();
     }
     camera.transform.position=target+new Vector3(6,3.35f,-2.7f);
     camera.transform.LookAt(target+Vector3.forward*2.2f+Vector3.up*1.05f);
     float contact=float.PositiveInfinity;int peak=0;bool saved=false,charged=false;
     float end=Time.realtimeSinceStartup+30;
     while(enemy.Attack.Stage!=EnemyAttackStage.Idle){
      Assert.Less(Time.realtimeSinceStartup,end);
      enemy.Attack.Tick();yield return null;
      Assert.False(fx.ForestOverflow||fx.Overflowed,move.pattern);
      peak=Mathf.Max(peak,fx.ForestParticles);
      if(!charged&&enemy.Attack.Stage==EnemyAttackStage.Windup&&enemy.Attack.Elapsed>.72f*a.Windup){
       Assert.True(fx.ForestLayer.enabled);charged=true;
       VeldrathCapture.Render(camera,folder+"/"+move.pattern+"-Carga.png",960,540);
      }
      if(enemy.Attack.Repertoire.Offers>0||enemy.Attack.Repertoire.VisualContactCount>0)
       contact=Mathf.Min(contact,Time.time);
      if((move.pattern=="new_auto_stalker_burrow"&&enemy.Attack.Repertoire.VisualHeight<-.5f)||(move.pattern=="new_auto_stag_boundstorm"&&enemy.Attack.Repertoire.VisualHeight>.5f))
       contact=Mathf.Min(contact,Time.time);
      if(!saved&&Time.time-contact>=.105f&&fx.ForestParticles>0){
       int count=fx.ForestParticles;
       float hp=arena.PlayerVitals.Health.Value;
       Time.timeScale=0;yield return null;
       Assert.AreEqual(count,fx.ForestParticles);
       fx.ForestLayer.enabled=false;
       VeldrathCapture.Render(camera,folder+"/"+move.pattern+"-Antes.png",960,540);
       fx.ForestLayer.enabled=true;
       VeldrathCapture.Render(camera,folder+"/"+move.pattern+"-Ahora.png",960,540);
       Assert.AreEqual(hp,arena.PlayerVitals.Health.Value);
       saved=true;Time.timeScale=1;
      }
     }
     if(!charged||!saved)missing++;
     File.AppendAllText(folder+"/Checks.txt",move.pattern+" charged="+charged+" saved="+saved+" offers="+enemy.Attack.Repertoire.Offers+" blocked="+enemy.Attack.Repertoire.BlockedMoves+" peak="+peak+"\n");Assert.LessOrEqual(peak,128);
     File.AppendAllText(folder+"/Veldrath.tsv",subject.name+"\t"+a.Label+"\t"+move.pattern+"\t"+peak+"\n");
     enemy.Attack.Cancel();Assert.False(fx.ForestLayer.enabled);Assert.AreEqual(0,fx.ForestParticles);
     enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
    }
   }
   Assert.AreEqual(10,actors);Assert.AreEqual(0,missing);
  }
 }
}
#endif
