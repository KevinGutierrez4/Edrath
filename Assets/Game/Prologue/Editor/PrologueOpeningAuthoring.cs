using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Player;
using Edrath.ArtTests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueOpeningAuthoring
    {
        const string E=".phase-evidence/PrologueProduction_20261208";
        const string Root="Assets/Game/Prologue/OpeningActing";
        public static void ConnectThresholdLanding()
        {
            try
            {
                const string path="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(path,E+"/OpeningActing/Before/Village-before-landing-connection-v02.unity",false);var scene=EditorSceneManager.OpenScene(path);
                var portal=GameObject.Find("Ruinas prohibidas · Umbral monumental").transform.position;var landing=GameObject.Find("Suelo de transición").transform;
                landing.position=portal+new Vector3(0,-.16f,3.35f);var scale=landing.localScale;scale.z=9.3f;landing.localScale=scale;Physics.SyncTransforms();var collision=landing.GetComponent<Collider>();
                for(int i=0;i<=25;i++){var p=portal+new Vector3(0,2,-1.25f+i*.25f);if(!collision.Raycast(new Ray(p,Vector3.down),out var hit,4))throw new Exception("Landing support gap at "+p);}
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(E+"/OpeningThresholdConnected02.json","{\"landingExtended\":true,\"supportSamples\":26,\"controllerUnchanged\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/OpeningActing/LandingFailure02.txt",error.ToString());EditorApplication.Exit(1);}
        }
        public static void ReframeDepartureAndThreshold()
        {
            try
            {
                const string path="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(path,E+"/OpeningActing/Before/Village-before-reframe.unity",false);var scene=EditorSceneManager.OpenScene(path);
                var portal=GameObject.Find("Ruinas prohibidas · Umbral monumental").transform.position;
                for(int i=5;i<=6;i++)
                {
                    string clipPath=Root+"/OpeningPerformanceCamera"+i+".anim";File.Copy(clipPath,E+"/OpeningActing/Before/BeforeReframe-Camera"+i+".anim",false);var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                    Vector3 from=i==5?new Vector3(8.5f,6,2):portal+new Vector3(9,6,-20),to=i==5?new Vector3(8.5f,6,17):portal+new Vector3(7,5,-13);float duration=i==5?12:16;
                    for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[axis],duration,to[axis]));
                    foreach(var binding in AnimationUtility.GetCurveBindings(clip))if(binding.propertyName.IndexOf("rotation",StringComparison.OrdinalIgnoreCase)>=0)AnimationUtility.SetEditorCurve(clip,binding,null);EditorUtility.SetDirty(clip);
                }
                var performance=UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();var serialized=new SerializedObject(performance);var shots=serialized.FindProperty("followingShots");if(shots.arraySize!=4)throw new Exception("Unexpected existing shot bindings");shots.arraySize=5;shots.GetArrayElementAtIndex(4).objectReferenceValue=GameObject.Find("Plano actuado 6").transform.Find("ShotCamera");serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(E+"/OpeningActingReframed.json","{\"departurePerspectiveLowered\":true,\"thresholdTracksActor\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/OpeningActing/ReframeFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static string Key(string name)=>name.Replace(" ","").Replace("_","").ToLowerInvariant();
        static Vector3 Ground(MeshCollider ground,Vector3 p)
        {if(!ground.Raycast(new Ray(p+Vector3.up*90,Vector3.down),out var hit,180))throw new Exception("No terrain at "+p);return hit.point+Vector3.up*.025f;}
        static Transform Mark(string name,Vector3 p,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=p;return t;}
        public static void Install()
        {
            try
            {
                const string path="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(path,E+"/OpeningActing/Before/Village-before-performance.unity",false);
                var scene=EditorSceneManager.OpenScene(path);var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();var timeline=(TimelineAsset)director.playableAsset;
                File.Copy(AssetDatabase.GetAssetPath(timeline),E+"/OpeningActing/Before/VillageOpening-before-performance.playable",false);
                if(UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>()!=null)throw new Exception("Preserve the existing performance");
                var home=GameObject.Find("Hogar del explorador · Interior y exterior");var renders=home.GetComponentsInChildren<MeshRenderer>();
                var panels=renders.Where(r=>Key(r.name).StartsWith("dooroakplank")||Key(r.name).StartsWith("forgeddoorstrap")).ToArray();if(panels.Length<8)throw new Exception("Door leaves missing");
                var door=panels[0].bounds;foreach(var r in panels)door.Encapsulate(r.bounds);
                var outward=Vector3.ProjectOnPlane(door.center-home.transform.position,Vector3.up).normalized;var side=Vector3.Cross(Vector3.up,outward);
                var desk=renders.First(r=>Key(r.name).StartsWith("writingdesktop"));float floor=renders.Where(r=>Key(r.name).StartsWith("floorboard")).Max(r=>r.bounds.max.y)+.025f;
                // Own model proxies only; original assets and prior production scenes remain untouched.
                int colliders=0;foreach(var r in renders)
                {if(panels.Contains(r)||r.GetComponent<Collider>()!=null)continue;var c=r.gameObject.AddComponent<MeshCollider>();c.sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;PrefabUtility.RecordPrefabInstancePropertyModifications(c);colliders++;}
                foreach(var house in UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("Vivienda propia ")).ToArray())foreach(var r in house.GetComponentsInChildren<MeshRenderer>())if(r.GetComponent<Collider>()==null){r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;colliders++;}
                var terrain=GameObject.Find("Relieve continuo de la aldea").GetComponent<MeshCollider>();var entrance=GameObject.Find("Ruinas prohibidas · Umbral monumental");
                foreach(var r in entrance.GetComponentsInChildren<MeshRenderer>())if(r.GetComponent<Collider>()==null){r.gameObject.AddComponent<MeshCollider>().sharedMesh=r.GetComponent<MeshFilter>().sharedMesh;colliders++;}
                var barrier=new GameObject("Puerta del hogar · Colisión cerrada").AddComponent<BoxCollider>();barrier.transform.position=door.center;barrier.size=door.size+new Vector3(.02f,0,.04f);
                var staging=new GameObject("Actuación de apertura · Referencias de suelo").transform;
                Vector3 initial=desk.bounds.center+outward*1.15f-side*.9f;initial.y=floor;
                Vector3 center=home.transform.position;center.y=floor;var inside=door.center-outward*.75f;inside.y=floor;
                var marks=new[]{Mark("01 · Junto al escritorio",initial,staging),Mark("02 · Centro del hogar",center,staging),Mark("03 · Interior de puerta",inside,staging),Mark("04 · Exterior del hogar",Ground(terrain,door.center+outward*2.1f),staging),Mark("05 · Borde de plaza",Ground(terrain,new Vector3(-4,0,0)),staging),Mark("06 · Camino oriental",Ground(terrain,new Vector3(8.5f,0,14)),staging),Mark("07 · Final del paso entre casas",Ground(terrain,new Vector3(8.5f,0,29)),staging),Mark("08 · Aproximación al umbral",Ground(terrain,entrance.transform.position+Vector3.back*6),staging),Mark("09 · Interior del umbral",entrance.transform.position+new Vector3(0,.025f,5),staging)};
                var look=Mark("Mirada · Superficie del escritorio",desk.bounds.center,staging);
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab"));actor.name="Explorador · Actuación cinematográfica original";actor.transform.position=initial;PrefabUtility.UnpackPrefabInstance(actor,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach(string name in new[]{"Edrath.Weapons.WeaponHandSockets","Edrath.Weapons.WeaponAnimationBridge","Edrath.Weapons.WeaponCombat","Edrath.Weapons.WeaponWorld","Edrath.Character.CharacterActions","Edrath.Character.CharacterVoice"}){var c=actor.GetComponents<MonoBehaviour>().FirstOrDefault(b=>b.GetType().FullName==name);if(c!=null)UnityEngine.Object.DestroyImmediate(c);}
                var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();actor.GetComponent<PixelMotionAvatar>().BindView(camera);
                foreach(var old in timeline.GetOutputTracks())old.muted=true;
                foreach(var cm in UnityEngine.Object.FindObjectsByType<CinemachineCamera>())cm.gameObject.SetActive(false);
                var track=timeline.CreateTrack<CinemachineTrack>(null,"Prólogo · Vida anterior y expedición");director.SetGenericBinding(track,camera.GetComponent<CinemachineBrain>());
                var h=home.transform.position;var portal=entrance.transform.position;
                var from=new[]{new Vector3(28,17,-31),h+new Vector3(-10,5,10),initial+new Vector3(-2,1.6f,2.3f),door.center+outward*7+side*3+Vector3.up*.8f,new Vector3(-9,6,-10),new Vector3(4,9,16),portal+new Vector3(7,5,-12)};
                var to=new[]{new Vector3(23,14,-26),h+new Vector3(-8,4,8),initial+new Vector3(-1.7f,1.5f,2.1f),door.center+outward*6+side*3+Vector3.up*.8f,new Vector3(-7,5,1),new Vector3(4,9,30),portal+new Vector3(5,4,-8)};
                var focus=new[]{new Vector3(0,1,1),h+Vector3.up*2,initial+Vector3.up,marks[3].position+Vector3.up,new Vector3(1,1,5),new Vector3(8.5f,1.3f,23),portal+Vector3.up*2};
                float[] starts={0,8,16,25,33,51,62},lengths={9,8,9,9,19,12,16};string[] names={"Aldea · Vida anterior","Hogar · Exterior","Hogar · Preparación y mirada","Salida · Puerta y escalones","Aldea · Expedición","Bosque · Descubrimiento","Ruinas · Umbral"};var following=new List<Transform>();
                for(int i=0;i<7;i++)
                {
                    var root=new GameObject("Plano actuado "+i);var cm=new GameObject("ShotCamera").AddComponent<CinemachineCamera>();cm.transform.SetParent(root.transform,false);cm.transform.SetPositionAndRotation(from[i],Quaternion.LookRotation(focus[i]-from[i]));var lens=cm.Lens;lens.FieldOfView=i==2?53:48;cm.Lens=lens;
                    var shot=track.CreateClip<CinemachineShot>();shot.start=starts[i];shot.duration=lengths[i];shot.displayName=names[i];var asset=(CinemachineShot)shot.asset;asset.VirtualCamera=new ExposedReference<CinemachineVirtualCameraBase>{exposedName="ActedOpeningShot"+i};director.SetReferenceValue(asset.VirtualCamera.exposedName,cm);
                    var clip=new AnimationClip{name="OpeningPerformanceCamera"+i};for(int axis=0;axis<3;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[i][axis],lengths[i],to[i][axis]));
                    if(i>=2&&i<=5)following.Add(cm.transform);else for(int axis=0;axis<4;axis++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[axis],AnimationCurve.Constant(0,lengths[i],cm.transform.localRotation[axis]));
                    clip.EnsureQuaternionContinuity();AssetDatabase.CreateAsset(clip,Root+"/OpeningPerformanceCamera"+i+".anim");var animation=timeline.CreateTrack<AnimationTrack>(null,names[i]+" · Posición");var animator=root.AddComponent<Animator>();animator.applyRootMotion=false;director.SetGenericBinding(animation,animator);var move=animation.CreateClip(clip);move.start=starts[i];move.duration=lengths[i];
                }
                var hinge=door.center-side*(Vector3.Dot(door.extents, new Vector3(Mathf.Abs(side.x),0,Mathf.Abs(side.z))))-Vector3.up*door.extents.y;
                director.gameObject.AddComponent<PrologueOpeningPerformance>().Configure(director,actor.GetComponent<ProtagonistController>(),camera,marks,new float[]{0,20,23,27.5f,31,40,51,62,71},new float[]{0,23,27,31,40,51,62,71,77},look,panels.Select(r=>r.transform).ToArray(),hinge,barrier,following.ToArray());
                EditorUtility.SetDirty(timeline);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(E+"/OpeningActingInstallation.json","{\"integrated\":true,\"shots\":7,\"marks\":9,\"addedColliders\":"+colliders+",\"exclusiveAnimationsComplete\":false,\"fullPrologueComplete\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(E+"/OpeningActing/InstallationFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
