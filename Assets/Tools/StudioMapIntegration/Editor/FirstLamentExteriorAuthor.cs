using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildFirstLamentExterior(string id)=>BuildIntegratedCampaign(id,FirstLamentArchitectureAuthor.ExteriorDoc);}
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string ExteriorDoc="Docs/Phase9/FirstLamentExterior_20261129_01",ExteriorArt="Assets/Game/Art/Phase9FirstLamentExterior_v001";
        public static void BuildExteriorBatch()
        {
            try
            {
                var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-exterior-build-id");
                if(index<0||index+1>=args.Length)throw new ArgumentException("Explicit cumulative build id required");
                StudioMapIntegrationAuthor.BuildFirstLamentExterior(args[index+1]);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(2);}
        }
        static Scene OpenExterior()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve unsaved scene");
            return EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
        }
        [Serializable]sealed class ExteriorSurvey{public string id;public Vector3 entrance;public List<Vector3> samples=new List<Vector3>();public List<string> nearby=new List<string>();}
        public static string InspectExteriorInEditor(string id)
        {
            var scene=OpenExterior();var ground=All<VeldrathGround>(scene).Single();var at=ground.At(VeldrathRegionalLocations.ExteriorXZ(0));
            var r=new ExteriorSurvey{id=id,entrance=at};
            for(int z=-12;z<=12;z+=3)for(int x=-9;x<=9;x+=3)r.samples.Add(ground.At(new Vector2(at.x+x,at.z+z)));
            foreach(var renderer in All<MeshRenderer>(scene))if(Vector3.Distance(renderer.bounds.center,at)<18)r.nearby.Add(renderer.name+" "+renderer.bounds.ToString()+" material="+AssetDatabase.GetAssetPath(renderer.sharedMaterial));
            Directory.CreateDirectory(ExteriorDoc+"/Runs");string json=JsonUtility.ToJson(r,true);File.WriteAllText(ExteriorDoc+"/Runs/"+id+".json",json);return json;
        }
        public static string DressExteriorInEditor(string id)
        {
            var scene=OpenExterior();var ground=All<VeldrathGround>(scene).Single();
            string path=ExteriorArt+"/FirstLamentExteriorEntrance.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();var parent=owner.Architecture.transform;
                if(parent.Find("ThresholdWoodland")!=null)throw new IOException("Woodland already authored");
                var trees=new GameObject("ThresholdWoodland");trees.transform.SetParent(parent,false);
                var collision=prefab.transform.Find("Collision");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
                var points=new[]{new Vector2(-10,2),new Vector2(10,1),new Vector2(-9,-7),new Vector2(9,-7),new Vector2(-5,-13),new Vector2(5,-13),new Vector2(-14,9),new Vector2(14,9)};
                string[] families={"TwistedTree","WitheredTree","DryTree","TwistedTree","WitheredTree","DryTree","TwistedTreeB","DryTreeB"};
                for(int i=0;i<points.Length;i++)
                {
                    var entry=library.Find(families[i]);if(entry?.Prefab==null)throw new IOException("Existing forest family required");
                    var p=prefab.transform.TransformPoint(new Vector3(points[i].x,0,points[i].y));p=ground.At(new Vector2(p.x,p.z));
                    var tree=UnityEngine.Object.Instantiate(entry.Prefab,trees.transform,false);tree.name="ExistingForest_"+families[i]+"_"+i;tree.transform.position=p;
                    var capsule=tree.GetComponentInChildren<CapsuleCollider>();if(capsule==null)throw new IOException("Existing tree collision required");
                    var proxy=new GameObject("TreeProxy"+i);proxy.transform.SetParent(collision,false);proxy.transform.position=p;
                    var copy=proxy.AddComponent<CapsuleCollider>();EditorUtility.CopySerialized(capsule,copy);UnityEngine.Object.DestroyImmediate(capsule);
                    var obstacle=proxy.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Capsule;obstacle.center=copy.center;obstacle.radius=copy.radius;obstacle.height=copy.height;obstacle.carving=true;
                }
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            string receipt="{\"success\":true,\"trees\":8,\"existingFamiliesReused\":true}";File.WriteAllText(ExteriorDoc+"/Runs/"+id+".json",receipt);return receipt;
        }
    }
}
