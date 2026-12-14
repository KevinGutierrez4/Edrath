using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Editor
{
    public static class VeldrathGameplayBuilder
    {
        [Serializable]sealed class Receipt{public string utc;public int encounters,resources,restPoints,convertedDecorations;public string scope;}
        public static void Build()
        {
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=VeldrathLayout.ScenePath||scene.isDirty)throw new InvalidOperationException("Open saved VeldrathReference");if(Object.FindAnyObjectByType<VeldrathWorldDirector>()!=null)throw new IOException("World already composed; do not duplicate");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");if(ground==null||binding==null||library==null)throw new InvalidOperationException("Existing terrain/actor/vegetation required");
            ArenaDirector arena;var previous=EditorSceneManager.OpenScene(PhaseFourScenes.CombatDemo,OpenSceneMode.Additive);
            try
            {
                var source=previous.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ArenaDirector>(true)).Single();var copy=Object.Instantiate(source.gameObject);copy.name="VeldrathEncounterDirector";SceneManager.MoveGameObjectToScene(copy,scene);arena=copy.GetComponent<ArenaDirector>();
                EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=ground.At(new Vector2(x,z)),Yaw=180};
                arena.ConfigureScene(binding,source.Profiles,new[]{
                    new ArenaWave{Label="Encuentro de referencia · senda",Enemies=new[]{Spawn(EnemyRole.Normal,7,25),Spawn(EnemyRole.Normal,10,28)}},
                    new ArenaWave{Label="Encuentro de referencia · desvío oeste",Enemies=new[]{Spawn(EnemyRole.Armored,-26,34),Spawn(EnemyRole.Ranged,-22,37)}},
                    new ArenaWave{Label="Encuentro de referencia · desvío este",Enemies=new[]{Spawn(EnemyRole.Elite,24,49),Spawn(EnemyRole.Afflicter,28,53)}}});
                arena.AutoStartAtDemoThreshold=false;
            }
            finally{EditorSceneManager.CloseScene(previous,true);SceneManager.SetActiveScene(scene);}
            var host=new GameObject("VeldrathInventoryHost").AddComponent<InventoryDemoHost>();var profile=ScriptableObject.CreateInstance<InventoryScenario>();profile.Id=PhaseSevenScenes.ReferenceId;profile.PersistenceFolder="Phase7Reference";profile.IntroMessage="Veldrath · primer tramo de referencia";profile.ShowTrialControls=false;
            profile.Starter=new[]{new ItemStack("potion.health",2),new ItemStack("potion.stamina",1),new ItemStack("potion.mana",1),new ItemStack("armor.travel",1)};
            string herbPath=VeldrathTerrainBuilder.Folder+"/HarvestableHerb.prefab";if(File.Exists(herbPath))throw new IOException("Preserve herb variant");var herb=(GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>("InventoryProps/Plant"));GameObject herbPrefab;
            try
            {
                herb.name="HarvestableHerb";var old=herb.transform.Find("Model");if(old!=null)old.gameObject.SetActive(false);var visual=(GameObject)PrefabUtility.InstantiatePrefab(library.Find("HarvestPlant").Prefab,herb.transform);visual.name="PixelHerb";herb.GetComponent<InventoryPropView>().Gatherable=visual;herbPrefab=PrefabUtility.SaveAsPrefabAsset(herb,herbPath);
            }
            finally{Object.DestroyImmediate(herb);}
            var sources=new List<InventoryScenario.Source>();
            void Source(string id,string label,ResourceSourceKind kind,Vector2 p,ItemStack[] grants,GameObject prefab=null)=>sources.Add(new InventoryScenario.Source{Id="veldrath-ref:"+id,Label=label,Kind=kind,Position=ground.At(p),Grants=grants,Prefab=prefab});
            Source("chest-01","Cofre",ResourceSourceKind.Chest,new Vector2(-23,17),new[]{new ItemStack("material.coins",20),new ItemStack("material.basic",3),new ItemStack("potion.health",1)});
            Source("ore-01","Mineral",ResourceSourceKind.Mineral,new Vector2(-29,36),new[]{new ItemStack("material.ore",3),new ItemStack("material.basic",1)});
            Source("ore-02","Mineral",ResourceSourceKind.Mineral,new Vector2(32,51),new[]{new ItemStack("material.ore",3),new ItemStack("material.basic",1)});
            Source("workbench","Mesa de trabajo",ResourceSourceKind.Workbench,new Vector2(-6,-3),Array.Empty<ItemStack>());
            Vector2[] herbs={new Vector2(3,8),new Vector2(13,27),new Vector2(-19,19),new Vector2(-25,38),new Vector2(24,34),new Vector2(31,58),new Vector2(9,65),new Vector2(-5,78)};
            for(int i=0;i<herbs.Length;i++)Source("herb-"+i,"Planta recolectable",ResourceSourceKind.Plant,herbs[i],new[]{new ItemStack("material.plant",3),new ItemStack("material.region.1",2)},herbPrefab);
            profile.Sources=sources.ToArray();profile.Validate();AssetDatabase.CreateAsset(profile,VeldrathTerrainBuilder.Folder+"/InventoryScenario.asset");host.Scenario=profile;
            // The harvestable silhouette marks actual sources, not identical non-interactive decorations.
            int converted=0;foreach(var plant in Object.FindObjectsByType<VeldrathPlantView>())if(plant.gameObject.scene==scene&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(plant.gameObject)==VeldrathVegetationBuilder.Art+"/Prefabs/HarvestPlant.prefab")
            {
                var replacement=(GameObject)PrefabUtility.InstantiatePrefab(library.Find("Broadleaf").Prefab);replacement.transform.SetParent(plant.transform.parent,false);replacement.transform.SetPositionAndRotation(plant.transform.position,plant.transform.rotation);replacement.transform.localScale=plant.transform.localScale;replacement.name="Broadleaf_verge_"+converted;Object.DestroyImmediate(plant.gameObject);converted++;
            }
            var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");var rockMesh=AssetDatabase.LoadAssetAtPath<Mesh>(VeldrathTerrainBuilder.Folder+"/MossRock0.asset");var rockMat=AssetDatabase.LoadAssetAtPath<Material>(VeldrathTerrainBuilder.Folder+"/MossRock.mat");
            var restPoints=new List<RestPoint>();Vector2[] restPositions={new Vector2(0,-4),new Vector2(-1,80)};string[] ids={"reference-entry","reference-clearing"};
            for(int i=0;i<restPositions.Length;i++)
            {
                var root=new GameObject("VeldrathRest_"+i);root.transform.position=ground.At(restPositions[i]);var point=root.AddComponent<RestPoint>();var serialized=new SerializedObject(point);serialized.FindProperty("restPointId").stringValue=ids[i];serialized.ApplyModifiedPropertiesWithoutUndo();restPoints.Add(point);
                var marker=new GameObject("RestStone_"+i);marker.transform.SetParent(geometry.transform,false);marker.transform.position=ground.At(restPositions[i]+Vector2.left*2.4f)-Vector3.up*.08f;marker.transform.localScale=new Vector3(.7f,1.4f,.7f);marker.AddComponent<MeshFilter>().sharedMesh=rockMesh;marker.AddComponent<MeshRenderer>().sharedMaterial=rockMat;var collider=marker.AddComponent<BoxCollider>();collider.center=Vector3.up*.5f;collider.size=new Vector3(1.05f,1,.95f);
            }
            var world=new GameObject("VeldrathWorldDirector").AddComponent<VeldrathWorldDirector>();world.Host=host;world.RestPoints=restPoints.ToArray();world.EncounterTriggers=new[]{ground.At(new Vector2(8,21)),ground.At(new Vector2(-25,30)),ground.At(new Vector2(27,47))};
            var surface=geometry.GetComponent<NavMeshSurface>();var oldData=surface.navMeshData;surface.BuildNavMesh();var baked=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(baked,oldData);surface.navMeshData=oldData;surface.AddData();Object.DestroyImmediate(baked);EditorUtility.SetDirty(oldData);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();var settings=EditorBuildSettings.scenes.ToList();if(!settings.Any(s=>s.path==VeldrathLayout.ScenePath)){settings.Add(new EditorBuildSettingsScene(VeldrathLayout.ScenePath,true));EditorBuildSettings.scenes=settings.ToArray();}
            File.WriteAllText("Docs/Phase7/Evidence/20261116-01/GameplayComposition.json",JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("O"),encounters=3,resources=sources.Count,restPoints=2,convertedDecorations=converted,scope="Reuse approved P0 enemy definitions and existing inventory/rest/save/Mandate. No narrative quest, certification or new canonical enemy."},true));
        }
    }
}
