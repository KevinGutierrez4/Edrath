using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static partial class DungeonCompositionAuthor
 {
  [Serializable]sealed class AppliedRow{public int dungeon,addedColliders,triangles,surfaces,cutaway;public string scene,nav;}
  [Serializable]sealed class AppliedRows{public AppliedRow[] scenes;}
  static void Apply(bool pilot)
  {
   FolderSetup();var result=new List<AppliedRow>();for(int d=1;d<=4;d++)if(!pilot||d==3)result.Add(Compose(Paths[d-1],d));if(!pilot)Refine();AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/"+(pilot?"Pilot":"Applied")+".json",JsonUtility.ToJson(new AppliedRows{scenes=result.ToArray()},true));
  }
  static AppliedRow Compose(string path,int dungeon)
  {
   var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    var existing=All<DungeonCompositionPresentation>(scene).FirstOrDefault();if(existing!=null)return new AppliedRow{dungeon=dungeon,scene=path,addedColliders=existing.AddedColliderCount,triangles=existing.AuthoredTriangles,nav=AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData)};
    var nav=All<NavMeshSurface>(scene).Single();var living=All<LivingDungeonAmbience>(scene).FirstOrDefault();var go=new GameObject("DungeonComposition_v001");var marker=go.AddComponent<DungeonCompositionPresentation>();marker.Dungeon=dungeon;
    var visual=new GameObject("ArchitectureAndDressing");visual.transform.SetParent(go.transform,false);var collision=new GameObject("CompositionCollision");collision.transform.SetParent(living!=null?living.CollisionRoot:nav.transform,false);marker.CollisionRoot=collision.transform;
    var cut=new List<Renderer>();var replaced=new List<Renderer>();int serial=0;string prefix="C"+dungeon+"_";
    var stone=Surface(prefix+"Limestone",new Color(.68f,.65f,.56f));var floor=Surface(prefix+"WornFloor",dungeon==1?new Color(.65f,.60f,.49f):dungeon==3?new Color(.58f,.60f,.52f):new Color(.64f,.62f,.53f),1,.19f);
    var bark=Surface(prefix+"RootBark",new Color(.65f,.61f,.49f),.25f,.5f);var soil=Surface(prefix+"ForestLoam",new Color(.39f,.46f,.29f),.05f,.22f);var foliage=Surface(prefix+"LeafMass",new Color(.36f,.46f,.20f),0,.6f,.028f);var rootSource=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LivingDungeons_v001/Materials/06_RootStump/Surface.mat");if(rootSource!=null){bark.SetTexture("_BaseMap",rootSource.GetTexture("_BaseMap"));bark.SetFloat("_TextureStrength",1);EditorUtility.SetDirty(bark);}
    GameObject Mesh(Geo geo,string name,Material mat,bool fade=false){var g=geo.Save(prefix+name+serial++,visual.transform,mat);if(fade)cut.Add(g.GetComponent<Renderer>());return g;}
    void Box(Vector3 p,Vector3 size,string name,bool solid=true)
    {var geo=new Geo();geo.Box(p,size,Color.white);Mesh(geo,name,stone,true);if(solid){var c=new GameObject(name+"Proxy");c.transform.SetParent(collision.transform,false);c.transform.position=p;c.AddComponent<BoxCollider>().size=size;}}
    void Arch(float z,float radius,float halfWidth)
    {
     const float spring=3.1f;var crown=new Geo();crown.Crown(new Vector3(0,spring,z),radius,2.15f,.5f,.85f);Mesh(crown,"SegmentedArch",stone,true);
     foreach(float side in new[]{-1f,1})
     {
      Box(new Vector3(side*(radius+.25f),spring*.5f,z),new Vector3(.5f,spring,.85f),"ArchJamb");
      float w=halfWidth-radius-.5f;if(w>.1f)Box(new Vector3(side*(radius+.5f+w*.5f),2.05f,z),new Vector3(w,4.1f,.85f),"SteppedDoorWall");
      Box(new Vector3(side*(radius+.25f),.10f,z),new Vector3(.72f,.20f,1.05f),"ArchFooting");
     }
    }
    void Root(Vector3 p,float side,float reach=2.4f)
    {
     var root=new Geo();root.Tube(new[]{p,p+new Vector3(-side*.15f,.65f,.1f),p+new Vector3(-side*.6f,1.5f,.2f),p+new Vector3(-side*reach,2.4f,.4f)},.23f,Color.white);root.Tube(new[]{p,p+new Vector3(side*.3f,.07f,-.45f),p+new Vector3(side*.8f,.025f,-1.2f)},.19f,Color.white);Mesh(root,"RootButtress",bark,true);var a=p+Vector3.up*.12f;var b=p+new Vector3(-side*.75f,1.65f,.2f);var proxy=new GameObject("RootContactProxy");proxy.transform.SetParent(collision.transform,false);proxy.transform.SetPositionAndRotation(a,Quaternion.FromToRotation(Vector3.up,(b-a).normalized));var solid=proxy.AddComponent<CapsuleCollider>();solid.radius=.22f;solid.height=Vector3.Distance(a,b)+.44f;solid.center=Vector3.up*(Vector3.Distance(a,b)*.5f);
    }
    // Change only scene material assignments. Original shared material assets remain untouched.
    foreach(var r in All<MeshRenderer>(scene).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray())
    {
     bool baseFloor=dungeon==1&&(r.name.StartsWith("IrregularFlagstones")||r.name.StartsWith("Flagstones_"));
     bool earth=dungeon==2&&r.name.Contains("ContinuousForestSoil");
     if(baseFloor||earth){r.sharedMaterial=earth?soil:floor;replaced.Add(r);}
     if(dungeon>=3&&r.name.Contains("_Paving")){r.enabled=false;replaced.Add(r);}
     if(dungeon==3&&r.name=="D3_WornFuneralPassageV2"){r.enabled=false;replaced.Add(r);}
    }
    if(dungeon==3)
    {
     var paving=new Geo();foreach(var cell in BlackPollenLayout.Cells()){var p=new Vector3(cell.x*4,.012f,cell.y*4);paving.Quad(p+new Vector3(-2,0,-2),p+new Vector3(-2,0,2),p+new Vector3(2,0,2),p+new Vector3(2,0,-2),Color.white);}Mesh(paving,"ContinuousCryptFloor",floor);
     foreach(float z in new[]{16f,44,76,106})Arch(z,3.3f,6);
     // Offset screens create funerary bays; valve crossings and the central route remain open.
     foreach(var p in new[]{new Vector3(3.4f,1.1f,24),new Vector3(-3.4f,1.1f,38),new Vector3(3.4f,1.1f,82),new Vector3(-3.4f,1.1f,96)})
     {
      Box(p,new Vector3(.72f,2.2f,4.4f),"FuneraryBayScreen");var top=new Geo();top.Box(p+Vector3.up*1.18f,new Vector3(.86f,.16f,4.55f),Color.white*.85f);Mesh(top,"ErodedScreenCoping",stone,true);
     }
     foreach(float z in new[]{25f,38,53,68,82,96})foreach(float side in new[]{-1f,1})
     {
      if(side>0&&Mathf.Abs(z-24)<4)continue;var guide=VeldrathDungeonDefinition.Load(2).MuralPosition;if(Mathf.Sign(guide.x)==side&&Mathf.Abs(z-guide.z)<5)continue;Box(new Vector3(side*9.25f,.12f,z),new Vector3(1.05f,.24f,3.7f),"EmbeddedNichePlinth");
      Root(new Vector3(side*9.65f,0,z+1.5f),side,1.4f);
     }
     marker.WalkSites=new[]{new Vector3(0,0,10),new Vector3(0,0,20),new Vector3(0,0,40),new Vector3(0,0,48),new Vector3(0,0,72),new Vector3(0,0,80),new Vector3(0,0,102),new Vector3(0,0,110)};
    }
    if(dungeon==4)
    {
     var paving=new Geo();paving.Quad(new Vector3(-11,.012f,-3),new Vector3(-11,.012f,81),new Vector3(11,.012f,81),new Vector3(11,.012f,-3),Color.white);Mesh(paving,"ContinuousCeremonialFloor",floor);
     foreach(float z in new[]{12f,30,54})
     {
      // Open ceremonial arcades frame the view; no wall across the seal approaches.
      var arch=new Geo();arch.Crown(new Vector3(0,4.1f,z),7.7f,2.2f,.45f,.65f);Mesh(arch,"CeremonialArcade",stone,true);
      foreach(float side in new[]{-1f,1}){Box(new Vector3(side*8.0f,2.05f,z),new Vector3(.6f,4.1f,.65f),"CeremonialArcadePost");Root(new Vector3(side*10.0f,0,z-.4f),side,2.4f);}
     }
     var connectors=new Geo();foreach(float side in new[]{-1f,1}){connectors.Tube(new[]{new Vector3(side*10.7f,0,0),new Vector3(side*9.8f,2.1f,.1f),new Vector3(side*7.4f,3.2f,-.1f),new Vector3(side*5.4f,1.5f,.15f)},.34f,Color.white,9);connectors.Tube(new[]{new Vector3(side*9.5f,0,.1f),new Vector3(side*7.7f,.8f,-.1f),new Vector3(side*6.2f,2.3f,.1f),new Vector3(side*3.3f,1.6f,0)},.26f,Color.white,9);}marker.GateConnectors=connectors.Asset(prefix+"GateRootConnectors");marker.GateRootMaterial=bark;
     foreach(var r in All<MeshRenderer>(scene).Where(r=>r.name.Contains("CeremonialInlays")))r.sharedMaterial=Surface(prefix+"OldBronzeInlay",new Color(.42f,.39f,.25f),.6f,.25f);
     marker.WalkSites=new[]{new Vector3(0,0,7),new Vector3(0,0,18),new Vector3(0,0,25),new Vector3(0,0,38),new Vector3(0,0,51),new Vector3(0,0,62)};
    }
    if(dungeon==2)
    {
     var sites=new[]{new Vector3(-10.7f,0,23),new Vector3(10.7f,0,36),new Vector3(17.5f,0,56),new Vector3(30.5f,0,70),new Vector3(-10.7f,0,87),new Vector3(10.7f,0,101),new Vector3(7.7f,0,121),new Vector3(27.5f,0,136)};
     foreach(var p in sites)
     {
      float side=p.x<0?-1:1;Root(p,side,2.5f);var leaves=new Geo();
      for(int f=0;f<18;f++){float angle=f*2.39996f;var basePoint=p+new Vector3(Mathf.Cos(angle)*1.25f,2.6f+Noise(f,p.z)*1.35f,Mathf.Sin(angle)*1.25f);var direction=new Vector3(Mathf.Cos(angle),.05f,Mathf.Sin(angle));for(int n=0;n<5;n++)leaves.Leaf(basePoint+direction*(n*.14f),Quaternion.Euler(0,n%2==0?38:-38,0)*direction,.6f+Noise(f,n)*.25f,Color.white*(.78f+Noise(f,n)*.25f));}
      Mesh(leaves,"ClusteredCanopyLeaves",foliage,true);
     }
     foreach(var interval in new[]{new Vector3(0,5,15),new Vector3(24,54,71),new Vector3(0,85,102),new Vector3(16,118,138)})
     {
      var trail=new Geo();Vector3 At(float z,float side){float t=(z-interval.y)/(interval.z-interval.y);float width=1.3f+.35f*Mathf.Sin(t*12+interval.x);return new Vector3(interval.x+Mathf.Sin(t*4.5f+interval.x)*1.4f+side*width,.016f,z);}
      for(float z=interval.y;z<interval.z;z+=1)trail.Quad(At(z,-1),At(Mathf.Min(z+1,interval.z),-1),At(Mathf.Min(z+1,interval.z),1),At(z,1),Color.white);
      Mesh(trail,"RootWornLoam",Surface(prefix+"PathEarth",new Color(.42f,.42f,.28f),.13f,.35f));
     }
     marker.WalkSites=Array.Empty<Vector3>();
    }
    if(dungeon==1)
    {
     // Preserve the original organic shell, return loop, room metrics and mural solution.
     foreach(var p in VeldrathDungeonDefinition.Load(0).MechanismPositions)
     {
      var well=new Geo();for(int n=0;n<7;n++){float a=n*Mathf.PI*2/7;var q=p+new Vector3(Mathf.Cos(a)*.38f,.035f,Mathf.Sin(a)*.38f);well.Tube(new[]{q,q+new Vector3(.10f,.18f,.04f),p+Vector3.up*.5f},.07f,Color.white,5);}Mesh(well,"TotemRootSetting",bark);
     }
     foreach(var p in new[]{new Vector3(-10,0,8),new Vector3(10,0,34),new Vector3(-10,0,59),new Vector3(10,0,97)})Root(p,Mathf.Sign(p.x),2.7f);
     marker.WalkSites=Array.Empty<Vector3>();
    }
    foreach(var l in All<Light>(scene).Where(l=>l.type==LightType.Directional))
    {
     if(l.name=="VeldrathSoftFill"){l.transform.rotation=Quaternion.Euler(38,148,0);l.intensity=dungeon==1?.46f:.52f;l.color=new Color(.79f,.85f,.83f);}
     else if(l.name=="Directional Light")l.intensity=dungeon==2?.49f:.42f;
    }
    RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=dungeon==1?new Color(.255f,.26f,.245f):dungeon==2?new Color(.235f,.255f,.22f):new Color(.245f,.255f,.235f);
    marker.Cutaway=cut.ToArray();marker.ReplacedSurfaces=replaced.ToArray();marker.AddedColliderCount=collision.GetComponentsInChildren<Collider>(true).Length;marker.AuthoredTriangles=visual.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(i=>(int)f.sharedMesh.GetIndexCount(i)/3));
    if(living!=null)living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
    if(marker.AddedColliderCount>0){nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Empty composition bake");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/D"+dungeon+".asset");nav.navMeshData=data;nav.AddData();}
    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");return new AppliedRow{dungeon=dungeon,scene=path,addedColliders=marker.AddedColliderCount,triangles=marker.AuthoredTriangles,surfaces=replaced.Count,cutaway=cut.Count,nav=AssetDatabase.GetAssetPath(nav.navMeshData)};
   }
   finally{EditorSceneManager.CloseScene(scene,true);}
  }
 }
}
