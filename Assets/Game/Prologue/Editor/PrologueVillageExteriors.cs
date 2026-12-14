using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueVillageExteriors
    {
        const string Root="Assets/Game/Prologue";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        static readonly Dictionary<string,Material> Materials=new Dictionary<string,Material>();
        public static void Integrate()
        {
            try
            {
                const string scenePath="Assets/Scenes/Prologue_OriginVillage.unity";
                File.Copy(scenePath,Evidence+"/Before/Village-before-new-exteriors.unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);
                var floor=GameObject.Find("Relieve continuo de la aldea").GetComponent<MeshCollider>();
                var architecture=GameObject.Find("Vivienda 2").transform.parent;
                Directory.CreateDirectory(Root+"/Environment/ExteriorMaterials");AssetDatabase.Refresh();
                foreach(string texture in new[]{"OriginLimestone_v001","OriginOak_v001"})
                {
                    var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/Environment/Textures/"+texture+".png");
                    importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.SaveAndReimport();
                }
                int houses=0,houseTriangles=0;
                for(int i=0;i<7;i++)
                {
                    var old=GameObject.Find("Vivienda "+(i+2));if(old==null)throw new InvalidOperationException("Missing original dwelling "+i);
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/VillageHouses/VillageHouse"+i+".fbx");
                    var house=(GameObject)PrefabUtility.InstantiatePrefab(prefab,architecture);house.name="Vivienda propia "+(i+2);
                    house.transform.SetPositionAndRotation(Ground(floor,old.transform.position)-Vector3.up*.08f,old.transform.rotation);
                    ApplyMaterials(house);PrefabUtility.RecordPrefabInstancePropertyModifications(house.transform);
                    houseTriangles+=Triangles(house);old.SetActive(false);houses++;
                }
                var entrance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/ForbiddenEntrance/ForbiddenEntrance.fbx"));
                entrance.name="Ruinas prohibidas · Umbral monumental";
                entrance.transform.SetPositionAndRotation(Ground(floor,new Vector3(Mathf.Sin(42*.13f)*2,0,42))+Vector3.up*.5f,Quaternion.Euler(0,180,0));
                ApplyMaterials(entrance);PrefabUtility.RecordPrefabInstancePropertyModifications(entrance.transform);
                var colors=new[]{new Color(.13f,.25f,.045f),new Color(.19f,.32f,.075f),new Color(.25f,.36f,.10f),new Color(.10f,.19f,.045f)};
                foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Models/OriginTrees/Materials"}))
                {
                    var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    File.Copy(AssetDatabase.GetAssetPath(material),Evidence+"/Before/exterior-"+material.name+".mat",false);
                    int at=material.name.IndexOf("Leaf_",StringComparison.Ordinal);
                    if(at>=0)material.SetColor("_BaseColor",colors[material.name[at+5]-'0']);
                    else material.SetColor("_BaseColor",new Color(.15f,.09f,.035f));
                    EditorUtility.SetDirty(material);
                }
                var skyShader=AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Environment/OriginSky.shader");
                var sky=new Material(skyShader){name="Origin dawn sky"};sky.SetColor("_Horizon",new Color(.57f,.66f,.61f));sky.SetColor("_Zenith",new Color(.18f,.34f,.43f));
                AssetDatabase.CreateAsset(sky,Root+"/Environment/OriginSky.mat");RenderSettings.skybox=sky;
                UnityEngine.Object.FindAnyObjectByType<Camera>().clearFlags=CameraClearFlags.Skybox;
                AddEntranceShot(entrance.transform.position);
                foreach(var shaderPath in new[]{"OriginSky.shader","OriginGround.shader","OriginCanopy.shader"})
                    foreach(var message in ShaderUtil.GetShaderMessages(AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Environment/"+shaderPath)))
                        if(message.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)throw new Exception(message.message);
                var home=GameObject.Find("Hogar del explorador · Interior y exterior");
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/VillageExteriors.json",JsonUtility.ToJson(new Receipt{houses=houses,houseTriangles=houseTriangles,entranceTriangles=Triangles(entrance),homeTriangles=Triangles(home),homeMeshes=home.GetComponentsInChildren<MeshFilter>().Length,materials=Materials.Count,timelineShots=5,fullPrologueComplete=false},true));
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/VillageExteriorsFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static Vector3 Ground(MeshCollider floor,Vector3 point)
        {
            if(!floor.Raycast(new Ray(new Vector3(point.x,100,point.z),Vector3.down),out var hit,200))throw new Exception("Terrain support missing at "+point);
            return hit.point;
        }
        static int Triangles(GameObject go)=>go.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
        static void ApplyMaterials(GameObject go)
        {
            foreach(var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var source=slots[i];if(source==null)continue;
                    if(!Materials.TryGetValue(source.name,out var own))
                    {
                        own=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=source.name};
                        Color color=source.HasProperty("_Color")?source.GetColor("_Color").linear:Color.white;
                        own.SetColor("_BaseColor",color);own.SetFloat("_Smoothness",.16f);
                        if(source.name.Contains("Oak"))
                        {own.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/OriginOak_v001.png"));own.SetColor("_BaseColor",new Color(.65f,.58f,.48f));}
                        if(source.name.Contains("Limestone")||source.name.Contains("SecondaryStone"))
                        {own.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/OriginLimestone_v001.png"));own.SetColor("_BaseColor",new Color(.8f,.79f,.70f));own.SetTextureScale("_BaseMap",new Vector2(2,2));}
                        AssetDatabase.CreateAsset(own,Root+"/Environment/ExteriorMaterials/"+source.name+".mat");Materials.Add(source.name,own);
                    }
                    slots[i]=own;
                }
                renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }
        static void AddEntranceShot(Vector3 entry)
        {
            var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();var timeline=(TimelineAsset)director.playableAsset;
            File.Copy(AssetDatabase.GetAssetPath(timeline),Evidence+"/Before/Timeline-before-entrance.playable",false);
            var track=timeline.GetOutputTracks().OfType<CinemachineTrack>().Single();
            var rig=new GameObject("Travelling_RuinsThreshold");var child=new GameObject("ShotCamera");child.transform.SetParent(rig.transform,false);
            var camera=child.AddComponent<CinemachineCamera>();var lens=camera.Lens;lens.FieldOfView=55;camera.Lens=lens;
            var from=entry+new Vector3(10,7,-17);var to=entry+new Vector3(5,5,-12);var rotation=Quaternion.LookRotation(entry+Vector3.up*3-from);child.transform.SetPositionAndRotation(from,rotation);
            var shot=track.CreateClip<CinemachineShot>();shot.start=36;shot.duration=10;shot.displayName="Las ruinas · Umbral entre los árboles";
            var shotAsset=(CinemachineShot)shot.asset;shotAsset.VirtualCamera=new ExposedReference<CinemachineVirtualCameraBase>{exposedName="OriginRuinsThreshold"};director.SetReferenceValue(shotAsset.VirtualCamera.exposedName,camera);
            var animator=rig.AddComponent<Animator>();animator.applyRootMotion=false;
            var animationTrack=timeline.CreateTrack<AnimationTrack>(null,"Ruinas · Acercamiento");director.SetGenericBinding(animationTrack,animator);
            var clip=new AnimationClip{name="RuinsThresholdApproach"};
            for(int i=0;i<3;i++)clip.SetCurve("ShotCamera",typeof(Transform),"localPosition."+"xyz"[i],AnimationCurve.EaseInOut(0,from[i],10,to[i]));
            for(int i=0;i<4;i++)clip.SetCurve("ShotCamera",typeof(Transform),"localRotation."+"xyzw"[i],AnimationCurve.Constant(0,10,rotation[i]));
            clip.EnsureQuaternionContinuity();AssetDatabase.CreateAsset(clip,Root+"/Environment/RuinsThresholdApproach.anim");var ac=animationTrack.CreateClip(clip);ac.start=36;ac.duration=10;
        }
        [Serializable]sealed class Receipt{public int houses,houseTriangles,entranceTriangles,homeTriangles,homeMeshes,materials,timelineShots;public bool fullPrologueComplete;}
    }
}
