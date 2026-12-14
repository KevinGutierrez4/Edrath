using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Mandate;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Phase6
{
    [DisallowMultipleComponent] public sealed class InventorySpellBinding:MonoBehaviour
    {
        InventoryRuntimeBinding actor;CharacterVitals vitals;WeaponCombat combat;MandateActorBinding mandate;CombatStatusReceiver status;
        readonly Collider[] candidates=new Collider[64];readonly HashSet<EnemyActor> targets=new HashSet<EnemyActor>();readonly HashSet<CharacterVitals> healed=new HashSet<CharacterVitals>();
        static ulong nextSpell=0x4000000000000000;Vector3 healCenter;float healRemaining,healStep;
        public int Casts{get;private set;}public int Heals{get;private set;}
        bool bound;
        CombatFxDirector effects;
        Material fireMaterial;
        public void Configure(InventoryRuntimeBinding owner)
        {
            Release();actor=owner;vitals=GetComponent<CharacterVitals>();combat=GetComponent<WeaponCombat>();mandate=GetComponent<MandateActorBinding>();
            status=GetComponent<CombatStatusReceiver>();if(status==null)status=gameObject.AddComponent<CombatStatusReceiver>();
            foreach(var root in gameObject.scene.GetRootGameObjects()){effects=root.GetComponentInChildren<CombatFxDirector>();if(effects!=null)break;}
            fireMaterial=Resources.Load<Material>("InventoryFireProjectile");
            if(isActiveAndEnabled)Connect();
        }
        void OnEnable(){if(actor!=null)Connect();}
        void Connect(){if(bound)return;actor.Use.HasPoison=()=>status.Poisoned;actor.Use.RemovePoison=status.RemovePoison;actor.Use.CanCast=CanCast;actor.Use.Cast=Cast;vitals.Died+=Clear;vitals.Restored+=Clear;combat.World.TransientsCleared+=Clear;bound=true;}
        EnemyActor Target(float range=12,bool shieldOnly=false)
        {
            EnemyActor best=null;float score=float.NegativeInfinity;int n=Physics.OverlapSphereNonAlloc(transform.position,range,candidates,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){var enemy=candidates[i].GetComponentInParent<EnemyActor>();if(enemy==null||!enemy.Vitals.Alive||shieldOnly&&(enemy.Defense.Defense<=0||enemy.Definition.MagicArmorMultiplier>=1))continue;var delta=Vector3.ProjectOnPlane(enemy.transform.position-transform.position,Vector3.up);float dot=Vector3.Dot(transform.forward,delta.normalized);float value=dot*20-delta.magnitude;if(dot<.45f||value<=score||!WeaponCollisionQueries.ClearOfSolids(combat.Muzzle,enemy.Muzzle,gameObject,Physics.DefaultRaycastLayers))continue;score=value;best=enemy;}return best;
        }
        public bool CanCast(ItemEffect effect)
        {
            if(actor==null||!vitals.Alive||Time.timeScale<=0||(vitals.Afflictions?.MagicBlocked??false))return false;
            switch(effect){case ItemEffect.FireLance:return combat.World.CanLaunch(1);case ItemEffect.ShadowVeil:return !actor.Session.Hidden;case ItemEffect.HealingCircle:return healRemaining<=0;case ItemEffect.Repulsion:return Target(4)!=null;case ItemEffect.VoidCall:return mandate!=null&&mandate.CanAct&&mandate.Session.FragmentReceived&&Target()!=null;case ItemEffect.IcePrison:return Target()!=null;case ItemEffect.ArcaneRupture:return Target(shieldOnly:true)!=null;default:return false;}
        }
        public bool Cast(ItemEffect effect)
        {
            if(!CanCast(effect))return false;EnemyActor target;ulong id=++nextSpell;Vector3 direction=transform.forward;
            switch(effect)
            {
                case ItemEffect.FireLance:
                    var rules=combat.Definition.Basic.Copy();rules.Range=12;rules.Radius=.13f;rules.ProjectileSpeed=12;rules.BurstRadius=0;rules.ExtraPiercingTargets=0;
                    var hit=new DamageHit(55*actor.DamageMultiplier(true),gameObject,vitals.Team,id,direction,combat.Muzzle,kind:DamageKind.Magic|DamageKind.Projectile|DamageKind.Heat);
                    if(!combat.World.Launch(combat.Muzzle,direction,rules,hit,WeaponKind.Staff,projectileMaterial:fireMaterial))return false;if(effects!=null)effects.Emit(CombatFxIds.Ember,combat.Muzzle,gameObject,1);break;
                case ItemEffect.IcePrison:target=Target();if(target==null||!target.Status.ApplyRoot(3))return false;GetComponent<PlayerWeaponArt3D>()?.SpellApplied(effect,target.transform.position,target.Definition.Radius+.35f);if(effects!=null)effects.Emit(CombatFxIds.Frost,target.Muzzle,target.gameObject,1);break;
                case ItemEffect.ShadowVeil:break;
                case ItemEffect.ArcaneRupture:target=Target(shieldOnly:true);if(target==null||!target.Defense.WeakenMagicShield(6))return false;GetComponent<PlayerWeaponArt3D>()?.SpellApplied(effect,target.Muzzle,target.Definition.Radius+.35f);if(effects!=null)effects.Emit(CombatFxIds.Seal,target.Muzzle,target.gameObject,1);break;
                case ItemEffect.HealingCircle:healCenter=transform.position;healRemaining=4;healStep=0;if(effects!=null)effects.Emit(Phase234FxLibrary.HealArea,healCenter+Vector3.up*.04f,gameObject,1);break;
                case ItemEffect.Repulsion:
                    targets.Clear();int n=Physics.OverlapSphereNonAlloc(transform.position,4,candidates,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    for(int i=0;i<n;i++){var enemy=candidates[i].GetComponentInParent<EnemyActor>();if(enemy!=null&&enemy.Vitals.Alive&&targets.Add(enemy)&&WeaponCollisionQueries.ClearOfSolids(combat.Muzzle,enemy.Muzzle,gameObject,Physics.DefaultRaycastLayers)){enemy.Attack.Cancel();enemy.Mover.Push(enemy.transform.position-transform.position,5,.3f);}}GetComponent<PlayerWeaponArt3D>()?.SpellApplied(effect,transform.position+Vector3.up*.1f,4f);if(effects!=null)effects.Emit(CombatFxIds.Dust,transform.position+Vector3.up*.05f,gameObject,1);break;
                case ItemEffect.VoidCall:
                    target=Target();if(target==null||!mandate.Apply("inventory:void:"+System.Guid.NewGuid().ToString("N"),15))return false;
                    if(target.Vitals.Receive(new DamageHit(95*actor.DamageMultiplier(true),gameObject,vitals.Team,id,(target.transform.position-transform.position).normalized,target.Muzzle,kind:DamageKind.Magic)))GetComponent<PlayerWeaponArt3D>()?.SpellApplied(effect,target.Muzzle,target.Definition.Radius+.65f);break;
                default:return false;
            }
            actor.MarkCombat();Casts++;return true;
        }
        void Update()
        {
            if(healRemaining<=0||Time.timeScale<=0||vitals==null||!vitals.Alive)return;
            float delta=Mathf.Min(healRemaining,Time.deltaTime);healRemaining-=delta;healStep+=delta;
            if(healStep<.25f&&healRemaining>0)return;float amount=8*healStep;healStep=0;healed.Clear();
            int count=Physics.OverlapSphereNonAlloc(healCenter,2.5f,candidates,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var ally=candidates[i].GetComponentInParent<CharacterVitals>();if(ally!=null&&ally.Team==vitals.Team&&ally.Alive&&healed.Add(ally)&&WeaponCollisionQueries.ClearOfSolids(healCenter+Vector3.up,ally.transform.position+Vector3.up,gameObject,Physics.DefaultRaycastLayers)&&ally.Health.Restore(amount)>0)Heals++;}
        }
        void Clear(){healRemaining=healStep=0;}
        void Release(){Clear();if(!bound)return;if(vitals!=null){vitals.Died-=Clear;vitals.Restored-=Clear;}if(combat!=null&&combat.World!=null)combat.World.TransientsCleared-=Clear;if(actor!=null&&actor.Use!=null){actor.Use.CanCast=null;actor.Use.Cast=null;actor.Use.HasPoison=null;actor.Use.RemovePoison=null;}bound=false;}
        void OnDisable()=>Release();
    }
}
