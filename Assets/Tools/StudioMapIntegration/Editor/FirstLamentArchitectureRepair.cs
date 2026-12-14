using System;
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
        static void Repair(Receipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(state.Presentation.transform.Find("ClosedPerimeterMasonry")!=null)throw new IOException("Repair already exists");
            var oldWalls=state.Collision.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.EndsWith("_WallProxy")).ToArray();foreach(var c in oldWalls)c.enabled=false;state.SupersededColliders=state.SupersededColliders.Concat(oldWalls).ToArray();
            var oldRenderers=state.Presentation.GetComponentsInChildren<Renderer>().Where(r=>r.name.EndsWith("_Masonry")).ToArray();foreach(var r in oldRenderers)r.enabled=false;state.SupersededRenderers=state.SupersededRenderers.Concat(oldRenderers).ToArray();var masonry=new Geo();
            foreach(var area in Plan())for(int edge=0;edge<area.Points.Length;edge++)
            {
                var a=area.Points[edge];var b=area.Points[(edge+1)%area.Points.Length];int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/.5f);
                for(int step=0;step<steps;step++)
                {
                    var p=Vector2.Lerp(a,b,step/(float)steps);var q=Vector2.Lerp(a,b,(step+1f)/steps);var mid=(p+q)*.5f;if(Opening(mid,area))continue;Vector3 left=new Vector3(p.x,0,p.y),right=new Vector3(q.x,0,q.y),along=(right-left).normalized,outward=Vector3.Cross(Vector3.up,along);float height=Mathf.Max(Height(area,p),Height(area,q))+.2f;
                    masonry.Quad(left,right,right+Vector3.up*height,left+Vector3.up*height);masonry.Quad(right,left,left+Vector3.up*height,right+Vector3.up*height);Box(state.Collision.transform,area.Name+"_ClosedWallProxy",(left+right)*.5f+Vector3.up*height*.5f+outward*FirstLamentArchitecture.WallThickness*.5f,new Vector3(Vector3.Distance(left,right)+.01f,height,FirstLamentArchitecture.WallThickness),Quaternion.LookRotation(outward));
                }
            }
            masonry.Save("ClosedPerimeterMasonry",state.Presentation.transform,AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/RuinsLimestone.mat"));state.Triangles+=masonry.t.Count/3;
            // Background faces must render from inside the enclosure, not only from outside.
            var sky=AssetDatabase.LoadAssetAtPath<Material>(Art+"/OvercastRoofOpenings.mat");sky.SetFloat("_Cull",0);EditorUtility.SetDirty(sky);
            var surface=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var previous=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);if(surface.navMeshData!=previous){EditorUtility.CopySerialized(surface.navMeshData,previous);surface.RemoveData();surface.navMeshData=previous;surface.AddData();EditorUtility.SetDirty(previous);}
            receipt.triangles=state.Triangles;receipt.roofPanels=state.RoofPanels;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
    }
}
