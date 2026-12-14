using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    public static class WeaponCollisionQueries
    {
        public static bool IsOwner(Collider collider, GameObject owner) => owner != null && collider.transform.IsChildOf(owner.transform);
        public static bool DamageSurface(Collider collider) => collider != null && (collider.GetComponentInParent<CombatBodyVolume>() == null || collider.isTrigger && collider.GetComponent<CombatHurtboxVolume>() != null);
        public static IDamageReceiver Receiver(Collider collider) => collider.GetComponentInParent<IDamageReceiver>();
        public static bool Eligible(IDamageReceiver receiver, int team) => receiver != null && receiver.Alive && (team == 0 || receiver.Team != team);
        public static bool ClearOfSolids(Vector3 from, Vector3 to, GameObject owner, int mask)
        {
            foreach (var overlap in Physics.OverlapSphere(from, .01f, mask, QueryTriggerInteraction.Ignore))
                if (!IsOwner(overlap, owner) && Receiver(overlap) == null) return false;
            var delta = to - from; if (delta.sqrMagnitude < .000001f) return true;
            foreach (var hit in Physics.RaycastAll(from, delta.normalized, delta.magnitude, mask, QueryTriggerInteraction.Ignore))
                if (!IsOwner(hit.collider, owner) && Receiver(hit.collider) == null) return false;
            return true;
        }
        public static DamageHit At(DamageHit hit, Vector3 point, Vector3 direction) => new DamageHit(hit.Amount, hit.Source, hit.SourceTeam,
            hit.AttackId, direction, point, hit.DefenseDamage, hit.Kind, hit.StaggerSeconds);
    }
}
