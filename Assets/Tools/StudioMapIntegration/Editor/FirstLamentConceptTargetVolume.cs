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
        [Serializable]sealed class VerticalChange{public string utc;public float raise,archSpring,archRadius;public int raisedRoofs,raisedWallProxies,raisedLintels,newArchProxies;public bool groundCollidersUnchanged;public string[] alteredColliderFileIds;}
        static void ElevateConceptVolume(TargetReceipt receipt)
        {
            var scene=Open();var shell=All<FirstLamentArchitecture>(scene).Single();var group=shell.Presentation.transform.Find("ApprovedConceptPresentation");if(group.Find("RaisedWallBacking")!=null)throw new IOException("Vertical adaptation already installed");const float raise=1.6f;
            var ground=All<Collider>(scene).Where(c=>c.name.EndsWith("_FloorProxy")||c.name.StartsWith("DressingSolid_CAP_")).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var changed=new List<string>();var change=new VerticalChange{utc=DateTime.UtcNow.ToString("O"),raise=raise,archSpring=3,archRadius=3.1f};
            string Id(Component c)=>GlobalObjectId.GetGlobalObjectIdSlow(c).targetObjectId.ToString();
            var roofs=shell.Presentation.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.EndsWith("_Vault")&&f.GetComponent<Renderer>().enabled).ToArray();
            foreach(var roof in roofs)
            {
                var mesh=Object.Instantiate(roof.sharedMesh);mesh.name=roof.name+"_Raised_v004";var points=mesh.vertices;for(int i=0;i<points.Length;i++)points[i].y+=raise;mesh.vertices=points;mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TargetArt+"/"+mesh.name+".asset");roof.sharedMesh=mesh;
                var proxy=shell.Collision.GetComponentsInChildren<MeshCollider>().Single(c=>c.enabled&&c.name==roof.name+"Proxy");changed.Add(Id(proxy));proxy.sharedMesh=mesh;change.raisedRoofs++;
            }
            foreach(var wall in shell.Collision.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.name.EndsWith("_ClosedWallProxy")))
            {
                var size=wall.size;var position=wall.transform.position;float bottom=position.y-size.y/2;
                if(Mathf.Abs(bottom)<.08f){size.y+=raise;position.y+=raise/2;change.raisedWallProxies++;}
                else if(Mathf.Abs(bottom-5.05f)<.08f){float delta=6.1f-bottom;size.y-=delta;position.y+=delta/2;change.raisedLintels++;}
                else throw new IOException("Unrecognized wall proxy extent "+wall.name+" bottom="+bottom);
                changed.Add(Id(wall));wall.size=size;wall.transform.position=position;
            }
            var stone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat");var mortar=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RecessedMortar.mat");var plans=OrganicPlan();var backing=new Geo();var upper=new Geo();
            foreach(var area in plans)
            {
                var lengths=area.Points.Select((p,i)=>Vector2.Distance(p,area.Points[(i+1)%area.Points.Length])).ToArray();float total=lengths.Sum();
                Vector2 At(float distance){distance=Mathf.Repeat(distance,total);for(int k=0;k<lengths.Length;k++){if(distance<=lengths[k])return Vector2.Lerp(area.Points[k],area.Points[(k+1)%lengths.Length],distance/lengths[k]);distance-=lengths[k];}return area.Points[0];}
                for(float s=0;s<total;s+=.35f){var a=At(s);var b=At(s+.35f);var d=(b-a).normalized;var outside=new Vector2(d.y,-d.x);if(plans.Any(other=>other!=area&&Inside((a+b)*.5f+outside*.03f,other.Points)))continue;backing.Quad(new Vector3(a.x,5.5f,a.y),new Vector3(b.x,5.5f,b.y),new Vector3(b.x,8.3f,b.y),new Vector3(a.x,8.3f,a.y));}
                for(int row=9;row<13;row++)for(float s=(row%2)*.64f;s<total;s+=1.27f){var a=At(s);var b=At(s+1.24f);var mid=(a+b)*.5f;var d=(b-a).normalized;var outside=new Vector2(d.y,-d.x);if(plans.Any(other=>other!=area&&Inside(mid+outside*.03f,other.Points)))continue;var front=new Vector3(-outside.x,0,-outside.y);TargetBlock(upper,new Vector3(mid.x,.32f+row*.62f,mid.y)+front*.035f,new Vector3(d.x,0,d.y),front,Vector2.Distance(a,b)-.02f,.59f,.17f,.028f);}
            }
            TargetSave(backing,"RaisedWallBacking",group,mortar);var upperObject=TargetSave(upper,"UpperAshlarCourses",group,stone);TargetRoomChunks(group,upperObject.GetComponent<MeshFilter>(),"UpperRoomChunk");
            var arch=new Geo();var doorPositions=new[]{new Vector3(0,0,13.6f),new Vector3(2,0,18.5f),new Vector3(0,0,41.6f),new Vector3(0,0,51.5f),new Vector3(0,0,69.4f),new Vector3(0,0,82f)};
            foreach(var p in doorPositions)TargetArch(arch,p,Vector3.right,Vector3.back,3.1f,3);var archMesh=arch.Mesh("CompleteArchedThresholds_v004");AssetDatabase.CreateAsset(archMesh,TargetArt+"/"+archMesh.name+".asset");group.Find("CompleteArchedThresholds").GetComponent<MeshFilter>().sharedMesh=archMesh;
            // Separate smooth, low-resolution collision arch: no bevels/ridges in movement or boom casts.
            for(int door=0;door<doorPositions.Length;door++)
            {
                var proxy=new Geo();var origin=doorPositions[door];Vector3 P(float angle,float radius,float z)=>origin+new Vector3(Mathf.Cos(angle)*radius,3+Mathf.Sin(angle)*radius,z);
                for(int i=0;i<12;i++){float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;var a0=P(a,3.1f,-.7f);var b0=P(b,3.1f,-.7f);var a1=P(a,3.6f,-.7f);var b1=P(b,3.6f,-.7f);var z=Vector3.forward*1.4f;proxy.Quad(a0,b0,b1,a1);proxy.Quad(b0+z,a0+z,a1+z,b1+z);proxy.Quad(a0,a0+z,b0+z,b0);proxy.Quad(b1,a1,a1+z,b1+z);}
                var mesh=proxy.Mesh("ArchCameraProxy"+door);AssetDatabase.CreateAsset(mesh,TargetArt+"/"+mesh.name+".asset");var go=new GameObject(mesh.name);go.transform.SetParent(shell.Collision.transform,false);go.isStatic=true;go.AddComponent<MeshCollider>().sharedMesh=mesh;change.newArchProxies++;
            }
            var roots=group.Find("SculpturalRootMasses").GetComponent<MeshFilter>();var tall=Object.Instantiate(roots.sharedMesh);tall.name="SculpturalRootMasses_v004";var rootPoints=tall.vertices;var rootUv=tall.uv;
            for(int i=0;i<rootPoints.Length;i++)if(rootPoints[i].y>3.2f){float old=rootPoints[i].y;rootPoints[i].y=3.2f+(old-3.2f)*1.6f;rootUv[i].y+=(rootPoints[i].y-old)*.4f;}
            tall.vertices=rootPoints;tall.uv=rootUv;tall.RecalculateNormals();SmoothTarget(tall);tall.RecalculateBounds();AssetDatabase.CreateAsset(tall,TargetArt+"/"+tall.name+".asset");roots.sharedMesh=tall;
            foreach(var r in group.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("RootRoomChunk")))r.enabled=false;TargetRoomChunks(group,roots,"RootRoomChunkTall");
            var oldRibs=group.Find("VaultStructuralRibs").GetComponent<MeshFilter>();var rib=Object.Instantiate(oldRibs.sharedMesh);rib.name="VaultStructuralRibs_v004";var ribPoints=rib.vertices;for(int i=0;i<ribPoints.Length;i++)ribPoints[i].y+=raise;rib.vertices=ribPoints;rib.RecalculateBounds();AssetDatabase.CreateAsset(rib,TargetArt+"/"+rib.name+".asset");oldRibs.sharedMesh=rib;
            change.groundCollidersUnchanged=ground.All(p=>p.Value==EditorJsonUtility.ToJson(p.Key));if(!change.groundCollidersUnchanged)throw new IOException("Ground/previous detail collision changed");change.alteredColliderFileIds=changed.ToArray();File.WriteAllText(TargetDoc+"/VerticalChange.json",JsonUtility.ToJson(change,true));
            var surface=All<NavMeshSurface>(scene).Single();surface.RemoveData();surface.BuildNavMesh();var nav=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(Navigation);EditorUtility.CopySerialized(surface.navMeshData,nav);surface.RemoveData();surface.navMeshData=nav;surface.AddData();EditorUtility.SetDirty(nav);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyConceptTarget(scene);InspectTargetMetrics(scene,receipt);
        }
    }
}
