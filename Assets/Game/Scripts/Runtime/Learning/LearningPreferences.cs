using Edrath.CameraSystem;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Learning
{
    public static class LearningPreferences
    {
        static string Key=>EdrathOptionsSettings.KeyPrefix;
        public static float TextScale=>Mathf.Clamp(PlayerPrefs.GetFloat(Key+"TextScale",1),.85f,1.4f);
        public static bool SkipTutorials{get=>PlayerPrefs.GetInt(Key+"SkipTutorials",0)!=0;set{PlayerPrefs.SetInt(Key+"SkipTutorials",value?1:0);PlayerPrefs.Save();}}
        public static void SetTextScale(float value){PlayerPrefs.SetFloat(Key+"TextScale",Mathf.Clamp(value,.85f,1.4f));PlayerPrefs.Save();}
        public static void SaveCamera(ThirdPersonOrbitSettings p)
        {PlayerPrefs.SetFloat(Key+"CameraX",p.MouseSensitivity.x);PlayerPrefs.SetFloat(Key+"CameraY",p.MouseSensitivity.y);PlayerPrefs.SetFloat(Key+"CameraStickX",p.StickSpeed.x);PlayerPrefs.SetFloat(Key+"CameraStickY",p.StickSpeed.y);PlayerPrefs.SetInt(Key+"CameraInvert",p.InvertY?1:0);PlayerPrefs.Save();}
        public static void ApplyCamera(ThirdPersonOrbitSettings p)
        {
            p.MouseSensitivity=new Vector2(PlayerPrefs.GetFloat(Key+"CameraX",p.MouseSensitivity.x),PlayerPrefs.GetFloat(Key+"CameraY",p.MouseSensitivity.y));
            p.StickSpeed=new Vector2(PlayerPrefs.GetFloat(Key+"CameraStickX",p.StickSpeed.x),PlayerPrefs.GetFloat(Key+"CameraStickY",p.StickSpeed.y));
            p.InvertY=PlayerPrefs.GetInt(Key+"CameraInvert",p.InvertY?1:0)!=0;p.Validate();
        }
    }
    // Resizes the canvas reference, preserving each authored layout and font relationship.
    // A smaller reference yields larger text and controls; no per-label font rewrite or drift.
    [DisallowMultipleComponent]public sealed class AccessibleCanvasScale:MonoBehaviour
    {
        UnityEngine.UI.CanvasScaler scaler;Vector2 authored,lastApplied;float scale;
        void LateUpdate()
        {
            if(scaler==null){scaler=GetComponent<UnityEngine.UI.CanvasScaler>();if(scaler==null)return;authored=scaler.referenceResolution;lastApplied=authored;}
            if(scaler.uiScaleMode!=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize)return;
            if((scaler.referenceResolution-lastApplied).sqrMagnitude>.01f)authored=scaler.referenceResolution;
            scale=LearningPreferences.TextScale;lastApplied=authored/scale;bool changed=(scaler.referenceResolution-lastApplied).sqrMagnitude>.01f;scaler.referenceResolution=lastApplied;
            if(changed)Canvas.ForceUpdateCanvases();var canvasRect=(RectTransform)transform;
            foreach(Transform child in transform)if(child is RectTransform r&&r.anchorMin==Vector2.one*.5f&&r.anchorMax==r.anchorMin&&r.rect.width>200&&r.rect.height>200)
            {float fit=Mathf.Min(1,canvasRect.rect.width*.96f/r.rect.width,canvasRect.rect.height*.96f/r.rect.height);r.localScale=Vector3.one*fit;}
        }
    }
}
