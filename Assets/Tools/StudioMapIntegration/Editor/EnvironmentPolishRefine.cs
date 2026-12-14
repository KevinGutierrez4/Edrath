using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class EnvironmentPolishAuthor
    {
        [Serializable]sealed class RefinementReceipt{public bool success;public int movedRegionalCover,softenedBanks;}
        [Serializable]sealed class PrefabReceipt{public bool success;public int movedIndividualPlants;public string[] names;}
        static void ClearPrefabs(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);ground=Object.FindAnyObjectByType<VeldrathGround>();river=ground.RegionalSurface.RiverTerrain;roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");landscape=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();natural=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();state=Object.FindAnyObjectByType<EnvironmentPolish>();if(state.IndividualPlantsRepositioned>0)throw new IOException("Preserve existing prefab clearance");sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();paths=landscape.Loops.Select(l=>l.Points).Concat(sectors.Select(s=>s.WalkPoints)).ToArray();var textures=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary").Entries.Where(e=>!e.Id.Contains("Tree")&&e.Sprite!=null).Select(e=>e.Sprite.texture).ToHashSet();var names=new System.Collections.Generic.List<string>();
            foreach(var plant in Object.FindObjectsByType<VeldrathPlantView>().Where(p=>p.Surface!=null&&p.Surface.sprite!=null&&textures.Contains(p.Surface.sprite.texture)&&p.GetComponentsInChildren<Collider>().Length==0))
            {
                var at=plant.transform.position;if(!NearView(at,4.5f))continue;bool found=false;
                for(int n=0;n<120;n++){float angle=Hash(n+serial*17,91)*Mathf.PI*2,r=5+Hash(n+serial*7,63)*8;var candidate=at+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);if(!OnLand(candidate)||NearView(candidate,4.5f)||Wet(candidate)||RoadGap(candidate)<3.7f||PathGap(candidate)<3.3f)continue;plant.transform.position=ground.At(XZ(candidate));names.Add(plant.name+" / "+plant.Surface.sprite.name);state.IndividualPlantsRepositioned++;found=true;break;}
                if(!found)throw new IOException("Could not safely relocate individual plant "+plant.name);serial++;
            }
            if(state.IndividualPlantsRepositioned==0)throw new IOException("Expected the observed individual foreground cover");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new PrefabReceipt{success=true,movedIndividualPlants=state.IndividualPlantsRepositioned,names=names.ToArray()},true));
        }
        static void BindRegional(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var polish=Object.FindAnyObjectByType<WorldPolishPresentation>();if(polish==null)throw new IOException("Existing presentation owner required");
            foreach(var binding in polish.InstanceBindings)if(binding.target!=null)binding.after=binding.target.Batches;
            EditorUtility.SetDirty(polish);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json","{\"success\":true,\"existingPresentationBindingsUpdated\":true}");
        }
        static void Refine(string id)
        {
            const string art="Assets/Game/Art/Phase9EnvironmentPolish_v002";if(Directory.Exists(art))throw new IOException("Preserve previous refinement");var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);ground=Object.FindAnyObjectByType<VeldrathGround>();river=ground.RegionalSurface.RiverTerrain;roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");landscape=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();natural=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();state=Object.FindAnyObjectByType<EnvironmentPolish>();sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();paths=landscape.Loops.Select(l=>l.Points).Concat(sectors.Select(s=>s.WalkPoints)).ToArray();
            // Regional forest predates the local landscape and has independent batches. Move,
            // rather than remove, its low plants so original forest/data budgets remain valid.
            foreach(var draw in Object.FindObjectsByType<VeldrathGrassBatch>())foreach(var b in draw.Batches.Where(b=>b.Mesh.vertexCount==4&&!b.Material.name.Contains("Tree")))
            {
                for(int j=0;j<b.Matrices.Length;j++)
                {
                    var m=b.Matrices[j];var p=(Vector3)m.GetColumn(3);if(!NearView(p,4.5f))continue;bool found=false;
                    for(int n=0;n<80;n++){float angle=Hash(j+n*19,71)*Mathf.PI*2,r=5+Hash(j+n*7,33)*8;var candidate=p+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);if(!OnLand(candidate)||NearView(candidate,4.5f)||Wet(candidate)||RoadGap(candidate)<3.7f||PathGap(candidate)<3.3f)continue;var next=ground.At(XZ(candidate));m.SetColumn(3,new Vector4(next.x,next.y,next.z,1));b.Matrices[j]=m;found=true;state.RegionalPlantsRepositioned++;break;}
                    if(!found)throw new IOException("Could not safely relocate regional cover from a sampled view: "+p);
                }Bounds(b);EditorUtility.SetDirty(draw);
            }
            Directory.CreateDirectory(art);AssetDatabase.Refresh();var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"/RootedEarthRelief.mat")){name="SoftWeatheredBanks"};mat.SetColor("_BaseColor",new Color(.47f,.49f,.35f));AssetDatabase.CreateAsset(mat,art+"/SoftWeatheredBanks.mat");
            foreach(var filter in landscape.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("D1_RootedBank")))
            {
                var original=filter.sharedMesh;var mesh=Object.Instantiate(original);mesh.name=original.name+"_Softened";var vv=mesh.vertices;for(int i=0;i<vv.Length;i++){var p=filter.transform.TransformPoint(vv[i]);float y=ground.At(XZ(p)).y;p.y=y+(p.y-y)*.58f;vv[i]=filter.transform.InverseTransformPoint(p);}mesh.vertices=vv;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,art+"/"+mesh.name+".asset");filter.sharedMesh=mesh;filter.GetComponent<MeshRenderer>().sharedMaterial=mat;foreach(var collider in landscape.GetComponentsInChildren<MeshCollider>().Where(c=>c.sharedMesh==original))collider.sharedMesh=mesh;state.SoftenedBanks++;
            }
            var polish=Object.FindAnyObjectByType<WorldPolishPresentation>();foreach(var binding in polish.InstanceBindings)if(binding.target!=null)binding.after=binding.target.Batches;
            Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new RefinementReceipt{success=true,movedRegionalCover=state.RegionalPlantsRepositioned,softenedBanks=state.SoftenedBanks},true));
        }
    }
}
