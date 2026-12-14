using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static partial class GroveFinishAuthor
    {
        [Serializable]class ReusedRow{public string prefab;public int triangles;public Vector3 size;}
        [Serializable]class ReusedInventory{public ReusedRow[] models;public int instances,importedTriangles,authoredTriangles;}
        static void Textured()
        {
            const string kit="Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/";
            string[] paths={kit+"FLP_21_MossRock.prefab",kit+"FLP_29_Boulder.prefab",kit+"FLP_08_RuinedPillars.prefab"};
            var prefabs=paths.Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();var rows=new List<ReusedRow>();
            foreach(var prefab in prefabs)
            {
                if(prefab==null)throw new IOException("Existing textured kit missing");var renderers=prefab.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);int tris=prefab.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                if(tris>30000)throw new IOException("Existing prop exceeds30k budget: "+prefab.name+":"+tris);rows.Add(new ReusedRow{prefab=AssetDatabase.GetAssetPath(prefab),triangles=tris,size=bounds.size});
            }
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var finish=All<GroveFinishPresentation>(scene).Single();if(finish.OpaqueEdgeRocks.Length>0)throw new IOException("Already fitted textured props");var opaque=new List<Renderer>();int instances=0,imported=0;
                void Put(int model,Transform parent,Vector3 p,float width,float yaw)
                {
                    var wrapper=new GameObject("TexturedBoundaryProp"+instances);wrapper.transform.SetParent(parent,false);var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[model],wrapper.transform);instance.name="Model";
                    foreach(var c in instance.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
                    var source=instance.GetComponentsInChildren<Renderer>();var b=source[0].bounds;foreach(var r in source.Skip(1))b.Encapsulate(r.bounds);float scale=width/Mathf.Max(b.size.x,b.size.z);instance.transform.localScale*=scale;instance.transform.localRotation=Quaternion.Euler(0,yaw,0);b=source[0].bounds;foreach(var r in source.Skip(1))b.Encapsulate(r.bounds);instance.transform.position+=new Vector3(-b.center.x,-b.min.y,-b.center.z);wrapper.transform.position=p;
                    var lod=instance.GetComponent<LODGroup>();if(lod!=null)lod.RecalculateBounds();foreach(var r in source){r.shadowCastingMode=ShadowCastingMode.On;opaque.Add(r);}instances++;imported+=rows[model].triangles;
                }
                var old=finish.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("NaturalRockBoundary")).ToArray();
                for(int n=0;n<old.Length;n++)
                {
                    var b=old[n].bounds;var p=new Vector3(b.center.x,0,b.center.z);p.y=(GroveGroundLayout.Land(p.x,p.z)?Earth(p):-.45f)-.22f;old[n].enabled=false;Put(n%3==0?1:0,old[n].transform.parent,p,2.9f+N(n,p.x)*.7f,n*37.5f);
                }
                var banks=All<Transform>(scene).Where(t=>t.name=="Env_01_RootBankStraight"&&t.gameObject.activeInHierarchy).ToArray();var center=GroveGroundLayout.Rooms[2];
                foreach(var target in new[]{center+new Vector3(-14,0,-4),center+new Vector3(14,0,5)})
                {
                    var bank=banks.OrderBy(t=>(t.position-target).sqrMagnitude).First();var outward=Vector3.ProjectOnPlane(bank.position-center,Vector3.up).normalized;var p=bank.position+outward*1.7f;p.y=-.55f;Put(2,finish.ZoneRoots[2],p,2.5f,p.x<0?35:-40);
                }
                var floor=new Shape();Vector3 Deep(float x,float z)=>new Vector3(x,-8+.6f*Mathf.Sin(x*.04f)*Mathf.Cos(z*.06f),z);
                for(int z=-40;z<200;z+=8)for(int x=-84;x<108;x+=8)floor.Quad(Deep(x,z),Deep(x,z+8),Deep(x+8,z+8),Deep(x+8,z),Color.white);
                floor.Save("DeepForestFloor",finish.transform,Mat("C2_MoistLoam","DistantForestSoil",new Color(.26f,.32f,.24f)));
                finish.OpaqueEdgeRocks=opaque.ToArray();finish.ImportedTriangles=imported;
                finish.AddedTriangles=finish.GetComponentsInChildren<MeshFilter>().Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/Meshes/")&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).Sum(f=>f.sharedMesh.triangles.Length/3);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/ReusedModels.json",JsonUtility.ToJson(new ReusedInventory{models=rows.ToArray(),instances=instances,importedTriangles=imported,authoredTriangles=finish.AddedTriangles},true));File.WriteAllText(Doc+"/Textured.json",JsonUtility.ToJson(Inspect(scene),true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
