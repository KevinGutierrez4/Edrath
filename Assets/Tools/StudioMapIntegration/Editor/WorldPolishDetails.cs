using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        static void FinishPolishDetails(string id)
        {
            var scene=Open();polish=All<WorldPolishPresentation>(scene).Single();if(polish.AccentInstances>0)throw new InvalidOperationException("Polish accents already present");polishFolder="Assets/Game/Data/Phase9Veldrath/WorldPolish/"+id;if(Directory.Exists(polishFolder))throw new IOException("Preserve accent revision");Directory.CreateDirectory(polishFolder);AssetDatabase.Refresh();ground=All<VeldrathGround>(scene).Single();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var source=All<MeshRenderer>(scene).SelectMany(r=>r.sharedMaterials).First(m=>m!=null&&m.name=="RegionalEarthRoad");var rut=BlendMaterial(source,"WornEarth",.78f);
            foreach(var route in roads.Routes)foreach(int sign in new[]{-1,1}){var mesh=Ribbon(route.Points,(p,s)=>{float at=sign*(.88f+(Noise(XZ(p),8)-.5f)*.18f);return new[]{at-.19f,at,at+.19f};},"WearStrip_"+(polish.WearStrips++),1.8f);VisualMesh(mesh,rut,mesh.name);}
            var pebble=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase7Veldrath/MossRock0.asset");if(pebble==null)throw new InvalidDataException("Existing authored rock mesh required");float w=pebble.bounds.size.x,h=pebble.bounds.size.y;
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase7Veldrath/MossRock.mat")){name="ExistingMossRockInstanced",enableInstancing=true};material.SetFloat("_GpuBillboard",0);material.SetFloat("_WindStrength",0);AssetDatabase.CreateAsset(material,polishFolder+"/MossRockInstanced.mat");var items=RockAccentMatrices(pebble,material);
            var go=Go("WorldPolishRockInstances",polish.DetailRoot.transform);var batch=go.AddComponent<VeldrathGrassBatch>();batch.Batches=Pack(items,28);batch.RenderDistance=55;batch.Shadows=ShadowCastingMode.Off;polish.AccentInstances=items.Count;
            EditorUtility.SetDirty(polish);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(PolishDoc+"/"+id+".json","{\"accentInstances\":"+items.Count+",\"wearStrips\":"+polish.WearStrips+",\"detailTriangles\":"+polish.DetailTriangles+"}");
        }
        static List<(Matrix4x4,Mesh,Material)> RockAccentMatrices(Mesh pebble,Material material)
        {
            float w=pebble.bounds.size.x,h=pebble.bounds.size.y;var items=new List<(Matrix4x4,Mesh,Material)>();
            void Add(Vector2 p){if(items.Count>=1600||VeldrathRegionalTerrainGrid.InLegacy(p)||!ground.RegionalSurface.TrySample(p,out _)||RoadGap(p)<4.4f||ground.RegionalSurface.RiverTerrain.Bridges.Any(br=>br.TryHeight(p,out _)))return;float scale=(.24f+Noise(p,32)*.38f)/Mathf.Max(w,h);items.Add((Matrix4x4.TRS(ground.At(p),Quaternion.identity,Vector3.one*scale),pebble,material));}
            foreach(var arm in ground.RegionalSurface.RiverTerrain.Arms){Vector2? previous=null;for(int i=1;i<arm.Points.Length;i++)
            {var a=XZ(arm.Points[i-1]);var d=XZ(arm.Points[i])-a;int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/8));var side=new Vector2(d.y,-d.x).normalized;for(int k=0;k<n;k++){var p=a+d*(k+.5f)/n;if(previous.HasValue&&(p-previous.Value).sqrMagnitude<49)continue;previous=p;if(Noise(p,7)<.32f)continue;foreach(int sign in new[]{-1,1})Add(p+side*sign*(5.5f+Noise(p,11)*2.2f));}}}
            foreach(var route in roads.Routes){Vector2? previous=null;for(int i=1;i<route.Points.Length;i++)
            {var a=XZ(route.Points[i-1]);var d=XZ(route.Points[i])-a;int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/18));var side=new Vector2(d.y,-d.x).normalized;for(int k=0;k<n;k++){var p=a+d*(k+.5f)/n;if(previous.HasValue&&(p-previous.Value).sqrMagnitude<196)continue;previous=p;if(Noise(p,7)<.36f)continue;Add(p+side*((k%2==0)?-1:1)*(4.8f+Noise(p,2)));}}}return items;
        }
        static void RefinePolishAccents(string id)
        {
            var scene=Open();polish=All<WorldPolishPresentation>(scene).Single();ground=All<VeldrathGround>(scene).Single();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var batch=All<VeldrathGrassBatch>(scene).Single(b=>b.name=="WorldPolishRockInstances");int before=batch.TotalInstances;var sample=batch.Batches[0];var items=RockAccentMatrices(sample.Mesh,sample.Material);batch.Batches=Pack(items,28);polish.AccentInstances=items.Count;EditorUtility.SetDirty(batch);EditorUtility.SetDirty(polish);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(PolishDoc+"/"+id+".json","{\"before\":"+before+",\"after\":"+items.Count+",\"scope\":\"Sample actual distance along profiles, not one group per author control vertex\"}");
        }
    }
}
