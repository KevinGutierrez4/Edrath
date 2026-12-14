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
        static readonly string[] ArtIds={"Hunter","Insect","Priest","Mimic","Chimera","Herald","Devorarramas","Matriarch","Oracle","Mother02"};
        public static EnemyDefinition Create(int kind,bool boss)
        {
            if(kind<0||kind>=(boss?4:6))throw new ArgumentOutOfRangeException(nameof(kind));
            var p=ScriptableObject.CreateInstance<EnemyDefinition>();p.name="F11_"+(boss?BossIds[kind]:Ids[kind])+"_CandidateArt";p.Id="xalkora:"+(boss?BossIds[kind]:Ids[kind]);p.DisplayName=boss?XalkoraRules.Guardians[kind]:XalkoraRules.Families[kind];p.CanonicalDesignReference="GDD v3 §§8.3,8.5 Xal’Kora";
            p.Vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();p.Vitals.MaximumHealth=boss?360+kind*70:100+kind*15;p.Role=boss?EnemyRole.Boss:kind==4?EnemyRole.Elite:kind==1||kind==2||kind==5?EnemyRole.Ranged:EnemyRole.Normal;
            p.Accent=kind%2==0?new Color(.49f,.78f,.28f):new Color(.73f,.37f,.85f);p.Height=boss?new[]{4.2f,3.6f,4.4f,5.2f}[kind]:new[]{2.2f,1.25f,2.15f,1.6f,2.25f,2.6f}[kind];p.Radius=boss?1.05f:kind==4?.7f:.4f;p.MaximumDefense=boss&&kind==0?75:0;p.ArmoredDamageMultiplier=.55f;p.MagicArmorMultiplier=.7f;p.RecoveryArmorMultiplier=1;p.PhysicalMultiplier=p.MagicMultiplier=1;
            p.PatrolSpeed=1.2f;p.ChaseSpeed=kind==0&&!boss?4.2f:boss?2.3f:2.7f;p.SightRange=kind==3&&!boss?5:12;p.KeepSightRange=16;p.LeashRadius=18;p.PreferredDistance=!boss&&(kind==1||kind==2||kind==5)?5:0;p.PhaseTwoFraction=.5f;p.PhaseChangeSeconds=1.8f;p.ControlDurationMultiplier=boss?.6f:1;
            p.PatrolOffsets=new[]{Vector3.left*1.5f,Vector3.right*1.5f};p.PatrolWaits=Array.Empty<float>();p.PrototypeOnly=false;p.Coins=p.BasicMaterials=p.EliteMaterials=p.BossMaterials=0;p.ExperienceIsEncounterBudget=!boss;p.Experience=boss?XalkoraProgression.GuardianExperience(kind):0;
            if(!boss&&kind==3){p.PatrolOffsets=Array.Empty<Vector3>();p.ReactionSeconds=.9f;p.ChaseSpeed=3.6f;}
            if(!boss&&kind==4)p.ChaseSpeed=3.7f;
            p.DirectionalArt=LoadArt(ArtIds[boss?6+kind:kind],p.Height,p.Id);
            p.Attacks=XalkoraRepertoire.Create(p);
            foreach(var a in p.Attacks){a.Telegraph=p.Accent;a.Validate();}p.Validate();return p;
        }
        // These three authored sources advance toward screen-right; the shared controller
        // numbers view angles toward screen-left. Remap references, never mirror pixels.
        public static int SourceDirection(string subjectId,int direction)=>XalkoraRepertoire.IsBeast(subjectId)?(8-direction)%8:direction;
        static ActorDirectionalArt LoadArt(string id,float height,string subjectId)
        {
            string prefix="Phase11/CreatureCuts/"+id+"-isolated";var texture=Resources.Load<Texture2D>(prefix);if(texture==null){prefix="Phase11/Creatures/"+id;texture=Resources.Load<Texture2D>(prefix);}if(texture==null)throw new InvalidOperationException("Missing own jungle creature atlas: "+id);
            var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="XalkoraCreatures_20261208_"+id;
            var json=Resources.Load<TextAsset>(prefix+"-metrics");if(json==null)throw new InvalidOperationException("Atlas contact metrics missing: "+id);var metrics=JsonUtility.FromJson<XalkoraAtlasMetrics>(json.text);if(metrics.cells==null||metrics.cells.Length!=64||metrics.referencePixels<=0)throw new InvalidOperationException("Invalid atlas metrics: "+id);float ppu=metrics.referencePixels/height;
            var alternate=id=="Priest"?Resources.Load<Texture2D>("Phase11/CreatureCuts/Priest-safe-isolated"):null;XalkoraAtlasMetrics alternateMetrics=alternate==null?null:JsonUtility.FromJson<XalkoraAtlasMetrics>(Resources.Load<TextAsset>("Phase11/CreatureCuts/Priest-safe-isolated-metrics").text);
            for(int row=0;row<8;row++)for(int d=0;d<8;d++){int sourceDirection=SourceDirection(subjectId,d),f=row*8+sourceDirection;var c=metrics.cells[f];var selected=texture;float scale=ppu;if(alternate!=null&&c.edgePixels>0){c=alternateMetrics.cells[f];if(c.edgePixels>0)throw new InvalidOperationException("Fallback still clipped");selected=alternate;scale=alternateMetrics.referencePixels/height;}var rect=new Rect(c.x,c.y,c.w,c.h);var sprite=Sprite.Create(selected,rect,new Vector2(.5f,c.foot),scale,0,SpriteMeshType.FullRect);sprite.name=id+"_pose"+row+"_d"+sourceDirection;art.Frames[row*8+d]=sprite;}return art;
        }
        static EnemyAttackDefinition Strike(string label,float damage,float range,float windup)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=range,ArcDegrees=110,Windup=windup,ActiveSeconds=.24f,Recovery=1.4f,Cooldown=1.1f};
        static EnemyAttackDefinition Seeds(string label,float damage,int count,float windup,int phase=1)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.Projectile,Kind=DamageKind.Magic,Affliction=EnemyAffliction.Poison,StatusDuration=2.5f,StatusDamage=2,Damage=damage,Range=13,MinimumRange=2,ProjectileCount=count,ProjectileSpeed=5.5f,ProjectileRange=15,ProjectileRadius=.2f,Windup=windup,ActiveSeconds=.3f,Recovery=1.8f,Cooldown=2.8f,MinimumPhase=phase};
        static EnemyAttackDefinition Bloom(string label,float damage,float radius,float windup,int phase=1)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.GroundBurst,Kind=DamageKind.Magic,Affliction=EnemyAffliction.Poison,StatusDuration=2.5f,StatusDamage=2,Damage=damage,Range=11,BurstRadius=radius,GroundZones=phase==2?3:1,GroundFormation=phase==2?2:0,Ultimate=phase==2,Windup=windup,ActiveSeconds=.25f,Recovery=2.2f,Cooldown=phase==2?14:4,MinimumPhase=phase};
        public static EnemyActor Spawn(EnemyDefinition profile,Transform parent,Vector3 point,ArenaDirector services,ulong id,Camera reviewView=null)
        {
            if(!NavMesh.SamplePosition(point,out var sample,2,NavMesh.AllAreas))throw new InvalidOperationException("Jungle spawn off its owned navmesh: "+point);
            var root=new GameObject(profile.DisplayName);root.SetActive(false);root.transform.SetParent(parent,false);root.transform.SetPositionAndRotation(sample.position,Quaternion.Euler(0,180,0));var capsule=root.AddComponent<CapsuleCollider>();capsule.radius=profile.Radius;capsule.height=profile.Height;capsule.center=Vector3.up*profile.Height*.5f;var rb=root.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            root.AddComponent<NavMeshAgent>();root.AddComponent<CharacterVitals>();root.AddComponent<EnemyDefense>();root.AddComponent<CombatStatusReceiver>();root.AddComponent<EnemyLocomotion>();root.AddComponent<EnemyPerception>();root.AddComponent<EnemyAttackController>();root.AddComponent<EnemyBrain>();var actor=root.AddComponent<EnemyActor>();actor.Configure(profile,services.PlayerVitals,services.HostileWorld,null,id);
            var look=root.AddComponent<EnemyPresentation>();look.Configure(actor,reviewView??services.Binding.CameraRig.Output,services.SpriteMaterial,services.TelegraphMaterial,services.ShadowMaterial);
            var shader=Resources.Load<Shader>("Phase11/JungleCreature");if(shader==null)throw new InvalidOperationException("Jungle creature shader missing");var material=new Material(shader);look.BodyRenderer.sharedMaterial=material;root.AddComponent<XalkoraEnemyLife>().Initialize(actor,material,profile);
            root.AddComponent<XalkoraCreatureMotion>().Initialize(actor);root.AddComponent<EnemyAbilityVfx>().Configure(actor,services.HostileWorld);root.SetActive(true);return actor;
        }
    }
}
