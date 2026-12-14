#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.CartoonFXGallery.Tests
{
    public sealed class GalleryJourneyTests
    {
        Scene scene;
        CartoonFXGalleryController gallery;
        [UnitySetUp] public IEnumerator Setup()
        {
            scene=EditorSceneManager.LoadSceneInPlayMode("Assets/CartoonFXGallery/Scenes/CartoonFXSelectionGallery.unity",new LoadSceneParameters(LoadSceneMode.Additive));
            for(int i=0;i<120;i++){gallery=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CartoonFXGalleryController>()).FirstOrDefault();if(gallery!=null&&gallery.Original!=null)break;yield return null;}
            Assert.NotNull(gallery);Assert.NotNull(gallery.Original);gallery.Loop=false;
        }
        [UnityTearDown] public IEnumerator TearDown(){if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);}
        [UnityTest] public IEnumerator InterfaceAndSelectionWorkWithoutGameOrFocus()
        {
            var canvas=gallery.GetComponentInChildren<Canvas>();Assert.AreEqual(RenderMode.ScreenSpaceOverlay,canvas.renderMode);Assert.NotNull(EventSystem.current);Assert.NotNull(EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().actionsAsset);
            Assert.IsTrue(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>()).Any(c=>c.enabled&&c.targetTexture==null&&c.cullingMask==0),"Gallery must render to the display when opened alone, without a gameplay camera.");
            var buttons=canvas.GetComponentsInChildren<UnityEngine.UI.Button>();Assert.Greater(buttons.Length,25);
            var current=gallery.SelectedIndex;buttons.Single(b=>b.name=="Siguiente").onClick.Invoke();Assert.AreNotEqual(current,gallery.SelectedIndex);
            var scale=canvas.GetComponentsInChildren<UnityEngine.UI.Slider>().Single(s=>s.name=="Escala de adaptación");scale.value=1.3f;Assert.AreEqual(1.3f,gallery.Scale,.001f);
            Assert.IsFalse(scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).Any(b=>b!=null&&(b.GetType().Name=="EnemyBrain"||b.GetType().Name=="ArenaDirector")));
            yield return null;
        }
        [UnityTest] public IEnumerator PauseResumeAndRestartFreezeBothPreviews()
        {
            yield return null;gallery.SetPaused(true);float a=gallery.Original.Time,b=gallery.Adapted.Time;int count=gallery.Adapted.ParticleCount;
            yield return new WaitForSecondsRealtime(.2f);Assert.AreEqual(a,gallery.Original.Time);Assert.AreEqual(b,gallery.Adapted.Time);Assert.AreEqual(count,gallery.Adapted.ParticleCount);
            gallery.SetPaused(false);yield return null;yield return null;Assert.Greater(gallery.Original.Time,a);
            gallery.SetPaused(true);gallery.Restart();Assert.AreEqual(0,gallery.Original.Time);Assert.AreEqual(0,gallery.Adapted.Time);
        }
        [UnityTest] public IEnumerator EveryCandidateActuallyEmitsAndInstancesAreReclaimed()
        {
            gallery.SetPaused(true);
            for(int i=0;i<gallery.catalogue.entries.Length;i++)
            {
                if(!gallery.catalogue.entries[i].selected)continue;gallery.Select(i);int peak=0;
                foreach(float t in new[]{.08f,.2f,.45f,.85f,1.4f,2.4f}){gallery.Adapted.Seek(t,gallery.Duration);peak=Mathf.Max(peak,gallery.Adapted.ParticleCount);}
                Assert.Greater(peak,0,gallery.Current.title);yield return null;Assert.AreEqual(2,gallery.previews.childCount);
            }
        }
        [UnityTest] public IEnumerator InterfaceCanBeCapturedOffscreenWithoutActivatingEditor()
        {
            gallery.Select(System.Array.FindIndex(gallery.catalogue.entries,e=>e.title.Contains("sello arcano")));gallery.SetPaused(true);gallery.Original.Seek(.2f,3);gallery.Adapted.Seek(.2f,gallery.Duration);
            foreach(var camera in new[]{gallery.previewCamera,gallery.adaptationCamera})RenderPipeline.SubmitRenderRequest(camera,new RenderPipeline.StandardRequest{destination=camera.targetTexture});
            var canvas=gallery.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();var mode=scaler.uiScaleMode;var scale=scaler.scaleFactor;
            var capture=new GameObject("Offscreen UI capture").AddComponent<Camera>();capture.enabled=false;capture.cullingMask=1<<31;capture.clearFlags=CameraClearFlags.SolidColor;capture.backgroundColor=Color.black;capture.nearClipPlane=.01f;capture.farClipPlane=10;
            var rt=new RenderTexture(1920,1080,24);rt.Create();capture.targetTexture=rt;Texture2D texture=null;
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=capture;canvas.planeDistance=1;scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=1;yield return null;Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(capture,new RenderPipeline.StandardRequest{destination=rt});var previous=RenderTexture.active;RenderTexture.active=rt;texture=new Texture2D(1920,1080,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1920,1080),0,0);texture.Apply();RenderTexture.active=previous;
                string dir="Docs/Phase4/Evidence/CartoonFXArtisticAudit/UI";Directory.CreateDirectory(dir);File.WriteAllBytes(dir+"/Gallery-1920x1080.png",texture.EncodeToPNG());Assert.Greater(texture.GetPixels32().Count(p=>p.r>40||p.g>40||p.b>40),40000);
            }
            finally{canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;scaler.uiScaleMode=mode;scaler.scaleFactor=scale;capture.targetTexture=null;Object.Destroy(capture.gameObject);rt.Release();Object.Destroy(rt);if(texture!=null)Object.Destroy(texture);}
        }
        [UnityTest] public IEnumerator ArtisticFiltersKeepDiscardedAndTimeSelectionFreezes()
        {
            gallery.SetFilters("Todas","Todas","DESCARTAR");Assert.AreEqual(4,gallery.VisibleCount);Assert.AreEqual("DESCARTAR",gallery.Current.decision);
            gallery.SetFilters("Bastón","Todas","AJUSTAR");Assert.AreEqual(3,gallery.VisibleCount);
            gallery.Seek(.45f);Assert.IsTrue(gallery.Paused);Assert.AreEqual(.45f,gallery.Original.Time,.0001f);Assert.AreEqual(.45f,gallery.Adapted.Time,.0001f);
            yield return new WaitForSecondsRealtime(.1f);Assert.AreEqual(.45f,gallery.Adapted.Time,.0001f);
            gallery.SetFilters("Bastón","Bloqueos","CONSERVAR");Assert.AreEqual(0,gallery.VisibleCount);Assert.IsFalse(gallery.Original.Root.activeSelf);
            gallery.SetFilters("Todas","Todas","Todas");Assert.AreEqual(24,gallery.VisibleCount);Assert.IsTrue(gallery.Original.Root.activeSelf);yield return null;
        }
    }
}
#endif
