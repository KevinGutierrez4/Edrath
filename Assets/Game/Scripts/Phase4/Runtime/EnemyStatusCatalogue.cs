using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    public static class EnemyStatusCatalogue
    {
        public static void Bind(EnemyAttackDefinition a,string id)
        {
            a.StatusDuration=4;a.StatusStrength=.25f;
            switch(id)
            {
                case "veldrath:lobo-corrupto":a.Label="Aullido quebrantador";a.Delivery=EnemyDelivery.StatusPulse;a.Damage=0;a.DefenseDamage=0;a.Range=4;a.BurstRadius=4;a.MinimumRange=0;a.Windup=1.15f;a.ActiveSeconds=.24f;a.Recovery=1.4f;a.Cooldown=9;a.Affliction=EnemyAffliction.Exposed;a.StatusStrength=.3f;a.StatusDuration=6;break;
                case "veldrath:guardian-corteza":a.Affliction=EnemyAffliction.Root;a.StatusDuration=.8f;break;
                case "veldrath:espora-saltarina":case "veldrath:sepulturero-micelar":case "veldrath:viuda-musgosa":a.Affliction=EnemyAffliction.Poison;break;
                case "veldrath:acechador-raices":a.Affliction=EnemyAffliction.Slow;a.StatusStrength=.35f;break;
                case "veldrath:druida-marchito":a.Affliction=EnemyAffliction.Frailty;a.StatusStrength=.2f;break;
                case "veldrath:bestia-savia":case "veldrath:ciervo-mil-raices":case "nivoria:capitan-escarchado":a.Affliction=EnemyAffliction.Exhaustion;break;
                case "veldrath:vigia-corteza":case "nivoria:caballero-sepultado":a.Affliction=EnemyAffliction.Exposed;break;
                case "nivoria:espectro-glacial":case "nivoria:astronoma-ciega":a.Affliction=EnemyAffliction.Silence;a.StatusDuration=1.3f;break;
                case "nivoria:coloso-permafrost":a.Affliction=EnemyAffliction.Slow;a.StatusStrength=.45f;a.StatusDuration=2.5f;break;
                default:a.Affliction=EnemyAffliction.Chill;a.StatusStrength=id.Contains("reina")||id.Contains("abismo")?2:1;break;
            }
        }
        public static bool Apply(CombatStatusReceiver target,EnemyAttackDefinition a,GameObject source,int team)
        {
            if(target==null||a==null)return false;
            if(a.Affliction==EnemyAffliction.Poison){target.ApplyPoison(source,team,a.StatusDuration,a.StatusDamage);return target.Poisoned;}
            if(a.Affliction==EnemyAffliction.Root)
            {var v=target.GetComponent<CharacterVitals>();if(v==null||v.Team==team||(v.ActionInvulnerability?.Invoke()??false))return false;return target.ApplyRoot(a.StatusDuration,source);}
            CombatDebuffKind kind;
            switch(a.Affliction)
            {
                case EnemyAffliction.Exposed:kind=CombatDebuffKind.Exposed;break;
                case EnemyAffliction.Slow:kind=CombatDebuffKind.Slow;break;
                case EnemyAffliction.Exhaustion:kind=CombatDebuffKind.Exhaustion;break;
                case EnemyAffliction.Frailty:kind=CombatDebuffKind.Frailty;break;
                case EnemyAffliction.Silence:kind=CombatDebuffKind.Silence;break;
                case EnemyAffliction.Chill:kind=CombatDebuffKind.Chill;break;
                default:return false;
            }
            return target.ApplyDebuff(kind,a.StatusDuration,a.StatusStrength,source,team);
        }
    }
    public sealed partial class EnemyAttackController
    {
        readonly Collider[] statusTargets=new Collider[64];
        public int StatusOffers{get;private set;}
        void EmitStatusPulse()
        {
            int count=Physics.OverlapSphereNonAlloc(transform.position,Current.BurstRadius,statusTargets,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                var receiver=WeaponCollisionQueries.Receiver(statusTargets[i]);
                if(receiver==null||hits.Contains(receiver)||!(receiver is Component component))continue;
                var target=component.GetComponent<CombatStatusReceiver>();var health=component.GetComponent<CharacterVitals>();
                if(target==null||health==null||!health.Alive||health.Team==actor.Vitals.Team||!WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,component.transform.position+Vector3.up,gameObject,Physics.DefaultRaycastLayers))continue;
                hits.Add(receiver);if(EnemyStatusCatalogue.Apply(target,Current,gameObject,actor.Vitals.Team))StatusOffers++;
            }
        }
    }
}
