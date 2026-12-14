#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using Edrath.Character;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed partial class RepertoireCombatJourney
 {
  internal static string ReviewOutput() => Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT") ??
      Path.Combine(Application.temporaryCachePath,"EdrathAttackReview",Guid.NewGuid().ToString("N"));
  [Serializable]sealed class ArtCase {public string enemy,label,pattern,delivery,gesture,substance,contract,preparation,execution,impact,recovery,before,after;public int phase,peakVertices,contacts,groundReactions;public bool began,windup,active,recovered,overflow,unchanged,cleared,pauseStable;}
  [Serializable]sealed class ArtReview {public bool success;public string scope="Actual EnemyAttackController / WeaponWorld and live presentation; test drives selection/phase, not natural AI or complete campaign";public List<ArtCase> cases=new List<ArtCase>();}
  EnemyDefinition ArtProfile(string id)
  {
   if(id.StartsWith("xalkora:")){int k=Array.IndexOf(XalkoraRepertoire.Keys,id.Substring(8));return XalkoraCast.Create(k<6?k:k-6,k>=6);}
   return Profile(id);
  }
  [UnityTest,Timeout(1800000)]public IEnumerator EveryEnemyAttackArtReview()
  {
   string output=ReviewOutput();Assert.IsNotEmpty(output);Assert.False(File.Exists(output+"/Progress.json"));Directory.CreateDirectory(output);Time.captureDeltaTime=1f/30;arena.AutoStartAtDemoThreshold=false;
   foreach(var existing in arena.Actors.ToArray())if(existing!=null)existing.gameObject.SetActive(false);
   var review=new ArtReview();var ids=EnemyAbilityCatalogue.Ids.Concat(XalkoraRepertoire.Keys.Select(k=>"xalkora:"+k)).ToArray();string filter=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_FILTER");
   foreach(string id in ids)
   {
    if(!string.IsNullOrEmpty(filter)&&!filter.Split(';').Contains(id))continue;
    var source=ArtProfile(id);var life=EnemyAbilityCatalogue.ForLife(source);int total=life.Attacks.Length;
    for(int number=0;number<total;number++)
    {
     if(number>0 && id.StartsWith("xalkora:")) { source=ArtProfile(id); life=source; }
     var relay=life.Attacks[number].ProjectileRelayHomeOffset;
     var home=relay.sqrMagnitude>.001f?new Vector3(0,.05f,-3):new Vector3(-7,.05f,-5);arena.PlayerVitals.RestoreAtRest();arena.Player.Teleport(home+Vector3.forward*4,Quaternion.identity);
     EnemyActor enemy=id.StartsWith("xalkora:")?XalkoraCast.Spawn(source,arena.transform,home,arena,(ulong)(40000+review.cases.Count),camera):id.StartsWith("nivoria:")?Edrath.Nivoria.NivoriaRegionalActors.Spawn(source,arena.transform,home,arena,(ulong)(40000+review.cases.Count)):arena.Spawn(source,home,Quaternion.identity);
     enemy.Brain.enabled=false;enemy.Mover.Stop();var jungle=enemy.GetComponent<XalkoraEnemyLife>();if(jungle!=null)jungle.enabled=false;
     var a=enemy.Definition.Attacks[number];typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,a.MinimumPhase);yield return null;
     var art=enemy.GetComponent<EnemyAttackArt3D>();Assert.NotNull(art,id);float distance=Mathf.Clamp(a.Range*.65f,Mathf.Max(.75f,a.MinimumRange+.25f),Mathf.Max(.76f,a.Range-.15f));if(a.Delivery==EnemyDelivery.HealAllies)distance=.9f;
     var target=enemy.transform.position+Vector3.forward*distance;
     if(!enemy.Attack.CanUse(a,target))
     {
      // A relay needs line of sight along both legs. Find an unobstructed aim in the diagnostic arena.
      for(int step=1;step<=24;step++){var probe=enemy.transform.position+Quaternion.Euler(0,step*15,0)*Vector3.forward*distance;if(enemy.Attack.CanUse(a,probe)){target=probe;break;}}
     }
     arena.Player.Teleport(target,Quaternion.identity);Physics.SyncTransforms();
     string contract=JsonUtility.ToJson(a);string prefix=id.Replace(':','-')+"-"+number.ToString("D2");string dir=output+"/"+prefix;Directory.CreateDirectory(dir);
     var row=new ArtCase{enemy=id,label=a.Label,pattern=a.RepertoireId,delivery=a.Delivery.ToString(),phase=a.MinimumPhase,contract=contract};review.cases.Add(row);
     var center=(home+target)*.5f+Vector3.up*Mathf.Clamp(enemy.Definition.Height*.35f,1,1.8f);float zoom=Mathf.Clamp(Mathf.Max(distance,enemy.Definition.Height)/8f,.4f,1.25f);camera.transform.position=center+new Vector3(8,10,-11)*zoom;camera.transform.LookAt(center);camera.farClipPlane=90;
     foreach(var plane in enemy.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>())plane.Bind(camera);
     foreach(var plane in arena.Player.GetComponentsInChildren<Edrath.ArtTests.SpriteYBillboard>())plane.Bind(camera);
     row.began=enemy.Attack.TryBegin(a,target);Assert.True(row.began,id+" / "+a.Label+" could not begin");float deadline=Time.realtimeSinceStartup+40;bool paused=false;int tick=0;
     bool record=a.RepertoireId=="new_auto_xk_chimera_bite"||a.RepertoireId=="new_auto_grave_domino"||a.Label=="Reflejo astral";
     while(enemy.Attack.Stage!=EnemyAttackStage.Idle&&Time.realtimeSinceStartup<deadline)
     {
      enemy.Attack.Tick();yield return null;if(record)VeldrathCapture.Render(camera,output+"/Film/"+prefix+"/"+(tick++).ToString("D4")+".png",768,432);row.windup|=enemy.Attack.Stage==EnemyAttackStage.Windup;row.active|=enemy.Attack.Stage==EnemyAttackStage.Active;row.recovered|=enemy.Attack.Stage==EnemyAttackStage.Recovery;row.peakVertices=Math.Max(row.peakVertices,art.VertexCount);row.overflow|=art.Overflowed;
      var rep=enemy.Attack.Repertoire;if(a.Delivery==EnemyDelivery.Choreography&&rep!=null)row.overflow|=rep.GeometryOverflowed;
      if(row.preparation==null&&enemy.Attack.Stage==EnemyAttackStage.Windup&&enemy.Attack.Elapsed>a.Windup*.55f)
      {row.preparation=prefix+"/Windup.png";VeldrathCapture.Render(camera,output+"/"+row.preparation,1280,720);if(number==0&&!paused){paused=true;float age=enemy.Attack.Elapsed;int vertices=art.VertexCount;Time.timeScale=0;yield return null;yield return null;row.pauseStable=enemy.Attack.Elapsed==age&&art.VertexCount==vertices;Time.timeScale=1;Assert.True(row.pauseStable,id+" pause");}}
      if(row.execution==null&&enemy.Attack.Stage==EnemyAttackStage.Active&&enemy.Attack.Elapsed>=a.Windup+a.ActiveSeconds*.4f)
      {
       row.execution=prefix+"/Active.png";VeldrathCapture.Render(camera,output+"/"+row.execution,1280,720);var overlay=art.transform.Find("Attack material response 3D");Assert.NotNull(overlay);var mr=overlay.GetComponent<MeshRenderer>();bool shown=mr.enabled;mr.enabled=false;row.before=prefix+"/Before.png";VeldrathCapture.Render(camera,output+"/"+row.before,1280,720);mr.enabled=shown;row.after=row.execution;
      }
      if(row.impact==null&&art.AcceptedContacts>0){row.impact=prefix+"/Contact.png";VeldrathCapture.Render(camera,output+"/"+row.impact,1280,720);}
      if(row.recovery==null&&enemy.Attack.Stage==EnemyAttackStage.Recovery){row.recovery=prefix+"/Recovery.png";VeldrathCapture.Render(camera,output+"/"+row.recovery,1280,720);}
     }
     Assert.Less(Time.realtimeSinceStartup,deadline,id+" timeout");row.contacts=art.AcceptedContacts;row.groundReactions=art.GroundReactions;row.gesture=art.Profile.gesture.ToString();row.substance=art.Profile.substance.ToString();row.unchanged=contract==JsonUtility.ToJson(a);
     enemy.Attack.Cancel();enemy.gameObject.SetActive(false);row.cleared=!art.Visible;Object.Destroy(enemy.gameObject);yield return null;
     File.WriteAllText(output+"/Progress.json",JsonUtility.ToJson(review,true));Assert.True(row.windup&&row.active&&row.recovered&&row.peakVertices>0&&!row.overflow&&row.unchanged&&row.cleared,id+" / "+a.Label+" presentation contract");
    }
   }
   review.success=review.cases.Count>0;File.WriteAllText(output+"/Result.json",JsonUtility.ToJson(review,true));LogAssert.NoUnexpectedReceived();
  }
 }
}
#endif