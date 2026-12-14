using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueHomeIntegration
    {
        public static void IntegrateHome()
        {
            const string evidence=".phase-evidence/PrologueProduction_20261208";
            const string folder="Assets/Game/Prologue/Models/HeroHome";
            try
            {
                string path="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(path,evidence+"/Before/Village-before-custom-home.unity",false);
                var scene=EditorSceneManager.OpenScene(path);AssetDatabase.ImportAsset(folder+"/HeroHome.fbx",ImportAssetOptions.ForceSynchronousImport);
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/HeroHome.fbx");if(model==null)throw new InvalidOperationException("Home model import failed");
                var oldHome=GameObject.Find("Hogar del protagonista · Exterior");if(oldHome==null)throw new InvalidOperationException("Expected home anchor missing");
                var home=(GameObject)PrefabUtility.InstantiatePrefab(model,oldHome.transform.parent);home.name="Hogar del explorador · Interior y exterior";
                home.transform.position=oldHome.transform.position;home.transform.rotation=Quaternion.identity;oldHome.SetActive(false);
                Directory.CreateDirectory(folder+"/Materials");AssetDatabase.Refresh();var mats=new Dictionary<Material,Material>();int triangles=0;
                foreach(var renderer in home.GetComponentsInChildren<Renderer>())
                {
                    var materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        var source=materials[i];if(source==null)continue;
                        if(!mats.TryGetValue(source,out var material))
                        {
                            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=source.name};
                            material.SetColor("_BaseColor",source.HasProperty("_Color")?source.GetColor("_Color"):Color.white);material.SetFloat("_Smoothness",.19f);
                            string materialPath=folder+"/Materials/"+source.name+".mat";AssetDatabase.CreateAsset(material,materialPath);mats.Add(source,material);
                        }
                        materials[i]=material;
                    }
                    renderer.sharedMaterials=materials;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    var filter=renderer.GetComponent<MeshFilter>();if(filter!=null&&filter.sharedMesh!=null)triangles+=filter.sharedMesh.triangles.Length/3;
                }
                PrefabUtility.RecordPrefabInstancePropertyModifications(home.transform);
                var glow=new GameObject("Luz reflejada del hogar").AddComponent<Light>();glow.type=LightType.Point;glow.range=10;glow.intensity=3;glow.color=new Color(1,.76f,.48f);glow.transform.position=home.transform.position+new Vector3(0,2,0);
                var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
                for(int index=0;index<4;index++)
                {
                    var angle=Quaternion.Euler(0,index*90,0);var p=home.transform.position+angle*new Vector3(12,6,12);
                    Capture(camera,p,home.transform.position+Vector3.up*2.3f,evidence+"/Captures/HeroHome-"+index+".png");
                }
                var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();var timeline=(TimelineAsset)director.playableAsset;
                var track=timeline.GetOutputTracks();CinemachineTrack cameraTrack=null;foreach(var t in track)if(t is CinemachineTrack c)cameraTrack=c;
                if(cameraTrack==null)throw new InvalidOperationException("Opening camera track missing");
                var rig=new GameObject("Travelling_HomeInterior");var shotCamera=new GameObject("ShotCamera");shotCamera.transform.SetParent(rig.transform,false);
                var cm=shotCamera.AddComponent<CinemachineCamera>();var lens=cm.Lens;lens.FieldOfView=56;cm.Lens=lens;
                var start=home.transform.position+new Vector3(2,2.5f,-1);var end=start+new Vector3(-1,0,.5f);var focus=home.transform.position+new Vector3(-2.5f,1,1.5f);
                shotCamera.transform.position=start;shotCamera.transform.LookAt(focus);var rotation=shotCamera.transform.localRotation;
                var shot=cameraTrack.CreateClip<CinemachineShot>();shot.start=26;shot.duration=10;shot.displayName="El hogar · Escritorio y objetos personales";
                var asset=(CinemachineShot)shot.asset;asset.VirtualCamera=new ExposedReference<CinemachineVirtualCameraBase>{exposedName="OriginHomeInterior"};director.SetReferenceValue(asset.VirtualCamera.exposedName,cm);
                var animator=rig.AddComponent<Animator>();animator.applyRootMotion=false;var animationTrack=timeline.CreateTrack<AnimationTrack>(null,"Hogar · Acercamiento");director.SetGenericBinding(animationTrack,animator);
                var clip=new AnimationClip{name="HomeInteriorApproach"};for(int i=0;i<3;i++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[i],AnimationCurve.EaseInOut(0,start[i],10,end[i]));
                for(int i=0;i<4;i++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[i],AnimationCurve.Constant(0,10,rotation[i]));
                clip.EnsureQuaternionContinuity();AssetDatabase.CreateAsset(clip,folder+"/HomeInteriorApproach.anim");var ac=animationTrack.CreateClip(clip);ac.start=26;ac.duration=10;
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(evidence+"/HeroHomeIntegration.json",JsonUtility.ToJson(new Receipt{meshes=home.GetComponentsInChildren<MeshFilter>().Length,triangles=triangles,materials=mats.Count,timelineShots=4,artApproved=false},true));EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(evidence+"/HomeIntegrationFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static void Capture(Camera camera,Vector3 at,Vector3 focus,string path)
        {
            camera.transform.position=at;camera.transform.LookAt(focus);var rt=new RenderTexture(1280,720,24);camera.targetTexture=rt;camera.Render();camera.Render();var prior=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=prior;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        [Serializable]sealed class Receipt{public int meshes,triangles,materials,timelineShots;public bool artApproved;}
    }
}
