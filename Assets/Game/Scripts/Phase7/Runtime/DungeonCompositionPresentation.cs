using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace Edrath.Veldrath
{
 // Scene art only. The existing director, input, motor, camera and save remain owners.
 [DefaultExecutionOrder(450)]public sealed partial class DungeonCompositionPresentation:MonoBehaviour
 {
  public int Dungeon,Revision=1,AddedColliderCount,AuthoredTriangles,ImportedTriangles;
  public Transform[] Plants=Array.Empty<Transform>();public bool PlantsFaceBackward;public Vector3 ExitAnchor;public Transform ExitSeal;public Collider ExitBarrier;public UnityEngine.AI.NavMeshObstacle ExitObstacle;DungeonCompletedExit exit;
  public Transform CollisionRoot;
  public Renderer[] Cutaway=Array.Empty<Renderer>();
  public Renderer[] ReplacedSurfaces=Array.Empty<Renderer>();
  public Vector3[] WalkSites=Array.Empty<Vector3>();
  public Mesh GateConnectors;public Material GateRootMaterial;
  public bool Ready{get;private set;}public int OccludedCount{get;private set;}
  VeldrathWorldDirector world;float[] visibility;MaterialPropertyBlock block;
  static readonly int VisibilityId=Shader.PropertyToID("_Visibility");
  IEnumerator Start()
  {
   block=new MaterialPropertyBlock();
   while(world==null||!world.Ready){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
   var living=FindObjectsByType<LivingDungeonAmbience>().FirstOrDefault(m=>m.gameObject.scene==gameObject.scene);while(living!=null&&!living.Ready)yield return null;
   if(Dungeon==4&&GateConnectors!=null)foreach(var name in new[]{"RootGate0","RootGate1"}){var gate=gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name==name);if(gate!=null){var roots=new GameObject("ArchitectureBoundGateRoots");roots.transform.SetParent(gate.transform,false);roots.AddComponent<MeshFilter>().sharedMesh=GateConnectors;roots.AddComponent<MeshRenderer>().sharedMaterial=GateRootMaterial;}}
   yield return BindPolish();DressChamber();
   visibility=Enumerable.Repeat(1f,Cutaway.Length).ToArray();exit=world.Host.Actor.GetComponent<DungeonCompletedExit>();if(exit==null)exit=world.Host.Actor.gameObject.AddComponent<DungeonCompletedExit>();exit.Bind(world,this);Ready=true;
  }
  void LateUpdate()
  {
   if(!Ready||world==null||world.Host==null)return;WakeRelics();var camera=world.Host.Arena.Binding.CameraRig.Output;var target=world.Host.Actor.transform.position+Vector3.up*.95f;var delta=target-camera.transform.position;var ray=new Ray(camera.transform.position,delta.normalized);OccludedCount=0;
   foreach(var plant in Plants)if(plant!=null){var toward=camera.transform.position-plant.position;toward.y=0;if(toward.sqrMagnitude>.001f)plant.rotation=Quaternion.LookRotation(PlantsFaceBackward?-toward:toward,Vector3.up);var renderer=plant.GetComponent<Renderer>();if(plant.position.y>1.8f&&renderer!=null){var b=renderer.bounds;renderer.enabled=!(b.IntersectRay(ray,out float entry)&&entry<delta.magnitude-.25f);}}
   for(int i=0;i<Cutaway.Length;i++)
   {
    var renderer=Cutaway[i];if(renderer==null)continue;var b=renderer.bounds;b.Expand(.15f);bool hide=b.Contains(camera.transform.position)||(b.IntersectRay(ray,out float distance)&&distance<delta.magnitude-.3f);if(hide)OccludedCount++;
    if(renderer.sharedMaterial==null||!renderer.sharedMaterial.HasProperty(VisibilityId)){renderer.forceRenderingOff=hide;continue;}
    visibility[i]=Mathf.MoveTowards(visibility[i],hide?0:1,Time.unscaledDeltaTime*7);renderer.GetPropertyBlock(block);block.SetFloat(VisibilityId,visibility[i]);renderer.SetPropertyBlock(block);
   }
  }
  void OnDestroy(){ClosePassages();if(relics)Destroy(relics);if(exit!=null)exit.Unbind(this);}
  void OnDisable(){if(block==null)return;foreach(var r in Cutaway)if(r!=null){r.forceRenderingOff=false;r.GetPropertyBlock(block);block.SetFloat(VisibilityId,1);r.SetPropertyBlock(block);}}
 }
}
