using System;
using UnityEngine;

namespace Edrath.Character
{
    [DefaultExecutionOrder(50), DisallowMultipleComponent]
    public sealed class CharacterVitals : MonoBehaviour, IDamageReceiver
    {
        [SerializeField] private CharacterGameplayProfile profile;
        [SerializeField] private int team = 1;
        private float protectionUntil = float.NegativeInfinity;
        public CharacterGameplayProfile Profile => profile;
        public ResourcePool Health { get; private set; }
        public ResourcePool Stamina { get; private set; }
        public ResourcePool Mana { get; private set; }
        public int Team => team;
        public bool Alive => Health != null && Health.Value > 0;
        public Func<bool> ActionInvulnerability { get; set; }
        public Func<DamageHit, bool> InterceptHit { get; set; }
        public Func<DamageHit, float, float> DamageFilter { get; set; }
        public ICharacterAfflictions Afflictions { get; set; }
        public ICombatDebuffs CombatDebuffs { get; set; }
        public bool MagicBlocked=>(Afflictions?.MagicBlocked??false)||(CombatDebuffs?.MagicBlocked??false);
        public Edrath.Inventory.InventoryRuntimeBinding Equipment { get; set; }
        public float StaminaCost(float amount) => amount * (Afflictions?.StaminaCostMultiplier ?? 1) * (CombatDebuffs?.StaminaCostMultiplier??1) * (Equipment!=null?Equipment.StaminaCostMultiplier:1);
        public int DamageEvents { get; private set; }
        public event Action<DamageHit, float> Damaged;
        public event Action<DamageHit, float> Avoided;
        public event Action Died;
        public event Action Restored;
        private void Awake() { if (profile != null) Configure(profile, team); }
        public void Configure(CharacterGameplayProfile rules, int teamId = 1)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules)); rules.Validate();
            profile = rules; team = teamId;
            Health = new ResourcePool(profile.MaximumHealth); Stamina = new ResourcePool(profile.MaximumStamina); Mana = new ResourcePool(profile.MaximumMana);
            protectionUntil = float.NegativeInfinity; DamageEvents = 0;
        }
        private void Update() => Tick(Time.deltaTime, Time.time);
        public void Tick(float deltaTime, float now)
        {
            if (!Alive) return;
            Stamina.TickRecovery(profile.StaminaRecovery, profile.StaminaRecoveryDelay, deltaTime, now);
            Mana.TickRecovery(profile.ManaRecovery*(Equipment?.Session?.IsWorn("forge.ring")==true?1.1f:1), profile.ManaRecoveryDelay, deltaTime, now);
        }
        public bool Receive(DamageHit hit) => ReceiveAt(hit, Time.time);
        public bool ReceiveAt(DamageHit hit, float now)
        {
            if (!Alive || (hit.SourceTeam != 0 && hit.SourceTeam == team) ||
                (hit.Source != null && hit.Source.transform.IsChildOf(transform)) || now < protectionUntil) return false;
            if (ActionInvulnerability?.Invoke() ?? false) { Avoided?.Invoke(hit, now); return false; }
            if (InterceptHit?.Invoke(hit) ?? false) return false;
            float filtered = DamageFilter?.Invoke(hit, now) ?? hit.Amount;
            filtered = Afflictions?.Incoming(hit, filtered) ?? filtered;
            if(Equipment!=null)filtered=Equipment.Incoming(hit,filtered);
            filtered=CombatDebuffs?.Incoming(hit,filtered)??filtered;
            ResourcePool.RequireNonNegative(filtered, "filteredDamage");
            float applied = Health.Drain(filtered, now); if (applied <= 0) return false;
            protectionUntil = now + profile.DamageProtection; DamageEvents++;
            Damaged?.Invoke(hit, applied);
            if (!Alive) Died?.Invoke();
            return true;
        }
        public void RestoreAtRest()
        {
            if (Health == null) return;
            Health.Fill(); Stamina.Fill(); Mana.Fill(); protectionUntil = float.NegativeInfinity;
            Restored?.Invoke();
        }
        // Internal punishment is not an incoming weapon: no parry, dodge or hit-protection bypass exploit.
        public float ApplyInternalDamage(float amount, float now)
        {
            ResourcePool.RequireNonNegative(amount, nameof(amount)); ResourcePool.RequireNonNegative(now, nameof(now));
            if (!Alive || Time.timeScale <= 0) return 0;
            float applied = Health.Drain(amount, now); if (applied <= 0) return 0;
            DamageEvents++; Damaged?.Invoke(new DamageHit(applied, kind:DamageKind.Magic), applied);
            if (!Alive) Died?.Invoke(); return applied;
        }
        const int RestSeconds=120;
        long nextRestUtc;
        public int RestRemaining => (int)Math.Ceiling(Math.Max(0,Math.Min(RestSeconds,(nextRestUtc-DateTime.UtcNow.Ticks)/(double)TimeSpan.TicksPerSecond)));
        // Prepare a detached snapshot. The live actor changes only after the atomic write succeeds.
        public bool PrepareRest(CharacterResourceSnapshot snapshot)
        {
            if(!Alive||RestRemaining>0||snapshot.health>=1&&snapshot.stamina>=1&&snapshot.mana>=1)return false;
            snapshot.health=Mathf.Min(1,snapshot.health+.25f);
            snapshot.stamina=Mathf.Min(1,snapshot.stamina+.25f);
            snapshot.mana=Mathf.Min(1,snapshot.mana+.25f);
            snapshot.nextRestUtc=DateTime.UtcNow.AddSeconds(RestSeconds).Ticks;
            return true;
        }
        public CharacterResourceSnapshot CaptureResources(float now) => new CharacterResourceSnapshot {
            nextRestUtc=this.nextRestUtc, health=Health.Fraction, stamina=Stamina.Fraction, mana=Mana.Fraction,
            staminaDelay=Mathf.Clamp(Stamina.LastSpentTime + profile.StaminaRecoveryDelay - now, 0, profile.StaminaRecoveryDelay),
            manaDelay=Mathf.Clamp(Mana.LastSpentTime + profile.ManaRecoveryDelay - now, 0, profile.ManaRecoveryDelay) };
        public void RestoreResources(CharacterResourceSnapshot saved, float now)
        {
            if (saved == null || profile == null) throw new ArgumentNullException(nameof(saved));
            saved.Validate(); ResourcePool.RequireNonNegative(now, nameof(now));
            nextRestUtc=Math.Max(nextRestUtc,Math.Clamp(saved.nextRestUtc,0L,DateTime.UtcNow.AddSeconds(RestSeconds).Ticks));
            Health.RestoreSnapshot(saved.health, now);
            Stamina.RestoreSnapshot(saved.stamina, now - profile.StaminaRecoveryDelay + Mathf.Min(saved.staminaDelay, profile.StaminaRecoveryDelay));
            Mana.RestoreSnapshot(saved.mana, now - profile.ManaRecoveryDelay + Mathf.Min(saved.manaDelay, profile.ManaRecoveryDelay));
            protectionUntil = float.NegativeInfinity;
            if (Alive) Restored?.Invoke(); else Died?.Invoke();
        }
    }
}
