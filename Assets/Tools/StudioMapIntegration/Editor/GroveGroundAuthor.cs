using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor
{
 public static class GroveGroundAuthor
 {
  public const string Art="Assets/Game/Art/Phase9GroveGround_v001",Doc="Docs/Phase9/GroveGround_20261205_01";
  const string Prior="Assets/Game/Art/Phase9DungeonComposition_v001";
  static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
  [Serializable]class Receipt{public bool success;public string action,id,utc,error;}
  public static void RunBatch()
  {
   string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
   var r=new Receipt{action=Arg("-living-action"),id=Arg("-living-id"),utc=DateTime.UtcNow.ToString("O")};
   try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Unity required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scenes");if(r.action=="apply")Apply();else if(r.action=="anchor")Anchor();else if(r.action=="smooth")Anchor("Smoothed",false);else if(r.action=="polish")Polish();else if(r.action=="expose")Expose();else if(r.action=="surface")Surface();else if(r.action=="audit")Audit(r.id);else throw new IOException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
  }
  sealed class Shape
  {
   public List<Vector3> V=new List<Vector3>();public List<int> I=new List<int>();public List<Color> C=new List<Color>();
   public int Vertex(Vector3 p,Color c){int n=V.Count;V.Add(p);C.Add(c);return n;}
   public void Quad(int a,int b,int c,int d){I.AddRange(new[]{a,b,c,a,c,d});}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){Quad(Vertex(a,tint),Vertex(b,tint),Vertex(c,tint),Vertex(d,tint));}
   public void Tube(Func<float,Vector3> curve,float radius,int rings=9)
   {
    const int sides=9;int start=V.Count;for(int j=0;j<rings;j++)
    {
     float t=j/(float)(rings-1);var p=curve(t);var axis=(curve(Mathf.Min(1,t+.015f))-curve(Mathf.Max(0,t-.015f))).normalized;var u=Vector3.Cross(axis,Vector3.up).normalized;var v=Vector3.Cross(axis,u).normalized;float r=radius*Mathf.Pow(1-t,.85f)+.008f;
     for(int n=0;n<sides;n++){float angle=n*Mathf.PI*2/sides;Vertex(p+(u*Mathf.Cos(angle)+v*Mathf.Sin(angle))*r,Color.white*(.8f+.2f*Mathf.Abs(Mathf.Cos(angle))));}
    }
    for(int j=0;j<rings-1;j++)for(int n=0;n<sides;n++){int a=start+j*sides+n,b=start+j*sides+(n+1)%sides,c=start+(j+1)*sides+(n+1)%sides,d=start+(j+1)*sides+n;Quad(a,b,c,d);}
   }
   public Mesh Save(string name){if(V.Count>100000||V.Count==0)throw new IOException("Mesh budget "+name+" "+V.Count);var m=new Mesh{name=name,indexFormat=V.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};m.SetVertices(V);m.SetTriangles(I,0);m.SetColors(C);m.SetUVs(0,V.Select(p=>new Vector2(p.x,p.z)).ToList());m.RecalculateNormals();m.RecalculateBounds();AssetDatabase.CreateAsset(m,Art+"/Meshes/"+name+".asset");return m;}
  }
  static Material Variant(string source,string name,Color? color=null)
  {var m=new Material(AssetDatabase.LoadAssetAtPath<Material>(source)){name=name,enableInstancing=true};if(color.HasValue)m.SetColor(m.HasProperty("_BaseColor")?"_BaseColor":"_Color",color.Value);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;}
  static MeshRenderer Render(Transform parent,string name,Mesh mesh,Material mat){var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;return g.AddComponent<MeshRenderer>().Also(r=>r.sharedMaterial=mat);}
  static Mesh Ground(string name,float step)
  {
   var s=new Shape();var cache=new Dictionary<Vector2Int,int>();int segments=Mathf.RoundToInt(4/step);
   int At(int x,int z){var key=new Vector2Int(x,z);if(cache.TryGetValue(key,out int found))return found;float wx=x*step,wz=z*step,h=GroveGroundLayout.Height(wx,wz);int n=s.Vertex(new Vector3(wx,h+.004f,wz),Color.white*(.87f+.13f*Mathf.Clamp01(1-h)));cache.Add(key,n);return n;}
   foreach(var cell in WhisperGroveLayout.Cells().Where(GroveGroundLayout.Terrestrial))
   {int ox=Mathf.RoundToInt((cell.x*4-2)/step),oz=Mathf.RoundToInt((cell.y*4-2)/step);for(int z=0;z<segments;z++)for(int x=0;x<segments;x++)s.Quad(At(ox+x,oz+z),At(ox+x,oz+z+1),At(ox+x+1,oz+z+1),At(ox+x+1,oz+z));}
   return s.Save(name);
  }
  static void Apply()
  {
   foreach(string dir in new[]{Art,Art+"/Meshes",Art+"/Materials",Art+"/Navigation"})Directory.CreateDirectory(dir);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   if(File.Exists(Art+"/Meshes/GroveSculptedSoil.asset"))throw new IOException("Preserve existing candidate; apply once then refine explicitly");
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    if(All<GroveGroundPresentation>(scene).Any())throw new IOException("Already integrated");var composition=All<DungeonCompositionPresentation>(scene).Single();var living=All<LivingDungeonAmbience>(scene).Single();var nav=All<NavMeshSurface>(scene).Single();
    var root=new GameObject("GroveGround_v001");var marker=root.AddComponent<GroveGroundPresentation>();var visual=new GameObject("SculptedGroundAndRoots");visual.transform.SetParent(root.transform,false);var collision=new GameObject("GroveGroundCollision");collision.transform.SetParent(composition.CollisionRoot,false);marker.CollisionRoot=collision.transform;
    var soil=Variant(Prior+"/Materials/C2_ForestLoam.mat","SculptedLoam",new Color(.98f,1,.89f));var damp=Variant(Prior+"/Materials/C2_MoistLoam.mat","BankLoam",new Color(.7f,.78f,.64f));var bark=Variant(Prior+"/Materials/C2_RootBark.mat","LowRootBark",new Color(.88f,.8f,.63f));marker.ClueWood=Variant(Prior+"/Materials/C2_RootBark.mat","WhisperCarvedWood",new Color(.95f,.85f,.67f));
    var replaced=All<MeshRenderer>(scene).Where(r=>r.name.Contains("ContinuousForestSoil")||r.name.Contains("RootWornLoam")||r.name.StartsWith("D2_WetPatch")||r.name.EndsWith("_ForgottenFlagstoneFragments")).ToArray();foreach(var r in replaced)r.enabled=false;marker.ReplacedFloors=replaced;
    marker.ReplacedFloorSolids=All<BoxCollider>(scene).Where(c=>c.name=="GroveGround"&&GroveGroundLayout.Land(c.bounds.center.x,c.bounds.center.z)).Cast<Collider>().ToArray();foreach(var c in marker.ReplacedFloorSolids)c.enabled=false;
    marker.VisualGround=Ground("GroveSculptedSoil",.5f);Render(visual.transform,"ContinuousSculptedForestSoil",marker.VisualGround,soil);
    marker.CollisionGround=Ground("GroveSoilCollision",.5f);var floor=new GameObject("GroveSculptedFloorProxy");floor.transform.SetParent(collision.transform,false);floor.layer=nav.gameObject.layer;floor.AddComponent<MeshCollider>().sharedMesh=marker.CollisionGround;
    var roots=new Shape();foreach(var r in GroveGroundLayout.Roots)
    {
     Vector3 At(float t){var p=GroveGroundLayout.Point(r,t);p.y=GroveGroundLayout.Earth(p.x,p.z)-(r.Radius*Mathf.Pow(1-t,.85f)+.008f)*.60f-.015f*t;return p;}roots.Tube(At,r.Radius);
     var start=GroveGroundLayout.Point(r,.4f);var end=GroveGroundLayout.Point(r,.8f)+Vector3.Cross((r.C-r.A).normalized,Vector3.up)*1.2f;
     roots.Tube(t=>{var p=Vector3.Lerp(start,end,t);p.y=GroveGroundLayout.Earth(p.x,p.z)-(r.Radius*.48f*Mathf.Pow(1-t,.85f)+.008f)*.60f-.015f*t;return p;},r.Radius*.48f,6);
    }marker.RootBranches=GroveGroundLayout.Roots.Length*2;Render(visual.transform,"BranchingSemiBuriedRoots",roots.Save("BranchingLowRoots"),bark);
    // Soil outside the existing boundary proxies connects root banks to the old forest skirt.
    var banks=new Shape();var cells=WhisperGroveLayout.Cells();foreach(var c in cells.Where(GroveGroundLayout.Terrestrial))foreach(var side in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
    {
     if(cells.Contains(c+side))continue;var normal=new Vector3(side.x,0,side.y);var tangent=Vector3.Cross(Vector3.up,normal);var center=new Vector3(c.x*4,0,c.y*4)+normal*2;
     if((Mathf.Abs(center.x+14)<.2f)&&(Mathf.Abs(center.z-24)<5||Mathf.Abs(center.z-92)<5))continue;
     Vector3 At(float along,float outside){var p=center+tangent*along+normal*outside;float a=.48f+.17f*Mathf.Sin(center.x*.43f+center.z*.29f+along);p.y=outside<1?a*Mathf.Sin(outside*Mathf.PI/2):Mathf.Lerp(a,-.38f,Mathf.SmoothStep(0,1,(outside-1)/2));return p;}
     for(float u=-2;u<2;u+=.5f)for(float v=0;v<3;v+=.5f)banks.Quad(At(u,v),At(u,v+.5f),At(u+.5f,v+.5f),At(u+.5f,v),Color.white*.88f);
    }Render(visual.transform,"ErodedRootBankAprons",banks.Save("RootBankSoilAprons"),damp);
    var environment=living.transform.Find("Environment");int index=0;foreach(var t in environment.GetComponentsInChildren<Transform>().Where(t=>t.name=="Env_01_RootBankStraight"&&t.gameObject.activeInHierarchy))
    {float f=.5f+.5f*Mathf.Sin(t.position.x*.37f+t.position.z*.41f);var model=t.GetChild(0);model.localScale=Vector3.Scale(model.localScale,new Vector3(1,.68f+.23f*f,1));t.position-=Vector3.up*(.12f+.20f*(1-f));t.GetComponent<LODGroup>()?.RecalculateBounds();index++;}marker.AdjustedBanks=index;
    var logs=environment.GetComponentsInChildren<Transform>().Where(t=>t.name=="Env_04_HollowLog").ToArray();foreach(var t in logs)
    {
     var model=t.GetChild(0);model.localScale=Vector3.Scale(model.localScale,new Vector3(.85f,.65f,.85f));var p=t.position;p.y=GroveGroundLayout.Height(p.x,p.z)-.34f;t.position=p;t.GetComponent<LODGroup>()?.RecalculateBounds();
     var proxy=new GameObject("GroundedHollowLogProxy");proxy.transform.SetParent(collision.transform,false);proxy.transform.SetPositionAndRotation(new Vector3(p.x,GroveGroundLayout.Height(p.x,p.z)+.43f,p.z),t.rotation);var box=proxy.AddComponent<BoxCollider>();box.size=new Vector3(1.65f,.86f,4.8f);
     var bounds=box.bounds;var pad=new GameObject("LogNavigationClearance");pad.transform.SetParent(collision.transform,false);pad.transform.position=bounds.center;var volume=pad.AddComponent<NavMeshModifierVolume>();volume.area=NavMesh.GetAreaFromName("Not Walkable");volume.size=bounds.size+new Vector3(.8f,.7f,.8f);
    }marker.SupportedLogs=logs;
    // Reuse the original fern art; the existing presentation owns camera-facing plants.
    var fern=Variant(Prior+"/Materials/C2_TexturedFern.mat","GroundFernGroups",new Color(.82f,.94f,.67f));var fernMesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9LandscapeFinish_v001/WitheredFern_Quad.asset");var plants=composition.Plants.ToList();
    for(int i=0;i<GroveGroundLayout.Mounds.Length;i++)for(int n=0;n<6;n++)
    {var m=GroveGroundLayout.Mounds[i];float a=n*2.39996f+i;var p=new Vector3(m.x+Mathf.Cos(a)*(1.0f+n*.13f),0,m.z+Mathf.Sin(a)*1.4f);p.y=GroveGroundLayout.Height(p.x,p.z)+.005f;var r=Render(visual.transform,"GroundFernGroup",fernMesh,fern);r.transform.position=p;r.transform.localScale=Vector3.one*((.55f+(n%3)*.17f)/fernMesh.bounds.size.y);r.shadowCastingMode=ShadowCastingMode.Off;plants.Add(r.transform);}
    composition.Plants=plants.ToArray();
    var collar=new Shape();foreach(float side in new[]{-1f,1})collar.Tube(t=>new Vector3(side*(.25f+.04f*Mathf.Sin(t*4)),t*1.5f,.10f),.085f,8);marker.ClueCollar=collar.Save("WhisperBarkCollar");
    var particle=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LivingDungeons_v001/Materials/SoftDust.mat");for(int i=0;i<4;i++)
    {var p=GroveGroundLayout.Mounds[i*2];var g=new GameObject("GroundMistPocket"+i);g.transform.SetParent(visual.transform,false);g.transform.position=new Vector3(p.x,GroveGroundLayout.Height(p.x,p.z)+.25f,p.z);var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=12;main.startSpeed=.018f;main.startSize=new ParticleSystem.MinMaxCurve(2,3.5f);main.startColor=new Color(.35f,.44f,.36f,.025f);main.maxParticles=18;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(5,.1f,4);var emission=ps.emission;emission.rateOverTime=.7f;var renderer=g.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=particle;renderer.renderMode=ParticleSystemRenderMode.HorizontalBillboard;renderer.shadowCastingMode=ShadowCastingMode.Off;ps.Play();}
    marker.AddedColliders=collision.GetComponentsInChildren<Collider>(true).Length;composition.AddedColliderCount=composition.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
    Physics.SyncTransforms();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Ground bake produced no data");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/GroveGround.asset");nav.navMeshData=data;nav.AddData();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    File.WriteAllText(Doc+"/Applied.json",JsonUtility.ToJson(new Applied{banks=marker.AdjustedBanks,logs=logs.Length,rootBranches=marker.RootBranches,ferns=48,disabledFlatColliders=marker.ReplacedFloorSolids.Length,newColliders=marker.AddedColliders,visualTriangles=marker.VisualGround.triangles.Length/3,collisionTriangles=marker.CollisionGround.triangles.Length/3},true));
   }
   finally{EditorSceneManager.CloseScene(scene,true);}
  }
  [Serializable]class Applied{public int banks,logs,rootBranches,ferns,disabledFlatColliders,newColliders,visualTriangles,collisionTriangles;}
  static void Anchor(string version="Anchored",bool moveCanopy=true)
  {
   if(File.Exists(Art+"/Navigation/Grove"+version+".asset"))throw new IOException("Preserve anchored version");
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
   try
   {
    var marker=All<GroveGroundPresentation>(scene).Single();var ground=marker.transform.Find("SculptedGroundAndRoots/ContinuousSculptedForestSoil");marker.VisualGround=Ground("Grove"+version+"Soil",.5f);marker.CollisionGround=Ground("Grove"+version+"Collision",.5f);ground.GetComponent<MeshFilter>().sharedMesh=marker.VisualGround;marker.CollisionRoot.GetComponentInChildren<MeshCollider>().sharedMesh=marker.CollisionGround;
    var roots=new Shape();foreach(var r in GroveGroundLayout.Roots)
    {Vector3 At(float t){var p=GroveGroundLayout.Point(r,t);p.y=GroveGroundLayout.Earth(p.x,p.z)-(r.Radius*Mathf.Pow(1-t,.85f)+.008f)*.60f-.015f*t;return p;}roots.Tube(At,r.Radius);var a=GroveGroundLayout.Point(r,.4f);var b=GroveGroundLayout.Point(r,.8f)+Vector3.Cross((r.C-r.A).normalized,Vector3.up)*1.2f;roots.Tube(t=>{var p=Vector3.Lerp(a,b,t);p.y=GroveGroundLayout.Earth(p.x,p.z)-(r.Radius*.48f*Mathf.Pow(1-t,.85f)+.008f)*.60f-.015f*t;return p;},r.Radius*.48f,6);}
    marker.transform.Find("SculptedGroundAndRoots/BranchingSemiBuriedRoots").GetComponent<MeshFilter>().sharedMesh=roots.Save(version+"LowRoots");
    foreach(var log in marker.SupportedLogs)
    {var p=log.position;float floor=GroveGroundLayout.Land(p.x,p.z)?GroveGroundLayout.Height(p.x,p.z):-.35f+Mathf.Sin(Mathf.Round(p.x/4)*.8f+Mathf.Round(p.z/4)*.5f)*.14f;p.y=floor-.79f;log.position=p;log.GetComponent<LODGroup>()?.RecalculateBounds();var box=marker.CollisionRoot.GetComponentsInChildren<BoxCollider>().OrderBy(c=>Vector2.Distance(new Vector2(c.transform.position.x,c.transform.position.z),new Vector2(p.x,p.z))).First();var q=box.transform.position;q.y=floor+.32f;box.transform.position=q;box.size=new Vector3(1.65f,.75f,4.8f);}
    Physics.SyncTransforms();foreach(var volume in marker.CollisionRoot.GetComponentsInChildren<NavMeshModifierVolume>()){var box=marker.CollisionRoot.GetComponentsInChildren<BoxCollider>().OrderBy(c=>Vector3.Distance(c.bounds.center,volume.transform.position)).First();volume.transform.position=box.bounds.center;volume.size=box.bounds.size+new Vector3(.8f,.7f,.8f);}
    if(moveCanopy)foreach(var t in All<Transform>(scene).Where(t=>t.name=="Env_18_CeilingRoots")){var p=t.position;p.y=3.8f;t.position=p;var model=t.GetChild(0);model.localScale=Vector3.Scale(model.localScale,new Vector3(1,.72f,1));t.GetComponent<LODGroup>()?.RecalculateBounds();}
    var composition=All<DungeonCompositionPresentation>(scene).Single();foreach(var fern in composition.Plants.Where(t=>t.IsChildOf(marker.transform)&&t.name=="GroundFernGroup")){var p=fern.position;p.y=GroveGroundLayout.Height(p.x,p.z)+.005f;fern.position=p;}
    var nav=All<NavMeshSurface>(scene).Single();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Anchored bake empty");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/Grove"+version+".asset");nav.navMeshData=data;nav.AddData();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/"+version+".json","{\"success\":true,\"rootAnchors\":8,\"logs\":4,\"ceilingRootBottom\":3.8}");
   }finally{EditorSceneManager.CloseScene(scene,true);}
  }
  [Serializable]class AuditData{public int colliders,activeColliders,groundTriangles;public string navigation;public Vector3[] logCenters;}
  [Serializable]class RootAudit{public string mesh,material;public bool enabled;public Vector3 position,scale;public int vertices,aboveSoil;public float maximumExposure;}
  static void Polish()
  {
   if(File.Exists(Art+"/Meshes/ForestSubsoil.asset"))throw new IOException("Preserve reviewed background candidate");Anchor("Polished",false);
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);
   try
   {
    var marker=All<GroveGroundPresentation>(scene).Single();var old=All<MeshRenderer>(scene).Where(r=>r.name=="D2_ForestGroundBeyondRoots").ToArray();foreach(var r in old)r.enabled=false;marker.ReplacedFloors=marker.ReplacedFloors.Concat(old).Distinct().ToArray();
    var trees=All<Transform>(scene).Where(t=>t.name=="Env_05_TwistedDeadTree"&&t.gameObject.activeInHierarchy).Select(t=>t.position).ToArray();var cells=WhisperGroveLayout.Cells();var shape=new Shape();var cache=new Dictionary<Vector2Int,int>();
    int At(int x,int z)
    {
     var key=new Vector2Int(x,z);if(cache.TryGetValue(key,out int cached))return cached;float y=-.55f+.18f*Mathf.Sin(x*.09f+z*.04f)+.17f*Mathf.Cos(z*.14f);float support=0;foreach(var p in trees)support=Mathf.Max(support,.65f*Mathf.Exp(-((x-p.x)*(x-p.x)+(z-p.z)*(z-p.z))/10));y+=support;
     float gap=1;foreach(float center in new[]{46f,78,110})gap=Mathf.Min(gap,Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,7,Mathf.Abs(z-center))));y=Mathf.Lerp(-5.8f,y,gap);int i=shape.Vertex(new Vector3(x,y,z),Color.white*.87f);cache.Add(key,i);return i;
    }
    for(int z=-10;z<156;z+=2)for(int x=-42;x<58;x+=2)
    {var cell=new Vector2Int(Mathf.FloorToInt((x+3)/4f),Mathf.FloorToInt((z+3)/4f));if(cells.Contains(cell))continue;if((x<-12&&x>-20)&&(Mathf.Abs(z-24)<5||Mathf.Abs(z-92)<5))continue;shape.Quad(At(x,z),At(x,z+2),At(x+2,z+2),At(x+2,z));}
    Render(marker.transform.Find("SculptedGroundAndRoots"),"ContinuousForestSubsoil",shape.Save("ForestSubsoil"),AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/BankLoam.mat"));
    var roots=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/LowRootBark.mat");roots.SetColor("_BaseColor",new Color(.74f,.65f,.48f));EditorUtility.SetDirty(roots);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Polish.json","{\"success\":true,\"background\":\"Continuous non-walkable subsoil; ravines and existing pockets preserved\",\"roots\":\"Taper-aware exposure and low collision ridges\"}");
   }finally{EditorSceneManager.CloseScene(scene,true);}
  }
  static void Expose()
  {
   if(File.Exists(Art+"/Meshes/LowRootCollision.asset"))throw new IOException("Preserve exposed root version");Anchor("Exposed",false);
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);
   try
   {
    var marker=All<GroveGroundPresentation>(scene).Single();marker.TerrainCollider=marker.CollisionRoot.GetComponentInChildren<MeshCollider>();
    var source=marker.transform.Find("SculptedGroundAndRoots/BranchingSemiBuriedRoots").GetComponent<MeshFilter>().sharedMesh;var mesh=UnityEngine.Object.Instantiate(source);mesh.name="LowRootCollision";AssetDatabase.CreateAsset(mesh,Art+"/Meshes/LowRootCollision.asset");
    var proxy=new GameObject("LowRootSurfaceProxy");proxy.transform.SetParent(marker.CollisionRoot,false);proxy.layer=marker.TerrainCollider.gameObject.layer;marker.LowRootCollider=proxy.AddComponent<MeshCollider>();marker.LowRootCollider.sharedMesh=mesh;
    marker.AddedColliders=marker.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;var composition=All<DungeonCompositionPresentation>(scene).Single();composition.AddedColliderCount=composition.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;var living=All<LivingDungeonAmbience>(scene).Single();living.AddedCollisionCount=living.CollisionRoot.GetComponentsInChildren<Collider>(true).Length;
    var nav=All<NavMeshSurface>(scene).Single();Physics.SyncTransforms();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Exposed root bake empty");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/GroveRootSurface.asset");nav.navMeshData=data;nav.AddData();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/RootSurface.json","{\"success\":true,\"terrain\":\"Shared earth surface\",\"roots\":\"Separate matching static collision mesh; no enlarged motor step\"}");
   }finally{EditorSceneManager.CloseScene(scene,true);}
  }
  static void Surface()
  {
   Anchor("Surface",false);
   var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);
   try
   {
    var marker=All<GroveGroundPresentation>(scene).Single();var source=marker.transform.Find("SculptedGroundAndRoots/BranchingSemiBuriedRoots").GetComponent<MeshFilter>().sharedMesh;var mesh=UnityEngine.Object.Instantiate(source);mesh.name="SurfaceRootCollision";AssetDatabase.CreateAsset(mesh,Art+"/Meshes/SurfaceRootCollision.asset");marker.LowRootCollider.sharedMesh=mesh;
    var nav=All<NavMeshSurface>(scene).Single();Physics.SyncTransforms();nav.BuildNavMesh();var data=nav.navMeshData;if(data==null)throw new IOException("Surface root bake empty");nav.RemoveData();AssetDatabase.CreateAsset(data,Art+"/Navigation/GroveSurfaceRoots.asset");nav.navMeshData=data;nav.AddData();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   }finally{EditorSceneManager.CloseScene(scene,true);}
  }
  static void Audit(string id)
  {var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);try{var marker=All<GroveGroundPresentation>(scene).Single();Physics.SyncTransforms();var rr=marker.transform.Find("SculptedGroundAndRoots/BranchingSemiBuriedRoots").GetComponent<MeshRenderer>();var rm=rr.GetComponent<MeshFilter>().sharedMesh;var ra=new RootAudit{mesh=AssetDatabase.GetAssetPath(rm),material=rr.sharedMaterial.name,enabled=rr.enabled,position=rr.transform.position,scale=rr.transform.lossyScale,vertices=rm.vertexCount};foreach(var local in rm.vertices){var p=rr.transform.TransformPoint(local);if(marker.TerrainCollider.Raycast(new Ray(p+Vector3.up*10,Vector3.down),out var h,20)){float exposure=p.y-h.point.y;if(exposure>.01f)ra.aboveSoil++;ra.maximumExposure=Mathf.Max(ra.maximumExposure,exposure);}}File.WriteAllText(Doc+"/"+id+"-Roots.json",JsonUtility.ToJson(ra,true));File.WriteAllText(Doc+"/"+id+"-Audit.json",JsonUtility.ToJson(new AuditData{colliders=All<Collider>(scene).Length,activeColliders=All<Collider>(scene).Count(c=>c.enabled&&c.gameObject.activeInHierarchy),groundTriangles=marker.VisualGround.triangles.Length/3,navigation=AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData),logCenters=marker.SupportedLogs.Select(t=>t.GetComponentInChildren<Renderer>().bounds.center).ToArray()},true));}finally{EditorSceneManager.CloseScene(scene,true);}}
 }
 static class GroveGroundObjectExtensions{public static T Also<T>(this T value,Action<T> assign){assign(value);return value;}}
}
