using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    // An explicitly named test fixture, not production enemy AI or narrative content.
    [RequireComponent(typeof(CharacterVitals))]
    public sealed class WeaponTrainingTarget : MonoBehaviour
    {
        public float MaximumDefense = 50, ArmoredDamageMultiplier = .25f;
        public bool MoveInLane;
        public float LaneSpeed = 1, LaneExtent = 2;
        private CharacterVitals vitals; private Func<DamageHit, float, float> previousFilter;
        private Vector3 origin; private float laneTime;
        public float Defense { get; private set; }
        public float RootedUntil { get; private set; }
        public float StaggeredUntil { get; private set; }
        public bool Controlled => Time.time < Mathf.Max(RootedUntil, StaggeredUntil);
        public int DefenseBreaks { get; private set; }
        public int Hits { get; private set; }
        public DamageHit LastHit { get; private set; }
        public CharacterVitals Vitals => vitals;
        private void Awake() { vitals = GetComponent<CharacterVitals>(); origin = transform.position; ResetTarget(); }
        private void OnEnable() { previousFilter = vitals.DamageFilter; vitals.DamageFilter = Filter; vitals.Damaged += Damaged; vitals.Restored += ResetTarget; }
        private void OnDisable() { vitals.DamageFilter = previousFilter; vitals.Damaged -= Damaged; vitals.Restored -= ResetTarget; }
        public void SetDefense(float maximum)
        { ResourcePool.RequireNonNegative(maximum, nameof(maximum)); MaximumDefense = maximum; Defense = maximum; }
        private float Filter(DamageHit hit, float now)
        {
            float before = Defense; Defense = Mathf.Max(0, Defense - hit.DefenseDamage);
            if (before > 0 && Defense == 0) DefenseBreaks++;
            return (previousFilter?.Invoke(hit, now) ?? hit.Amount) * (Defense > 0 ? ArmoredDamageMultiplier : 1);
        }
        private void Damaged(DamageHit hit, float amount)
        {
            Hits++; LastHit = hit;
            if ((hit.Kind & DamageKind.Trap) != 0) RootedUntil = Mathf.Max(RootedUntil, Time.time + hit.StaggerSeconds);
            else StaggeredUntil = Mathf.Max(StaggeredUntil, Time.time + hit.StaggerSeconds);
        }
        public void ResetTarget() { Defense = MaximumDefense; RootedUntil = StaggeredUntil = float.NegativeInfinity; Hits = DefenseBreaks = 0; }
        private void Update()
        {
            if (!MoveInLane || Controlled || !vitals.Alive) return;
            laneTime += Time.deltaTime * LaneSpeed; transform.position = origin + Vector3.right * Mathf.Sin(laneTime) * LaneExtent;
        }
    }
}
