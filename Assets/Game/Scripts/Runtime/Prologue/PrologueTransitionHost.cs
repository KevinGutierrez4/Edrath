using System.Collections;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Prologue
{
    // Short-lived presentation service survives source deactivation by SceneLoader.
    // No actor, saves or campaign services are carried into DontDestroyOnLoad.
    [DefaultExecutionOrder(1000)]
    public sealed class PrologueTransitionHost : MonoBehaviour
    {
        public static bool InProgress { get; private set; }
        public static string LastError { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { InProgress = false; LastError = null; }
        CanvasGroup fade;
        Camera loadingCamera;
        public float Opacity => fade != null ? fade.alpha : 0;
        public static void BeginCampaign(Scene source,PrologueSaveState explored)
        {
            if(InProgress)return;InProgress=true;LastError=null;
            var host=new GameObject("Prólogo · Camino hacia Veldrath").AddComponent<PrologueTransitionHost>();DontDestroyOnLoad(host.gameObject);host.StartCoroutine(host.CrossCampaign(source,explored));
        }
        IEnumerator CrossCampaign(Scene source,PrologueSaveState explored)
        {
            BuildCurtain();fade.alpha=1;
            foreach(var view in FindObjectsByType<PrologueDialogueView>())view.BlackOpacity=0;
            var vista=Resources.Load<Texture2D>("UICinematic/VeldrathRuin_v001");
            if(vista!=null)
            {
                var image=new GameObject("Camino a Veldrath",typeof(RectTransform),typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
                var rt=image.rectTransform;rt.SetParent(fade.transform,false);
                rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
                image.texture=vista;image.color=new Color(.66f,.6f,.72f,1);
                var aspect=image.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                aspect.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
                aspect.aspectRatio=(float)vista.width/vista.height;
                var caption=Edrath.UI.PrototypeUiFactory.Label(fade.transform,"Destino","Camino a Veldrath…",25);
                caption.alignment=TextAnchor.LowerCenter;
                caption.rectTransform.offsetMin=new Vector2(0,48);
                yield return null;yield return null;
            }
            var boot=Edrath.SceneFlow.Bootstrap.Instance??Edrath.SceneFlow.Bootstrap.PreviewFromPrologue(source);
            if(boot.Scenes.CurrentContentPath!=source.path&&!boot.Scenes.TryAdoptPrologue(source)){LastError="Cannot adopt the prologue for campaign handoff.";Finish();yield break;}
            if(!boot.CompletePrologue(explored)){LastError=boot.LastCampaignError??"Campaign handoff rejected.";Finish();yield break;}
            while(boot.Scenes.IsLoading)yield return null;
            if(!boot.IsWorldCampaign){LastError=boot.Scenes.LastError??"Campaign did not become ready.";Finish();yield break;}
            IPrologueCampaignCheckpoint checkpoint=null;float timeout=Time.realtimeSinceStartup+90;
            while(Time.realtimeSinceStartup<timeout)
            {
                foreach(var item in FindObjectsByType<MonoBehaviour>())if(item is IPrologueCampaignCheckpoint candidate&&candidate.IsCampaign&&candidate.Ready){checkpoint=candidate;break;}
                if(checkpoint!=null)break;yield return null;
            }
            if(checkpoint==null){LastError="Campaign checkpoint was not ready.";Finish();yield break;}
            yield return null;yield return null;
            IPrologueArrivalPresentation arrival=null;
            foreach(var item in FindObjectsByType<MonoBehaviour>())if(item is IPrologueArrivalPresentation candidate){arrival=candidate;break;}
            if(arrival!=null)
            {
                float readyBy=Time.realtimeSinceStartup+30;
                while(!arrival.Ready&&Time.realtimeSinceStartup<readyBy)yield return null;
                if(!arrival.Ready||!arrival.Prepare()){LastError="City arrival presentation was not ready.";Finish();yield break;}
                yield return FadeTo(0);
                fade.blocksRaycasts=false;
                fade.gameObject.SetActive(false);
                if(loadingCamera!=null)loadingCamera.gameObject.SetActive(false);
                if(loadingCamera!=null)loadingCamera.enabled=false;
                yield return null;
                yield return arrival.PlayArrival();
                if(!arrival.Completed){Finish();yield break;}
            }
            try{var snapshot=checkpoint.CapturePrologueArrival();arrival?.StampArrival(snapshot);boot.CampaignSaves.Save(snapshot);}
            catch(System.Exception error){LastError=error.Message;}
            yield return FadeTo(0);Finish();
        }
        public static void Begin(Scene source)
        {
            if (InProgress) return;
            InProgress = true; LastError = null;
            var host = new GameObject("Prólogo · Fundido hacia las ruinas").AddComponent<PrologueTransitionHost>();
            DontDestroyOnLoad(host.gameObject);
            host.StartCoroutine(host.Cross(source));
        }
        void BuildCurtain()
        {
            var root = new GameObject("Fundido", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32000;
            fade = root.GetComponent<CanvasGroup>(); fade.alpha = 0; fade.blocksRaycasts = true;
            root.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var rect = new GameObject("Negro", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
            rect.SetParent(root.transform, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.GetComponent<UnityEngine.UI.Image>().color = Color.black;
            loadingCamera = new GameObject("Cámara negra durante carga").AddComponent<Camera>();
            loadingCamera.transform.SetParent(transform, false); loadingCamera.cullingMask = 0; loadingCamera.clearFlags = CameraClearFlags.SolidColor;
            loadingCamera.backgroundColor = Color.black; loadingCamera.depth = -100; loadingCamera.enabled = false;
        }
        void LateUpdate()
        {
            if (loadingCamera == null) return;
            if(fade==null||!fade.gameObject.activeInHierarchy){loadingCamera.enabled=false;return;}
            bool world = false;
            foreach (var camera in Camera.allCameras) if (camera != loadingCamera && camera.isActiveAndEnabled && camera.targetTexture == null) { world = true; break; }
            loadingCamera.enabled = !world;
        }
        IEnumerator FadeTo(float target)
        {
            while (!Mathf.Approximately(fade.alpha, target))
            {
                fade.alpha = Mathf.MoveTowards(fade.alpha, target, Time.unscaledDeltaTime / .8f);
                yield return null;
            }
        }
        IEnumerator Cross(Scene source)
        {
            BuildCurtain();
            var loader = Bootstrap.Instance != null ? Bootstrap.Instance.Scenes : null;
            if (loader == null) { loader = gameObject.AddComponent<SceneLoader>(); loader.Initialize(new GameState()); }
            if (loader.CurrentContentPath != source.path && !loader.TryAdoptPrologue(source))
            { LastError = "The current loader cannot adopt the prologue source."; Finish(); yield break; }
            yield return FadeTo(1);
            if (!loader.TryLoad(PrologueScenes.Ruins))
            { LastError = loader.LastError ?? "Ruins loading was rejected."; yield return FadeTo(0); Finish(); yield break; }
            while (loader.IsLoading) yield return null;
            if (loader.CurrentContentPath != PrologueScenes.Ruins)
            { LastError = loader.LastError ?? "Ruins did not become current content."; yield return FadeTo(0); Finish(); yield break; }
            PrologueExplorationBinding binding = null;
            float timeout = Time.realtimeSinceStartup + 30;
            while (Time.realtimeSinceStartup < timeout)
            {
                binding = FindAnyObjectByType<PrologueExplorationBinding>();
                if (binding != null && binding.Ready) break;
                yield return null;
            }
            if (binding == null || !binding.Ready) LastError = "Ruins exploration binding did not become ready.";
            yield return FadeTo(0);
            if (binding != null && binding.Ready)
            {
                binding.Player.ResetIntent(); binding.Input.DiscardPendingGameplay();
                binding.Input.SetGameplayBlocked(false); binding.Player.InputSuspended = false;
            }
            Finish();
        }
        void Finish()
        {
            if (LastError != null) Debug.LogError("Prologue entry: " + LastError);
            InProgress = false; Destroy(gameObject);
        }
        void OnDestroy() { InProgress = false; }
    }
}
