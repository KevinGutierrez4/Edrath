using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    { public static void BuildFirstLamentPolish(string id) => BuildIntegratedCampaign(id, FirstLamentArchitectureAuthor.PolishDoc); }
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string PolishDoc="Docs/Phase9/FirstLamentPolish_20261129_01";
        public const string PolishArt="Assets/Game/Art/Phase9FirstLamentPolish_v001";
        [Serializable] sealed class PolishReceipt
        { public string id,action,utc,error; public bool success,physicsPreserved,navigationPreserved; public int triangles,branches,ferns,rubble,renderers,sources; }
        [Serializable] sealed class PolishMeshRow
        { public string name,parent,mesh,material,shader; public bool enabled,active;public int vertices,triangles;public Vector3 center,size; }
        [Serializable] sealed class PolishInspection
        { public string utc;public int colliders;public Color ambient;public float directional;public PolishMeshRow[] meshes; }
        public static void PolishRunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];
            Directory.CreateDirectory(PolishDoc+"/Runs");string output=PolishDoc+"/Runs/"+id+".json";
            if(File.Exists(output))throw new IOException("Fresh evidence required");
            var r=new PolishReceipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Editor version");
                if(action=="audit")InspectPolish(Open(),id);
                else if(action=="apply")ApplySevenPolish(r);
                else if(action=="finish")
                {
                    var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
                    RenderSettings.ambientLight=new Color(.246f,.26f,.246f);
                    var finish=All<FirstLamentFinish>(scene).Single();r.triangles=finish.AddedTriangles;r.branches=finish.FineBranches;r.ferns=finish.Ferns;r.rubble=finish.RubblePieces;r.renderers=finish.GetComponentsInChildren<Renderer>().Length;r.sources=finish.Ambience.Length;
                    r.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Value==EditorJsonUtility.ToJson(p.Key));r.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));
                    if(!r.physicsPreserved||!r.navigationPreserved)throw new IOException("Lighting refinement changed collision/navigation");
                    EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                }
                else if(action=="build")StudioMapIntegrationAuthor.BuildFirstLamentPolish(id);
                else throw new ArgumentException(action);
                r.success=true;
            }
            catch(Exception e){r.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(output,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        static void InspectPolish(Scene scene,string id)
        {
            var inspection=new PolishInspection{utc=DateTime.UtcNow.ToString("O"),colliders=All<Collider>(scene).Count(),ambient=RenderSettings.ambientLight,
                directional=All<Light>(scene).First(l=>l.type==LightType.Directional).intensity,
                meshes=All<MeshFilter>(scene).Where(f=>f.sharedMesh!=null).Select(f=>
                {var r=f.GetComponent<Renderer>();return new PolishMeshRow{name=f.name,parent=f.transform.parent!=null?f.transform.parent.name:"",mesh=AssetDatabase.GetAssetPath(f.sharedMesh),vertices=f.sharedMesh.vertexCount,triangles=(int)f.sharedMesh.GetIndexCount(0)/3,material=r!=null&&r.sharedMaterial!=null?r.sharedMaterial.name:"",shader=r!=null&&r.sharedMaterial!=null?r.sharedMaterial.shader.name:"",enabled=r!=null&&r.enabled,active=f.gameObject.activeInHierarchy,center=r!=null?r.bounds.center:Vector3.zero,size=r!=null?r.bounds.size:Vector3.zero};}).ToArray()};
            File.WriteAllText(PolishDoc+"/Runs/"+id+"-inspection.json",JsonUtility.ToJson(inspection,true));
        }
        static void ApplySevenPolish(PolishReceipt receipt)
        { PolishGeometryAndSignals(receipt); }
    }
}
