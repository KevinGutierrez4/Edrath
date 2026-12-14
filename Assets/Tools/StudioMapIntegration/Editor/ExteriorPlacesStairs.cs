using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static class ExteriorPlacesStairs
    {
        [Serializable]sealed class Sample{public float z,model,support;}
        [Serializable]sealed class Result{public float maximumSlope;public int triangles;public Sample[] samples;}
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);var temporary=new List<GameObject>();
            try
            {
                var marker=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<DungeonExteriorPlacePresentation>()).Single();if(marker.EntranceRamp!=null)throw new IOException("Preserve existing stair support");var threshold=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<DungeonThresholdPresentation>()).Single();var entry=threshold.Entries[2];var site=marker.Sites[2];var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();var colliders=new List<MeshCollider>();
                // Read the actual imported staircase without changing its importer or prefab.
                foreach(var f in entry.AlignedLandmark.GetComponentsInChildren<MeshFilter>(true))
                {
                    var g=new GameObject("TemporaryStairSampler");SceneManager.MoveGameObjectToScene(g,scene);g.transform.SetPositionAndRotation(f.transform.position,f.transform.rotation);g.transform.localScale=f.transform.lossyScale;var c=g.AddComponent<MeshCollider>();c.sharedMesh=f.sharedMesh;colliders.Add(c);temporary.Add(g);
                }
                Physics.SyncTransforms();var rows=new List<Sample>();
                for(int n=0;n<=40;n++)
                {
                    float z=-2+n*.25f,model=-10;
                    foreach(float x in new[]{-.3f,0,.3f})foreach(var c in colliders)
                    {
                        var ray=new Ray(site.Root.TransformPoint(new Vector3(x,2.2f,z)),Vector3.down);if(c.Raycast(ray,out var hit,5)&&hit.normal.y>.5f){float h=site.Root.InverseTransformPoint(hit.point).y;if(h<1.9f)model=Mathf.Max(model,h);}
                    }
                    var at=site.Root.TransformPoint(new Vector3(0,0,z));float terrain=ground.At(new Vector2(at.x,at.z)).y-site.Portal.y;rows.Add(new Sample{z=z,model=model,support=Mathf.Max(terrain+.015f,model>.03f?model+.025f:terrain+.015f)});
                }
                if(rows.Where(r=>r.z>=0&&r.z<=3).Max(r=>r.model)<.2f)throw new IOException("Sampler did not find the visible staircase; preserve scene");
                const float slope=.466f; // tan25°, a smooth physical support over sculpted risers.
                for(int pass=0;pass<2;pass++){for(int n=rows.Count-2;n>=0;n--)rows[n].support=Mathf.Max(rows[n].support,rows[n+1].support-slope*.25f);for(int n=1;n<rows.Count;n++)rows[n].support=Mathf.Max(rows[n].support,rows[n-1].support-slope*.25f);}
                var far=site.Root.TransformPoint(new Vector3(0,0,rows[^1].z));float farTerrain=ground.At(new Vector2(far.x,far.z)).y-site.Portal.y;if(rows[^1].support-farTerrain>.08f)throw new IOException("Ramp does not meet approach ground");
                var vertices=new List<Vector3>();var indices=new List<int>();for(int n=0;n<rows.Count;n++){vertices.Add(new Vector3(-1.7f,rows[n].support,rows[n].z));vertices.Add(new Vector3(1.7f,rows[n].support,rows[n].z));if(n>0){int a=(n-1)*2,b=n*2;indices.AddRange(new[]{a,b,a+1,a+1,b,b+1});}}
                // Winding gives an upward support normal; no rendering mesh is added.
                var mesh=new Mesh{name="D3_StairSupport"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();if(mesh.normals.Any(n=>n.y<.85f))throw new IOException("Invalid walk support normals");AssetDatabase.CreateAsset(mesh,ExteriorPlacesAuthor.Art+"/Meshes/D3_StairSupport.asset");var ramp=new GameObject("D3_WalkableEntranceRamp");ramp.transform.SetParent(marker.Collision,false);ramp.transform.SetPositionAndRotation(site.Portal,site.Root.rotation);ramp.layer=marker.Collision.GetComponentInChildren<Collider>().gameObject.layer;marker.EntranceRamp=ramp.AddComponent<MeshCollider>();marker.EntranceRamp.sharedMesh=mesh;
                foreach(var g in temporary)UnityEngine.Object.DestroyImmediate(g);temporary.Clear();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                float max=0;for(int n=1;n<rows.Count;n++)max=Mathf.Max(max,Mathf.Atan(Mathf.Abs(rows[n].support-rows[n-1].support)/.25f)*Mathf.Rad2Deg);File.WriteAllText(ExteriorPlacesAuthor.Doc+"/StairSupport.json",JsonUtility.ToJson(new Result{maximumSlope=max,triangles=indices.Count/3,samples=rows.ToArray()},true));
            }
            finally{foreach(var g in temporary)if(g!=null)UnityEngine.Object.DestroyImmediate(g);EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
