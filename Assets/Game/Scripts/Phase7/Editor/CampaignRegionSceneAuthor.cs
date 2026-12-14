using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.Persistence;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class CampaignRegionSceneAuthor
    {
        [MenuItem("Edrath/Campaña/Crear escenas regionales autorizadas")]
        public static void Build()
        {
            const string folder="Assets/Game/Data/CampaignRegions";
            var output=Environment.GetEnvironmentVariable("EDRATH_REGION_OUTPUT");
            if(string.IsNullOrEmpty(output))throw new InvalidOperationException("Use the backed-up regional migration runner.");
            for(int r=2;r<=4;r++)for(int d=-1;d<4;d++)if(File.Exists(CampaignRegions.Path(r,d)))throw new IOException("Preserve existing regional scene: "+CampaignRegions.Path(r,d));
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            if(string.IsNullOrEmpty(SceneManager.GetActiveScene().path))EditorSceneManager.OpenScene(PhaseOneScenes.MainMenu);
            var prior=SceneManager.GetActiveScene();var preview=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Reference);
            var created=new List<string>();
            try
            {
                var names=new HashSet<string>{"CameraTarget","Main Camera","Directional Light","InputRoot","EventSystem","ThirdPersonCameraRig","Protagonist_Provisional","ProtagonistSceneBinding","VeldrathEncounterDirector","VeldrathSoftFill"};
                var group=new GameObject("CampaignSceneServices");SceneManager.MoveGameObjectToScene(group,preview);
                foreach(var root in preview.GetRootGameObjects())if(names.Contains(root.name))root.transform.SetParent(group.transform,true);
                if(group.GetComponentsInChildren<ProtagonistController>(true).Length!=1||group.GetComponentsInChildren<ArenaDirector>(true).Length!=1)throw new InvalidOperationException("Shared campaign service selection changed.");
                var frontier=preview.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="FutureContinentalTransitionReserved_NoInteraction");
                var settings=AssetDatabase.LoadAssetAtPath<CampaignRegionSettings>("Assets/Game/Resources/CampaignRegionSettings.asset");
                if(settings==null){settings=ScriptableObject.CreateInstance<CampaignRegionSettings>();settings.VeldrathFrontier=frontier.position;AssetDatabase.CreateAsset(settings,"Assets/Game/Resources/CampaignRegionSettings.asset");}
                if(settings.VeldrathFrontier!=frontier.position)throw new InvalidOperationException("Existing frontier setting differs; inspect before replacing.");
                var scenario=AssetDatabase.LoadAssetAtPath<InventoryScenario>(folder+"/CampaignInventory.asset");
                if(scenario==null){scenario=ScriptableObject.CreateInstance<InventoryScenario>();scenario.Id=PhaseSevenScenes.ReferenceId;scenario.PersistenceFolder="CumulativeCampaign";scenario.IntroMessage="Campaña de Edrath";scenario.ShowTrialControls=false;scenario.Starter=Array.Empty<ItemStack>();scenario.Sources=Array.Empty<InventoryScenario.Source>();AssetDatabase.CreateAsset(scenario,folder+"/CampaignInventory.asset");}
                for(int region=2;region<=4;region++)for(int dungeon=-1;dungeon<4;dungeon++)
                {
                    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
                    try
                    {
                        var copy=Object.Instantiate(group);copy.name="CampaignServices";SceneManager.MoveGameObjectToScene(copy,scene);
                        var binding=copy.GetComponentInChildren<ProtagonistSceneBinding>();binding.Player.transform.SetPositionAndRotation(new Vector3(0,.035f,0),Quaternion.identity);
                        var arena=copy.GetComponentInChildren<ArenaDirector>();arena.AutoStartAtDemoThreshold=false;
                        var host=new GameObject("CampaignInventoryHost").AddComponent<InventoryDemoHost>();host.Scenario=scenario;
                        var point=new GameObject("CampaignRestoreAnchor").AddComponent<RestPoint>();var serialized=new SerializedObject(point);serialized.FindProperty("restPointId").stringValue="reference-entry";serialized.ApplyModifiedPropertiesWithoutUndo();
                        var world=new GameObject("CampaignWorldDirector").AddComponent<VeldrathWorldDirector>();world.Host=host;world.RestPoints=new[]{point};world.EncounterTriggers=Array.Empty<Vector3>();world.AutomaticEncounters=false;
                        // Temporary assembly floor prevents falling while existing services initialize.
                        // It is far from every regional map; real traversal uses each map's own colliders.
                        var landing=new GameObject("CampaignAssemblyFloor");landing.transform.position=new Vector3(0,-.5f,0);landing.AddComponent<BoxCollider>().size=new Vector3(8,1,8);
                        RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.36f,.41f,.36f);
                        var path=CampaignRegions.Path(region,dungeon);if(!EditorSceneManager.SaveScene(scene,path))throw new IOException(path);created.Add(path);
                    }
                    finally{EditorSceneManager.CloseScene(scene,true);}
                }
                var scenes=EditorBuildSettings.scenes.ToList();foreach(var path in created)scenes.Add(new EditorBuildSettingsScene(path,true));EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
                Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"Authored.json"),JsonUtility.ToJson(new Result{success=true,scenes=created.ToArray(),frontier=settings.VeldrathFrontier},true));
            }
            finally{EditorSceneManager.ClosePreviewScene(preview);if(prior.IsValid()&&prior.isLoaded)SceneManager.SetActiveScene(prior);}
        }
        [Serializable]sealed class Result{public bool success;public string[] scenes;public Vector3 frontier;}
    }
}
