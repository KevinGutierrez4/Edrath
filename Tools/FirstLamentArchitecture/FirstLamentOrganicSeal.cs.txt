using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static void SealOrganic(OrganicReceipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();if(state.Presentation.transform.Find("UnionRoofSpandrels")!=null)throw new IOException("Seal already exists");var areas=OrganicPlan();
            var retired=state.Collision.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.name.EndsWith("_ClosedWallProxy")).ToArray();foreach(var c in retired)c.enabled=false;state.SupersededColliders=state.SupersededColliders.Concat(retired).ToArray();
            var spandrels=new Geo();var material=AssetDatabase.LoadAssetAtPath<Material>(OrganicArt+"/CurvedStone.mat");
            foreach(var area in areas)
            {
                var geo=new Geo();float perimeter=0;
                for(int i=0;i<area.Points.Length;i++)
                {
                    Vector2 p=area.Points[i],q=area.Points[(i+1)%area.Points.Length],delta=q-p;var cuts=new List<float>{0,1};
                    // Split at real polygon intersections. Midpoint culling with a .18m offset left cracks at joins.
                    foreach(var other in areas.Where(a=>a!=area))for(int k=0;k<other.Points.Length;k++)
                    {var a=other.Points[k];var e=other.Points[(k+1)%other.Points.Length]-a;float den=Cross2(delta,e);if(Mathf.Abs(den)<.000001f)continue;float t=Cross2(a-p,e)/den,s=Cross2(a-p,delta)/den;if(t>.00001f&&t<.99999f&&s>=0&&s<=1)cuts.Add(t);}
                    cuts=cuts.OrderBy(t=>t).Distinct().ToList();
                    for(int c=0;c<cuts.Count-1;c++)
                    {
                        var start=Vector2.Lerp(p,q,cuts[c]);var end=Vector2.Lerp(p,q,cuts[c+1]);int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(start,end)/.6f));
                        for(int j=0;j<steps;j++)
                        {
                            var a=Vector2.Lerp(start,end,j/(float)steps);var b=Vector2.Lerp(start,end,(j+1f)/steps);if(Vector2.Distance(a,b)<.002f)continue;var mid=(a+b)*.5f;var d=(b-a).normalized;var outside=new Vector2(d.y,-d.x);bool opening=areas.Any(other=>other!=area&&Inside(mid+outside*.001f,other.Points));
                            float H(Vector2 v)=>5.6f+.28f*Mathf.Sin(v.y*.45f)+.2f*Mathf.Cos(v.x*.7f);float top=opening?9:Mathf.Max(H(a),H(b))+.3f,bottom=opening?5.05f:0;
                            var left=new Vector3(a.x,bottom,a.y);var right=new Vector3(b.x,bottom,b.y);var g=opening?spandrels:geo;int n=g.uv.Count;g.Quad(left,right,new Vector3(b.x,top,b.y),new Vector3(a.x,top,a.y));float u=perimeter+Vector2.Distance(p,a),v=Vector2.Distance(a,b);var uv=new[]{new Vector2(u,bottom),new Vector2(u+v,bottom),new Vector2(u+v,top),new Vector2(u,bottom),new Vector2(u+v,top),new Vector2(u,top)};for(int t=0;t<6;t++)g.uv[n+t]=uv[t];
                            var outward=new Vector3(outside.x,0,outside.y);Box(state.Collision.transform,area.Name+"_ClosedWallProxy",new Vector3(mid.x,(bottom+top)*.5f,mid.y)+outward*.25f,new Vector3(v+.035f,top-bottom,.65f),Quaternion.LookRotation(outward));receipt.wallSegments++;
                        }
                    }
                    perimeter+=delta.magnitude;
                }
                var asset=AssetDatabase.LoadAssetAtPath<Mesh>(OrganicArt+"/"+area.Name+"_Masonry.asset");state.Triangles-=(int)asset.GetIndexCount(0)/3;var replacement=geo.Mesh(area.Name+"_Masonry");EditorUtility.CopySerialized(replacement,asset);Object.DestroyImmediate(replacement);EditorUtility.SetDirty(asset);state.Triangles+=geo.t.Count/3;
            }
            SaveOrganic(spandrels,"UnionRoofSpandrels",state.Presentation.transform,material);state.Triangles+=spandrels.t.Count/3;
            var surface=All<NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var nav=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);EditorUtility.CopySerialized(surface.navMeshData,nav);surface.RemoveData();surface.navMeshData=nav;surface.AddData();EditorUtility.SetDirty(nav);receipt.triangles=state.Triangles;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Verify(scene);
        }
    }
}
