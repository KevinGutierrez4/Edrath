using System;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Xalkora
{
    public static class XalkoraCast
    {
        static readonly string[] Ids={"cazador-lianas","insecto-acido","sacerdote-esporas","mimico-vegetal","quimera-jungla","heraldo-micotico"};
        static readonly string[] BossIds={"devorarramas","matriarca-prismatica","oraculo-esporal","madre-esporas"};
        static readonly string[] Sources={"veldrath:acechador-raices","veldrath:espora-saltarina","veldrath:druida-marchito","veldrath:guardian-corteza","veldrath:bestia-savia","veldrath:druida-marchito"};
        public static EnemyDefinition Create(int kind,bool boss)
        {
            var library=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");int source=boss?new[]{4,1,2,4}[kind]:kind;var original=library?.Find(Sources[source]);if(original==null)throw new InvalidOperationException("Verified enemy component/art source missing");
            var p=UnityEngine.Object.Instantiate(original);p.name="F11_"+(boss?BossIds[kind]:Ids[kind])+"_ART_REVIEW_REQUIRED";p.Id="xalkora:"+(boss?BossIds[kind]:Ids[kind]);p.DisplayName=boss?XalkoraRules.Guardians[kind]:XalkoraRules.Families[kind];p.CanonicalDesignReference="GDD v3 §§8.3,8.5 Xal’Kora";
            p.Vitals=UnityEngine.Object.Instantiate(original.Vitals);p.Vitals.MaximumHealth=boss?360+kind*70:100+kind*15;p.Role=boss?EnemyRole.Boss:kind==4?EnemyRole.Elite:kind==1||kind==2||kind==5?EnemyRole.Ranged:EnemyRole.Normal;
            p.Accent=kind%2==0?new Color(.49f,.78f,.28f):new Color(.73f,.37f,.85f);p.Height=boss?2.3f:kind==1?1.1f:1.75f;p.Radius=boss?.65f:.4f;p.MaximumDefense=boss&&kind==0?75:0;p.ArmoredDamageMultiplier=.55f;p.PhysicalMultiplier=p.MagicMultiplier=1;
            p.PatrolSpeed=1.2f;p.ChaseSpeed=kind==0&&!boss?4.2f:boss?2.3f:2.7f;p.SightRange=kind==3&&!boss?5:12;p.KeepSightRange=16;p.LeashRadius=18;p.PreferredDistance=!boss&&(kind==1||kind==2||kind==5)?5:0;p.PhaseTwoFraction=.5f;p.PhaseChangeSeconds=1.8f;p.ControlDurationMultiplier=boss?.6f:1;
            p.PatrolOffsets=new[]{Vector3.left*1.5f,Vector3.right*1.5f};p.PatrolWaits=Array.Empty<float>();p.PrototypeOnly=true; // Component integration is real; inherited silhouettes are not new approved jungle art.
            if(!boss)
            {
                var melee=Strike(kind==0?"Azote de liana":kind==3?"Emboscada vegetal":kind==4?"Garra de quimera":"Golpe orgánico",18+kind*2,kind==4?3:2.3f,kind==3?1.25f:.95f);
                p.Attacks=kind==1||kind==2||kind==5?new[]{melee,Seeds(kind==1?"Abanico de ácido":kind==2?"Semillas de esporas":"Procesión micótica",18+kind,kind==5?5:3,1.3f)}:kind==4?new[]{melee,Bloom("Estallido de quimera",25,1.8f,1.55f)}:new[]{melee};
            }
            else if(kind==0)p.Attacks=new[]{Strike("Mandíbula acorazada",30,3.2f,1.35f),Bloom("Raíces bajo la coraza",29,2,1.8f),Bloom("Ruptura del Sendero",34,2.2f,2.4f,2)};
            else if(kind==1)p.Attacks=new[]{Seeds("Abanico prismático",25,3,1.4f),Bloom("Resina ácida",28,2,1.75f),Seeds("Corona de cristal verde",29,7,2.1f,2)};
            else if(kind==2)p.Attacks=new[]{Seeds("Visión espiral",24,3,1.5f),Bloom("Huella del sueño",27,2,1.8f),Seeds("Recuerdos superpuestos",28,5,2.2f,2)};
            else p.Attacks=new[]{Strike("Garra de carne verde",32,3.8f,1.4f),Seeds("Semillero de la Madre",28,5,1.65f),Bloom("Germinación voraz",35,2.4f,2.6f,2)};
            foreach(var a in p.Attacks){a.Telegraph=p.Accent;a.Validate();}p.Validate();return p;
        }
        static EnemyAttackDefinition Strike(string label,float damage,float range,float windup)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=range,ArcDegrees=110,Windup=windup,ActiveSeconds=.24f,Recovery=1.4f,Cooldown=1.1f};
        static EnemyAttackDefinition Seeds(string label,float damage,int count,float windup,int phase=1)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.Projectile,Kind=DamageKind.Magic,Affliction=EnemyAffliction.Poison,StatusDuration=2.5f,StatusDamage=2,Damage=damage,Range=13,MinimumRange=2,ProjectileCount=count,ProjectileSpeed=5.5f,ProjectileRange=15,ProjectileRadius=.2f,Windup=windup,ActiveSeconds=.3f,Recovery=1.8f,Cooldown=2.8f,MinimumPhase=phase};
        static EnemyAttackDefinition Bloom(string label,float damage,float radius,float windup,int phase=1)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.GroundBurst,Kind=DamageKind.Magic,Affliction=EnemyAffliction.Poison,StatusDuration=2.5f,StatusDamage=2,Damage=damage,Range=11,BurstRadius=radius,GroundZones=phase==2?3:1,GroundFormation=phase==2?2:0,Ultimate=phase==2,Windup=windup,ActiveSeconds=.25f,Recovery=2.2f,Cooldown=phase==2?14:4,MinimumPhase=phase};
        public static EnemyActor Spawn(EnemyDefinition profile,Transform parent,Vector3 point,ArenaDirector services,ulong id)
        {
            if(!NavMesh.SamplePosition(point,out var sample,2,NavMesh.AllAreas))throw new InvalidOperationException("Jungle spawn off its owned navmesh: "+point);
            var root=new GameObject(profile.DisplayName);root.SetActive(false);root.transform.SetParent(parent,false);root.transform.SetPositionAndRotation(sample.position,Quaternion.Euler(0,180,0));var capsule=root.AddComponent<CapsuleCollider>();capsule.radius=profile.Radius;capsule.height=profile.Height;capsule.center=Vector3.up*profile.Height*.5f;var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            root.AddComponent<NavMeshAgent>();root.AddComponent<CharacterVitals>();root.AddComponent<EnemyDefense>();root.AddComponent<CombatStatusReceiver>();root.AddComponent<EnemyLocomotion>();root.AddComponent<EnemyPerception>();root.AddComponent<EnemyAttackController>();root.AddComponent<EnemyBrain>();var actor=root.AddComponent<EnemyActor>();actor.Configure(profile,services.PlayerVitals,services.HostileWorld,null,id);root.AddComponent<EnemyPresentation>().Configure(actor,services.Binding.CameraRig.Output,services.SpriteMaterial,services.TelegraphMaterial,services.ShadowMaterial);root.AddComponent<EnemyAbilityVfx>().Configure(actor,services.HostileWorld);root.SetActive(true);return actor;
        }
    }
}
