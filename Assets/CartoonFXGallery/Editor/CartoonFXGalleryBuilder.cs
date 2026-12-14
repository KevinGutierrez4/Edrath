using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.CartoonFXGallery.Editor
{
    public static partial class CartoonFXGalleryTasks
    {
        public const string GalleryRoot="Assets/CartoonFXGallery";
        public const string ScenePath=GalleryRoot+"/Scenes/CartoonFXSelectionGallery.unity";
        public const string CataloguePath=GalleryRoot+"/Data/Selection.asset";
        const string VendorRoot="Assets/JMO Assets/Cartoon FX Remaster";
        sealed class Choice
        {
            public string source,title,category,use,color;public float scale,duration;
            public Choice(string source,string title,string category,string use,string color,float scale,float duration)
            {this.source=source;this.title=title;this.category=category;this.use=use;this.color=color;this.scale=scale;this.duration=duration;}
        }
        static readonly Choice[] Choices={
            new Choice("CFXR Hit D 3D (Yellow)","Hacha · impacto de hierro","Impactos físicos","Hacha / impacto contundente","#BFA475",.48f,.48f),
            new Choice("CFXR2 Ground Hit","Hacha · polvo de ceniza","Humo y polvo","Hacha / polvo y onda pequeña","#868C91",.38f,.65f),
            new Choice("CFXR2 Sparks Rain","Hacha · chispas de forja","Chispas","Hacha / colisión metálica","#D1AB76",.55f,.45f),
            new Choice("CFXR4 Sword Hit PLAIN (Cross)","Estoque · cruce preciso","Cortes","Estoque / corte breve","#CEC6AA",.7f,.28f),
            new Choice("CFXR4 Sword Trail PLAIN (360 Thin Spiral)","Estoque · arco fino","Cortes","Estoque / trayectoria, no animación nueva","#B6A997",.52f,.32f),
            new Choice("CFXR Hit A (Red)","Estoque · impacto breve","Impactos físicos","Estoque / contacto puntual","#D8C6A0",.32f,.24f),
            new Choice("CFXR Impact Glowing HDR (Blue)","Bastón · sello arcano","Magia","Bastón / contacto mágico","#A097CB",.52f,.56f),
            new Choice("CFXR3 Magic Aura A (Runic)","Bastón · círculo rúnico","Magia","Bastón / preparación, radio a revisar","#9B8AB6",.4f,1.5f),
            new Choice("CFXR Magic Poof","Bastón · ruptura arcana","Explosiones","Bastón / explosión de energía","#9C99C4",.4f,.65f),
            new Choice("CFXR3 Ambient Glows","Bastón · motas del umbral","Magia","Bastón / partículas ambientales","#8EB2AF",.55f,1.7f),
            new Choice("CFXR3 Hit Misc A","Arco · impacto de flecha","Proyectiles","Arco / impacto, no proyectil jugable","#C2B493",.3f,.3f),
            new Choice("CFXR3 Hit Light B (Air)","Arco · descarga velada","Proyectiles","Arco / impacto especial","#CBBE96",.35f,.45f),
            new Choice("CFXR Explosion 1","Arco · estallido pequeño","Explosiones","Arco / explosión especial pequeña","#BAA17B",.24f,.5f),
            new Choice("CFXR3 Hit Fire B (Air)","Enemigo · ascua oscura","Magia","Enemigos / fuego","#C89578",.4f,.6f),
            new Choice("CFXR3 Hit Ice B (Air)","Enemigo · escarcha gris","Magia","Enemigos / hielo","#9BB9C6",.4f,.6f),
            new Choice("CFXR Flash","Crítico · destello breve","Impactos físicos","Crítico / destello localizado","#D4CAAC",.3f,.18f),
            new Choice("CFXR3 Hit Electric C (Air)","Parada · filo de plata","Bloqueos","Parada / confirmación puntual","#B1C4C6",.38f,.35f),
            new Choice("CFXR4 Sword Hit ICE (Cross)","Defensa · cruce de acero","Bloqueos","Bloqueo / señal fría contenida","#A6B5B9",.6f,.32f),
            new Choice("CFXR2 Poison Cloud","Estado · niebla venenosa","Estados","Veneno / volumen, legibilidad pendiente","#A3B18B",.55f,1.1f),
            new Choice("CFXR Electrified 3","Estado · residuo arcano","Estados","Estados / carga residual","#A494B6",.4f,1.1f),
            new Choice("CFXR2 Souls Escape","Muerte · almas del umbral","Muerte","Muerte / disipación","#AABDBA",.55f,1.1f),
            new Choice("CFXR2 Skull Head Alt","Custodio · presagio","Jefe","Custodio / candidato de señal especial","#BAB0C6",.75f,1.5f),
            new Choice("CFXR Explosion Smoke 2 Solo (HDR)","Custodio · ceniza ritual","Jefe","Custodio / ataque fuerte, sin integrar","#9C8B84",.38f,.85f),
            new Choice("CFXR3 Hit Misc F Smoke","Impacto · polvo breve","Humo y polvo","Enemigos / golpe contra suelo","#929796",.38f,.6f)
        };
        [Serializable] sealed class Audit { public string edition,unity,pipeline;public List<PrefabAudit> prefabs=new List<PrefabAudit>(); }
        [Serializable] sealed class PrefabAudit
        {
            public string path,category,decision,reason;public int particleSystems,maxParticles,renderers;public float maxLifetime;
            public string[] dependencies,materials,shaders;public bool allShadersSupported;public string[] missingShaders;
        }
        [MenuItem("Edrath/Phase 4/Cartoon FX/Build independent gallery")]
        public static void BuildGallery()
        {
            if(File.Exists(ScenePath)||File.Exists(CataloguePath))throw new IOException("Gallery already exists; do not overwrite review assets.");
            foreach(var dir in new[]{"Data","Variants","Materials","Scenes"})Directory.CreateDirectory(GalleryRoot+"/"+dir);
            AssetDatabase.Refresh();
            var originals=AssetDatabase.FindAssets("t:Prefab",new[]{VendorRoot+"/CFXR Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();
            if(originals.Length!=65)throw new InvalidDataException("Expected the inspected 65 prefabs, got "+originals.Length);
            var entries=new List<CartoonFXCatalogue.Entry>();var audit=new Audit{edition="Free R 1.5.1",unity=Application.unityVersion,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name};
            var holder=new GameObject("Inactive variant staging");holder.SetActive(false);
            try
            {
                foreach(string path in originals)
                {
                    string name=Path.GetFileNameWithoutExtension(path);var choice=Choices.FirstOrDefault(c=>c.source==name);
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new InvalidDataException(path);
                    var entry=new CartoonFXCatalogue.Entry{ id=AssetDatabase.AssetPathToGUID(path),sourcePath=path,original=source,selected=choice!=null,title=choice?.title??name,category=choice?.category??Category(path),use=choice?.use??"Catálogo completo / sin candidato",reason=choice==null?DiscardReason(path):"Candidato adaptado: menor escala, brillo y densidad. Pendiente de revisión humana.",scale=choice?.scale??1,duration=choice?.duration??2,opacity=.78f};
                    ColorUtility.TryParseHtmlString(choice?.color??"#FFFFFF",out entry.tint);
                    if(choice!=null)
                    {
                        var copy=UnityEngine.Object.Instantiate(source,holder.transform);copy.name="Edrath_"+name;
                        copy.transform.localScale*=choice.scale;
                        foreach(var b in copy.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null&&b.GetType().FullName=="CartoonFX.CFXR_Effect")b.enabled=false;
                        foreach(var light in copy.GetComponentsInChildren<Light>(true))light.enabled=false;
                        GalleryVisualAdaptation.Tint(copy,entry.tint,entry.opacity);GalleryVisualAdaptation.Limit(copy,entry.duration);
                        CopyMaterials(copy,entry.id);
                        entry.adaptation=PrefabUtility.SaveAsPrefabAsset(copy,GalleryRoot+"/Variants/"+entry.id+".prefab");
                        UnityEngine.Object.DestroyImmediate(copy);
                    }
                    entries.Add(entry);audit.prefabs.Add(Inspect(source,entry));
                }
            }
            finally {UnityEngine.Object.DestroyImmediate(holder);}
            var catalogue=ScriptableObject.CreateInstance<CartoonFXCatalogue>();catalogue.entries=entries.OrderByDescending(e=>e.selected).ThenBy(e=>e.category).ThenBy(e=>e.title).ToArray();AssetDatabase.CreateAsset(catalogue,CataloguePath);
            CreateScene(catalogue);AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/PrefabAudit.json",JsonUtility.ToJson(audit,true));
            File.WriteAllText(Evidence+"/Selection.json",JsonUtility.ToJson(catalogue,true));
        }
        static string Category(string path)
        {
            if(path.Contains("/Texts/"))return "Textos descartados";
            if(path.Contains("/Sword Trails/"))return "Cortes";
            if(path.Contains("/Impacts/"))return "Impactos físicos";
            if(path.Contains("/Explosions/"))return "Explosiones";
            if(path.Contains("/Eerie/"))return "Muerte";
            if(path.Contains("/Electric/"))return "Chispas";
            if(path.Contains("/Liquids/"))return "Líquidos";
            if(path.Contains("/Nature/"))return "Naturaleza";
            if(path.Contains("Smoke"))return "Humo y polvo";
            if(path.Contains("Poison"))return "Estados";
            return "Magia";
        }
        static string DiscardReason(string path)
        {
            if(path.Contains("/Texts/"))return "Onomatopeya o texto prefabricado: estética de cómic y tipografía ajenas al juego.";
            if(path.Contains("Firework")||path.Contains("Heart")||path.Contains("Cartoon Fight"))return "Motivo festivo o caricaturesco incompatible con esta selección Dark Fantasy.";
            if(path.Contains("/Liquids/")||path.Contains("/Nature/"))return "Efecto ambiental o líquido; sin necesidad de combate en esta etapa. Se conserva en el catálogo.";
            if(path.Contains("360 Spiral"))return "Trayectoria ancha o muy intensa; se prefiere la variante de corte fino para legibilidad.";
            return "Redundante, gran volumen o sin uso prioritario frente a los candidatos. Conservado para revisión; descarte provisional.";
        }
        static void CopyMaterials(GameObject go,string id)
        {
            var copies=new Dictionary<Material,Material>();int count=0;
            foreach(var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    if(mats[i]==null)continue;
                    if(!copies.TryGetValue(mats[i],out var copy))
                    {
                        copy=new Material(mats[i]);copy.name="Edrath_"+mats[i].name;
                        if(copy.HasProperty("_HdrMultiply"))copy.SetFloat("_HdrMultiply",Mathf.Min(mats[i].GetFloat("_HdrMultiply"),1));
                        foreach(string prop in new[]{"_Color","_TintColor","_EmissionColor"})if(copy.HasProperty(prop)){var c=copy.GetColor(prop);float v=Mathf.Min(1,Mathf.Max(c.r,Mathf.Max(c.g,c.b)));copy.SetColor(prop,new Color(v,v,v,c.a));}
                        string path=GalleryRoot+"/Materials/"+id+"_"+(count++)+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(existing!=null){EditorUtility.CopySerialized(copy,existing);UnityEngine.Object.DestroyImmediate(copy);copy=existing;EditorUtility.SetDirty(copy);}else AssetDatabase.CreateAsset(copy,path);
                        copies.Add(mats[i],copy);
                    }
                    mats[i]=copy;
                }
                renderer.sharedMaterials=mats;
            }
        }
        static PrefabAudit Inspect(GameObject source,CartoonFXCatalogue.Entry e)
        {
            var particles=source.GetComponentsInChildren<ParticleSystem>(true);var renderers=source.GetComponentsInChildren<Renderer>(true);var mats=renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Distinct().ToArray();
            return new PrefabAudit{path=e.sourcePath,category=e.category,decision=e.selected?"candidate":"not selected",reason=e.reason,particleSystems=particles.Length,maxParticles=particles.Sum(p=>p.main.maxParticles),maxLifetime=particles.Length==0?0:particles.Max(p=>p.main.startLifetime.constantMax),renderers=renderers.Length,dependencies=AssetDatabase.GetDependencies(e.sourcePath,true),materials=mats.Select(AssetDatabase.GetAssetPath).ToArray(),shaders=mats.Select(m=>m.shader?.name??"MISSING").Distinct().ToArray(),allShadersSupported=mats.All(m=>m.shader!=null&&m.shader.isSupported),missingShaders=mats.Where(m=>m.shader==null||!m.shader.isSupported).Select(m=>m.name).ToArray()};
        }
        static Material StageMaterial(string name,Color color)
        {
            var existing=AssetDatabase.LoadAssetAtPath<Material>(GalleryRoot+"/Materials/"+name+".mat");if(existing!=null)return existing;
            var shader=Shader.Find("Universal Render Pipeline/Unlit");if(shader==null)throw new InvalidDataException("URP Unlit missing");
            var mat=new Material(shader){name=name};mat.SetColor("_BaseColor",color);AssetDatabase.CreateAsset(mat,GalleryRoot+"/Materials/"+name+".mat");return mat;
        }
        static void ResumeScene()
        {
            if(File.Exists(ScenePath))throw new IOException("Refusing scene overwrite");
            var catalogue=AssetDatabase.LoadAssetAtPath<CartoonFXCatalogue>(CataloguePath);if(catalogue==null)throw new IOException("Missing prepared catalogue");
            CreateScene(catalogue);AssetDatabase.SaveAssets();
            var audit=new Audit{edition=catalogue.edition,unity=Application.unityVersion,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name};
            foreach(var e in catalogue.entries)audit.prefabs.Add(Inspect(e.original,e));
            File.WriteAllText(Evidence+"/PrefabAudit.json",JsonUtility.ToJson(audit,true));File.WriteAllText(Evidence+"/Selection.json",JsonUtility.ToJson(catalogue,true));
        }
        static void RetuneCandidates()
        {
            var catalogue=AssetDatabase.LoadAssetAtPath<CartoonFXCatalogue>(CataloguePath);var holder=new GameObject("Inactive legibility tuning");holder.SetActive(false);
            try
            {
                foreach(var e in catalogue.entries.Where(e=>e.selected))
                {
                    var choice=Choices.Single(c=>c.source==Path.GetFileNameWithoutExtension(e.sourcePath));e.scale=choice.scale;e.duration=choice.duration;e.opacity=.9f;ColorUtility.TryParseHtmlString(choice.color,out e.tint);
                    var copy=UnityEngine.Object.Instantiate(e.original,holder.transform);copy.name="Edrath_"+choice.source;copy.transform.localScale*=e.scale;
                    foreach(var b in copy.GetComponentsInChildren<MonoBehaviour>(true))if(b!=null&&b.GetType().FullName=="CartoonFX.CFXR_Effect")b.enabled=false;
                    foreach(var light in copy.GetComponentsInChildren<Light>(true))light.enabled=false;
                    GalleryVisualAdaptation.Tint(copy,e.tint,e.opacity);GalleryVisualAdaptation.Limit(copy,e.duration);CopyMaterials(copy,e.id);
                    e.adaptation=PrefabUtility.SaveAsPrefabAsset(copy,GalleryRoot+"/Variants/"+e.id+".prefab");UnityEngine.Object.DestroyImmediate(copy);
                }
                EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/Selection.json",JsonUtility.ToJson(catalogue,true));
            }
            finally{UnityEngine.Object.DestroyImmediate(holder);}
        }
        static void CreateScene(CartoonFXCatalogue catalogue)
        {
            var previous=SceneManager.GetActiveScene();bool restoreEmpty=string.IsNullOrEmpty(previous.path)&&previous.rootCount==0;
            if(string.IsNullOrEmpty(previous.path)&&previous.rootCount>0)
            {
                string snapshot=GalleryRoot+"/WorkspaceSnapshot/EditorUntitled_beforegallery.unity";
                if(File.Exists(snapshot))throw new IOException("Refusing to overwrite the untitled scene snapshot");
                Directory.CreateDirectory(Path.GetDirectoryName(snapshot));
                if(!EditorSceneManager.SaveScene(previous,snapshot))throw new IOException("Cannot preserve the untitled scene");
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,restoreEmpty?NewSceneMode.Single:NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var root=new GameObject("Cartoon FX · independent review");SceneManager.MoveGameObjectToScene(root,scene);var controller=root.AddComponent<CartoonFXGalleryController>();controller.catalogue=catalogue;
                controller.previews=new GameObject("Disposable previews").transform;controller.previews.SetParent(root.transform);
                controller.previewCamera=StageCamera("Gallery original camera",-2.45f,29);controller.adaptationCamera=StageCamera("Gallery adapted camera",2.45f,30);
                controller.previewCamera.transform.SetParent(root.transform);controller.adaptationCamera.transform.SetParent(root.transform);
                var mat=StageMaterial("Gallery slate",new Color32(30,39,45,255));var edge=StageMaterial("Gallery pedestal",new Color32(46,56,60,255));
                var definition=AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/Game/Data/Phase4Demo/Normal.asset");
                var views=new SerializedObject(definition).FindProperty("Views");var sprite=views.GetArrayElementAtIndex(0).objectReferenceValue as Sprite;
                if(sprite==null)throw new InvalidDataException("Existing Pixel Art reference missing");
                var pixel=AssetDatabase.LoadAssetAtPath<Material>(GalleryRoot+"/Materials/Gallery pixel reference.mat");if(pixel==null){pixel=new Material(Shader.Find("Edrath/Diagnostic/PixelSpriteUnlit")){name="Gallery pixel reference"};AssetDatabase.CreateAsset(pixel,GalleryRoot+"/Materials/Gallery pixel reference.mat");}
                foreach(float x in new[]{-2.45f,2.45f})
                {
                    int layer=x<0?29:30;
                    var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Neutral reference plane";floor.layer=layer;floor.transform.position=new Vector3(x,-.1f,0);floor.transform.localScale=new Vector3(6,.1f,5);floor.GetComponent<Renderer>().sharedMaterial=mat;UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
                    floor.transform.SetParent(root.transform);
                    var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);disc.name="Scale reference, diameter 2m";disc.layer=layer;disc.transform.position=new Vector3(x,0,0);disc.transform.localScale=new Vector3(2,.035f,2);disc.GetComponent<Renderer>().sharedMaterial=edge;UnityEngine.Object.DestroyImmediate(disc.GetComponent<Collider>());
                    disc.transform.SetParent(root.transform);
                    float referenceScale=1.65f/sprite.bounds.size.y;
                    var reference=new GameObject("Static existing Pixel Art reference");reference.layer=layer;reference.transform.position=new Vector3(x,.08f-sprite.bounds.min.y*referenceScale,.4f);reference.transform.localScale=Vector3.one*referenceScale;var sr=reference.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=pixel;
                    reference.transform.SetParent(root.transform);
                }
                if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new IOException("Scene save failed");
            }
            finally {if(restoreEmpty)EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);else{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);}}
        }
        static Camera StageCamera(string name,float x,int layer)
        {
            var camera=new GameObject(name).AddComponent<Camera>();camera.transform.position=new Vector3(x,4,-9);camera.transform.LookAt(new Vector3(x,.65f,0));camera.orthographic=true;camera.orthographicSize=3.3f;camera.backgroundColor=new Color32(14,20,26,255);camera.clearFlags=CameraClearFlags.SolidColor;camera.cullingMask=1<<layer;camera.nearClipPlane=.1f;camera.farClipPlane=40;return camera;
        }
        static void GalleryLighting()
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                if(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light>()).Any())throw new InvalidOperationException("Gallery light already exists");
                var light=new GameObject("Gallery neutral light").AddComponent<Light>();SceneManager.MoveGameObjectToScene(light.gameObject,scene);light.type=LightType.Directional;light.color=new Color(.9f,.95f,1);light.intensity=1;light.shadows=LightShadows.None;light.cullingMask=(1<<29)|(1<<30);light.transform.rotation=Quaternion.Euler(40,-35,0);
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            finally{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);}
        }
        static void GalleryDisplay()
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
            try
            {
                if(scene.GetRootGameObjects().Any(g=>g.name=="Gallery display camera"))throw new InvalidOperationException("Display camera already exists");
                var camera=new GameObject("Gallery display camera").AddComponent<Camera>();SceneManager.MoveGameObjectToScene(camera.gameObject,scene);camera.cullingMask=0;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(14,20,26,255);camera.depth=-100;camera.nearClipPlane=.1f;camera.farClipPlane=10;
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            finally{if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
