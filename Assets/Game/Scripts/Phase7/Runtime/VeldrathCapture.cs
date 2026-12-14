using System;
using System.IO;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Off-screen game-camera evidence, explicitly distinct from native window screenshots.
    public static class VeldrathCapture
    {
        public static System.Collections.IEnumerator WaitForCaptureFrame()
        {if(Application.isBatchMode)yield return null;else yield return new WaitForEndOfFrame();}
        // Batch mode has no presented window/end-of-frame. These frames are camera evidence, never window evidence.
        public static Texture2D CaptureWindowOrCamera()
        {
            if(!Application.isBatchMode)return ScreenCapture.CaptureScreenshotAsTexture();
            var camera=Camera.main;if(camera==null)throw new InvalidOperationException("Production camera required for batch evidence.");
            var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            try
            {
                camera.targetTexture=target;foreach(var grass in UnityEngine.Object.FindObjectsByType<VeldrathGrassBatch>())if(grass.isActiveAndEnabled)grass.Submit(camera);camera.Render();RenderTexture.active=target;
                var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,1280,720),0,0);frame.Apply();return frame;
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);}
        }
        public static void RenderInteger(Camera camera,string path,int width,int height)
        {
            if(File.Exists(path))throw new IOException("Preserve previous capture");var layout=Edrath.ArtTests.IntegerPixelPresentation.CalculateLayout(width,height);var previous=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;var target=RenderTexture.GetTemporary(layout.Width,layout.Height,24,RenderTextureFormat.ARGB32);Texture2D logical=null,presented=null;
            try
            {
                camera.targetTexture=target;camera.aspect=layout.Width/(float)layout.Height;foreach(var grass in UnityEngine.Object.FindObjectsByType<VeldrathGrassBatch>())grass.Submit(camera);camera.Render();RenderTexture.active=target;logical=new Texture2D(layout.Width,layout.Height,TextureFormat.RGB24,false);logical.ReadPixels(new Rect(0,0,layout.Width,layout.Height),0,0);logical.Apply();var source=logical.GetPixels32();var pixels=new Color32[width*height];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(0,0,0,255);for(int y=0;y<layout.Viewport.height;y++)for(int x=0;x<layout.Viewport.width;x++)pixels[(y+layout.Viewport.y)*width+x+layout.Viewport.x]=source[(y/layout.Scale)*layout.Width+x/layout.Scale];presented=new Texture2D(width,height,TextureFormat.RGB24,false);presented.SetPixels32(pixels);presented.Apply();File.WriteAllBytes(path,presented.EncodeToPNG());
            }
            finally{camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(logical!=null)UnityEngine.Object.Destroy(logical);if(presented!=null)UnityEngine.Object.Destroy(presented);}
        }
        public static void Render(Camera camera,string path,int width=1280,int height=720)
        {
            if(camera==null||File.Exists(path))throw new InvalidOperationException("Camera and fresh capture path required");
            Directory.CreateDirectory(Path.GetDirectoryName(path));var previous=camera.targetTexture;var active=RenderTexture.active;var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);Texture2D frame=null;
            try{camera.targetTexture=target;foreach(var grass in UnityEngine.Object.FindObjectsByType<VeldrathGrassBatch>())if(grass.isActiveAndEnabled)grass.Submit(camera);camera.Render();RenderTexture.active=target;frame=new Texture2D(width,height,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply();File.WriteAllBytes(path,frame.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);if(frame!=null){if(Application.isPlaying)UnityEngine.Object.Destroy(frame);else UnityEngine.Object.DestroyImmediate(frame);}}
        }
    }
}
