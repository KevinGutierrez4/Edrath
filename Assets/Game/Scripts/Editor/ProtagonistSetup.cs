using System;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        private const string PlayerEvidence="Docs/Verification/Protagonist";
        [InitializeOnLoadMethod] private static void RegisterPlayerInbox()
        {if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=PlayerPoll;}
        private static void PlayerPoll()
        {
            const string path="Temp/EdrathPlayerRequest.json";
            if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(path))return;
            if(!string.IsNullOrEmpty(SessionState.GetString("Edrath.Camera.Tests","")))return;
            var request=JsonUtility.FromJson<Request>(File.ReadAllText(path));
            if(request==null||string.IsNullOrEmpty(request.runId)||request.runId.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
            File.Move(path,"Temp/EdrathPlayerRequest_"+request.runId+".json");
            bool success=true;string message="Completed";
            try{
                switch(request.command){
                    case "install":InstallProtagonist();break;
                    case "retire-preview":RetirePreview();break;
                    case "edit-tests":StartCameraTests(false,request.runId,PlayerEvidence);break;
                    case "play-tests":StartCameraTests(true,request.runId,PlayerEvidence);break;
                    case "finish":
                        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(PhaseOneScenes.Boot);
                        AssetDatabase.SaveAssets();break;
                    case "status":break;
                    default:throw new InvalidOperationException("Unknown protagonist task.");
                }
            }catch(Exception ex){success=false;message=ex.ToString();Debug.LogException(ex);}
            Directory.CreateDirectory(PlayerEvidence);
            File.WriteAllText(PlayerEvidence+"/"+request.runId+".json",JsonUtility.ToJson(new Result{
                command=request.command,runId=request.runId,success=success,message=message,utc=DateTime.UtcNow.ToString("O"),
                unityVersion=Application.unityVersion,isPlaying=EditorApplication.isPlaying,isCompiling=EditorApplication.isCompiling,
                playModeStartScene=EditorSceneManager.playModeStartScene==null?"":AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                buildTarget=EditorUserBuildSettings.activeBuildTarget.ToString(),logPath=Application.consoleLogPath},true));
        }
        [MenuItem("Tools/El Ultimo Mandato/Protagonista/Verificar EditMode")]
        private static void PlayerEditMenu()=>StartCameraTests(false,"player-edit-manual-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss"),PlayerEvidence);
        [MenuItem("Tools/El Ultimo Mandato/Protagonista/Verificar PlayMode")]
        private static void PlayerPlayMenu()=>StartCameraTests(true,"player-play-manual-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss"),PlayerEvidence);
        private static Scene OpenPlayerScene()
        {
            if(EditorApplication.isPlaying||EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Wait until Play has completely stopped.");
            var scene=SceneManager.GetSceneByPath(PhaseOneScenes.PrototypeRoom);
            if(scene.IsValid()&&scene.isLoaded)throw new InvalidOperationException("Close PrototypeRoom first; never overwrite unsaved scene edits.");
            return EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom,OpenSceneMode.Additive);
        }
        private static int EnsurePlayerLayer()
        {
            int existing=LayerMask.NameToLayer("Protagonist");if(existing>=0)return existing;
            var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=tags.FindProperty("layers");
            for(int i=8;i<layers.arraySize;i++)if(string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue)){
                layers.GetArrayElementAtIndex(i).stringValue="Protagonist";tags.ApplyModifiedPropertiesWithoutUndo();return i;
            }
            throw new InvalidOperationException("No free layer for protagonist.");
        }
        private static void PlayerLayer(GameObject root,int layer)
        {foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
        [MenuItem("Tools/El Ultimo Mandato/Protagonista/Instalar base (una vez)")]
        public static void InstallProtagonist()
        {
            var previous=SceneManager.GetActiveScene();var scene=OpenPlayerScene();
            try{
                SceneManager.SetActiveScene(scene);
                if(GameObject.Find("Protagonist_Provisional")!=null)throw new InvalidOperationException("Protagonist already installed.");
                const string profilePath="Assets/Game/Data/Player/ProtagonistMovement.asset";
                const string prefabPath="Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
                if(File.Exists(profilePath)||File.Exists(prefabPath))throw new IOException("Refusing to overwrite protagonist assets.");
                int layer=EnsurePlayerLayer();
                if(!AssetDatabase.IsValidFolder("Assets/Game/Data/Player"))AssetDatabase.CreateFolder("Assets/Game/Data","Player");
                var settings=ScriptableObject.CreateInstance<PlayerMovementSettings>();
                settings.GroundLayers=Physics.DefaultRaycastLayers&~(1<<layer);settings.Validate();AssetDatabase.CreateAsset(settings,profilePath);
                var root=new GameObject("Protagonist_Provisional",typeof(CharacterController),typeof(CharacterMotor3D),typeof(ProtagonistPresentation),typeof(ProtagonistController));
                root.transform.position=new Vector3(-3,0,-1.5f);
                var model=new GameObject("Model_ReplaceWithApprovedArt").transform;model.SetParent(root.transform,false);
                var body=GameObject.CreatePrimitive(PrimitiveType.Capsule);body.name="Placeholder_NotFinalAppearance";body.transform.SetParent(model,false);
                UnityEngine.Object.DestroyImmediate(body.GetComponent<Collider>());
                body.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/CameraPreviewTarget.mat");
                var front=GameObject.CreatePrimitive(PrimitiveType.Cube);front.name="DirectionReference";front.transform.SetParent(model,false);
                UnityEngine.Object.DestroyImmediate(front.GetComponent<Collider>());
                front.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/CameraPreviewDirection.mat");
                var reference=new GameObject("CameraReference_Feet").transform;reference.SetParent(root.transform,false);
                root.GetComponent<ProtagonistPresentation>().Configure(model,body.transform,front.transform,reference,settings);
                var player=root.GetComponent<ProtagonistController>();player.ApplySettings(settings);PlayerLayer(root,layer);
                PrefabUtility.SaveAsPrefabAssetAndConnect(root,prefabPath,InteractionMode.AutomatedAction);
                var rig=FindNamed(scene,"ThirdPersonCameraRig").GetComponent<ThirdPersonCameraRig>();
                var legacy=rig.Output.GetComponent<OrthographicFollowRig>();
                var input=FindNamed(scene,"InputRoot").GetComponent<GameplayInputReader>();
                Assign(input,"aimOrigin",root.transform);
                rig.Settings.ObstacleLayers=rig.Settings.ObstacleLayers.value&~(1<<layer);EditorUtility.SetDirty(rig.Settings);
                // Keep the original fixture until the new actor has passed its journeys, away from the spawn.
                var oldTarget=FindNamed(scene,"CameraTarget");oldTarget.transform.position=new Vector3(-9,0,-6);
                oldTarget.GetComponent<CameraTargetPreview>().Stop();
                legacy.Bind(reference);legacy.enabled=false;rig.Bind(reference);rig.UsePerspective();
                var binding=new GameObject("ProtagonistSceneBinding").AddComponent<ProtagonistSceneBinding>();
                Assign(binding,"player",player);Assign(binding,"input",input);Assign(binding,"cameraRig",rig);Assign(binding,"legacy",legacy);
                var canvas=FindNamed(scene,"RestPointCanvas").transform;
                Panel(canvas,"ProtagonistPanel",new Vector2(.65f,.72f),new Vector2(.98f,.98f),new Color(.035f,.045f,.065f,.94f));
                Label(canvas,"ProtagonistTitle","PROTAGONISTA PROVISIONAL\nWASD / flechas / stick izquierdo\nSin combate ni habilidades",new Vector2(.67f,.86f),new Vector2(.965f,.965f),23,TextAnchor.MiddleLeft,Gold);
                var reset=ButtonAt(canvas,"PlayerResetButton","Restablecer ensayo",new Vector2(.67f,.795f),new Vector2(.965f,.85f));
                var mode=ButtonAt(canvas,"PlayerCameraButton","Alternar cámara",new Vector2(.67f,.735f),new Vector2(.965f,.79f));
                Assign(binding,"resetButton",reset);Assign(binding,"cameraButton",mode);
                Physics.SyncTransforms();rig.SnapToTarget();
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(PhaseOneScenes.Boot);
            }finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        private static void RetirePreview()
        {
            string proof=PlayerEvidence+"/player-stage-play-verdict.json";
            if(!File.Exists(proof)||!JsonUtility.FromJson<CameraVerdict>(File.ReadAllText(proof)).success)
                throw new InvalidOperationException("Verify the staged protagonist before retiring the original fixture.");
            var previous=SceneManager.GetActiveScene();var scene=OpenPlayerScene();
            try{
                var old=FindNamed(scene,"CameraTarget");old.GetComponent<CameraTargetPreview>().Stop();old.SetActive(false);
                foreach(string name in new[]{"CameraTestPanel","CameraTestTitle","CameraRouteButton","CameraTurnButton","CameraStopButton","CameraObstacleButton","CameraLegacyButton"})FindNamed(scene,name).SetActive(false);
                EditorSceneManager.SaveScene(scene);
            }finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
    }
}
