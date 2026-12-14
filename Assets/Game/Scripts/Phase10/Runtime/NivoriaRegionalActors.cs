using System;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Weapons;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Nivoria
{
    // Regional composition of the established enemy components; no replacement combat/AI.
    public static class NivoriaRegionalActors
    {
        public static EnemyDefinition Profile(bool captain)
        {
            if(!captain)return NivoriaFamilies.Profile(5);
            var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");
            var source=catalogue?.Find("veldrath:lobo-corrupto");
            if(source==null)source=catalogue?.Find("veldrath:guardian-corteza");
            if(source==null)throw new InvalidOperationException("Existing regional enemy art library unavailable");
            var p=UnityEngine.Object.Instantiate(source);p.name=captain?"F10_Captain":"F10_FrostWolf";
            p.Id=captain?"nivoria:capitan-escarchado":"nivoria:lobo-escarcha";p.DisplayName=captain?"Capitán Escarchado":"Lobo de Escarcha";
            p.CanonicalDesignReference="GDD v3, 8.2 / 8.5 Nivoria";p.Experience=NivoriaFinishRules.BossExperience(0);
            p.Vitals=UnityEngine.Object.Instantiate(source.Vitals);p.Vitals.MaximumHealth=captain?240:65;
            p.Role=captain?EnemyRole.Boss:EnemyRole.Normal;p.MaximumDefense=0;p.PhysicalMultiplier=p.MagicMultiplier=1;
            p.Accent=new Color(.5f,.85f,1);p.Radius=captain?.55f:.38f;p.Height=captain?3.25f:NivoriaFamilies.FamilyHeight(5);
            p.PatrolSpeed=captain?1.2f:1.5f;p.ChaseSpeed=captain?2.2f:3.4f;p.SightRange=10;p.KeepSightRange=14;p.LeashRadius=captain?16:12;
            p.ReactionSeconds=.65f;p.MemorySeconds=2;p.PatrolOffsets=new[]{Vector3.left*2,Vector3.right*2};p.PatrolWaits=Array.Empty<float>();p.PatrolWait=1.2f;p.PreferredDistance=0;p.ControlDurationMultiplier=captain?.6f:1;
            p.PhaseTwoFraction=.5f;p.PhaseChangeSeconds=1.5f;
            if(captain){p.DirectionalArt=CaptainArt();p.PrototypeOnly=false;}
            p.Attacks=captain?new[]{
                new EnemyAttackDefinition{Label="Barrido del ancla",Damage=20,DefenseDamage=16,Range=3,ArcDegrees=105,Windup=1.05f,ActiveSeconds=.25f,Recovery=1.5f,Cooldown=1,Telegraph=new Color(.3f,.8f,1)},
                new EnemyAttackDefinition{Label="Ola congelada",Delivery=EnemyDelivery.Projectile,Damage=17,Range=12,MinimumRange=3,ProjectileSpeed=5,ProjectileRange=15,ProjectileRadius=.3f,ProjectileCount=3,Windup=1.25f,ActiveSeconds=.35f,Recovery=1.5f,Cooldown=2,Kind=DamageKind.Magic|DamageKind.Cold,Telegraph=new Color(.35f,.65f,1)},
                new EnemyAttackDefinition{Label="Marea de escarcha",Delivery=EnemyDelivery.Radial,MinimumPhase=2,Damage=22,Range=10,ProjectileSpeed=4,ProjectileRadius=.24f,ProjectileRange=13,ProjectileCount=8,Windup=1.6f,ActiveSeconds=.4f,Recovery=2.2f,Cooldown=3,Kind=DamageKind.Magic|DamageKind.Cold,Telegraph=new Color(.68f,.35f,1)}
            }:new[]{new EnemyAttackDefinition{Label="Mordida de escarcha",Damage=12,Range=1.8f,ArcDegrees=70,Windup=.8f,ActiveSeconds=.2f,Recovery=1.1f,Cooldown=.8f,Telegraph=new Color(.4f,.85f,1)}};
            // A reused silhouette is explicitly a derivation, not a claim of new approved pixel art.
            p.PrototypeOnly=source.PrototypeOnly;p.Validate();return p;
        }
        static ActorDirectionalArt CaptainArt()
        {
            var texture=Resources.Load<Texture2D>("Nivoria/Captain");if(texture==null)throw new InvalidOperationException("Captain atlas missing");
            var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="F10_Captain_original_20261204";var cells=new Sprite[32];
            for(int row=0;row<4;row++)for(int d=0;d<8;d++)cells[row*8+d]=NivoriaSpriteSlices.Frame("Captain",4,row,d,3.25f,0);
            int[] poseRows={0,0,0,0,1,2,0,3};for(int pose=0;pose<8;pose++)for(int d=0;d<8;d++)art.Frames[pose*8+d]=cells[poseRows[pose]*8+d];return art;
        }
        public static EnemyActor Spawn(EnemyDefinition p,Transform parent,Vector3 position,ArenaDirector services,ulong id)
        {
            if(!NavMesh.SamplePosition(position,out var sample,2,NavMesh.AllAreas))throw new InvalidOperationException("Nivoria spawn is off navigation: "+position);
            var root=new GameObject(p.DisplayName);root.SetActive(false);root.transform.SetParent(parent,false);root.transform.SetPositionAndRotation(sample.position,Quaternion.Euler(0,180,0));
            var collider=root.AddComponent<CapsuleCollider>();collider.radius=p.Radius;collider.height=p.Height;collider.center=Vector3.up*p.Height/2;
            var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            root.AddComponent<NavMeshAgent>();root.AddComponent<CharacterVitals>();root.AddComponent<EnemyDefense>();root.AddComponent<CombatStatusReceiver>();root.AddComponent<EnemyLocomotion>();root.AddComponent<EnemyPerception>();root.AddComponent<EnemyAttackController>();root.AddComponent<EnemyBrain>();
            var enemy=root.AddComponent<EnemyActor>();enemy.Configure(p,services.PlayerVitals,services.HostileWorld,null,id);
            var look=root.AddComponent<EnemyPresentation>();look.Configure(enemy,services.Binding.CameraRig.Output,services.SpriteMaterial,services.TelegraphMaterial,services.ShadowMaterial);
            if(p.DirectionalArt!=null){var shader=Resources.Load<Shader>("Nivoria/RegionalSprite");if(shader==null)throw new InvalidOperationException("Regional sprite shader missing");var material=new Material(shader);look.BodyRenderer.sharedMaterial=material;look.BodyRenderer.gameObject.AddComponent<NivoriaSilhouetteBinding>();root.AddComponent<NivoriaOwnedMaterial>().Value=material;}
            if(p.Id=="nivoria:lobo-escarcha"&&p.DirectionalArt==null){var shader=Resources.Load<Shader>("Nivoria/FrostSprite");if(shader==null)throw new InvalidOperationException("Frost sprite shader missing");var material=new Material(shader);look.BodyRenderer.sharedMaterial=material;look.BodyRenderer.gameObject.AddComponent<NivoriaSilhouetteBinding>();root.AddComponent<NivoriaOwnedMaterial>().Value=material;}
            if(p.DirectionalArt!=null&&p.DirectionalArt.SourceId.StartsWith("NivoriaFinishFamily_",StringComparison.Ordinal)){int kind=int.Parse(p.DirectionalArt.SourceId.Substring("NivoriaFinishFamily_".Length));root.AddComponent<NivoriaRegionalPose>().Configure(enemy,kind);}
            services.Player.GetComponent<NivoriaFrontier>()?.RegisterRegionalEnemy(enemy);root.SetActive(true);return enemy;
        }
    }
    public sealed class NivoriaOwnedMaterial:MonoBehaviour
    {
        public Material Value;void OnDestroy(){if(Value!=null)Destroy(Value);}
    }
}
