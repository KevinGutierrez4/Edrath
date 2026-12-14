using System.Collections.Generic;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        private static readonly Color Gold = new Color(0.82f, 0.68f, 0.4f);
        private static readonly Color Ink = new Color(0.035f, 0.045f, 0.065f);

        private static void ConfigureFlow()
        {
            var original = SceneManager.GetActiveScene();
            ConfigureScene(PhaseOneScenes.Boot, scene =>
            {
                var services = FindNamed(scene, "Services");
                services.AddComponent<SceneLoader>();
                services.AddComponent<Bootstrap>();
                var canvas = CanvasRoot("LoadingCanvas", 100);
                canvas.AddComponent<CanvasGroup>();
                canvas.AddComponent<LoadingOverlay>();
                Panel(canvas.transform, "LoadingBackground", Vector2.zero, Vector2.one, Ink);
                Label(canvas.transform, "LoadingLabel", "Cargando…", new Vector2(0.3f,0.45f), new Vector2(0.7f,0.55f), 32, TextAnchor.MiddleCenter, Gold);
            });
            ConfigureScene(PhaseOneScenes.MainMenu, scene =>
            {
                var camera = new GameObject("MenuCamera", typeof(UnityEngine.Camera), typeof(AudioListener)).GetComponent<UnityEngine.Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;
                var canvas = CanvasRoot("MainMenuCanvas");
                Panel(canvas.transform,"Background",Vector2.zero,Vector2.one,Ink);
                Panel(canvas.transform,"Accent",new Vector2(0.12f,0.54f),new Vector2(0.36f,0.544f),Gold);
                Label(canvas.transform,"WorldName","EDRATH",new Vector2(0.12f,0.78f),new Vector2(0.7f,0.84f),24,TextAnchor.MiddleLeft,Gold);
                Label(canvas.transform,"GameTitle","EL ÚLTIMO\nMANDATO",new Vector2(0.12f,0.57f),new Vector2(0.82f,0.77f),70,TextAnchor.MiddleLeft,Color.white);
                var begin=Button(canvas.transform,"BeginButton","Comenzar",0.43f);
                var resume=Button(canvas.transform,"ContinueButton","Continuar",0.34f);
                var exit=Button(canvas.transform,"ExitButton","Salir",0.25f);
                var status=Label(canvas.transform,"Status","",new Vector2(0.12f,0.12f),new Vector2(0.8f,0.2f),22,TextAnchor.MiddleLeft,Gold);
                var view=canvas.AddComponent<MainMenuView>();
                Assign(view,"beginButton",begin); Assign(view,"continueButton",resume); Assign(view,"exitButton",exit); Assign(view,"status",status);
                CreateEventSystem();
            });
            ConfigureScene(PhaseOneScenes.PrototypeRoom, scene =>
            {
                var canvas=CanvasRoot("RestPointCanvas");
                Panel(canvas.transform,"RestPanel",new Vector2(0.035f,0.04f),new Vector2(0.43f,0.33f),new Color(Ink.r,Ink.g,Ink.b,0.96f));
                Label(canvas.transform,"RestTitle","Punto de descanso",new Vector2(0.055f,0.25f),new Vector2(0.41f,0.31f),30,TextAnchor.MiddleLeft,Gold);
                var rest=ButtonAt(canvas.transform,"RestButton","Descansar y guardar",new Vector2(0.055f,0.165f),new Vector2(0.41f,0.23f));
                var back=ButtonAt(canvas.transform,"BackButton","Volver al menú",new Vector2(0.055f,0.09f),new Vector2(0.41f,0.15f));
                var status=Label(canvas.transform,"RestStatus","",new Vector2(0.055f,0.045f),new Vector2(0.41f,0.085f),20,TextAnchor.MiddleLeft,Color.white);
                var view=canvas.AddComponent<PrototypeRoomView>();
                Assign(view,"backButton",back);Assign(view,"restButton",rest);Assign(view,"status",status);
                CreateEventSystem();
            });
            if(original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            var scenes=new List<EditorBuildSettingsScene>();
            foreach(string path in new[]{PhaseOneScenes.Boot,PhaseOneScenes.MainMenu,PhaseOneScenes.PrototypeRoom})
                scenes.Add(new EditorBuildSettingsScene(path,true));
            foreach(var existing in EditorBuildSettings.scenes)
                if(existing.path!=PhaseOneScenes.Boot && existing.path!=PhaseOneScenes.MainMenu && existing.path!=PhaseOneScenes.PrototypeRoom) scenes.Add(existing);
            EditorBuildSettings.scenes=scenes.ToArray();
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(PhaseOneScenes.Boot);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureScene(string path, System.Action<Scene> configure)
        {
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try {SceneManager.SetActiveScene(scene);configure(scene);EditorSceneManager.SaveScene(scene);}
            finally {EditorSceneManager.CloseScene(scene,true);if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);}
        }

        private static void Assign(Component owner,string field,UnityEngine.Object value)
        {
            var data=new SerializedObject(owner);data.FindProperty(field).objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CanvasRoot(string name,int order=0)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
            var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            return obj;
        }

        private static RectTransform Rect(Transform parent,string name,Vector2 min,Vector2 max)
        {
            var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>();rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            return rect;
        }

        private static void Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {var rect=Rect(parent,name,min,max);var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=false;}

        private static UnityEngine.UI.Text Label(Transform parent,string name,string content,Vector2 min,Vector2 max,int size,TextAnchor alignment,Color color)
        {
            var rect=Rect(parent,name,min,max);var text=rect.gameObject.AddComponent<UnityEngine.UI.Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text=content;text.fontSize=size;text.color=color;
            text.alignment=alignment;text.raycastTarget=false;text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }

        private static UnityEngine.UI.Button Button(Transform parent,string name,string text,float y)
            => ButtonAt(parent,name,text,new Vector2(0.12f,y),new Vector2(0.39f,y+0.065f));

        private static UnityEngine.UI.Button ButtonAt(Transform parent,string name,string text,Vector2 min,Vector2 max)
        {
            var rect=Rect(parent,name,min,max);var image=rect.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=Color.white;
            var button=rect.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=new Color(0.13f,0.15f,0.2f);colors.highlightedColor=new Color(0.34f,0.27f,0.15f);
            colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(0.44f,0.33f,0.19f);colors.disabledColor=new Color(0.08f,0.09f,0.12f);button.colors=colors;
            Label(rect,"Label",text,new Vector2(0.05f,0),new Vector2(0.95f,1),25,TextAnchor.MiddleLeft,new Color(0.94f,0.93f,0.89f));
            return button;
        }

        private static void CreateEventSystem()
        {
            var obj=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var module=obj.GetComponent<InputSystemUIInputModule>();
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);module.actionsAsset=asset;
            module.point=UiReference(asset,"Point");module.leftClick=UiReference(asset,"Click");
            module.rightClick=UiReference(asset,"RightClick");module.middleClick=UiReference(asset,"MiddleClick");
            module.move=UiReference(asset,"Navigate");module.submit=UiReference(asset,"Submit");
            module.cancel=UiReference(asset,"Cancel");module.scrollWheel=UiReference(asset,"ScrollWheel");
            module.deselectOnBackgroundClick=false;
        }

        private static InputActionReference UiReference(InputActionAsset asset,string action)
        {
            const string directory="Assets/Game/Data/Input";
            if(!AssetDatabase.IsValidFolder(directory))AssetDatabase.CreateFolder("Assets/Game/Data","Input");
            string path=directory+"/UI_"+action+".asset";
            var reference=AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
            if(reference==null){reference=InputActionReference.Create(asset.FindAction("UI/"+action,true));AssetDatabase.CreateAsset(reference,path);}
            return reference;
        }
    }
}
