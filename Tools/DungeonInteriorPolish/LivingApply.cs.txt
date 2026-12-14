using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class LivingDungeonAuthor
 {
  [Serializable] sealed class SceneResult{public string scene,oldNavigation,newNavigation;public int dungeon,instances,collidersBefore,collidersAfter,openedSections,triangles,lights,particles;public Vector3[] journey;}
  [Serializable] sealed class SceneResults{public bool success;public SceneResult[] scenes;}
  static void Apply()
  {
   var models=JsonUtility.FromJson<Models>(File.ReadAllText(Doc+"/ImportedModels.json"));if(!models.success||models.models.Length!=18)throw new IOException("Verified kit required");
   catalogue=models.models.ToDictionary(m=>int.Parse(m.id.Substring(0,2)));var particle=ParticleMaterial();var results=new List<SceneResult>();
   var scenes=new[]{PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
   for(int i=0;i<3;i++)results.Add(ApplyScene(scenes[i],i+2,particle));
   AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Applied.json",JsonUtility.ToJson(new SceneResults{success=true,scenes=results.ToArray()},true));
  }
  static T[] All<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
  static SceneResult ApplyScene(string path,int dungeon,Material particle)
  {
   var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    if(All<LivingDungeonAmbience>(scene).Length>0)throw new IOException("Preserve already integrated scene: "+path);
    var result=new SceneResult{scene=path,dungeon=dungeon,collidersBefore=All<Collider>(scene).Length};
    var old=All<DungeonInteriorPresentation>(scene).Single();var nav=All<NavMeshSurface>(scene).Single();result.oldNavigation=AssetDatabase.GetAssetPath(nav.navMeshData);
    var root=new GameObject("LivingDungeon_v001");var marker=root.AddComponent<LivingDungeonAmbience>();marker.Dungeon=dungeon;
    var visual=new GameObject("Environment");visual.transform.SetParent(root.transform,false);
    var collision=new GameObject("LivingDungeonCollision_v001");collision.transform.SetParent(nav.transform,false);marker.CollisionRoot=collision.transform;
    movement=new List<LivingDungeonAmbience.Sway>();audio=new List<AudioSource>();instances=0;
    string prefix="D"+dungeon+"_";const string rooms="Assets/Game/Art/Phase9FirstLamentRooms_v001/";
    var earth=Surface(prefix+"DampLoam",rooms+"DampEarth.mat",new Color(.32f,.37f,.25f),.18f);
    var wet=Surface(prefix+"WetStone",rooms+"Floor_A.mat",new Color(.22f,.29f,.25f),.72f);
    var leaf=Surface(prefix+"LeafClusters",rooms+"Moss.mat",new Color(.29f,.36f,.14f),.1f);
    var fabric=Surface(prefix+"WeatheredCloth",null,new Color(.29f,.25f,.17f));
    // Retain the authored scene as recovery, replacing only repeated presentation.
    foreach(var r in old.VisualRoot.GetComponentsInChildren<Renderer>(true))
    {
     bool hide=dungeon==2&&(r.name.Contains("RootEmbankments")||r.name.Contains("CanopyRoot")||r.name.Contains("ForestBackdrop")||r.GetComponentInParent<SpriteRenderer>()!=null||r.transform.GetComponentsInParent<Transform>().Any(t=>t.name=="Reused_ForestSilhouette"));
     hide|=dungeon==4&&(r.name.Contains("CeremonialDoorways")||r.name.Contains("ColumnBases")||r.transform.GetComponentsInParent<Transform>().Any(t=>t.name=="Reused_Column"));
     if(hide)r.enabled=false;
    }
    var opened=new List<Collider>();var points=new List<Vector3>();
    void Capsule(Vector3 p,float radius,float height)
    {var g=new GameObject("RoundedBoundaryProxy");g.transform.SetParent(collision.transform,false);g.transform.position=p;var c=g.AddComponent<CapsuleCollider>();c.radius=radius;c.height=height;c.center=Vector3.up*(height*.5f);}
    void Pocket(float edge,float z,float outward)
    {
     int openedBefore=opened.Count;foreach(var c in All<BoxCollider>(scene).Where(c=>c.name=="BoundaryCollision"&&Mathf.Abs(c.transform.position.x-edge)<.8f&&Mathf.Abs(c.transform.position.z-z)<1))
     {c.enabled=false;opened.Add(c);}
     if(opened.Count==openedBefore)throw new IOException("No exact boundary section found for pocket");
     var center=new Vector3(edge,0,z);var shape=new Shape();shape.Disc(center,4,p=>Mathf.Max(0,(p.x-edge)*outward)*.08f);
     var floor=shape.Save(prefix+"PocketFloor"+points.Count,collision.transform,earth,true);floor.layer=nav.gameObject.layer;
     for(int n=0;n<=6;n++)
     {float angle=(-90+n*30)*Mathf.Deg2Rad;var dir=new Vector3(Mathf.Cos(angle)*outward,0,Mathf.Sin(angle));var p=center+dir*4.5f;Capsule(p,1.05f,2.5f);Prop(visual.transform,dungeon==2?1:12,p,3.7f,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg+90);}
     points.Add(new Vector3(edge-outward*2,0,z));points.Add(new Vector3(edge+outward*3,.24f,z));points.Add(new Vector3(edge-outward*2,0,z));
    }
    void Island(Vector3 p,int model,float width)
    {Capsule(p,width*.36f,1.25f);Prop(visual.transform,model,p,width,Noise(p.x,p.z)*360);}
    if(dungeon==2)
    {
     Pocket(-14,24,-1);Pocket(-14,92,-1);
     var cells=WhisperGroveLayout.Cells();var skirt=new Shape();var ferns=new Shape();var litter=new Shape();
     for(int z=-3;z<39;z++)for(int x=-10;x<15;x++)
     {
      if(cells.Contains(new Vector2Int(x,z)))continue;
      bool ravine=(z>=10&&z<=12)||(z>=18&&z<=20)||(z>=26&&z<=28);float y=ravine?-6f:-.35f+Mathf.Sin(x*.8f+z*.5f)*.14f;
      skirt.Quad(new Vector3(x*4-2,y,z*4-2),new Vector3(x*4-2,y,z*4+2),new Vector3(x*4+2,y,z*4+2),new Vector3(x*4+2,y,z*4-2));
     }
     skirt.Save(prefix+"ForestGroundBeyondRoots",visual.transform,earth);
     foreach(var c in cells)
     foreach(var side in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
     {
      if(cells.Contains(c+side))continue;var normal=new Vector3(side.x,0,side.y);var p=new Vector3(c.x*4,0,c.y*4)+normal*2.1f;
      if(Mathf.Abs(p.x+14)<.5f&&((Mathf.Abs(p.z-24)<2.5f)||(Mathf.Abs(p.z-92)<2.5f)))continue;
      float h=Noise(p.x,p.z);Prop(visual.transform,1,p+normal*.7f-Vector3.up*.10f,4.6f,Mathf.Atan2(normal.x,normal.z)*Mathf.Rad2Deg);
      if(h>.68f){Prop(visual.transform,5,p+normal*4,6+h*3,h*360,true);Prop(visual.transform,6,p+normal*1.3f,1.3f+h,h*140);}
      for(int plant=0;plant<3;plant++)Fern(ferns,p-normal*.4f+new Vector3(Mathf.Sin(plant*4+h),0,Mathf.Cos(plant*5+h)),.45f+h*.55f,h*360+plant*50);
     }
     ferns.Save(prefix+"FernUnderstory",visual.transform,leaf);
     foreach(var spec in new[]{new Vector3(-7,0,8),new Vector3(7,0,29),new Vector3(18,0,55),new Vector3(31,0,69),new Vector3(-7,0,86),new Vector3(7,0,101),new Vector3(7,0,120),new Vector3(25,0,136)})
     {Prop(visual.transform,3,spec,5.5f,Noise(spec.x,spec.z)*35-17);Prop(visual.transform,18,spec+new Vector3(2,5,1),2.7f,45,false,true);}
     foreach(var spec in new[]{new Vector3(-10,0,14),new Vector3(32,0,58),new Vector3(-10,0,96),new Vector3(26,0,129)})Prop(visual.transform,4,spec,2.8f,Noise(spec.x,spec.z)*150);
     foreach(var spec in new[]{new Vector3(-10,0,30),new Vector3(32,0,62),new Vector3(-10,0,88),new Vector3(27,0,129)})Island(spec,6,2.8f);
     int patch=0;foreach(var center in new[]{new Vector3(1,.06f,12),new Vector3(23,.06f,60),new Vector3(0,.06f,89),new Vector3(16,.06f,126)})
     {
      var puddle=new Shape();puddle.Disc(center,1.35f);puddle.Save(prefix+"WetPatch"+patch,visual.transform,wet);
      for(int n=0;n<80;n++){float a=n*2.4f;var p=center+new Vector3(Mathf.Cos(a)*(1+n%5),0,Mathf.Sin(a)*(1+n%7));var tip=p+new Vector3(.16f,.01f,.05f);litter.Tri(p,p+new Vector3(.06f,.025f,.15f),tip);}
      Particles(visual.transform,"CanopyDust"+patch,center+Vector3.up*3,particle,new Color(.57f,.64f,.34f,.3f),new Vector3(10,2,10),5,.03f);
      Lamp(visual.transform,"FilteredCanopyPool"+patch,center+new Vector3(0,7,-1),new Color(.68f,.76f,.53f),8,16,true);patch++;
     }
     litter.Save(prefix+"FallenLeaves",visual.transform,leaf);
     Sound(visual.transform,new Vector3(-10,2,26),"Assets/Game/Art/Phase9FirstLamentFinish_v001/AirBed.wav",.05f);
     Sound(visual.transform,new Vector3(29,1,63),"Assets/Game/Art/Phase9FirstLamentFinish_v001/StoneDrips.wav",.045f);
    }
    else if(dungeon==3)
    {
     Pocket(10,24,1);Pocket(10,92,1);
     foreach(float z in new[]{24f,32,40})foreach(float side in new[]{-1f,1})Prop(visual.transform,7,new Vector3(side*9.3f,0,z),3.6f,side>0?90:-90,true);
     foreach(float z in new[]{52f,60,68})foreach(float side in new[]{-1f,1})Prop(visual.transform,9,new Vector3(side*9.2f,0,z),3.6f,side>0?90:-90,true);
     foreach(float z in new[]{82f,96f})foreach(float side in new[]{-1f,1})Prop(visual.transform,12,new Vector3(side*8.4f,0,z),3.0f,side>0?70:-70);
     foreach(float z in new[]{30f,61f,90f})
     {Island(new Vector3(5.6f,0,z+4),8,2.8f);Island(new Vector3(-5.6f,0,z-4),8,2.8f);Prop(visual.transform,10,new Vector3(8.8f,0,z+8),3.8f,90,true);Prop(visual.transform,10,new Vector3(-8.8f,0,z-8),3.8f,-90,true);}
     var flows=new List<ParticleSystem>();var cloths=new List<Transform>();
     for(int i=0;i<3;i++)
     {
      var v=BlackPollenLayout.Valves[i];float side=Mathf.Sign(v.x);Prop(visual.transform,11,v+new Vector3(side*2.2f,1.0f,0),2.7f,side>0?90:-90);
      cloths.Add(Cloth(visual.transform,v+new Vector3(side*1.6f,3.7f,1.65f),side>0?90:-90,fabric,i).transform);
      flows.Add(Particles(visual.transform,"VisibleAirflow"+i,v+Vector3.up*1.8f,particle,new Color(.65f,.66f,.28f,.36f),new Vector3(2,1.5f,2),8,.02f,80));
      Lamp(visual.transform,"VentColdAccent"+i,v+new Vector3(-side*.6f,3,0),new Color(.40f,.64f,.58f),3.6f,8);
      Lamp(visual.transform,"CryptWarmPool"+i,new Vector3(0,6,v.z-4),new Color(.85f,.60f,.32f),7,15,true);
      Sound(visual.transform,v+Vector3.up*2,"Assets/Game/Art/Phase9FirstLamentFinish_v001/AirBed.wav",.045f);
      Sound(visual.transform,new Vector3(-6,2,v.z-3),"Assets/Game/Art/Phase9FirstLamentFinish_v001/StoneDrips.wav",.04f);
     }
     marker.Airflow=flows.ToArray();marker.AirflowCloth=cloths.ToArray();
     foreach(float z in new[]{12f,43,77,115}){Prop(visual.transform,18,new Vector3(-5,5.4f,z),3,15,false,true);Particles(visual.transform,"StoneDrips"+z,new Vector3(-5,5,z),particle,new Color(.48f,.62f,.62f,.5f),new Vector3(1,.1f,1),1,.35f,24);}
    }
    else
    {
     foreach(float z in new[]{24f,48f})Prop(visual.transform,13,new Vector3(0,0,z),6.8f);
     foreach(float z in new[]{7f,29,53,74})foreach(float side in new[]{-1f,1})Prop(visual.transform,16,new Vector3(side*8.8f,0,z),5.6f,side*45,true);
     foreach(float z in new[]{16f,38,65})Prop(visual.transform,17,new Vector3(10.7f,.7f,z),2.9f,90);
     Prop(visual.transform,15,new Vector3(0,0,74),4.1f);
     var altar=new GameObject("AltarProxy");altar.transform.SetParent(collision.transform,false);altar.transform.position=new Vector3(0,.55f,74);altar.AddComponent<BoxCollider>().size=new Vector3(3.6f,1.1f,1.6f);
     foreach(var p in new[]{new Vector3(-8,0,9),new Vector3(8,0,19),new Vector3(-8,0,31),new Vector3(8,0,43),new Vector3(-8,0,57)})Island(p,6,2.6f);
     for(int i=0;i<6;i++){float z=9+i*12;Prop(visual.transform,18,new Vector3(i%2==0?-4:4,6.2f,z),3.8f,i*37,false,true);Lamp(visual.transform,"CeremonialPathLight"+i,new Vector3(0,6.5f,z-1),new Color(.87f,.68f,.39f),6.5f,14,true);}
     foreach(var p in new[]{new Vector3(-8,1.9f,16),new Vector3(8,1.9f,35),new Vector3(-8,1.9f,42)})Lamp(visual.transform,"SealSapAccent",p,new Color(.58f,.78f,.38f),2.4f,5);
     var ramp=new Shape();ramp.Quad(new Vector3(5,.025f,67),new Vector3(5,.025f,71),new Vector3(9,.345f,71),new Vector3(9,.345f,67));ramp.Save(prefix+"CeremonialSideRise",collision.transform,wet,true);points.AddRange(new[]{new Vector3(4,0,69),new Vector3(8.5f,.28f,69),new Vector3(4,0,69)});
     Sound(visual.transform,new Vector3(-8,2,40),"Assets/Game/Art/Phase9FirstLamentFinish_v001/AirBed.wav",.04f);Sound(visual.transform,new Vector3(7,2,68),"Assets/Game/Art/Phase9FirstLamentFinish_v001/StoneDrips.wav",.04f);
     Particles(visual.transform,"SanctuaryDust",new Vector3(0,3,64),particle,new Color(.70f,.62f,.37f,.32f),new Vector3(13,3,12),7,.025f);
    }
    foreach(var light in old.LocalLights)if(light!=null)light.intensity*=.55f;
    foreach(var light in All<Light>(scene).Where(l=>l.type==LightType.Directional))light.intensity=light.name=="Directional Light"?(dungeon==2?.48f:.38f):.25f;
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=dungeon==2?new Color(.15f,.18f,.13f):new Color(.13f,.14f,.12f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=dungeon==2?new Color(.09f,.14f,.115f):new Color(.075f,.09f,.085f);RenderSettings.fogDensity=dungeon==2?.026f:.017f;
    marker.BarrierPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(catalogue[14].prefab);marker.TotemPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(catalogue[6].prefab);marker.Motion=movement.ToArray();marker.LocalAudio=audio.ToArray();marker.ImportedInstances=instances;marker.OpenedBoundarySections=opened.ToArray();marker.JourneyWaypoints=points.ToArray();marker.AddedCollisionCount=collision.GetComponentsInChildren<Collider>().Length;
    nav.BuildNavMesh();var fresh=nav.navMeshData;if(fresh==null)throw new IOException("New layout navigation bake empty");nav.RemoveData();result.newNavigation=Art+"/Navigation/D"+dungeon+".asset";AssetDatabase.CreateAsset(fresh,result.newNavigation);nav.navMeshData=fresh;nav.AddData();
    result.instances=instances;result.collidersAfter=All<Collider>(scene).Length;result.openedSections=opened.Count;result.journey=points.ToArray();result.triangles=visual.GetComponentsInChildren<MeshFilter>(true).Sum(m=>Enumerable.Range(0,m.sharedMesh.subMeshCount).Sum(k=>(int)m.sharedMesh.GetIndexCount(k)/3));result.lights=visual.GetComponentsInChildren<Light>().Length;result.particles=visual.GetComponentsInChildren<ParticleSystem>().Length;
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");return result;
   }
   finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
  }
 }
}
