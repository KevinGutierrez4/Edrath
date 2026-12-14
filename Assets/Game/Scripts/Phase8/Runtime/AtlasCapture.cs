using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace Edrath.Atlas
{
    // Opt-in evidence capture. Renders the actual responsive uGUI + relief at a requested size;
    // separate from native-window screenshots and never claims the desktop changed resolution.
    public static class AtlasCapture
    {
        public static IEnumerator Render(AtlasPanel panel,string path,int width,int height,Action verifyFrame=null)
        {
            if(!panel.Opened)throw new InvalidOperationException("Open atlas required");
            var canvas=panel.Canvas;var scaler=canvas.GetComponent<CanvasScaler>();var mode=canvas.renderMode;var camera=canvas.worldCamera;float plane=canvas.planeDistance,scale=scaler.scaleFactor;var scaleMode=scaler.uiScaleMode;
            var transforms=canvas.GetComponentsInChildren<Transform>(true);var layers=new int[transforms.Length];for(int i=0;i<transforms.Length;i++){layers[i]=transforms[i].gameObject.layer;transforms[i].gameObject.layer=30;}
            var go=new GameObject("AtlasEvidenceUICamera");var view=go.AddComponent<Camera>();view.transform.position=new Vector3(0,0,-10000);view.orthographic=true;view.orthographicSize=height*.5f;view.nearClipPlane=.1f;view.farClipPlane=20;view.cullingMask=1<<30;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.black;view.enabled=false;view.allowHDR=false;view.allowMSAA=false;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);target.Create();view.targetTexture=target;
            try{
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view;canvas.planeDistance=10;scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=Mathf.Min(width/1100f,height/780f);UnityEngine.Canvas.ForceUpdateCanvases();panel.SetCaptureDimensions(width,height);yield return null;yield return null;UnityEngine.Canvas.ForceUpdateCanvases();panel.Rig.Draw();view.Render();verifyFrame?.Invoke();
                var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(width,height,TextureFormat.RGB24,false);try{texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,texture.EncodeToPNG());}finally{RenderTexture.active=previous;UnityEngine.Object.Destroy(texture);}
            }finally{
                canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=plane;scaler.uiScaleMode=scaleMode;scaler.scaleFactor=scale;for(int i=0;i<transforms.Length;i++)if(transforms[i]!=null)transforms[i].gameObject.layer=layers[i];panel.SetCaptureDimensions(0,0);view.targetTexture=null;target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(go);
            }
        }
    }
}
