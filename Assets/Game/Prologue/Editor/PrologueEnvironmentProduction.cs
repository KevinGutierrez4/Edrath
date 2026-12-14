using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace Edrath.Prologue.Editor
{
    // Authored production composition. All conversions are copies owned by the prologue.
    public static class PrologueEnvironmentProduction
    {
        const string Output="Assets/Game/Prologue/Environment";
        const string Library="Assets/EmaceArt/Slavic World Free/Prefabs";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        static readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
        static readonly List<string> sources=new List<string>();
        static Transform architecture,nature,detail;
        static string[] prefabs;

        public static void RefineVillage()
        {
            try
            {
                string scenePath="Assets/Scenes/Prologue_OriginVillage.unity";
                var scene=EditorSceneManager.OpenScene(scenePath);
                File.Copy(scenePath,Evidence+"/Before/Village-initial.unity",false);
                var landscape=GameObject.Find("Paisaje y vegetación");
                foreach(Transform plant in landscape.transform)
                {
                    var renderers=plant.GetComponentsInChildren<Renderer>();if(renderers.Length==0)continue;
                    var bounds=renderers[0].bounds;foreach(var item in renderers)bounds.Encapsulate(item.bounds);
                    float target=plant.name.Contains("Grass")?.42f:plant.name.Contains("Tree")?11:2;
                    float scale=target/Mathf.Max(.01f,bounds.size.y);
                    plant.localScale*=scale;
                    var pos=plant.position;bounds=renderers[0].bounds;foreach(var item in renderers)bounds.Encapsulate(item.bounds);
                    plant.position+=Vector3.up*(Height(pos.x,pos.z)-bounds.min.y);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(plant);
                }
                var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
                var brain=camera.gameObject.AddComponent<CinemachineBrain>();
                var timeline=ScriptableObject.CreateInstance<TimelineAsset>();timeline.editorSettings.frameRate=30;
                AssetDatabase.CreateAsset(timeline,Output+"/VillageOpening.playable");
                var director=new GameObject("Aldea · Apertura cinematográfica").AddComponent<PlayableDirector>();
                director.playableAsset=timeline;director.playOnAwake=true;director.extrapolationMode=DirectorWrapMode.Hold;
                var cameraTrack=timeline.CreateTrack<CinemachineTrack>(null,"Presentación de la vida anterior");director.SetGenericBinding(cameraTrack,brain);
                Vector3[] from={new Vector3(34,23,-39),new Vector3(5,9,-2),new Vector3(-6,5,-5)};
                Vector3[] to={new Vector3(25,17,-30),new Vector3(-4,7,-3),new Vector3(-9,4,-5)};
                Vector3[] focus={new Vector3(0,1,1),new Vector3(-15,2,-12),new Vector3(-15,2.5f,-12)};
                string[] names={"Aldea al amanecer","El camino a casa","El hogar del explorador"};
                for(int i=0;i<from.Length;i++)
                {
                    var go=new GameObject(names[i]);var cm=go.AddComponent<CinemachineCamera>();go.transform.position=from[i];go.transform.LookAt(focus[i]);
                    var lens=cm.Lens;lens.FieldOfView=i==0?50:42;cm.Lens=lens;
                    var shot=cameraTrack.CreateClip<CinemachineShot>();shot.start=i*8.5;shot.duration=10;shot.displayName=names[i];
                    var asset=(CinemachineShot)shot.asset;asset.VirtualCamera=new ExposedReference<CinemachineVirtualCameraBase>{exposedName=new PropertyName("OriginShot"+i)};
                    director.SetReferenceValue(asset.VirtualCamera.exposedName,cm);
                    var animationTrack=timeline.CreateTrack<AnimationTrack>(null,names[i]+" · Desplazamiento");var animator=go.AddComponent<Animator>();director.SetGenericBinding(animationTrack,animator);
                    var clip=new AnimationClip{name="OriginCameraMove"+i};
                    for(int axis=0;axis<3;axis++)clip.SetCurve("",typeof(Transform),"localPosition."+"xyz"[axis],AnimationCurve.EaseInOut(0,from[i][axis],10,to[i][axis]));
                    AssetDatabase.CreateAsset(clip,Output+"/OpeningCamera"+i+".anim");var animation=animationTrack.CreateClip(clip);animation.start=shot.start;animation.duration=shot.duration;
                }
                camera.transform.position=from[0];camera.transform.LookAt(focus[0]);
                Capture(camera,from[0],focus[0],"Village-wide-refined");Capture(camera,from[2],focus[2],"Home-exterior-refined");
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/VillageRefined.json","{\"sceneSaved\":true,\"timelineShots\":3,\"finalArtApproved\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/VillageRefineFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }

        public static void BuildVillage()
        {
            try
            {
                if(File.Exists("Assets/Scenes/Prologue_OriginVillage.unity"))throw new InvalidOperationException("Preserve the existing production scene before rebuilding.");
                Directory.CreateDirectory(Output+"/Materials");Directory.CreateDirectory(Evidence+"/Captures");
                AssetDatabase.Refresh();
                prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{Library}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                scene.name="Prologue_OriginVillage";
                architecture=new GameObject("Aldea de origen · Arquitectura").transform;
                nature=new GameObject("Paisaje y vegetación").transform;
                detail=new GameObject("Vida cotidiana y mobiliario").transform;
                Ground();
                var houses=prefabs.Where(p=>p.Contains("/Town/Building/")).ToArray();
                if(houses.Length<5)throw new InvalidOperationException("Five distinct local house sources required.");
                Vector3[] homes={new Vector3(-15,0,-12),new Vector3(0,0,-17),new Vector3(16,0,-12),new Vector3(23,0,3),new Vector3(16,0,20),new Vector3(-1,0,23),new Vector3(-18,0,17),new Vector3(-25,0,2)};
                for(int i=0;i<homes.Length;i++)
                {
                    float yaw=Mathf.Atan2(-homes[i].x,-homes[i].z)*Mathf.Rad2Deg;
                    var house=Place(houses[i%houses.Length],homes[i],yaw,i==0?10:8.5f,architecture);
                    house.name=i==0?"Hogar del protagonista · Exterior":"Vivienda "+(i+1);
                    string bench=Find("Town_Bench_01a");Place(bench,homes[i]+Quaternion.Euler(0,yaw,0)*new Vector3(4,0,4.8f),yaw,1.7f,detail);
                }
                var trees=prefabs.Where(p=>p.Contains("/Nature/Tree/")).ToArray();
                var rock=Find("Nature_Solid_Flat_01a");
                for(int i=0;i<90;i++)
                {
                    float angle=i*2.399963f;float radius=35+(i%7)*2.2f;
                    var point=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                    Place(trees[i%trees.Length],point,i*47,9+i%5,nature);
                    if(i%3==0)Place(rock,point*.9f,i*31,1.5f+i%3,nature);
                }
                var grass=Find("Plant_Grass_01d");
                for(int i=0;i<110;i++)
                {
                    float angle=i*2.399963f, radius=12+i%27;
                    var point=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                    if(Mathf.Abs(point.x)<4||Mathf.Abs(point.z)<4)continue;
                    Place(grass,point,i*23,.6f+(i%4)*.14f,nature);
                }
                Lighting();
                var cameraRoot=new GameObject("Cámara de composición de producción");var camera=cameraRoot.AddComponent<Camera>();
                camera.fieldOfView=48;camera.nearClipPlane=.1f;camera.farClipPlane=250;camera.backgroundColor=new Color(.42f,.55f,.56f);
                cameraRoot.AddComponent<AudioListener>();
                Capture(camera,new Vector3(57,38,-62),new Vector3(0,1,3),"Village-wide");
                Capture(camera,new Vector3(-5,9,-1),new Vector3(-15,3,-12),"Home-exterior");
                camera.transform.SetPositionAndRotation(new Vector3(57,38,-62),Quaternion.LookRotation(new Vector3(0,1,3)-new Vector3(57,38,-62)));
                EditorSceneManager.SaveScene(scene,"Assets/Scenes/Prologue_OriginVillage.unity");
                AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/VillageSources.txt",string.Join("\n",sources.Distinct()));
                File.WriteAllText(Evidence+"/VillageBuild.json",JsonUtility.ToJson(new Receipt{scene=scene.path,prefabSources=sources.Distinct().Count(),instances=sources.Count,convertedMaterials=materials.Count,sceneSaved=true},true));
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/VillageFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static string Find(string fragment)
        {
            string value=prefabs.FirstOrDefault(p=>p.Contains(fragment));
            if(value==null)throw new InvalidOperationException("Missing local art source "+fragment);
            return value;
        }
        static GameObject Place(string path,Vector3 at,float yaw,float width,Transform parent)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            var renderers=go.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0)throw new InvalidOperationException("No renderers in "+path);
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float scale=width/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z));
            go.transform.localScale*=scale;
            go.transform.rotation=Quaternion.Euler(0,yaw,0);
            go.transform.position=new Vector3(at.x,Height(at.x,at.z)-bounds.min.y*scale,at.z);
            foreach(var r in renderers)
            {
                var copies=r.sharedMaterials;
                for(int i=0;i<copies.Length;i++)if(copies[i]!=null)copies[i]=Convert(copies[i]);
                r.sharedMaterials=copies;
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            foreach(var r in renderers)PrefabUtility.RecordPrefabInstancePropertyModifications(r);
            sources.Add(path);return go;
        }
        static Material Convert(Material original)
        {
            if(materials.TryGetValue(original,out var converted))return converted;
            converted=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            converted.name="Origin_"+original.name;
            Texture texture=original.HasProperty("_BaseMap")?original.GetTexture("_BaseMap"):original.HasProperty("_MainTex")?original.GetTexture("_MainTex"):null;
            Color color=original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):original.HasProperty("_Color")?original.GetColor("_Color"):Color.white;
            converted.SetTexture("_BaseMap",texture);converted.SetColor("_BaseColor",color);converted.SetFloat("_Smoothness",.19f);
            converted.SetFloat("_AlphaClip",1);converted.SetFloat("_Cutoff",.45f);converted.EnableKeyword("_ALPHATEST_ON");
            string name=original.name.ToLowerInvariant();
            if(name.Contains("leaf")||name.Contains("leav")||name.Contains("grass")||name.Contains("plant"))
            {converted.SetFloat("_AlphaClip",1);converted.SetFloat("_Cutoff",.45f);converted.SetFloat("_Cull",0);converted.EnableKeyword("_ALPHATEST_ON");converted.renderQueue=2450;}
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(original,out string guid,out long localId);string id=guid+"_"+localId;
            if(string.IsNullOrEmpty(id))id=materials.Count.ToString();
            AssetDatabase.CreateAsset(converted,Output+"/Materials/"+id+".mat");materials.Add(original,converted);return converted;
        }
        static float Height(float x,float z)=>Mathf.Sin(x*.055f)*.8f+Mathf.Sin(z*.047f)*.55f+Mathf.Pow(Mathf.Max(0,Mathf.Abs(x)-29)*.08f,2);
        static void Ground()
        {
            const int cells=96;var vertices=new Vector3[(cells+1)*(cells+1)];var uv=new Vector2[vertices.Length];var triangles=new int[cells*cells*6];
            for(int z=0;z<=cells;z++)for(int x=0;x<=cells;x++)
            {int i=z*(cells+1)+x;float wx=x-48,wz=z-48;vertices[i]=new Vector3(wx,Height(wx,wz),wz);uv[i]=new Vector2(x*.08f,z*.08f);if(x==cells||z==cells)continue;int k=(z*cells+x)*6;triangles[k]=i;triangles[k+1]=i+cells+1;triangles[k+2]=i+1;triangles[k+3]=i+1;triangles[k+4]=i+cells+1;triangles[k+5]=i+cells+2;}
            var mesh=new Mesh{name="Origin rolling ground"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Output+"/Ground.asset");
            var go=new GameObject("Relieve continuo de la aldea");go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshCollider>().sharedMesh=mesh;
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.SetColor("_BaseColor",new Color(.22f,.29f,.12f));mat.SetFloat("_Smoothness",.1f);AssetDatabase.CreateAsset(mat,Output+"/Materials/Ground.mat");go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        static void Lighting()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.53f,.64f,.68f);RenderSettings.ambientEquatorColor=new Color(.32f,.37f,.29f);RenderSettings.ambientGroundColor=new Color(.16f,.17f,.12f);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.57f,.66f,.61f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.008f;
            var sun=new GameObject("Sol bajo · Vida anterior").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.86f,.65f);sun.intensity=1.8f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(31,-38,0);RenderSettings.sun=sun;
        }
        static void Capture(Camera camera,Vector3 position,Vector3 target,string name)
        {
            camera.transform.position=position;camera.transform.LookAt(target);
            var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Evidence+"/Captures/"+name+".png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(image);rt.Release();UnityEngine.Object.DestroyImmediate(rt);
        }
        [Serializable]sealed class Receipt {public string scene;public int prefabSources,instances,convertedMaterials;public bool sceneSaved;}
    }
}
