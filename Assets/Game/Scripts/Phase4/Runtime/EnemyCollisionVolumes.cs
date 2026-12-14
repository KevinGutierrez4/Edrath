using Edrath.Character;using UnityEngine;
namespace Edrath.Enemies
{
    public readonly struct EnemyVolumeShape
    {
        public readonly float BodyRadius,BodyHeight,HurtRadius,HurtHeight,Hover;
        public EnemyVolumeShape(float r,float h,float hr,float hh,float hover){BodyRadius=r;BodyHeight=Mathf.Max(h,2*r);HurtRadius=hr;HurtHeight=Mathf.Max(hh,2*hr);Hover=hover;}
    }
    public static class EnemyCollisionVolumes
    {
        // Authored body cores, excluding antlers, weapons, spread wings and attack
        // extensions. A sprite's maximum bounding rectangle is not a physical body.
        public static EnemyVolumeShape Shape(EnemyDefinition d)
        {
            float r=d.Radius,h=d.Height,hr=r,hh=h;
            switch(d.Id){
                case "veldrath:lobo-corrupto":r=.46f;h=1.5f;hr=.70f;hh=1.85f;break;
                case "veldrath:guardian-corteza":h=2.12f;hr=.82f;hh=2.35f;break;
                case "veldrath:acechador-raices":hr=.64f;hh=1.28f;break;
                case "veldrath:druida-marchito":hr=.55f;hh=1.95f;break;
                case "veldrath:bestia-savia":hr=.86f;hh=1.85f;break;
                case "veldrath:vigia-corteza":hr=1.02f;hh=2.85f;break;
                case "veldrath:viuda-musgosa":hr=1.16f;hh=2.35f;break;
                case "veldrath:sepulturero-micelar":hr=1.03f;hh=2.72f;break;
                case "veldrath:ciervo-mil-raices":r=.65f;h=1.9f;hr=.86f;hh=2.15f;break;
                default:
                    if(!d.PrototypeOnly&&(d.Id.StartsWith("nivoria:")||d.Id.StartsWith("xalkora:"))){hr=Mathf.Max(r,Mathf.Min(h*.23f,r*1.45f));hh=h*.94f;}
                    break;
            }
            if(d.Id=="nivoria:lobo-escarcha"){r=.43f;hr=.60f;hh=1.65f;}
            if(d.Id=="nivoria:coloso-permafrost"){r=.9f;hr=1.12f;hh=3.95f;}
            if(d.Id=="xalkora:quimera-jungla"){hr=.92f;hh=2.15f;}
            return new EnemyVolumeShape(r,h,hr,hh,d.HoverHeight);
        }
        public static void Configure(EnemyActor actor,EnemyDefinition data)
        {
            var s=Shape(data);var body=actor.GetComponent<CapsuleCollider>();
            if(body==null)body=actor.gameObject.AddComponent<CapsuleCollider>();
            body.radius=s.BodyRadius;body.height=s.BodyHeight;body.center=Vector3.up*s.BodyHeight*.5f;body.isTrigger=false;
            if(actor.GetComponent<CombatBodyVolume>()==null)actor.gameObject.AddComponent<CombatBodyVolume>();
            var root=new GameObject("CombatHurtbox");root.transform.SetParent(actor.transform,false);
            root.AddComponent<CombatHurtboxVolume>();var hurt=root.AddComponent<CapsuleCollider>();hurt.radius=s.HurtRadius;hurt.height=s.HurtHeight;hurt.center=Vector3.up*(s.HurtHeight*.5f);hurt.isTrigger=true;
        }
    }
}
