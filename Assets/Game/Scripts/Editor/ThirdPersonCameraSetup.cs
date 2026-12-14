using System;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Core;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        [InitializeOnLoadMethod]
        private static void RegisterCameraInbox()
        {
            if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += CameraPoll;
        }

        private static void CameraPoll()
        {
            const string requestPath = "Temp/EdrathCameraRequest.json";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(requestPath)) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(requestPath));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            File.Move(requestPath, "Temp/EdrathCameraRequest_" + request.runId + ".json");
            bool success = true; string message = "Completed";
            try
            {
                switch (request.command)
                {
                    case "setup": SetupThirdPersonCamera(); break;
                    case "edit-tests": StartCameraTests(false,request.runId); break;
                    case "play-tests": StartCameraTests(true,request.runId); break;
                    case "status": break;
                    case "tune": TuneThirdPersonCamera(); break;
                    case "finish":
                        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(PhaseOneScenes.Boot);
                        AssetDatabase.SaveAssets();
                        break;
                    default: throw new InvalidOperationException("Unknown camera command.");
                }
            }
            catch (Exception error) { success = false; message = error.ToString(); Debug.LogException(error); }
            var result = new Result { command=request.command, runId=request.runId, success=success, message=message,
                utc=DateTime.UtcNow.ToString("O"), unityVersion=Application.unityVersion,
                isPlaying=EditorApplication.isPlaying, isCompiling=EditorApplication.isCompiling,
                buildTarget=EditorUserBuildSettings.activeBuildTarget.ToString(), logPath=Application.consoleLogPath,
                playModeStartScene=EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) };
            Directory.CreateDirectory("Docs/Verification/ThirdPersonCamera");
            File.WriteAllText("Docs/Verification/ThirdPersonCamera/" + request.runId + ".json", JsonUtility.ToJson(result,true));
        }

        [MenuItem("Tools/El Ultimo Mandato/Camara/Configurar PrototypeRoom (una vez)")]
        public static void SetupThirdPersonCamera()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            var old = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(PhaseOneScenes.PrototypeRoom);
            if (scene.IsValid() && scene.isLoaded) throw new InvalidOperationException("Close PrototypeRoom before the one-time setup; unsaved edits are never overwritten.");
            scene = EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                if (GameObject.Find("ThirdPersonCameraRig") != null) throw new InvalidOperationException("Camera already configured.");
                var camera = FindNamed(scene,"Main Camera").GetComponent<UnityEngine.Camera>();
                var legacy = camera.GetComponent<OrthographicFollowRig>();
                if (legacy == null || legacy.Target == null) throw new InvalidOperationException("Missing original camera configuration.");
                var subject = legacy.Target;
                subject.position = new Vector3(-3,0,-1.5f); subject.rotation = Quaternion.identity;
                subject.gameObject.layer = 2; // Temporary fixture only; excluded by DefaultRaycastLayers.
                if (!AssetDatabase.IsValidFolder("Assets/Game/Data/Camera")) AssetDatabase.CreateFolder("Assets/Game/Data","Camera");
                const string profilePath = "Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset";
                if (File.Exists(profilePath)) throw new IOException("Refusing to overwrite a camera profile.");
                var profile = ScriptableObject.CreateInstance<ThirdPersonCameraSettings>();
                AssetDatabase.CreateAsset(profile,profilePath);
                var owner = new GameObject("ThirdPersonCameraRig");
                var pose = new GameObject("SmoothedTrackingPose").transform; pose.SetParent(owner.transform,false);
                var virtualObject = new GameObject("ThirdPersonCamera", typeof(CinemachineCamera), typeof(CinemachineThirdPersonFollow));
                virtualObject.transform.SetParent(owner.transform,false);
                var virtualCamera = virtualObject.GetComponent<CinemachineCamera>(); virtualCamera.Priority = 20;
                var brain = camera.gameObject.AddComponent<CinemachineBrain>();
                var rig = owner.AddComponent<ThirdPersonCameraRig>();
                rig.Configure(subject,pose,camera,brain,virtualCamera,profile,legacy);
                var bodyMaterial = Material("CameraPreviewTarget",new Color(0.5f,0.46f,0.33f));
                var directionMaterial = Material("CameraPreviewDirection",Gold);
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name="TemporaryCameraTarget_NotProtagonist"; body.transform.SetParent(subject,false);
                body.transform.localPosition=new Vector3(0,.9f,0); body.transform.localScale=new Vector3(.8f,.9f,.8f);
                body.layer=2; body.GetComponent<Renderer>().sharedMaterial=bodyMaterial;
                var front=Box("FixtureFrontMarker",subject.position+new Vector3(0,1.25f,.42f),new Vector3(.25f,.3f,.10f),directionMaterial);
                front.transform.SetParent(subject,true);front.layer=2;
                var obstacle=Box("CameraObstacle_TestOnly",new Vector3(-3,1.6f,-4.5f),new Vector3(4,3.2f,.5f),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Stone.mat"));
                obstacle.transform.SetParent(owner.transform,true);obstacle.SetActive(false);
                var canvas=FindNamed(scene,"RestPointCanvas").transform;
                Panel(canvas,"CameraTestPanel",new Vector2(.025f,.52f),new Vector2(.325f,.975f),new Color(.035f,.045f,.065f,.94f));
                Label(canvas,"CameraTestTitle","PRUEBA DE CÁMARA\nObjetivo temporal, no protagonista",new Vector2(.04f,.86f),new Vector2(.31f,.955f),24,TextAnchor.MiddleLeft,Gold);
                var route=ButtonAt(canvas,"CameraRouteButton","Recorrido de prueba",new Vector2(.04f,.79f),new Vector2(.31f,.85f));
                var turn=ButtonAt(canvas,"CameraTurnButton","Girar objetivo 90°",new Vector2(.04f,.725f),new Vector2(.31f,.785f));
                var stop=ButtonAt(canvas,"CameraStopButton","Detener recorrido",new Vector2(.04f,.66f),new Vector2(.31f,.72f));
                var wall=ButtonAt(canvas,"CameraObstacleButton","Activar / quitar pared",new Vector2(.04f,.595f),new Vector2(.31f,.655f));
                var mode=ButtonAt(canvas,"CameraLegacyButton","Alternar cámara anterior",new Vector2(.04f,.53f),new Vector2(.31f,.59f));
                var preview=subject.gameObject.AddComponent<CameraTargetPreview>();
                Assign(preview,"rig",rig);Assign(preview,"obstacle",obstacle);Assign(preview,"routeButton",route);
                Assign(preview,"turnButton",turn);Assign(preview,"stopButton",stop);Assign(preview,"obstacleButton",wall);Assign(preview,"legacyButton",mode);
                Physics.SyncTransforms(); rig.SnapToTarget();
                EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(PhaseOneScenes.Boot);
                Debug.Log("[EDRATH-CAMERA] PrototypeRoom configured; previous camera preserved disabled.");
            }
            finally { EditorSceneManager.CloseScene(scene,true);if(old.IsValid() && old.isLoaded)SceneManager.SetActiveScene(old); }
        }

        private static void TuneThirdPersonCamera()
        {
            var old=SceneManager.GetActiveScene();
            var loaded=SceneManager.GetSceneByPath(PhaseOneScenes.PrototypeRoom);
            if(loaded.IsValid()&&loaded.isLoaded)throw new InvalidOperationException("Close PrototypeRoom before tuning its saved pose.");
            var scene=EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom,OpenSceneMode.Additive);
            try {
                var rig=FindNamed(scene,"ThirdPersonCameraRig").GetComponent<ThirdPersonCameraRig>();
                rig.Settings.Inclination=17;
                EditorUtility.SetDirty(rig.Settings);
                Physics.SyncTransforms();rig.SnapToTarget();
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            }finally {EditorSceneManager.CloseScene(scene,true);if(old.IsValid()&&old.isLoaded)SceneManager.SetActiveScene(old);}
        }
    }
}
