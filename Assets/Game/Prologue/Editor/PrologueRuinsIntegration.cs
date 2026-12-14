using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueRuinsIntegration
    {
        const string Root="Assets/Game/Prologue";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        public static void Build()
        {
            try
            {
                const string scenePath="Assets/Scenes/Prologue_ForbiddenRuins.unity";
                if(File.Exists(scenePath))throw new Exception("Keep the authored scene and use an incremental job.");
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/ForbiddenRuins/ForbiddenRuins.fbx");if(model==null)throw new Exception("Ruins source missing");
                var architecture=(GameObject)PrefabUtility.InstantiatePrefab(model);architecture.name="Ruinas prohibidas · Siete zonas";
                var materials=new Dictionary<string,Material>();Directory.CreateDirectory(Root+"/Models/ForbiddenRuins/Materials");AssetDatabase.Refresh();
                int triangles=0;
                foreach(var renderer in architecture.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                    {
                        var source=slots[i];if(source==null)continue;
                        if(!materials.TryGetValue(source.name,out var material))
                        {
                            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=source.name};
                            var color=source.HasProperty("_Color")?source.GetColor("_Color").linear:Color.gray;
                            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",.22f);
                            if(source.name.Contains("Stone")||source.name.Contains("Edge"))
                            {material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/OriginLimestone_v001.png"));material.SetColor("_BaseColor",new Color(.7f,.72f,.67f));material.SetTextureScale("_BaseMap",new Vector2(2,2));}
                            if(source.name.Contains("Bronze")){material.SetFloat("_Metallic",.6f);material.SetColor("_BaseColor",new Color(.21f,.18f,.07f));}
                            if(source.name.Contains("Crystal")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.1f,1.5f,1.4f));}
                            AssetDatabase.CreateAsset(material,Root+"/Models/ForbiddenRuins/Materials/"+source.name+".mat");materials.Add(source.name,material);
                        }
                        slots[i]=material;
                    }
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    var filter=renderer.GetComponent<MeshFilter>();triangles+=filter.sharedMesh.triangles.Length/3;
                    if(!renderer.name.Contains("Fragment anchor"))renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
                }
                RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.09f,.12f,.14f);RenderSettings.ambientEquatorColor=new Color(.055f,.07f,.075f);RenderSettings.ambientGroundColor=new Color(.025f,.03f,.03f);
                RenderSettings.fog=true;RenderSettings.fogColor=new Color(.016f,.027f,.032f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.018f;RenderSettings.skybox=null;
                Vector3[] centers={new Vector3(0,0,0),new Vector3(0,0,-22),new Vector3(12,0,-42),new Vector3(-6,-1.5f,-78),new Vector3(17,-1.5f,-109),new Vector3(5,-3,-132),new Vector3(0,-3,-166)};
                for(int i=0;i<centers.Length;i++)
                {
                    Point("Luz oblicua de cámara "+(i+1),centers[i]+new Vector3(-4,8,1),new Color(.53f,.72f,.75f),5,24);
                    Point("Luz cálida secundaria "+(i+1),centers[i]+new Vector3(5,3,0),new Color(1,.62f,.29f),2.8f,16);
                }
                Point("Resonancia visual del Fragmento",new Vector3(0,1,-169),new Color(.18f,.85f,.9f),4,14);
                var camera=new GameObject("Cámara de exploración").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.nearClipPlane=.15f;camera.farClipPlane=250;camera.gameObject.AddComponent<AudioListener>();
                var brain=camera.gameObject.AddComponent<CinemachineBrain>();
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab"));actor.name="Explorador · Protagonista original sin combate";
                actor.transform.SetPositionAndRotation(new Vector3(0,.05f,4),Quaternion.Euler(0,180,0));PrefabUtility.RecordPrefabInstancePropertyModifications(actor.transform);
                PrefabUtility.UnpackPrefabInstance(actor,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach(string type in new[]{"Edrath.Weapons.WeaponHandSockets","Edrath.Weapons.WeaponAnimationBridge","Edrath.Weapons.WeaponCombat","Edrath.Weapons.WeaponWorld","Edrath.Character.CharacterActions","Edrath.Character.CharacterVoice"})
                {
                    var behaviour=actor.GetComponents<MonoBehaviour>().FirstOrDefault(c=>c.GetType().FullName==type);
                    if(behaviour!=null)UnityEngine.Object.DestroyImmediate(behaviour);
                }
                var player=actor.GetComponent<ProtagonistController>();var avatar=actor.GetComponent<PixelMotionAvatar>();avatar.BindView(camera);
                var cameraSettings=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<ThirdPersonCameraSettings>("Assets/Game/Data/Camera/ThirdPersonCameraSettings.asset"));cameraSettings.name="Ruinas · Encuadre monumental";
                cameraSettings.Distance=9;cameraSettings.Height=7;cameraSettings.Inclination=32;cameraSettings.TargetPivotHeight=1.1f;cameraSettings.LateralOffset=0;cameraSettings.ObstacleLayers=~(1<<actor.layer);cameraSettings.VerticalFieldOfView=58;
                AssetDatabase.CreateAsset(cameraSettings,Root+"/Models/ForbiddenRuins/ExplorationCamera.asset");
                var cm=new GameObject("Cinemachine · Exploración de ruinas").AddComponent<CinemachineCamera>();cm.gameObject.AddComponent<CinemachineThirdPersonFollow>();
                var pose=new GameObject("Referencia de cámara de ruinas").transform;
                var rig=new GameObject("Composición de exploración").AddComponent<ThirdPersonCameraRig>();rig.Configure(player.CameraReference,pose,camera,brain,cm,cameraSettings,null);
                var reader=rig.gameObject.AddComponent<GameplayInputReader>();
                rig.gameObject.AddComponent<PrologueExplorationBinding>().Configure(player,reader,AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),camera,rig);
                EditorSceneManager.SaveScene(scene,scenePath);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/RuinsIntegration.json",JsonUtility.ToJson(new Receipt{scene=scenePath,zones=7,triangles=triangles,colliders=architecture.GetComponentsInChildren<MeshCollider>().Length,explorationConfigured=true,campaignConnected=false,fullPrologueComplete=false},true));EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/RuinsIntegrationFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static void Point(string name,Vector3 at,Color color,float intensity,float range)
        {var light=new GameObject(name).AddComponent<Light>();light.type=LightType.Point;light.transform.position=at;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.Soft;}
        [Serializable]sealed class Receipt{public string scene;public int zones,triangles,colliders;public bool explorationConfigured,campaignConnected,fullPrologueComplete;}
    }
}
