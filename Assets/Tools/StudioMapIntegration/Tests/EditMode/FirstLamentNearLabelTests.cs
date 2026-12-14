using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentNearLabelTests
    {
        [TestCase(1280,960)][TestCase(1920,1080)][TestCase(2560,1080)][TestCase(900,1600)]
        public void ExitSentenceFitsWhenApproachedAndRejectsTheCroppedForeground(int width,int height)
        {
            var cameraObject=new GameObject("Transient exit-label lens");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;
            var textObject=new GameObject("Transient original exit wording");var text=textObject.AddComponent<TextMesh>();var target=RenderTexture.GetTemporary(128,128,24);var active=RenderTexture.active;
            try
            {
                float aspect=width/(float)height;camera.aspect=aspect;camera.nearClipPlane=.1f;camera.farClipPlane=100;
                camera.fieldOfView=2*Mathf.Atan(Mathf.Tan(55*Mathf.Deg2Rad/2)*Mathf.Max(1,(16f/9)/aspect))*Mathf.Rad2Deg;
                camera.transform.SetPositionAndRotation(new Vector3(.35f,2.815f,7.73783f),Quaternion.Euler(17,180,0));camera.targetTexture=target;
                text.text="Salida a Veldrath";text.fontSize=40;text.anchor=TextAnchor.MiddleCenter;text.characterSize=FirstLamentFinish.NearbyLabelSize;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.GetComponent<Renderer>().sharedMaterial=text.font.material;
                text.transform.position=new Vector3(0,FirstLamentFinish.ReturnLabelHeight,0);text.transform.rotation=Quaternion.LookRotation(text.transform.position-camera.transform.position);camera.Render();
                var renderer=text.GetComponent<Renderer>();Assert.That(renderer.bounds.size.x,Is.GreaterThan(.1f));
                Assert.That(FirstLamentFinish.NearbyLabelFits(camera,renderer.bounds,new Vector3(0,.04f,2),7),Is.True,"Real glyph bounds must fit the existing safe frame at "+width+"x"+height);
                camera.transform.SetPositionAndRotation(new Vector3(.35f,2.815f,.26217f),Quaternion.Euler(17,0,0));text.transform.rotation=Quaternion.LookRotation(text.transform.position-camera.transform.position);camera.Render();
                Assert.That(FirstLamentFinish.NearbyLabelFits(camera,renderer.bounds,new Vector3(0,.04f,6),7),Is.False,"The near-camera cropped sentence must be rejected");
            }
            finally{camera.targetTexture=null;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(textObject);Object.DestroyImmediate(cameraObject);}
        }
        [Test]public void NativeFrameWitnessRejectsBlackAndUniformImagesAndAcceptsVisibleContrast()
        {
            var frame=new Texture2D(16,16,TextureFormat.RGB24,false);
            try
            {
                var pixels=new Color32[256];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(0,0,0,255);frame.SetPixels32(pixels);frame.Apply();Assert.That(FirstLamentFinishAcceptance.HasPresentedContent(frame),Is.False);
                for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(90,90,90,255);frame.SetPixels32(pixels);frame.Apply();Assert.That(FirstLamentFinishAcceptance.HasPresentedContent(frame),Is.False);
                for(int i=0;i<pixels.Length;i+=2)pixels[i]=new Color32(220,170,80,255);frame.SetPixels32(pixels);frame.Apply();Assert.That(FirstLamentFinishAcceptance.HasPresentedContent(frame),Is.True);
            }
            finally{Object.DestroyImmediate(frame);}
        }
    }
}
