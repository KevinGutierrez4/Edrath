#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
 public sealed partial class RepertoireCombatJourney
 {
  [Serializable]sealed class FinishView{public string id,name,before,after;public int changedPixels,accentVertices;public bool textureBound;}
  [Serializable]sealed class FinishViews{public bool success;public string folder;public List<FinishView> views=new List<FinishView>();}
  Color32[] ReadFinishFrame(string path)
  {
   var rt=new RenderTexture(1280,720,24);var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);var old=RenderTexture.active;var prior=camera.targetTexture;
   try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());return tex.GetPixels32();}
   finally{camera.targetTexture=prior;RenderTexture.active=old;rt.Release();Object.Destroy(rt);Object.Destroy(tex);}
  }
  [UnityTest,Timeout(600000)]public IEnumerator CompareTexturedEffectsAcrossTwentyRealEnemyAttacks()
  {
   var all=new FinishViews{folder=folder};
   foreach(var subject in EnemyRepertoireCatalogue.Board.items)
   {
    var move=subject.actions.Last();var target=new Vector3(-7,.05f,-5);arena.Player.Teleport(target,Quaternion.identity);arena.PlayerVitals.RestoreAtRest();
    var enemy=arena.Spawn(Profile(subject.id),target+Vector3.forward*(move.pattern=="new_auto_wolf_roar"?3:5),Quaternion.Euler(0,180,0));enemy.Brain.enabled=false;enemy.Mover.Stop();typeof(EnemyBrain).GetProperty("Phase").SetValue(enemy.Brain,move.phase);
    if(subject.id.StartsWith("veldrath:"))enemy.GetComponent<EnemyPresentation>().BodyRenderer.sharedMaterial=arena.SpriteMaterial;
    yield return null;Physics.SyncTransforms();var a=enemy.Definition.Attacks.Single(x=>x.RepertoireId==move.pattern);Assert.IsTrue(enemy.Attack.TryBegin(a,target),move.pattern);
    float end=Time.realtimeSinceStartup+30;
    while(enemy.Attack.Repertoire.Offers==0&&enemy.Attack.Stage!=EnemyAttackStage.Idle){Assert.Less(Time.realtimeSinceStartup,end);enemy.Attack.Tick();yield return null;}
    Assert.Greater(enemy.Attack.Repertoire.Offers,0,move.pattern);enemy.Attack.Tick();yield return null;
    camera.transform.position=target+new Vector3(6,7,-8);camera.transform.LookAt(target+Vector3.up*.7f);Time.timeScale=0;yield return null;
    var prefix=subject.id.Replace(':','-');var view=new FinishView{id=subject.id,name=subject.name,before=prefix+"-Before.png",after=prefix+"-After.png"};
    var accent=enemy.GetComponent<RepertoireAccent3D>();view.accentVertices=accent.VertexCount;Assert.Greater(view.accentVertices,0);Assert.LessOrEqual(view.accentVertices,EnemyAbilityGeometry3D.VertexLimit);
    var meshes=enemy.GetComponentsInChildren<MeshRenderer>().Where(x=>x.name=="Reviewed attack solids"||x.name=="Spatial status geometry - no billboard"||x.name=="Attack chips and charged motes 3D").ToArray();
    var materials=meshes.Select(x=>x.sharedMaterials).ToArray();var enabled=meshes.Select(x=>x.enabled).ToArray();var baseline=new Material(Resources.Load<Shader>("RepertoireFinish_v002/PreviousSurface"));
    baseline.SetTexture("_DensityVolume",Resources.Load<Texture3D>("RepertoireFinish_v001/Density"));baseline.SetFloat("_Pattern",System.Array.IndexOf(EnemyAbilityCatalogue.Ids,subject.id));baseline.SetFloat("_Clock",Time.time);Assert.IsFalse(accent.GeometryOverflowed);
    var geometry=enemy.Attack.Repertoire.VertexCount;float hp=arena.PlayerVitals.Health.Value;
    try
    {
     view.textureBound=meshes.Where(x=>x.name=="Reviewed attack solids").All(x=>x.sharedMaterial.GetTexture("_DensityVolume") is Texture3D volume&&volume.width==64);Assert.IsTrue(view.textureBound);
     var after=ReadFinishFrame(folder+"/"+view.after);
     for(int i=0;i<meshes.Length;i++){if(meshes[i].name=="Attack chips and charged motes 3D")meshes[i].enabled=false;else meshes[i].sharedMaterials=Enumerable.Repeat(baseline,materials[i].Length).ToArray();}
     var before=ReadFinishFrame(folder+"/"+view.before);
     for(int i=0;i<after.Length;i++)if(Mathf.Abs(after[i].r-before[i].r)+Mathf.Abs(after[i].g-before[i].g)+Mathf.Abs(after[i].b-before[i].b)>35)view.changedPixels++;
     Assert.Greater(view.changedPixels,150,subject.id);Assert.AreEqual(geometry,enemy.Attack.Repertoire.VertexCount);Assert.AreEqual(hp,arena.PlayerVitals.Health.Value);
    }
    finally{for(int i=0;i<meshes.Length;i++){meshes[i].sharedMaterials=materials[i];meshes[i].enabled=enabled[i];}Object.Destroy(baseline);Time.timeScale=1;}
    while(enemy.Attack.Stage!=EnemyAttackStage.Idle){enemy.Attack.Tick();yield return null;Assert.IsFalse(accent.GeometryOverflowed,subject.id);Assert.LessOrEqual(accent.VertexCount,EnemyAbilityGeometry3D.VertexLimit);}
    all.views.Add(view);enemy.Attack.Cancel();enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);yield return null;
   }
   all.success=all.views.Count==20;Directory.CreateDirectory((Environment.GetEnvironmentVariable("EDRATH_ABILITY_REVIEW_ROOT")??"Docs/VFX/RepertoireFinish_20261207")+"/VisualReview");File.WriteAllText((Environment.GetEnvironmentVariable("EDRATH_ABILITY_REVIEW_ROOT")??"Docs/VFX/RepertoireFinish_20261207")+"/VisualReview/Latest.json",JsonUtility.ToJson(all,true));
  }
  [UnityTest]public IEnumerator AddedMeshMotesRespectPauseDeathAndCleanup()
  {
   var enemy=SpawnForSafety();yield return null;var a=enemy.Definition.Attacks.First(x=>x.RepertoireId=="new_auto_wolf_maul");Assert.IsTrue(enemy.Attack.TryBegin(a,arena.Player.transform.position));yield return null;
   var fx=enemy.GetComponent<RepertoireAccent3D>();Assert.IsTrue(fx.Visible);float clock=fx.ShaderClock;int count=fx.VertexCount;Time.timeScale=0;yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(clock,fx.ShaderClock);Assert.AreEqual(count,fx.VertexCount);Time.timeScale=1;
   enemy.Vitals.ApplyInternalDamage(100000,Time.time);yield return null;Assert.IsFalse(fx.Visible);
  }
 }
}
#endif
