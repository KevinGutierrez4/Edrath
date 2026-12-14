using System;
using UnityEngine;
namespace Edrath.UI
{
    [Serializable] public sealed class CinematicRegion
    {
        public string Id,Title,Subtitle,NormalResource,RuinResource;
        public Color Atmosphere=Color.gray;
        public Vector4 WaterBounds;
        public float VisionAt=12;
    }
    public sealed class CinematicMenuLibrary : ScriptableObject
    {
        public CinematicRegion[] Regions=Array.Empty<CinematicRegion>();
        public float SecondsPerRegion=28,TransitionSeconds=1.4f;
        public void Validate()
        {
            if(Regions==null||Regions.Length!=4||SecondsPerRegion<20||TransitionSeconds<.5f)throw new InvalidOperationException("Four authored regional pairs and a readable duration are required");
            foreach(var r in Regions)if(r==null||string.IsNullOrEmpty(r.NormalResource)||string.IsNullOrEmpty(r.RuinResource)||r.NormalResource==r.RuinResource||r.VisionAt<4||r.VisionAt>SecondsPerRegion-4)throw new InvalidOperationException("Invalid registered normal/ruined pair");
        }
    }
    public readonly struct CinematicFrame
    {
        public readonly int Region;public readonly float LocalTime,Vision,Curtain,Zoom,Caption;public readonly Vector2 Pan;
        public CinematicFrame(int region,float local,float vision,float curtain,float zoom,Vector2 pan,float caption){Region=region;LocalTime=local;Vision=vision;Curtain=curtain;Zoom=zoom;Pan=pan;Caption=caption;}
    }
    public static class CinematicTimeline
    {
        public static CinematicFrame Sample(CinematicMenuLibrary library,double seconds,bool reduced,int visionMode)
        {
            double elapsed=Math.Max(0,seconds),span=library.SecondsPerRegion;long shot=(long)Math.Floor(elapsed/span);int index=(int)(shot%library.Regions.Length);float local=(float)(elapsed-shot*span),t=local/(float)span;
            float rise=visionMode==1?.42f:.22f,fall=visionMode==1?.58f:.42f;
            float onset=library.Regions[index].VisionAt+(float)Math.Sin((shot/library.Regions.Length)*1.79+index*.3)*.45f;
            float v=visionMode==0?0:Mathf.SmoothStep(0,1,Mathf.Clamp01((local-onset)/rise))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((local-onset-rise-1)/fall)));
            float curtain=Mathf.Max(1-Mathf.SmoothStep(0,1,local/library.TransitionSeconds),Mathf.SmoothStep(0,1,(local-((float)span-library.TransitionSeconds))/library.TransitionSeconds));
            // The camera path has no dependency on Vision. Both physical states use
            // this one pose, including the one-second full-vision plateau.
            var pan=reduced?Vector2.zero:new Vector2(Mathf.Lerp(-.012f,.012f,t)*(index%2==0?1:-1),Mathf.Sin(t*Mathf.PI)*.006f);
            float zoom=reduced?1.04f:1.045f+.028f*Mathf.SmoothStep(0,1,t);
            float caption=Mathf.SmoothStep(0,1,(local-1.1f)/1.2f)*(1-Mathf.SmoothStep(0,1,(local-(float)span+4)/1.4f));
            return new CinematicFrame(index,local,v,Mathf.Clamp01(curtain),zoom,pan,caption);
        }
        public static float Depth(Vector2 uv,int region)
        {
            float ground=Mathf.Pow(1-Mathf.Clamp01(uv.y/.66f),1.5f);
            float edge=Mathf.Clamp01((Mathf.Abs(uv.x-.5f)-.30f)/.20f);
            float canopy=Mathf.Clamp01((uv.y-.72f)/.28f)*edge;
            return Mathf.Clamp01(Mathf.Max(ground,Mathf.Max(edge*.85f,canopy)));
        }
    }
    public static class CinematicPreferences
    {
        public static string Key="Edrath.UI.CinematicVisions";
        public static int VisionMode {get=>Mathf.Clamp(PlayerPrefs.GetInt(Key,2),0,2);set{PlayerPrefs.SetInt(Key,Mathf.Clamp(value,0,2));PlayerPrefs.Save();}}
    }
}
