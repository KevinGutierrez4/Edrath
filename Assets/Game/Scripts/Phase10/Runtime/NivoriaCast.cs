using System;
using Edrath.Character;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Nivoria
{
    public static class NivoriaCast
    {
        static Sprite[] sprites;
        public static Sprite Frame(int row,int direction)
        {
            if(sprites==null){var texture=Resources.Load<Texture2D>("Nivoria/RegionalCast");if(texture==null)throw new InvalidOperationException("Regional cast atlas missing");var pixels=texture.GetPixels32();sprites=new Sprite[40];
                for(int r=0;r<5;r++)for(int d=0;d<8;d++){int x=Mathf.RoundToInt(d*texture.width/8f),right=Mathf.RoundToInt((d+1)*texture.width/8f),y=Mathf.RoundToInt((4-r)*texture.height/5f),top=Mathf.RoundToInt((5-r)*texture.height/5f),foot=0;
                    for(int line=y;line<top;line++){int n=0;for(int px=x;px<right;px++)if(pixels[line*texture.width+px].a>220)n++;if(n>8){foot=line-y;break;}}
                    sprites[r*8+d]=Sprite.Create(texture,new Rect(x,y,right-x,top-y),new Vector2(.5f,foot/(float)(top-y)),texture.height/5f/1.9f);sprites[r*8+d].name="RegionalCast_"+r+"_"+d;}}
            return sprites[row*8+(direction%8+8)%8];
        }
        public static EnemyDefinition Boss(int kind)
        {
            var p=NivoriaRegionalActors.Profile(false);p.name="NivoriaCanonicalBoss"+kind;p.Id=new[]{"","nivoria:astronoma-ciega","nivoria:gusano-abismo-blanco","nivoria:reina-invierno-hueco"}[kind];p.DisplayName=new[]{"","Astrónoma Ciega","Gusano del Abismo Blanco","Reina del Invierno Hueco"}[kind];p.Role=EnemyRole.Boss;p.PrototypeOnly=false;
            p.Experience=NivoriaFinishRules.BossExperience(kind);p.Vitals.MaximumHealth=kind==1?260:kind==2?300:380;p.Height=NivoriaFamilies.BossHeight(kind);p.Radius=kind==2?.85f:.5f;p.LeashRadius=15;p.ChaseSpeed=kind==2?2.5f:1.9f;p.PreferredDistance=kind==1?5:0;
            if(p.DirectionalArt!=null)UnityEngine.Object.Destroy(p.DirectionalArt);p.DirectionalArt=NivoriaFamilies.BossArt(kind);p.SightRange=14;p.KeepSightRange=18;p.SightAngle=150;p.KeepSightAngle=180;
            if(kind==1)p.Attacks=new[]{
                new EnemyAttackDefinition{Label="Reflejo astral",Delivery=EnemyDelivery.Projectile,ProjectileRelayHomeOffset=new Vector3(-6,1.4f,-3),Damage=18,Range=15,MinimumRange=2.8f,ProjectileRange=22,ProjectileSpeed=7,Windup=1.3f,ActiveSeconds=.3f,Recovery=1.8f,Cooldown=1.2f,Kind=DamageKind.Magic|DamageKind.Cold,Telegraph=new Color(.6f,.85f,1)},
                new EnemyAttackDefinition{Label="Constelación rota",MinimumPhase=2,Delivery=EnemyDelivery.Radial,Damage=20,Range=11,ProjectileCount=8,ProjectileSpeed=4,ProjectileRange=14,Windup=1.5f,ActiveSeconds=.3f,Recovery=2,Cooldown=2,Kind=DamageKind.Magic|DamageKind.Cold,Telegraph=new Color(.7f,.4f,1)}};
            else if(kind==2)p.Attacks=new[]{
                new EnemyAttackDefinition{Label="Emerger del permafrost",Damage=24,DefenseDamage=18,Range=3.1f,ArcDegrees=85,Windup=1.35f,ActiveSeconds=.3f,Recovery=1.8f,Cooldown=1.2f,Telegraph=new Color(.4f,.8f,1)},
                new EnemyAttackDefinition{Label="Fractura glacial",Delivery=EnemyDelivery.Radial,Damage=18,Range=12,ProjectileCount=6,ProjectileSpeed=4.5f,ProjectileRange=15,Windup=1.5f,ActiveSeconds=.3f,Recovery=2,Cooldown=2,Kind=DamageKind.Magic|DamageKind.Cold},
                new EnemyAttackDefinition{Label="Abismo blanco",MinimumPhase=2,Delivery=EnemyDelivery.Projectile,Damage=23,Range=14,MinimumRange=3.2f,ProjectileCount=3,ProjectileSpeed=6,ProjectileRange=18,Windup=1.4f,ActiveSeconds=.25f,Recovery=2.2f,Cooldown=2,Kind=DamageKind.Cold|DamageKind.Magic}};
            else p.Attacks=new[]{
                new EnemyAttackDefinition{Label="Cetro del invierno",Damage=22,DefenseDamage=18,Range=2.6f,ArcDegrees=90,Windup=1.1f,ActiveSeconds=.25f,Recovery=1.6f,Cooldown=1},
                new EnemyAttackDefinition{Label="Cortejo de escarcha",Delivery=EnemyDelivery.Projectile,Damage=20,Range=15,MinimumRange=3,ProjectileCount=3,ProjectileSpeed=5,ProjectileRange=19,Windup=1.4f,ActiveSeconds=.3f,Recovery=1.8f,Cooldown=1.8f,Kind=DamageKind.Magic|DamageKind.Cold},
                new EnemyAttackDefinition{Label="Invierno hueco",MinimumPhase=2,Delivery=EnemyDelivery.Radial,Damage=25,Range=12,ProjectileCount=10,ProjectileSpeed=4,ProjectileRange=16,Windup=1.8f,ActiveSeconds=.3f,Recovery=2.5f,Cooldown=2.7f,Kind=DamageKind.Magic|DamageKind.Cold,Telegraph=new Color(.7f,.35f,1)}};
            p.Validate();return p;
        }
    }
    [DefaultExecutionOrder(330)]public sealed class NivoriaBossPresentation:MonoBehaviour
    {
        EnemyActor actor;EnemyPresentation look;LineRenderer line;float clock;
        public void Configure(EnemyActor enemy,Material sprite,Material signals){actor=enemy;look=GetComponent<EnemyPresentation>();line=transform.Find("AttackTelegraph").GetComponent<LineRenderer>();}
        void LateUpdate(){if(actor==null||look==null)return;if(Time.timeScale>0&&actor.Brain.enabled)clock+=Time.deltaTime;bool dead=!actor.Vitals.Alive;float t=dead?Mathf.Clamp01((Time.time-actor.DeathAt)/.8f):0;var body=look.BodyRenderer;body.transform.localScale=Vector3.one;body.transform.localRotation=Quaternion.Euler(0,0,t*80);body.transform.localPosition=new Vector3(0,dead?-.04f:Mathf.Sin(clock*2)*.012f,0);body.color=dead?new Color(.45f,.5f,.6f,.65f):Color.white;if(!dead&&Time.time-actor.LastDamageAt>=.12f){int pose=NivoriaAttackPose.ArtPose(actor.Attack.Stage,actor.Attack.Elapsed,actor.Attack.Current);if(pose>=0)body.sprite=actor.Definition.DirectionalArt.Frame(pose,look.Direction);}NivoriaAttackPose.Apply(actor,body,true);var a=actor.Attack.Current;if(a!=null&&a.ProjectileRelayHomeOffset.sqrMagnitude>.001f&&actor.Vitals.Alive&&(actor.Attack.Stage==EnemyAttackStage.Windup||actor.Attack.Stage==EnemyAttackStage.Active)){line.enabled=true;line.positionCount=3;line.SetPosition(0,actor.Muzzle);line.SetPosition(1,actor.Home+a.ProjectileRelayHomeOffset);line.SetPosition(2,actor.Attack.LockedPoint+Vector3.up);}}
    }
    public sealed class NivoriaNpcView:MonoBehaviour
    {
        public int Row;public Camera View;public Material Material;SpriteRenderer renderer;
        void Start(){var visual=new GameObject("RegionalNpcPixels");visual.transform.SetParent(transform,false);renderer=visual.AddComponent<SpriteRenderer>();renderer.sharedMaterial=Material;}
        void LateUpdate(){if(renderer==null||View==null)return;var direction=Vector3.ProjectOnPlane(View.transform.position-transform.position,Vector3.up);int d=Mathf.RoundToInt(Mathf.Repeat(Vector3.SignedAngle(-Vector3.forward,direction,Vector3.up),360)/45)%8;renderer.sprite=NivoriaCast.Frame(Row,d);renderer.transform.rotation=Quaternion.Euler(0,View.transform.eulerAngles.y,0);}
    }
}
