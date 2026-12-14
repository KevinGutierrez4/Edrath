using System;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemyPerception : MonoBehaviour
    {
        private EnemyDefinition rules;
        private CharacterVitals target;
        private float nextSense;
        private static int budgetFrame, budgetUsed;
        private readonly EnemyCombatObserver combatObserver=new EnemyCombatObserver();
        private CombatBalanceSettings combatSettings;
        public EnemyCombatObservation CombatObservation=>combatObserver.Read(Visible,Time.time,combatSettings!=null?combatSettings.ObservationMemory:1.25f);
        public bool Visible { get; private set; }
        public bool HasKnownPosition { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public float LastSeenAt { get; private set; } = float.NegativeInfinity;
        public uint ThreatRevision { get; private set; }
        public int Casts { get; private set; }
        public int Deferred { get; private set; }
        public string SightReason { get; private set; } = "NotSampled";
        public bool HasMemory => rules != null && HasKnownPosition && Time.time - LastSeenAt <= rules.MemorySeconds;

        public void Configure(EnemyDefinition profile, CharacterVitals subject)
        {
            rules = profile != null ? profile : throw new ArgumentNullException(nameof(profile));
            target = subject;
            combatSettings=Resources.Load<CombatBalanceSettings>("CombatBalanceP0");combatObserver.Bind(subject);
            Forget();
            nextSense = Time.time + ((GetEntityId().GetHashCode() & 0x7fffffff) % 7) * .014f;
        }

        public void Sample(Vector3 home)
        {
            if (rules == null || Time.timeScale <= 0 || Time.time < nextSense) return;
            nextSense = Time.time + rules.DecisionInterval;
            if (target == null || !target.Alive) { LoseSight("NoLivingTarget"); return; }
            Vector3 point = target.transform.position;
            Vector3 delta = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            float range = Visible ? rules.KeepSightRange : rules.SightRange;
            if(target.Equipment!=null)range*=target.Equipment.DetectionMultiplier;
            float angle = Visible ? rules.KeepSightAngle : rules.SightAngle;
            float territory = rules.LeashRadius * (Visible ? 1 : .9f);
            if (Vector3.ProjectOnPlane(point - home, Vector3.up).sqrMagnitude > territory * territory)
            { LoseSight("OutsideTerritory"); return; }
            if (delta.sqrMagnitude > range * range) { LoseSight("OutsideRange"); return; }
            if (delta.sqrMagnitude > .0001f && Vector3.Dot(transform.forward, delta.normalized) < Mathf.Cos(angle * .5f * Mathf.Deg2Rad))
            { LoseSight("OutsideCone"); return; }
            if (budgetFrame != Time.frameCount) { budgetFrame = Time.frameCount; budgetUsed = 0; }
            if (budgetUsed >= 64)
            {
                // Stale visibility must never authorize an attack through newly introduced cover.
                LoseSight("Deferred"); Deferred++; return;
            }
            budgetUsed++; Casts++;
            var eye = transform.position + Vector3.up * (rules.Height * .7f);
            if (!WeaponCollisionQueries.ClearOfSolids(eye, point + Vector3.up, gameObject, Physics.DefaultRaycastLayers))
            { LoseSight("Occluded"); return; }
            Visible = true; HasKnownPosition = true; SightReason = "Seen"; LastKnownPosition = point; LastSeenAt = Time.time;
            combatObserver.Sample(Time.time,combatSettings!=null?combatSettings.ObservationReaction:rules.ReactionSeconds);
        }
        private void LoseSight(string reason){Visible=false;SightReason=reason;combatObserver.LostSight();}

        public void ThreatDirection(Vector3 incoming)
        {
            if (rules == null) return;
            var direction = Vector3.ProjectOnPlane(incoming, Vector3.up);
            if (direction.sqrMagnitude < .0001f) return;
            // A hit reveals a direction, never an occluded attacker's live position.
            LastKnownPosition = transform.position - direction.normalized * 2;
            LastSeenAt = Time.time; HasKnownPosition = true; ThreatRevision++;
        }

        public void Forget()
        {
            Visible = false; HasKnownPosition = false; LastSeenAt = float.NegativeInfinity;
            combatObserver.Clear();
        }
    }
}
