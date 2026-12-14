using UnityEngine;

namespace Edrath.CartoonFXGallery
{
    public static class GalleryVisualAdaptation
    {
        static Color Tone(Color source, Color tint, float opacity)
        {
            float value=Mathf.Clamp(Mathf.Max(source.r,Mathf.Max(source.g,source.b)),0.35f,1f);
            return new Color(tint.r*value,tint.g*value,tint.b*value,source.a*opacity);
        }
        static Gradient Map(Gradient g, Color tint, float opacity, bool alphaOnly=false)
        {
            var keys=g.colorKeys;
            for(int i=0;i<keys.Length;i++) keys[i].color=alphaOnly?Color.white:Tone(keys[i].color,tint,1);
            var alphas=g.alphaKeys;
            for(int i=0;i<alphas.Length;i++) alphas[i].alpha*=opacity;
            var result=new Gradient(); result.SetKeys(keys,alphas);result.mode=g.mode;return result;
        }
        public static void Tint(GameObject root, Color tint, float opacity)
        {
            foreach(var p in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=p.main; var c=main.startColor;
                switch(c.mode)
                {
                    case ParticleSystemGradientMode.Color: c=new ParticleSystem.MinMaxGradient(Tone(c.color,tint,opacity));break;
                    case ParticleSystemGradientMode.TwoColors: c=new ParticleSystem.MinMaxGradient(Tone(c.colorMin,tint,opacity),Tone(c.colorMax,tint,opacity));break;
                    case ParticleSystemGradientMode.TwoGradients: c=new ParticleSystem.MinMaxGradient(Map(c.gradientMin,tint,opacity),Map(c.gradientMax,tint,opacity));break;
                    default: c=new ParticleSystem.MinMaxGradient(Map(c.gradient,tint,opacity));break;
                }
                main.startColor=c;
                var over=p.colorOverLifetime;
                if(over.enabled)
                {
                    var oc=over.color;
                    switch(oc.mode)
                    {
                        case ParticleSystemGradientMode.Color: oc=new ParticleSystem.MinMaxGradient(new Color(1,1,1,oc.color.a));break;
                        case ParticleSystemGradientMode.TwoColors: oc=new ParticleSystem.MinMaxGradient(new Color(1,1,1,oc.colorMin.a),new Color(1,1,1,oc.colorMax.a));break;
                        case ParticleSystemGradientMode.TwoGradients: oc=new ParticleSystem.MinMaxGradient(Map(oc.gradientMin,tint,1,true),Map(oc.gradientMax,tint,1,true));break;
                        default: oc=new ParticleSystem.MinMaxGradient(Map(oc.gradient,tint,1,true));break;
                    }
                    over.color=oc;
                }
            }
        }
        public static void Limit(GameObject root,float duration)
        {
            foreach(var p in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main=p.main;main.maxParticles=Mathf.Min(main.maxParticles,40);main.useUnscaledTime=false;main.stopAction=ParticleSystemStopAction.None;
                main.startLifetime=Cap(main.startLifetime,Mathf.Max(0.12f,duration*0.9f));
                var emission=p.emission;emission.rateOverTimeMultiplier*=0.5f;
                var bursts=new ParticleSystem.Burst[emission.burstCount];emission.GetBursts(bursts);
                for(int i=0;i<bursts.Length;i++){var burst=bursts[i];burst.count=Cap(burst.count,12);bursts[i]=burst;}
                emission.SetBursts(bursts);
            }
        }
        static ParticleSystem.MinMaxCurve Cap(ParticleSystem.MinMaxCurve curve,float maximum)
        {
            if(curve.mode==ParticleSystemCurveMode.Constant)return new ParticleSystem.MinMaxCurve(Mathf.Min(curve.constant,maximum));
            if(curve.mode==ParticleSystemCurveMode.TwoConstants)return new ParticleSystem.MinMaxCurve(Mathf.Min(curve.constantMin,maximum),Mathf.Min(curve.constantMax,maximum));
            curve.curveMultiplier=Mathf.Min(curve.curveMultiplier,maximum);return curve;
        }
    }
}
