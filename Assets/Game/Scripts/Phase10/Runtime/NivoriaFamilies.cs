using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Nivoria
{
    public static class NivoriaFamilies
    {
        public static readonly string[] Names={"Caballero Sepultado","Espectro Glacial","Gusano de Hielo","Coloso de Permafrost","Sacerdote de la Nieve","Lobo de Escarcha"};
        public static Sprite Sprite(string atlas,int rows,int row,int direction,float height)=>NivoriaSpriteSlices.Frame(atlas,rows,row,direction,height);
        public static float FamilyHeight(int kind)=>kind==2?1.7f:kind==3?4.2f:kind==5?1.65f:kind==1?2.55f:kind==4?2.65f:2.6f;
        public static float BossHeight(int kind)=>kind==2?4.5f:kind==3?3.75f:3.3f;
        public static Sprite AttackFrame(int kind,int direction,bool release)=>NivoriaSpriteSlices.Frame("FamilyAttacks",12,kind*2+(release?1:0),direction,FamilyHeight(kind),kind*2);
        public static ActorDirectionalArt Art(int kind)
        {
            float h=FamilyHeight(kind);var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="NivoriaFinishFamily_"+kind;for(int pose=0;pose<8;pose++)for(int d=0;d<8;d++)art.Frames[pose*8+d]=pose==2||pose==3?Sprite("FinishFamilyWalk",12,kind*2+pose-2,d,h):Sprite("FinishFamilies",6,kind,d,h);return art;
        }
        public static ActorDirectionalArt BossArt(int kind)
        {
            var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="NivoriaFinishBoss_"+kind;for(int pose=0;pose<8;pose++)for(int d=0;d<8;d++)art.Frames[pose*8+d]=NivoriaSpriteSlices.Frame("FinishBossPoses",9,(kind-1)*3+(pose==4?1:pose==5?2:0),d,BossHeight(kind),(kind-1)*3);return art;
        }
        public static EnemyDefinition Profile(int kind)
        {
            if(kind<0||kind>5)throw new ArgumentOutOfRangeException(nameof(kind));
            var source=Resources.Load<NivoriaRegionalArtLibrary>("Nivoria/ArtLibrary")?.BuriedKnight;if(source==null)throw new InvalidOperationException("Existing combat base missing");var p=UnityEngine.Object.Instantiate(source);p.Vitals=UnityEngine.Object.Instantiate(source.Vitals);p.Vitals.MaximumHealth=new[]{105,65,85,190,75,65}[kind];p.Id="nivoria:"+new[]{"caballero-sepultado","espectro-glacial","gusano-hielo","coloso-permafrost","sacerdote-nieve","lobo-escarcha"}[kind];p.DisplayName=Names[kind];p.Experience=NivoriaFinishRules.FamilyExperience(kind);p.CanonicalDesignReference="GDD v3 8.2 Nivoria";p.PrototypeOnly=false;p.DirectionalArt=Art(kind);
            p.Role=kind==0||kind==3?EnemyRole.Armored:kind==1?EnemyRole.Flying:kind==4?EnemyRole.Support:EnemyRole.Normal;p.MaximumDefense=kind==0?20:kind==3?36:0;p.PhysicalMultiplier=kind==3?.85f:1;p.MagicMultiplier=1;p.RecoveryArmorMultiplier=1;p.PreciseRecoveryMultiplier=1.2f;p.Radius=kind==3?.8f:kind==2?.5f:.38f;p.Height=FamilyHeight(kind);p.HoverHeight=kind==1?.4f:0;p.SightRange=7;p.KeepSightRange=9;p.LeashRadius=8;p.PatrolOffsets=Array.Empty<Vector3>();p.PatrolWaits=Array.Empty<float>();p.PreferredDistance=kind==1?4:kind==4?6:0;p.ChaseSpeed=kind==3?1.5f:kind==5?3.4f:2.5f;p.ReactionSeconds=.65f;p.MemorySeconds=2;p.ControlDurationMultiplier=kind==3?.75f:1;
            var cold=DamageKind.Magic|DamageKind.Cold;
            p.Attacks=kind==0?new[]{Melee("Espada sepultada",14,1.95f,1.05f,1.4f),new EnemyAttackDefinition{Label="Rompeguardia",Damage=20,DefenseDamage=24,Range=2.35f,ArcDegrees=65,Windup=1.5f,ActiveSeconds=.22f,Recovery=1.9f,Cooldown=3}}:
                kind==1?new[]{Shot("Lamento glacial",11,9,5,1.2f,1.5f,cold)}:
                kind==2?new[]{Melee("Mordida bajo el hielo",15,1.85f,1.15f,1.5f),Shot("Fragmento helado",10,7,4.5f,1.3f,1.5f,cold)}:
                kind==3?new[]{new EnemyAttackDefinition{Label="Puño de permafrost",Damage=22,DefenseDamage=24,Range=2.9f,ArcDegrees=85,Windup=1.5f,ActiveSeconds=.25f,Recovery=2.1f,Cooldown=1.6f,Telegraph=new Color(.5f,.8f,1)},Shot("Esquirlas de hielo",14,10,4,1.7f,2,cold)}:
                kind==4?new[]{Shot("Vigilia de nieve",8,10,4.5f,1.4f,1.6f,cold)}:new[]{Melee("Mordida de escarcha",12,1.5f,.85f,1.2f)};
            // Ranged families can defend themselves without firing from inside the player.
            if(kind==1||kind==4){var shot=p.Attacks[0];shot.MinimumRange=2.6f;shot.ProjectileRadius=.16f;
                p.Attacks=new[]{shot,Melee(kind==1?"Garra glacial":"Golpe del baston",kind==1?8:6,1.7f,1.05f,1.5f)};}
            if(kind==2)p.Attacks[1].MinimumRange=3;
            if(kind==3){p.Attacks[1].MinimumRange=3.2f;p.Attacks[1].ProjectileCount=3;p.Attacks[1].ProjectileRadius=.18f;}
            p.Validate();return p;
        }
        static EnemyAttackDefinition Melee(string name,float damage,float range,float windup,float recovery)=>new EnemyAttackDefinition{Label=name,Damage=damage,Range=range,Windup=windup,ActiveSeconds=.2f,Recovery=recovery,Cooldown=.9f,Telegraph=new Color(.5f,.8f,1)};
        static EnemyAttackDefinition Shot(string name,float damage,float range,float speed,float windup,float recovery,DamageKind kind)=>new EnemyAttackDefinition{Label=name,Damage=damage,Range=range,MinimumRange=2,Delivery=EnemyDelivery.Projectile,ProjectileSpeed=speed,ProjectileRange=range+3,Windup=windup,ActiveSeconds=.25f,Recovery=recovery,Cooldown=1.8f,Kind=kind,Telegraph=new Color(.45f,.8f,1)};
    }
    [DefaultExecutionOrder(335)]public sealed class NivoriaRegionalPose:MonoBehaviour
    {
        EnemyActor actor;EnemyPresentation look;float clock;int kind;public bool SupportPreparing;public string Pose{get;private set;}="Idle";
        public void Configure(EnemyActor owner,int family){actor=owner;kind=family;look=GetComponent<EnemyPresentation>();}
        void LateUpdate(){if(actor==null||look==null)return;if(Time.timeScale>0&&actor.Brain.enabled)clock+=Time.deltaTime;var body=look.BodyRenderer;bool dead=!actor.Vitals.Alive;float phase=actor.Attack.Current==null?0:Mathf.Clamp01(actor.Attack.Elapsed/actor.Attack.Current.Windup);Pose=dead?"Death":actor.Attack.Stage.ToString();float walk=actor.Mover.Velocity.magnitude>.1f?Mathf.Sin(clock*(kind==5?11:6))*.025f:Mathf.Sin(clock*2)*.012f;
            body.transform.localPosition=new Vector3(0,dead?-.05f:walk,0);body.transform.localRotation=Quaternion.Euler(0,0,dead?Mathf.Min(1,(Time.time-actor.DeathAt)/.7f)*82:actor.Attack.Stage==EnemyAttackStage.Windup?(kind==3?-3:2)*phase:0);body.transform.localScale=Vector3.one;body.color=SupportPreparing&&!dead?new Color(.6f,1,.8f):dead?new Color(.55f,.6f,.65f,.65f):kind==1?new Color(.8f,.93f,1,.85f):Color.white;
            if(!dead&&Time.time-actor.LastDamageAt>=.12f)
            {
                int pose=NivoriaAttackPose.ArtPose(actor.Attack.Stage,actor.Attack.Elapsed,actor.Attack.Current);
                if(pose>=0)body.sprite=NivoriaFamilies.AttackFrame(kind,look.Direction,pose==5);
            }
            NivoriaAttackPose.Apply(actor,body,kind==0||kind==3);
        }
    }
}
