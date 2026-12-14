using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonExteriorSectorAuthor
    {
        static float FlatDistance(Vector3 p,Vector3 a,Vector3 b,out Vector3 nearest)
        {var d=b-a;d.y=0;var q=p-a;q.y=0;float t=d.sqrMagnitude<.001f?0:Mathf.Clamp01(Vector3.Dot(q,d)/d.sqrMagnitude);nearest=a+d*t;return Vector3.ProjectOnPlane(p-nearest,Vector3.up).magnitude;}
        static void JoinFirstApproach(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var owner=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==0);var ground=Object.FindAnyObjectByType<VeldrathGround>();var portal=owner.transform.position;
            string meshPath=Art+"/D1/ApproachBend.asset";if(File.Exists(meshPath))throw new IOException("Preserve prior approach revision");
            var preceding=owner.WalkPoints.Where(p=>p.x>portal.x+20).ToList();
            var controls=new[]{preceding.Last(),ground.At(new Vector2(portal.x+14,portal.z-7)),ground.At(new Vector2(portal.x+8,portal.z-10)),ground.At(new Vector2(portal.x,portal.z-8)),ground.At(new Vector2(portal.x,portal.z-2.5f))};
            var curve=new List<Vector3>();
            for(int i=0;i<controls.Length-1;i++)
            {
                var p0=controls[Mathf.Max(0,i-1)];var p1=controls[i];var p2=controls[i+1];var p3=controls[Mathf.Min(controls.Length-1,i+2)];int steps=Mathf.CeilToInt(Vector3.Distance(p1,p2)/.65f);
                for(int n=0;n<steps;n++){float t=n/(float)steps;var p=.5f*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t);curve.Add(ground.At(new Vector2(p.x,p.z)));}
            }
            curve.Add(controls.Last());preceding.RemoveAt(preceding.Count-1);preceding.AddRange(curve.Where((p,n)=>n%3==0||n==curve.Count-1));owner.WalkPoints=preceding.ToArray();
            int shifted=0;var collision=owner.transform.Find("Collision");var visuals=owner.transform.Find("Visuals");
            foreach(var collider in collision.GetComponentsInChildren<Collider>())
            {
                var p=collider.transform.position;Vector3 nearest=Vector3.zero;float closest=float.MaxValue;
                for(int i=1;i<curve.Count;i++){float d=FlatDistance(p,curve[i-1],curve[i],out var at);if(d<closest){closest=d;nearest=at;}}
                float footprint=collider is BoxCollider box?Mathf.Max(box.size.x,box.size.z)*.5f:.45f;if(closest>footprint+3)continue;
                var direction=Vector3.ProjectOnPlane(p-nearest,Vector3.up).normalized;if(direction.sqrMagnitude<.1f)direction=Vector3.back;
                var next=nearest+direction*(footprint+3.5f);next=ground.At(new Vector2(next.x,next.z));var delta=next-p;
                string name=collider.name.EndsWith("_Proxy")?collider.name.Substring(0,collider.name.Length-6):"BillboardTree_"+collider.name.Substring("BillboardTrunk_".Length);var visual=visuals.Find(name);if(visual==null)throw new IOException("Scenery proxy lost visual owner "+name);visual.position+=delta;collider.transform.position=next;shifted++;
            }
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();float distance=0;
            for(int i=0;i<curve.Count;i++)
            {
                if(i>0)distance+=Vector3.Distance(curve[i],curve[i-1]);var tangent=curve[Mathf.Min(curve.Count-1,i+1)]-curve[Mathf.Max(0,i-1)];tangent.y=0;tangent.Normalize();var side=Vector3.Cross(Vector3.up,tangent);float width=2.15f+Mathf.Sin(i*.72f)*.17f;
                for(int n=0;n<2;n++){var p=curve[i]+side*(n==0?-width:width);p=ground.At(new Vector2(p.x,p.z))+Vector3.up*.045f;vertices.Add(owner.transform.InverseTransformPoint(p));uv.Add(new Vector2(n,distance/6));}
                if(i>0){int a=(i-1)*2,b=i*2;indices.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
            }
            var mesh=new Mesh{name="D1_GroundFollowingApproachBend"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,meshPath);
            var trail=new GameObject("CurvedApproachToSouthThreshold");trail.transform.SetParent(visuals,false);trail.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=trail.AddComponent<MeshRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9FirstLamentExterior_v001/EntranceEarthApproach.mat");renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;owner.SourceTriangles+=indices.Count/3;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new JoinReceipt{success=true,shifted=shifted,walk=owner.WalkPoints,triangles=indices.Count/3},true));
        }
        [Serializable]sealed class JoinReceipt{public bool success;public int shifted,triangles;public Vector3[] walk;}
    }
}
