using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        static void RefineFirstLamentFinish(FinishReceipt receipt)
        {
            var scene=Open();var state=All<FirstLamentFinish>(scene).Single();var shell=All<FirstLamentArchitecture>(scene).Single();
            if(AssetDatabase.LoadAssetAtPath<Mesh>(FinishArt+"/EntryCurvedRootFiligree.asset")!=null)throw new IOException("Refinement already exists");
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            var source=shell.Presentation.transform.Find("ApprovedConceptPresentation/SculpturalRootMasses").GetComponent<MeshFilter>().sharedMesh.vertices;
            var names=new[]{"Entry","Mural","Sap","Guardian"};var plans=OrganicPlan();const int massVertices=46*84+2*28*84;
            Vector3 Station(int mass,int step)=>Enumerable.Range(0,14).Select(k=>source[mass*massVertices+step*84+k*6]).Aggregate(Vector3.zero,(a,b)=>a+b)/14;
            int branches=0;
            for(int room=0;room<4;room++)
            {
                var area=plans.Single(a=>a.Name==names[room]);var mesh=new Geo();
                Vector3 Surface(Vector3 p,float inset)
                {
                    var q=new Vector2(p.x,p.z);float best=float.MaxValue;Vector2 hit=q,normal=Vector2.zero;
                    for(int e=0;e<area.Points.Length;e++){var a=area.Points[e];var b=area.Points[(e+1)%area.Points.Length];var d=b-a;var nearest=a+d*Mathf.Clamp01(Vector2.Dot(q-a,d)/d.sqrMagnitude);float distance=(q-nearest).sqrMagnitude;if(distance<best){best=distance;hit=nearest;d.Normalize();normal=new Vector2(-d.y,d.x);}}
                    var result=new Vector3(hit.x+normal.x*inset,p.y,hit.y+normal.y*inset);
                    // Preserve the six openings: focal growth stays on the masonry beside the arch.
                    if(room==1&&result.z>39&&Mathf.Abs(result.x)<3.9f)result.x=Mathf.Sign(p.x)*3.9f;
                    return result;
                }
                int[] steps={4,8,11,17,21,23,29,33,37};float[] direction={1,-1,-1,1,-1,1,1,-1,1};float[] rise={-1.15f,.45f,1.25f,-.65f,.75f,-1.3f,.35f,1.1f,-.8f};
                for(int trunk=0;trunk<(room==1?6:4);trunk++)
                {
                    int mass=trunk<4?room*4+trunk:16+trunk-4;var origin=Station(mass,0);var s=Surface(origin,.2f);var normal=Vector3.ProjectOnPlane(s-Surface(origin,0),Vector3.up).normalized;var tangent=Vector3.Cross(Vector3.up,normal);
                    for(int branch=0;branch<9;branch++)
                    {
                        var a=Station(mass,steps[branch])+normal*.10f;float sign=direction[branch];float length=1.1f+.14f*((branch*3+trunk)%8);float dy=rise[branch];
                        // Opposed control heights produce gentle S-shaped veins rather than a ladder
                        // of straight spines. Tips fade into the same actual masonry surface.
                        var b=Surface(a+tangent*sign*.38f+Vector3.up*(dy>0?.60f:-.22f),.12f);
                        var c=Surface(a+tangent*sign*length*.72f+Vector3.up*(dy>0?-.18f:.35f),.07f);
                        var d=Surface(a+tangent*sign*length+Vector3.up*dy,-.055f);
                        FinishTube(mesh,a,b,c,d,.065f+.012f*(branch%3));branches++;
                    }
                    for(int k=0;k<3;k++)
                    {
                        var a=origin+normal*.12f+tangent*(k-1)*.025f;a.y=.10f;var b=a+tangent*(k-1)*.65f+normal*.3f;b.y=.075f;var c=b+tangent*(k-1)*.5f+normal*.16f;c.y=.035f;var d=c+tangent*(k-1)*.35f;d.y=.01f;
                        FinishTube(mesh,a,b,c,d,.055f);branches++;
                    }
                }
                var replacement=mesh.Mesh(names[room]+"CurvedRootFiligree");SmoothTarget(replacement);AssetDatabase.CreateAsset(replacement,FinishArt+"/"+replacement.name+".asset");
                state.transform.Find(names[room]+"Finish/"+names[room]+"RootFiligree").GetComponent<MeshFilter>().sharedMesh=replacement;
            }
            foreach(var row in new[]{("Entry",new Vector3(0,3.6f,0)),("Sap",new Vector3(0,3.6f,53)),("Guardian",new Vector3(0,3.8f,90))})
            {var light=state.transform.Find(row.Item1+"SoftBounce").GetComponent<Light>();light.transform.position=row.Item2;light.range=14;light.intensity=4;}
            state.FineBranches=branches;state.AddedTriangles=state.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);EditorUtility.SetDirty(state);
            receipt.branches=branches;receipt.triangles=state.AddedTriangles;receipt.ferns=state.Ferns;receipt.rubble=state.RubblePieces;receipt.renderers=state.GetComponentsInChildren<Renderer>().Length;receipt.sources=state.Ambience.Length;
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Refinement altered physics/navigation");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
