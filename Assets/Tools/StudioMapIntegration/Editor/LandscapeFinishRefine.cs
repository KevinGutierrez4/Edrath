using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class LandscapeFinishAuthor
    {
        static void Refine(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var owner=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();if(owner==null)throw new IOException("Existing integrated finish required");
            if(owner.transform.Find("BillboardCanopy")!=null){Backdrops(owner);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json","{\"success\":true,\"backdropsSettled\":true}");return;}
            var draw=owner.GetComponentsInChildren<VeldrathGrassBatch>().Single();
            var canopy=new GameObject("BillboardCanopy");canopy.transform.SetParent(owner.transform,false);var trees=canopy.AddComponent<VeldrathGrassBatch>();trees.Batches=draw.Batches.Where(b=>b.Material.name.Contains("Tree")).ToArray();trees.RenderDistance=105;trees.Shadows=ShadowCastingMode.TwoSided;
            draw.Batches=draw.Batches.Where(b=>!b.Material.name.Contains("Tree")).ToArray();draw.RenderDistance=48;
            var soil=AssetDatabase.LoadAssetAtPath<Material>(Art+"/RootedGreenEarth.mat");var original=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9FirstLamentExterior_v001/RootedForestEarth.mat");if(original.GetTexture("_BaseMap")!=null){soil.SetTexture("_BaseMap",original.GetTexture("_BaseMap"));soil.SetColor("_BaseColor",new Color(.44f,.51f,.32f));}EditorUtility.SetDirty(soil);
            Backdrops(owner);
            var sap=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="OldSapStains"};sap.SetColor("_BaseColor",new Color(.27f,.15f,.035f));sap.SetFloat("_Smoothness",.37f);AssetDatabase.CreateAsset(sap,Art+"/OldSapStains.mat");foreach(var r in owner.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("SapStainedStone")))r.sharedMaterial=sap;
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json","{\"success\":true,\"groundDistance\":48,\"treeDistance\":105,\"groundBatches\":"+draw.Batches.Length+",\"treeBatches\":"+trees.Batches.Length+"}");
        }
        static void Backdrops(VeldrathLandscapeFinish owner)
        {
            if(owner.transform.Find("BackdropsGrounded")!=null)return;
            root=owner.transform;collision=root.Find("Collision");ground=Object.FindAnyObjectByType<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");earth=AssetDatabase.LoadAssetAtPath<Material>(Art+"/RootedGreenEarth.mat");serial=1000;
            foreach(int dungeon in new[]{2,3}){var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==dungeon);var outward=(sector.WalkPoints.Last()-sector.transform.position);outward.y=0;outward.Normalize();Bank("D"+(dungeon+1)+"_BuriedComplexBackdrop",sector.transform.position-outward*27,dungeon==2?14:16,dungeon==2?6:8);}
            Physics.SyncTransforms();
            foreach(var batch in owner.GetComponentsInChildren<VeldrathGrassBatch>().SelectMany(d=>d.Batches))
            {
                for(int i=0;i<batch.Matrices.Length;i++){var matrix=batch.Matrices[i];var p=(Vector3)matrix.GetColumn(3);foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,15,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider is MeshCollider&&hit.collider.transform.IsChildOf(collision)&&hit.normal.y>.55f)p.y=Mathf.Max(p.y,hit.point.y);matrix.SetColumn(3,new Vector4(p.x,p.y,p.z,1));batch.Matrices[i]=matrix;}var bounds=batch.Bounds;bounds.Expand(new Vector3(0,16,0));batch.Bounds=bounds;
            }
            foreach(var capsule in collision.GetComponentsInChildren<CapsuleCollider>()){var p=capsule.transform.position;foreach(var hit in Physics.RaycastAll(p+Vector3.up*12,Vector3.down,15,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.collider is MeshCollider&&hit.collider.transform.IsChildOf(collision)&&hit.normal.y>.55f)p.y=Mathf.Max(p.y,hit.point.y);capsule.transform.position=p;}
            new GameObject("BackdropsGrounded").transform.SetParent(root,false);
        }
    }
}
