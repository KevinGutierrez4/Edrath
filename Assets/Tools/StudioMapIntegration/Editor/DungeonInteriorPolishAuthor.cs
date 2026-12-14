using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonInteriorPolishAuthor
    {
        public const string Doc="Docs/Phase9/DungeonInteriors_20261203_01";
        public const string Art="Assets/Game/Art/Phase9DungeonInteriors_v001";
        static readonly string[] Scenes={PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
        [Serializable]sealed class Receipt{public bool success;public string action,id,utc,error;public SceneAudit[] scenes;}
        [Serializable]sealed class SceneAudit
        {
            public string path;public string[] roots,materials,rendererKinds,navigation;
            public int renderers,enabledRenderers,colliders,triangles,floorCells;
            public Color ambient,fog;public float fogDensity;public LightAudit[] lights;
        }
        [Serializable]sealed class LightAudit{public string name,type,mode,shadows;public Color color;public float intensity,range;public Vector3 position;public bool active;}
        public static void RunBatch()
        {
            string Arg(string flag){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,flag);return i>=0&&i+1<a.Length?a[i+1]:null;}
            string action=Arg("-dungeon-polish-action"),id=Arg("-dungeon-polish-id");
            var receipt=new Receipt{action=action,id=id,utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(!System.Text.RegularExpressions.Regex.IsMatch(id??"","^[A-Za-z0-9_-]+$"))throw new IOException("Explicit fresh run id");
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve pinned Unity");
                for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scenes");
                if(action=="audit")receipt.scenes=Scenes.Select(Audit).ToArray();
                else if(action=="apply"){ApplyInEditor(id);receipt.scenes=Scenes.Select(Audit).ToArray();}
                else throw new InvalidOperationException("Unknown scoped action");
                receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();Debug.LogError(receipt.error);}
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(receipt,true));EditorApplication.Exit(receipt.success?0:1);
        }
        static SceneAudit Audit(string path)
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var roots=scene.GetRootGameObjects();var renderers=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).ToArray();
                var meshes=roots.SelectMany(r=>r.GetComponentsInChildren<MeshFilter>(true)).Where(m=>m.sharedMesh!=null).ToArray();
                return new SceneAudit{path=path,roots=roots.Select(r=>r.name).ToArray(),renderers=renderers.Length,enabledRenderers=renderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy),
                    colliders=roots.Sum(r=>r.GetComponentsInChildren<Collider>(true).Length),triangles=meshes.Sum(m=>Triangles(m.sharedMesh)),
                    floorCells=renderers.Count(r=>r.name=="GroveGround"),materials=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(AssetDatabase.GetAssetPath).Distinct().ToArray(),
                    rendererKinds=renderers.GroupBy(r=>r.name).OrderByDescending(g=>g.Count()).Take(18).Select(g=>g.Key+":"+g.Count()).ToArray(),
                    navigation=roots.SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>(true)).Select(s=>AssetDatabase.GetAssetPath(s.navMeshData)).ToArray(),
                    ambient=RenderSettings.ambientLight,fog=RenderSettings.fogColor,fogDensity=RenderSettings.fogDensity,
                    lights=roots.SelectMany(r=>r.GetComponentsInChildren<Light>(true)).Select(l=>new LightAudit{name=l.name,type=l.type.ToString(),mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),intensity=l.intensity,range=l.range,color=l.color,position=l.transform.position,active=l.enabled&&l.gameObject.activeInHierarchy}).ToArray()};
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        static int Triangles(Mesh mesh){long n=0;for(int i=0;i<mesh.subMeshCount;i++)n+=mesh.GetIndexCount(i)/3;return (int)n;}
    }
}
