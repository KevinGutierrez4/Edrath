using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Editor
{
    // Read-only inspection. Never saves a scene, rebuilds navigation or changes art.
    public static class VeldrathDungeonAudit
    {
        [Serializable]class Item{public string path,prefab,mesh,material,shader;public bool active,enabled;public int vertices,triangles,colliders;public Vector3 position,size;public string[] components;}
        [Serializable]class SceneReport{public string scene;public int objects,renderers,activeRenderers,colliders,lights,shadowLights,missingScripts,missingObjectReferences,missingMaterials;public long sourceTriangles;public string collisionSha256;public Item[] candidates;public string[] dependencies,behaviours;}
        [Serializable]class Collision{public string path,type,mesh;public bool enabled,active,trigger;public int layer,direction;public Vector3 position,scale,center,size;public Quaternion rotation;public float radius,height;}
        static string Hierarchy(Transform t){string s=t.name;while(t.parent!=null){t=t.parent;s=t.name+"/"+s;}return s;}
        static int Triangles(Mesh m){if(m==null)return 0;long n=0;for(int i=0;i<m.subMeshCount;i++)if(m.GetTopology(i)==UnityEngine.MeshTopology.Triangles)n+=(long)m.GetIndexCount(i)/3;return(int)Math.Min(n,int.MaxValue);}
        public static void Inspect()
        {
            string scenePath=Environment.GetEnvironmentVariable("EDRATH_DUNGEON_AUDIT_SCENE"),output=Environment.GetEnvironmentVariable("EDRATH_DUNGEON_AUDIT_OUTPUT");
            if(string.IsNullOrEmpty(scenePath)||string.IsNullOrEmpty(output)||!scenePath.StartsWith("Assets/Scenes/Veldrath",StringComparison.Ordinal))throw new InvalidDataException("Explicit canonical scene and fresh output required");
            Directory.CreateDirectory(output);if(File.Exists(output+"/StaticScene.json"))throw new IOException("Preserve earlier audit");
            var scene=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);var roots=scene.GetRootGameObjects();var all=roots.SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            var renderers=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();var colliders=all.SelectMany(t=>t.GetComponents<Collider>()).ToArray();var lights=all.SelectMany(t=>t.GetComponents<Light>()).ToArray();
            var items=new List<Item>();long triangles=0;int missing=0,missingRefs=0,missingMaterials=0;
            foreach(var t in all)
            {
                missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                foreach(var b in t.GetComponents<MonoBehaviour>())if(b!=null){var so=new SerializedObject(b);var p=so.GetIterator();while(p.NextVisible(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue==null&&!p.objectReferenceEntityIdValue.Equals(default(EntityId)))missingRefs++;}
                var r=t.GetComponent<Renderer>();var f=t.GetComponent<MeshFilter>();triangles+=Triangles(f!=null?f.sharedMesh:null);
                if(r!=null)missingMaterials+=r.sharedMaterials.Count(m=>m==null);
                string name=t.name.ToLowerInvariant();
                if(name.Contains("arch")||name.Contains("portal")||name.Contains("passage")||name.Contains("marker")||name.Contains("threshold")||name.Contains("exit")||name.Contains("gate")||name.Contains("totem")||name.Contains("mural")||name.Contains("vent")||name.Contains("illusion")||name.Contains("memory"))
                {
                    var material=r!=null?r.sharedMaterial:null;var mesh=f!=null?f.sharedMesh:null;
                    items.Add(new Item{path=Hierarchy(t),prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject),mesh=mesh!=null?AssetDatabase.GetAssetPath(mesh):null,material=material!=null?AssetDatabase.GetAssetPath(material):null,shader=material!=null&&material.shader!=null?material.shader.name:null,active=t.gameObject.activeInHierarchy,enabled=r!=null&&r.enabled,vertices=mesh!=null?mesh.vertexCount:0,triangles=Triangles(mesh),colliders=t.GetComponentsInChildren<Collider>(true).Length,position=t.position,size=r!=null?r.bounds.size:Vector3.zero,components=t.GetComponents<Component>().Select(c=>c!=null?c.GetType().FullName:"MISSING_SCRIPT").ToArray()});
                }
            }
            var signature=string.Join("\n",colliders.OrderBy(c=>Hierarchy(c.transform)).Select(c=>{var v=new Collision{path=Hierarchy(c.transform),type=c.GetType().Name,enabled=c.enabled,active=c.gameObject.activeInHierarchy,trigger=c.isTrigger,layer=c.gameObject.layer,position=c.transform.position,rotation=c.transform.rotation,scale=c.transform.lossyScale};if(c is BoxCollider box){v.center=box.center;v.size=box.size;}else if(c is CapsuleCollider capsule){v.center=capsule.center;v.radius=capsule.radius;v.height=capsule.height;v.direction=capsule.direction;}else if(c is SphereCollider sphere){v.center=sphere.center;v.radius=sphere.radius;}else if(c is MeshCollider mesh)v.mesh=AssetDatabase.GetAssetPath(mesh.sharedMesh);else if(c is TerrainCollider terrain)v.mesh=AssetDatabase.GetAssetPath(terrain.terrainData);return JsonUtility.ToJson(v);}));string digest;
            using(var sha=System.Security.Cryptography.SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(signature))).Replace("-","").ToLowerInvariant();
            var report=new SceneReport{scene=scenePath,objects=all.Length,renderers=renderers.Length,activeRenderers=renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),colliders=colliders.Length,lights=lights.Length,shadowLights=lights.Count(l=>l.enabled&&l.shadows!=LightShadows.None),missingScripts=missing,missingObjectReferences=missingRefs,missingMaterials=missingMaterials,sourceTriangles=triangles,collisionSha256=digest,candidates=items.ToArray(),dependencies=AssetDatabase.GetDependencies(scenePath,true),behaviours=all.SelectMany(t=>t.GetComponents<MonoBehaviour>()).Where(b=>b!=null).Select(b=>b.GetType().FullName).Distinct().OrderBy(s=>s).ToArray()};
            File.WriteAllText(output+"/StaticScene.json",JsonUtility.ToJson(report,true));Debug.Log("[VELDRATH-DUNGEON-AUDIT] "+scenePath+" objects="+report.objects+" markers="+items.Count+" missing="+(missing+missingRefs+missingMaterials));
        }
    }
}
