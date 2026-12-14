using System;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Edrath.Veldrath
{
 [DefaultExecutionOrder(650)]public sealed class GroveGroundPresentation:MonoBehaviour
 {
  public Mesh VisualGround,CollisionGround;public Collider[] ReplacedFloorSolids=Array.Empty<Collider>();public Renderer[] ReplacedFloors=Array.Empty<Renderer>();public Material ClueWood;public Mesh ClueCollar;
  public Transform[] SupportedLogs=Array.Empty<Transform>();public int RootBranches,AdjustedBanks,AddedColliders;public Transform CollisionRoot;public MeshCollider TerrainCollider,LowRootCollider;public bool Ready{get;private set;}public int FinishedHints{get;private set;}
  IEnumerator Start()
  {
   VeldrathWorldDirector world=null;LivingDungeonAmbience living=null;
   while(world==null||!world.Ready||living==null||!living.Ready){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);living=FindObjectsByType<LivingDungeonAmbience>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
   foreach(var hint in gameObject.scene.GetRootGameObjects().Where(g=>g.name.StartsWith("WhisperHint")))
   {
    var stem=hint.transform.Find("CarvedRootPillar");if(stem!=null)stem.GetComponent<Renderer>().sharedMaterial=ClueWood;
    var g=new GameObject("GroundedClueBarkCollar");g.transform.SetParent(hint.transform,false);g.AddComponent<MeshFilter>().sharedMesh=ClueCollar;g.AddComponent<MeshRenderer>().sharedMaterial=ClueWood;FinishedHints++;
   }
   Ready=true;
  }
 }
}
