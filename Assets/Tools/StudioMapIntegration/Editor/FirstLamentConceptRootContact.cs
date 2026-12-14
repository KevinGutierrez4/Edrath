using System;
using System.IO;
using System.Linq;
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
        [Serializable]sealed class RootContactReceipt{public string utc,cause;public int roots,proxies;public float surfaceOffset;public bool floorsUnchanged;}
        static void CorrectRootContact(TargetReceipt receipt)
        {
            var scene=Open();var state=All<FirstLamentArchitecture>(scene).Single();var group=state.Presentation.transform.Find("ApprovedConceptPresentation");if(group.Find("RootRoomChunkFixed0")!=null)throw new IOException("Root contact already corrected");
            var floors=state.Collision.GetComponentsInChildren<Collider>().Where(c=>c.name.EndsWith("_FloorProxy")).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var source=group.Find("SculpturalRootMasses").GetComponent<MeshFilter>();var mesh=Object.Instantiate(source.sharedMesh);mesh.name="SculpturalRootMasses_v005";var vertices=mesh.vertices;var plans=OrganicPlan().Where(a=>new[]{"Entry","Mural","Sap","Guardian"}.Contains(a.Name)).ToArray();
            const int sides=14,stride=84,longCount=45,shortCount=27,massVertices=(longCount+1)*stride+2*(shortCount+1)*stride;
            Vector3 Station(int start,int j,int count)=>Enumerable.Range(0,sides).Select(s=>vertices[start+(j==count?(count-1)*stride+s*6+5:j*stride+s*6)]).Aggregate(Vector3.zero,(a,b)=>a+b)/sides;
            for(int mass=0;mass<16;mass++)
            {
                int start=mass*massVertices;var centre=Station(start,0,longCount);var point=new Vector2(centre.x,centre.z);float best=float.MaxValue;var inward=Vector3.zero;
                foreach(var area in plans)for(int e=0;e<area.Points.Length;e++){var a=area.Points[e];var b=area.Points[(e+1)%area.Points.Length];var d=b-a;var nearest=a+d*Mathf.Clamp01(Vector2.Dot(point-a,d)/d.sqrMagnitude);float distance=(point-nearest).sqrMagnitude;if(distance<best){best=distance;d.Normalize();inward=new Vector3(-d.y,0,d.x);}}
                for(int i=start;i<start+massVertices;i++){float fade=1-Mathf.Clamp01((vertices[i].y-6.3f)/1.1f);vertices[i]+=inward*(.45f*fade);}
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();SmoothTarget(mesh);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TargetArt+"/"+mesh.name+".asset");source.sharedMesh=mesh;
            foreach(var renderer in group.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("RootRoomChunk")))renderer.enabled=false;TargetRoomChunks(group,source,"RootRoomChunkFixed");
            int proxies=0;
            for(int mass=0;mass<18;mass++)
            {
                int start=mass*massVertices;
                for(int j=0;j<longCount;j+=9)
                {
                    var a=Station(start,j,longCount);var b=Station(start,j+9,longCount);float radius=0;
                    foreach(int station in new[]{j,j+4,j+9}){var c=Station(start,station,longCount);var along=b-a;var projection=a+along*Mathf.Clamp01(Vector3.Dot(c-a,along)/along.sqrMagnitude);float bend=Vector3.Distance(c,projection);int segment=station==longCount?longCount-1:station;for(int s=0;s<sides;s++){int index=start+segment*stride+s*6+(station==longCount?5:0);radius=Mathf.Max(radius,Vector3.Distance(vertices[index],c)+bend);}}
                    var go=new GameObject("RootContact_"+mass+"_"+j);go.transform.SetParent(state.Collision.transform,false);go.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,(b-a).normalized));go.isStatic=true;var collider=go.AddComponent<CapsuleCollider>();collider.radius=radius;collider.height=Vector3.Distance(a,b)+radius*2;collider.direction=1;proxies++;
                }
            }
            var record=new RootContactReceipt{utc=DateTime.UtcNow.ToString("O"),cause="Generic roots followed the wall with an outward0.35m axis offset; taper buried their upper surface. Move toward the visible surface, fade the last tips into masonry and fit smooth collision to actual trunk rings.",roots=18,proxies=proxies,surfaceOffset=.45f,floorsUnchanged=floors.All(p=>EditorJsonUtility.ToJson(p.Key)==p.Value)};if(!record.floorsUnchanged)throw new IOException("Ground collider changed");File.WriteAllText(TargetDoc+"/RootContactChange.json",JsonUtility.ToJson(record,true));
            var surface=All<NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var nav=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);EditorUtility.CopySerialized(surface.navMeshData,nav);surface.RemoveData();surface.navMeshData=nav;surface.AddData();EditorUtility.SetDirty(nav);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyConceptTarget(scene);InspectTargetMetrics(scene,receipt);
        }
    }
}
