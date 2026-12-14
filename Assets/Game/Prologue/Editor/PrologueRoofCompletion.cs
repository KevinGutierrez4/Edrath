using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueRoofCompletion
    {
        public static void CompleteRoofs()
        {
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            try
            {
                const string scenePath="Assets/Scenes/Prologue_OriginVillage.unity";
                File.Copy(scenePath,evidence+"/Before/Village-before-roofs.unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);
                var architecture=GameObject.Find("Aldea de origen · Arquitectura");int count=0;
                var roofPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EmaceArt/Slavic World Free/Prefabs/Compound/Roofs/EA03_Village_Hut_Roof_01c_PRE.prefab");
                if(roofPrefab==null)throw new InvalidOperationException("Authored roof source missing");
                foreach(Transform house in architecture.transform)
                {
                    string source=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(house.gameObject);
                    if(!source.Contains("Comp_03"))continue;
                    var renderers=house.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    var roof=(GameObject)PrefabUtility.InstantiatePrefab(roofPrefab);roof.transform.rotation=house.rotation;
                    var roofRenderers=roof.GetComponentsInChildren<Renderer>();var rb=roofRenderers[0].bounds;foreach(var r in roofRenderers)rb.Encapsulate(r.bounds);
                    float factor=Mathf.Max(bounds.size.x,bounds.size.z)*1.12f/Mathf.Max(rb.size.x,rb.size.z);roof.transform.localScale*=factor;
                    rb=roofRenderers[0].bounds;foreach(var r in roofRenderers)rb.Encapsulate(r.bounds);
                    roof.transform.position+=new Vector3(bounds.center.x-rb.center.x,bounds.max.y-rb.min.y-.25f,bounds.center.z-rb.center.z);
                    roof.transform.SetParent(house,true);roof.name="Cubierta completa";PrefabUtility.RecordPrefabInstancePropertyModifications(roof.transform);count++;
                }
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(evidence+"/RoofCompletion.json","{\"roofsAdded\":"+count+",\"fullPrologueComplete\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/RoofFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
