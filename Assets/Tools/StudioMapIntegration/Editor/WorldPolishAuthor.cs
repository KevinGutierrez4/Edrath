using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        public const string PolishDoc="Docs/Phase9/WorldPolish_20261127_01";
        [Serializable]sealed class PolishAudit
        {
            public string utc;public Color ambient,sky,equator,lower;public float ambientIntensity,reflectionIntensity,fogDensity;
            public List<string> lights=new List<string>(),materials=new List<string>(),batches=new List<string>(),sceneMeshes=new List<string>(),serviceModels=new List<string>();
            public int forestTrees,forestCover;
        }
        static void InspectPolish(string id)
        {
            var scene=Open();var a=new PolishAudit{utc=DateTime.UtcNow.ToString("O"),ambient=RenderSettings.ambientLight,sky=RenderSettings.ambientSkyColor,equator=RenderSettings.ambientEquatorColor,lower=RenderSettings.ambientGroundColor,ambientIntensity=RenderSettings.ambientIntensity,reflectionIntensity=RenderSettings.reflectionIntensity,fogDensity=RenderSettings.fogDensity};
            foreach(var l in All<Light>(scene))a.lights.Add(l.name+" mode="+l.lightmapBakeType+" intensity="+l.intensity+" type="+l.type+" colour="+l.color);
            foreach(var m in All<Renderer>(scene).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct())a.materials.Add(AssetDatabase.GetAssetPath(m)+" | "+m.name+" shader="+m.shader.name+" smooth="+(m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):-1)+" metallic="+(m.HasProperty("_Metallic")?m.GetFloat("_Metallic"):-1)+" glossmap="+(m.HasProperty("_MetallicGlossMap")&&m.GetTexture("_MetallicGlossMap")!=null));
            foreach(var b in All<VeldrathGrassBatch>(scene))a.batches.Add(b.name+" count="+b.TotalInstances+" batches="+b.Batches.Length+" mesh="+AssetDatabase.GetAssetPath(b.Batches[0].Mesh));
            foreach(var f in All<MeshFilter>(scene).Where(f=>f.name.Contains("Road")||f.name.StartsWith("River_")||f.name.Contains("Bridge")))a.sceneMeshes.Add(f.name+" | "+AssetDatabase.GetAssetPath(f.sharedMesh));
            var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");a.forestTrees=forest.Placements.Count(p=>p.Solid);a.forestCover=forest.Placements.Count(p=>!p.Solid);
            foreach(var s in Resources.Load<VeldrathSettlementContent>("F9Settlements").Services)
            {
                a.serviceModels.Add(s.Id+" prefab="+AssetDatabase.GetAssetPath(s.Visual));if(s.Visual==null)continue;
                foreach(var t in s.Visual.GetComponentsInChildren<Transform>(true))if(t.GetComponent<Renderer>()!=null||t.GetComponent<Collider>()!=null)a.serviceModels.Add("  "+t.name+" p="+t.localPosition+" scale="+t.localScale+" collider="+(t.GetComponent<Collider>()!=null));
            }
            Directory.CreateDirectory(PolishDoc);File.WriteAllText(PolishDoc+"/"+id+".json",JsonUtility.ToJson(a,true));
        }
    }
}
