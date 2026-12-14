using System.Linq;
using UnityEngine;

namespace Edrath.Tests
{
    // Batch mode has no presented GameView frame. Restore all Canvas properties after capture.
    internal static class UIOffscreenCapture
    {
        sealed class State {public Canvas Canvas;public RenderMode Mode;public Camera Camera;public float Distance;}
        public static Texture2D Render(int width,int height)
        {
            var states=Object.FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay)
                .Select(c=>new State{Canvas=c,Mode=c.renderMode,Camera=c.worldCamera,Distance=c.planeDistance}).ToArray();
            var go=new GameObject("UI batch capture only");var camera=go.AddComponent<Camera>();
            camera.transform.position=new Vector3(0,0,-10000);camera.orthographic=true;camera.orthographicSize=5;
            camera.nearClipPlane=.1f;camera.farClipPlane=20;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Edrath.UI.EdrathUiTheme.Ink;
            var target=new RenderTexture(width,height,24){antiAliasing=1};var previous=RenderTexture.active;
            try
            {
                target.Create();camera.targetTexture=target;
                foreach(var state in states){state.Canvas.renderMode=RenderMode.ScreenSpaceCamera;state.Canvas.worldCamera=camera;state.Canvas.planeDistance=1;}
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
                var image=new Texture2D(width,height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();return image;
            }
            finally
            {
                foreach(var state in states)if(state.Canvas!=null){state.Canvas.renderMode=state.Mode;state.Canvas.worldCamera=state.Camera;state.Canvas.planeDistance=state.Distance;}
                RenderTexture.active=previous;camera.targetTexture=null;target.Release();Object.Destroy(target);Object.Destroy(go);Canvas.ForceUpdateCanvases();
            }
        }
    }
}
