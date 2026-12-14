using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Edrath.Dev.VFX.Editor
{
    public static class LabAuthor
    {
        public const string Root="Assets/EDRATH/Dev/VFXQualityTest",ScenePath=Root+"/VFXQualityTest.unity";
        static string Evidence=>Environment.GetEnvironmentVariable("EDRATH_VFX_EVIDENCE")??".phase-evidence/VFXQualityTest_20261208";
        [MenuItem("Edrath/Dev/Abrir laboratorio VFX")]
        public static void Open(){EditorSceneManager.OpenScene(ScenePath);}
        public static void RepairLocalGrade()
        {
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"/Materials/LaboratoryGrade.asset");profile.components.RemoveAll(c=>c==null);
            if(!profile.TryGet<Bloom>(out var bloom)){bloom=profile.Add<Bloom>(true);AssetDatabase.AddObjectToAsset(bloom,profile);}bloom.threshold.value=1.2f;bloom.intensity.value=.25f;bloom.scatter.value=.45f;
            if(!profile.TryGet<Tonemapping>(out var tone)){tone=profile.Add<Tonemapping>(true);AssetDatabase.AddObjectToAsset(tone,profile);}tone.mode.value=TonemappingMode.Neutral;EditorUtility.SetDirty(profile);EditorUtility.SetDirty(bloom);EditorUtility.SetDirty(tone);AssetDatabase.SaveAssets();
            File.WriteAllText(Evidence+"/Repaired.json","{\"success\":true,\"scope\":\"Laboratory profile subassets only\"}");EditorApplication.Exit(0);
        }
        static Material Material(string label,string shader,Color color)
        {
            string path=Root+"/Materials/"+label+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing!=null)return existing;var sh=Shader.Find(shader);if(sh==null)throw new InvalidOperationException(shader);var m=new Material(sh){name=label};if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.3f);AssetDatabase.CreateAsset(m,path);return m;
        }
        static GameObject Block(string name,PrimitiveType shape,Vector3 position,Vector3 scale,Material material)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=name;go.layer=30;go.transform.position=position;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        static void Text(string label,Vector3 position,float size,Color color,Quaternion rotation)
        {
            var go=new GameObject(label);go.layer=30;go.transform.position=position;go.transform.rotation=rotation;var text=go.AddComponent<TextMesh>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;text.text=label;text.fontSize=64;text.characterSize=size;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color;
        }
        public static void Prepare()
        {
            try
            {
                Directory.CreateDirectory(Evidence);Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Prefabs");AssetDatabase.Refresh();
                if(File.Exists(ScenePath))throw new IOException("Do not overwrite an authored laboratory scene");
                // Inspect vendor content in place; no prefab copies, upgrades or migrations.
                var audit=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs"}).Select(id=>{string p=AssetDatabase.GUIDToAssetPath(id);var go=AssetDatabase.LoadAssetAtPath<GameObject>(p);var systems=go.GetComponentsInChildren<ParticleSystem>(true);return new VendorEffect{path=p,systems=systems.Length,capacity=systems.Sum(s=>s.main.maxParticles),materials=go.GetComponentsInChildren<ParticleSystemRenderer>(true).Select(r=>r.sharedMaterial!=null?r.sharedMaterial.name+" / "+r.sharedMaterial.shader.name:"missing").Distinct().ToArray()};}).ToArray();
                File.WriteAllText(Evidence+"/CartoonFxAudit.json",JsonUtility.ToJson(new VendorAudit{effects=audit},true));
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.12f,.17f,.19f);RenderSettings.ambientEquatorColor=new Color(.08f,.10f,.12f);RenderSettings.ambientGroundColor=new Color(.04f,.05f,.06f);RenderSettings.fog=false;
                var stone=Material("Basalt","Universal Render Pipeline/Lit",new Color(.10f,.13f,.14f));var dark=Material("Obsidian","Universal Render Pipeline/Lit",new Color(.045f,.055f,.065f));var metal=Material("OldBrass","Universal Render Pipeline/Lit",new Color(.32f,.23f,.10f));metal.SetFloat("_Metallic",.5f);
                var energy=Material("ArcaneFilament","Edrath/Dev/VFXQuality/ArcaneFilament",Color.white);var haze=Material("AshenVeil","Edrath/Dev/VFXQuality/AshenVeil",Color.white);
                var shardGeo=new LabGeometry();shardGeo.Shard(Vector3.zero,Vector3.up,1,.14f,Color.white);shardGeo.Apply();AssetDatabase.CreateAsset(shardGeo.Mesh,Root+"/Meshes/ParticleShard.asset");
                var cameraGo=new GameObject("Laboratory demonstration camera");var camera=cameraGo.AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.018f,.027f,.034f);camera.nearClipPlane=.1f;camera.farClipPlane=90;camera.cullingMask=1<<30;camera.allowHDR=true;camera.allowMSAA=false;
                var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.None;data.volumeLayerMask=1<<30;
                var lightGo=new GameObject("Laboratory key");var light=lightGo.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(.63f,.76f,.85f);light.intensity=1.25f;light.cullingMask=1<<30;lightGo.transform.rotation=Quaternion.Euler(48,-30,0);
                var volumeGo=new GameObject("Laboratory-only grade");volumeGo.layer=30;var volume=volumeGo.AddComponent<Volume>();volume.isGlobal=true;var profile=ScriptableObject.CreateInstance<VolumeProfile>();var bloom=profile.Add<Bloom>(true);bloom.threshold.value=1.2f;bloom.intensity.value=.25f;bloom.scatter.value=.45f;var tone=profile.Add<Tonemapping>(true);tone.mode.value=TonemappingMode.Neutral;AssetDatabase.CreateAsset(profile,Root+"/Materials/LaboratoryGrade.asset");AssetDatabase.AddObjectToAsset(bloom,profile);AssetDatabase.AddObjectToAsset(tone,profile);volume.sharedProfile=profile;
                Block("Laboratory floor",PrimitiveType.Cube,new Vector3(0,-.25f,1),new Vector3(26,.4f,29),stone);
                var root=new GameObject("EDRATH VFX QUALITY / isolated presentation only");var lab=root.AddComponent<VFXLaboratory>();lab.EnergyMaterial=energy;lab.HazeMaterial=haze;lab.FragmentMesh=shardGeo.Mesh;lab.DemonstrationCamera=camera;lab.ReferenceSprites=new SpriteRenderer[4];
                var hero=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_Front_0.png");if(hero==null)throw new InvalidOperationException("Existing Pixel Art reference missing");
                var pixels=hero.texture.GetPixels32();int minY=int.MaxValue,maxY=-1;for(int y=(int)hero.rect.y;y<hero.rect.yMax;y++)for(int x=(int)hero.rect.x;x<hero.rect.xMax;x++)if(pixels[y*hero.texture.width+x].a>=128){minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}if(maxY<minY)throw new InvalidOperationException("Empty Pixel Art reference");float visibleHeight=(maxY-minY+1)/hero.pixelsPerUnit;
                string[] labels={"A / FILAMENTO ESPIRAL","B / CORTE CRECIENTE","C / DESCARGA RAMIFICADA","D / RUPTURA ARCANA"};
                for(int i=0;i<4;i++)
                {
                    var p=VFXLaboratory.Station(i);Block("Station "+i,PrimitiveType.Cube,p+Vector3.down*.03f,new Vector3(10,.22f,9.5f),dark);
                    for(int edge=0;edge<4;edge++){float a=edge*90;var v=Quaternion.Euler(0,a,0)*Vector3.forward;var go=Block("Brass perimeter",PrimitiveType.Cube,p+v*4.6f,new Vector3(9.3f,.045f,.025f),metal);go.transform.rotation=Quaternion.Euler(0,a,0);}
                    for(int tick=0;tick<9;tick++)Block("1m distance tick",PrimitiveType.Cube,p+new Vector3(tick-4,.13f,-3.7f),new Vector3(.025f,.015f,tick%2==0?.30f:.16f),metal);
                    for(int side=-1;side<=1;side+=2){Block("Basalt obelisk",PrimitiveType.Cube,p+new Vector3(side*4.2f,1.15f,3.5f),new Vector3(.65f,2.3f,.65f),stone);Block("Obelisk crown",PrimitiveType.Cube,p+new Vector3(side*4.2f,2.34f,3.5f),new Vector3(.8f,.09f,.8f),metal);}
                    Text(labels[i],p+new Vector3(0,.14f,-4.2f),.045f,new Color(.65f,.57f,.38f),Quaternion.Euler(90,0,0));Text("1 m",p+new Vector3(-3,.14f,-3.3f),.035f,new Color(.4f,.45f,.45f),Quaternion.Euler(90,0,0));
                    var heroGo=new GameObject("Unmodified existing Pixel Art / 1.85 m");heroGo.layer=30;heroGo.transform.position=p+new Vector3(-3.2f,.14f,-1.8f);var sprite=heroGo.AddComponent<SpriteRenderer>();sprite.sprite=hero;heroGo.transform.localScale=Vector3.one*(1.85f/visibleHeight);lab.ReferenceSprites[i]=sprite;
                    // A deliberately abstract stone target, never a 3D replacement character.
                    Block("Impact surface / scale reference",PrimitiveType.Cube,p+new Vector3(3.1f,1.1f,1.0f),new Vector3(.45f,2,.85f),stone);
                }
                Text("EDRATH / ESTUDIOS DE ENERGIA",new Vector3(0,.15f,14.2f),.10f,new Color(.7f,.63f,.46f),Quaternion.Euler(90,0,0));
                Text("1-4 : ESTACION     R : REPETIR     0 : SALA     ESPACIO : TODOS\nP : PAUSA LOCAL     X : LIMPIAR     L : CICLO",new Vector3(0,.15f,-12.5f),.065f,new Color(.55f,.60f,.59f),Quaternion.Euler(90,0,0));
                camera.orthographicSize=14.6f;camera.transform.position=new Vector3(16,23,-27);camera.transform.LookAt(new Vector3(0,0,1));
                for(int i=0;i<4;i++){var prefab=new GameObject(((LabEffectKind)i)+" isolated effect");var fx=prefab.AddComponent<LabEffect>();fx.Kind=(LabEffectKind)i;fx.Standalone=true;fx.EnergySource=energy;fx.HazeSource=haze;fx.FragmentSource=shardGeo.Mesh;PrefabUtility.SaveAsPrefabAsset(prefab,Root+"/Prefabs/"+(LabEffectKind)i+".prefab");UnityEngine.Object.DestroyImmediate(prefab);}
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
                foreach(string path in new[]{Root+"/Shaders/ArcaneFilament.shader",Root+"/Shaders/AshenVeil.shader"}){var shader=AssetDatabase.LoadAssetAtPath<Shader>(path);var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).ToArray();if(errors.Length>0)throw new InvalidOperationException(string.Join(";",errors.Select(e=>e.message)));}
                File.WriteAllText(Evidence+"/Prepared.json","{\"success\":true,\"scene\":\""+ScenePath+"\",\"vendorPrefabsInspected\":"+audit.Length+",\"productionScenesEdited\":false}");EditorApplication.Exit(0);
            }
            catch(Exception e){File.WriteAllText(Evidence+"/PrepareFailure.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}
        }
        [Serializable]sealed class VendorEffect{public string path;public int systems,capacity;public string[] materials;}
        [Serializable]sealed class VendorAudit{public VendorEffect[] effects;}
    }
}
