using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static void AddDressingSolids(Receipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(state.Collision.GetComponentsInChildren<Collider>().Any(c=>c.name.StartsWith("DressingSolid_")))throw new IOException("Dressing proxies already present");var group=state.Presentation.transform.Find("CollectionDetails");
            // Side-wall pieces are solids; never box-fill an archway or a hollow vault.
            foreach(string id in new[]{"CAP_01","CAP_03","CAP_05"}){var b=group.Find(id).GetComponentInChildren<Renderer>().bounds;Box(state.Collision.transform,"DressingSolid_"+id,b.center,b.size,Quaternion.identity);}
            var surface=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var previous=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);if(surface.navMeshData!=previous){EditorUtility.CopySerialized(surface.navMeshData,previous);surface.RemoveData();surface.navMeshData=previous;surface.AddData();EditorUtility.SetDirty(previous);}AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);receipt.triangles=state.Triangles;receipt.roofPanels=state.RoofPanels;Verify(scene);
        }
    }
}
