using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Weapons
{
    [DefaultExecutionOrder(110), DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterVitals), typeof(CharacterActions), typeof(WeaponWorld))]
    public sealed class WeaponCombat : MonoBehaviour
    {
        [SerializeField] private WeaponCatalogue catalogue;
        [SerializeField] private WeaponFxLibrary effects;
        [SerializeField] private Transform aimOrigin;
        private CharacterVitals vitals; private CharacterActions actions; private ProtagonistController actor; private WeaponWorld world;
        private WeaponSaveState state; private readonly float[] specialReady = new float[4]; private float trapReady;
        private Func<DamageHit, float, float> previousFilter;
        private readonly HashSet<IDamageReceiver> meleeHits = new HashSet<IDamageReceiver>();
        private float clock, chargeStarted, counterUntil = float.NegativeInfinity, blockStarted = float.NegativeInfinity;
        private float lastAxeBasic = float.NegativeInfinity, queuedUntil = float.NegativeInfinity;
        private int comboIndex = -1, consumedDodge = -1;
        private bool emitted, subscribed;
        private Vector3 trapPoint, attackOrigin;
        private WeaponAttackRules activeRules;
        private static ulong sequence;
        public WeaponCatalogue Catalogue => catalogue;
        public WeaponDefinition Definition => catalogue.Get(Equipped);
        public WeaponKind Equipped => (WeaponKind)state.Equipped;
        public AmmunitionReserve Ammunition { get; private set; }
        public WeaponProgression Progression { get; private set; }
        public WeaponWorld World => world;
        public WeaponMove Move { get; private set; }
        public bool ActiveAttack { get; private set; }
        public bool IsCharging => actions != null && actions.Action == CharacterAction.Charge;
        public bool Blocking { get; private set; }
        public float ChargeRatio => !IsCharging ? 0 : Mathf.Clamp01((clock - chargeStarted) / Definition.Strong.ChargeMaximum);
        public bool CounterAvailable => clock <= counterUntil;
        public Vector3 AttackDirection { get; private set; }
        public Vector3 Muzzle => aimOrigin != null ? aimOrigin.position : transform.position + Vector3.up * (actor.Settings.Height * catalogue.MuzzleHeightFraction);
        public int ComboStep => comboIndex + 1;
        // Read-only values from the committed action, including applied upgrades.
        public float CommittedReach => activeRules?.Range ?? 0;
        public float CommittedArc => activeRules?.ArcDegrees ?? 0;
        public float CommittedActiveSeconds => activeRules == null ? 0 : activeRules.Duration * (activeRules.ActiveEnd - activeRules.Windup);
        public Vector3 PlacedTrapPoint => trapPoint;
        public ulong AttackId { get; private set; }
        public int Activations { get; private set; }
        public int CriticalHits { get; private set; }
        public int Parries { get; private set; }
        public string LastMessage { get; private set; } = "Arma preparada.";
        public event Action EquippedChanged;
        // Presentation signals only; the existing action clock still owns release and defense.
        public event Action<WeaponCombat> AttackReleased;
        public event Action<DamageHit, bool> Defended;
        private void Awake()
        {
            vitals = GetComponent<CharacterVitals>(); actions = GetComponent<CharacterActions>(); actor = GetComponent<ProtagonistController>(); world = GetComponent<WeaponWorld>();
            if (catalogue == null) catalogue = Resources.Load<WeaponCatalogue>("WeaponCatalogueP0");
            if (catalogue == null) { Debug.LogError("Weapon catalogue missing."); enabled = false; return; }
            catalogue.Validate(); state = (Bootstrap.Instance != null ? Bootstrap.Instance.WeaponState : WeaponSaveState.New(WeaponKind.Staff, catalogue.StartingArrows)).Copy(); state.Validate();
            if (aimOrigin != null) aimOrigin.localPosition = Vector3.up * (actor.Settings.Height * catalogue.MuzzleHeightFraction);
            Ammunition = new AmmunitionReserve(catalogue.MaximumArrows, Mathf.Min(state.Arrows, catalogue.MaximumArrows)); Progression = new WeaponProgression(state, catalogue.Upgrades);
            for (int i = 0; i < 4; i++) specialReady[i] = Time.time + state.SpecialCooldownRemaining[i]; trapReady = Time.time + state.TrapCooldownRemaining;
            world.Configure(gameObject, catalogue, effects);
        }
        private void OnEnable()
        {
            if (catalogue == null || actions == null || subscribed) return;
            previousFilter = vitals.DamageFilter; vitals.DamageFilter = FilterIncoming; vitals.Avoided += OnAvoided; vitals.Restored += OnRest;vitals.Damaged+=OnHurtSound;
            actions.CommandHandler = HandleCommands; actions.Changed += ActionChanged; world.Offered += OnOffered; subscribed = true;
            actions.AttackCompletionReady = AttackCompletion;
        }
        private void OnDisable()
        {
            if (!subscribed) return; vitals.DamageFilter = previousFilter; vitals.Avoided -= OnAvoided; vitals.Restored -= OnRest;vitals.Damaged-=OnHurtSound;
            if (actions.CommandHandler == HandleCommands) actions.CommandHandler = null; actions.Changed -= ActionChanged; world.Offered -= OnOffered;
            if (actions.AttackCompletionReady == AttackCompletion) actions.AttackCompletionReady = null;
            actions.MovementScale = actions.DodgeCostMultiplier = 1; Blocking = ActiveAttack = false; actions.CancelCharge(Time.time); subscribed = false;
        }
        public bool Known(WeaponKind weapon) => state.Known[(int)weapon];
        public void UnlockForTraining(WeaponKind weapon) { state.Known[(int)weapon] = true; }
        public bool TryEquip(WeaponKind weapon)
        {
            if (!Enum.IsDefined(typeof(WeaponKind), weapon) || !Known(weapon) || !vitals.Alive || actions.Busy || Blocking) return Fail("No se puede cambiar de arma ahora.");
            state.Equipped = (int)weapon; comboIndex = -1; queuedUntil = float.NegativeInfinity; LastMessage = catalogue.Get(weapon).DisplayName; EquippedChanged?.Invoke(); return true;
        }
        public float SpecialRemaining(float now) => Mathf.Max(0, specialReady[(int)Equipped] - now);
        public WeaponSaveState CaptureState(float now)
        {
            var saved = state.Copy(); saved.Arrows = Ammunition.Count; Progression.WriteTo(saved);
            for (int i = 0; i < 4; i++) saved.SpecialCooldownRemaining[i] = Mathf.Max(0, specialReady[i] - now);
            saved.TrapCooldownRemaining = Mathf.Max(0, trapReady - now); saved.Validate(); return saved;
        }
        private bool Fail(string message) { LastMessage = message; return false; }
        public void RestoreState(WeaponSaveState saved,float now)
        {
            saved.Validate();actions.ResetActions();world.ClearTransients();state=saved.Copy();
            Ammunition=new AmmunitionReserve(catalogue.MaximumArrows,Mathf.Min(state.Arrows,catalogue.MaximumArrows));Progression=new WeaponProgression(state,catalogue.Upgrades);
            for(int i=0;i<4;i++)specialReady[i]=now+state.SpecialCooldownRemaining[i];trapReady=now+state.TrapCooldownRemaining;
            ActiveAttack=Blocking=false;emitted=false;comboIndex=-1;queuedUntil=counterUntil=float.NegativeInfinity;EquippedChanged?.Invoke();
        }
        private bool AttackCompletion() => !ActiveAttack || emitted;
        private Vector3 Aim(GameplayInputFrame input)
        {
            var aim = input.HasAim ? Vector3.ProjectOnPlane(input.Aim, Vector3.up) : transform.forward;
            return aim.sqrMagnitude > .0001f ? aim.normalized : transform.forward;
        }
        private bool HandleCommands(InputCommand pressed, GameplayInputFrame input, float now)
        {
            clock = now;
            if(vitals.CombatDebuffs?.ActionsLocked??false){Blocking=false;return true;}
            int technical = Progression.Level(Equipped, UpgradeBranch.Technical);
            actions.DodgeCostMultiplier = Equipped == WeaponKind.Rapier ? 1 - technical * catalogue.Upgrades.RapierDodgeCostReduction : 1;
            if ((pressed & InputCommand.Block) != 0) blockStarted = now;
            Blocking = vitals.Alive && !actions.Busy && (input.Held & InputCommand.Block) != 0;
            actions.MovementScale = Blocking ? catalogue.BlockMoveMultiplier : 1;
            if ((pressed & InputCommand.Dodge) != 0)
            {
                if (IsCharging && actor.Motor.Grounded && vitals.Stamina.CanSpend(vitals.StaminaCost(vitals.Profile.DodgeCost * actions.DodgeCostMultiplier))) actions.CancelCharge(now);
                if (actions.TryDodge(input.Move, now)) { Blocking = false; actions.MovementScale = 1; queuedUntil = float.NegativeInfinity; }
                return true;
            }
            if (IsCharging)
            {
                if ((input.Released & InputCommand.AttackStrong) != 0 || (input.Held & InputCommand.AttackStrong) == 0) ReleaseCharge(now);
                return true;
            }
            if (actions.Busy)
            {
                if (Equipped == WeaponKind.Axe && ActiveAttack && Move == WeaponMove.Basic && actions.NormalizedTime >= catalogue.ComboQueueStart && (pressed & InputCommand.AttackBasic) != 0)
                    queuedUntil = now + catalogue.ComboBufferTime;
                return true;
            }
            if (now <= queuedUntil) { queuedUntil = float.NegativeInfinity; TryUse(WeaponMove.Basic, AttackDirection, now); return true; }
            if ((pressed & InputCommand.AttackStrong) != 0)
            {
                if (Definition.ChargesStrong) BeginCharge(Aim(input), now); else TryUse(WeaponMove.Strong, Aim(input), now);
                if (IsCharging && (input.Held & InputCommand.AttackStrong) == 0) ReleaseCharge(now); return true;
            }
            // Rupture is a close-range strike in the actor's current facing. An orbiting
            // camera may look behind the actor; pressing Q must not reverse this swing.
            if ((pressed & InputCommand.Special) != 0) TryUse(WeaponMove.Special, Equipped == WeaponKind.Axe ? transform.forward : Aim(input), now);
            else if ((pressed & InputCommand.UseItem) != 0 && Equipped == WeaponKind.Bow) TryUse(WeaponMove.Trap, Aim(input), now);
            else if ((pressed & InputCommand.AttackBasic) != 0) TryUse(WeaponMove.Basic, Aim(input), now);
            return true;
        }
        public bool BeginCharge(Vector3 direction, float now)
        {
            if (Equipped == WeaponKind.Staff && vitals.MagicBlocked) return Fail("Silencio Arcano: conjuro bloqueado.");
            clock = now; if (!Definition.ChargesStrong || !actions.CanBeginAttack(now)) return Fail("No se puede cargar ahora.");
            var rules = Progression.Resolve(Definition, WeaponMove.Strong); if (!WeaponPayment.CanPay(vitals, Ammunition, rules)) return Fail("Recursos insuficientes para la carga.");
            AttackDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized; if (AttackDirection.sqrMagnitude < .001f) AttackDirection = transform.forward;
            if (!actions.TryBeginCharge(AttackDirection, now)) return false; chargeStarted = now; Move = WeaponMove.Strong; ActiveAttack = false;
            LastMessage = "Cargando: soltar ataque fuerte para disparar.";
            if(Equipped==WeaponKind.Bow)world.PlayFeedback(Edrath.Audio.GameAudioBank.Approved("bow-draw"),Muzzle,.55f,1);return true;
        }
        public bool ReleaseCharge(float now)
        {
            clock = now; if (!IsCharging) return false; float elapsed = now - chargeStarted; var definition = Definition;
            actions.CancelCharge(now); if (elapsed < definition.Strong.ChargeMinimum) return Fail("Carga demasiado breve; sin consumo.");
            return TryUse(WeaponMove.Strong, AttackDirection, now, Mathf.Clamp01(elapsed / definition.Strong.ChargeMaximum));
        }
        public bool TryUse(WeaponMove move, Vector3 direction, float now, float charge = 1)
        {
            clock = now; if (!actions.CanBeginAttack(now)) return Fail("Acción o recuperación en curso.");
            if (move == WeaponMove.Trap && Equipped != WeaponKind.Bow) return Fail("La trampa pertenece al arco.");
            if (move == WeaponMove.Special && now < specialReady[(int)Equipped] || move == WeaponMove.Trap && now < trapReady) return Fail("Habilidad en recuperación.");
            if (move == WeaponMove.Special && Equipped == WeaponKind.Rapier && !CounterAvailable) return Fail("Requiere parada precisa o golpe evadido.");
            var rules = Progression.Resolve(Definition, move); direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized; if (direction.sqrMagnitude < .001f) direction = transform.forward;
            if(vitals.Equipment!=null){rules.Damage*=vitals.Equipment.DamageMultiplier(Equipped==WeaponKind.Staff);rules.Mana*=vitals.Equipment.ManaCostMultiplier;if(Equipped==WeaponKind.Staff||Equipped==WeaponKind.Bow)direction=vitals.Equipment.ResolveAim(direction,Muzzle,rules.Range);}
            if ((Equipped == WeaponKind.Staff || rules.Mana > 0) && vitals.MagicBlocked) return Fail("Silencio Arcano: conjuro bloqueado.");
            int shotsNeeded = move == WeaponMove.Trap || Equipped == WeaponKind.Axe || Equipped == WeaponKind.Rapier ? 0 : Equipped == WeaponKind.Bow && move == WeaponMove.Special ? catalogue.RainArrows : 1;
            if (!world.CanLaunch(shotsNeeded) || move == WeaponMove.Trap && (!world.CanPlaceTrap || !FindTrapPoint(direction, rules.Range, out trapPoint))) return Fail("Sin espacio o suelo válido para la acción.");
            if (!WeaponPayment.CanPay(vitals, Ammunition, rules)) return Fail("Recursos insuficientes: resistencia, maná o flechas.");
            if (move == WeaponMove.Strong && Definition.ChargesStrong) rules.Damage *= Mathf.Lerp(rules.MinimumChargeDamage, 1, Mathf.Clamp01(charge));
            if (Equipped == WeaponKind.Axe && move == WeaponMove.Basic)
            {
                comboIndex = now - lastAxeBasic > catalogue.ComboResetTime ? 0 : (comboIndex + 1) % Definition.BasicComboMultipliers.Length;
                rules.Damage *= Definition.BasicComboMultipliers[comboIndex]; lastAxeBasic = now;
            }
            if (Equipped != WeaponKind.Staff) rules.Damage *= vitals.Afflictions?.PhysicalDamageMultiplier ?? 1;
            if (!actions.TryAttack(rules.Duration, now)) return false;
            if (!WeaponPayment.TryPay(vitals, Ammunition, rules, now)) throw new InvalidOperationException("Weapon payment changed during one main-thread commit.");
            activeRules = rules; AttackDirection = direction; attackOrigin = transform.position; Move = move; AttackId = ++sequence; ActiveAttack = true; emitted = false; meleeHits.Clear(); Activations++;
            actions.ConfigureAttackMotion(direction, rules.MoveMultiplier); Blocking = false; actions.MovementScale = 1;
            if (move == WeaponMove.Special) { specialReady[(int)Equipped] = now + rules.Cooldown; if (Equipped == WeaponKind.Rapier) counterUntil = float.NegativeInfinity; }
            if (move == WeaponMove.Trap) trapReady = now + rules.Cooldown;
            LastMessage = Definition.DisplayName + " · " + new[] { "básico", "fuerte", "especial", "trampa" }[(int)move]; return true;
        }
        private bool FindTrapPoint(Vector3 direction, float reach, out Vector3 point)
        {
            point = Vector3.zero; var from = transform.position + direction * reach + Vector3.up * 2;
            var hits = Physics.RaycastAll(from, Vector3.down, 4, actor.Settings.GroundLayers, QueryTriggerInteraction.Ignore); Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (WeaponCollisionQueries.IsOwner(hit.collider, gameObject) || hit.normal.y < .7f || WeaponCollisionQueries.Receiver(hit.collider) != null || Mathf.Abs(hit.point.y - transform.position.y) > actor.Settings.StepHeight + .1f) continue;
                if (!WeaponCollisionQueries.ClearOfSolids(Muzzle, hit.point + Vector3.up * .15f, gameObject, world.CollisionMask)) return false; point = hit.point; return true;
            }
            return false;
        }
        private void Update()
        {
            if (catalogue == null) return; clock = Time.time;
            if(vitals.CombatDebuffs?.ActionsLocked??false){Blocking=ActiveAttack=false;actions.CancelCharge(clock);actions.CancelPreparedAttack(clock);queuedUntil=float.NegativeInfinity;return;}
            if (Equipped == WeaponKind.Staff && vitals.MagicBlocked)
            {
                if (IsCharging) actions.CancelCharge(clock);
                if (ActiveAttack && !emitted) { ActiveAttack = false; actions.CancelPreparedAttack(clock); }
            }
            if (actor.InputSuspended || !vitals.Alive) { Blocking = false; actions.MovementScale = 1; queuedUntil = float.NegativeInfinity; }
            if (!ActiveAttack || actions.Action != CharacterAction.Attack || activeRules == null) return;
            float phase = actions.NormalizedTime; if (phase < activeRules.Windup) return;
            if (!emitted) world.PlaySound(Equipped, Move, Muzzle);
            if (Equipped == WeaponKind.Axe || Equipped == WeaponKind.Rapier)
            {
                bool first = !emitted;
                if (!emitted) { world.Ring(Muzzle, activeRules.Range, Equipped, AttackDirection, activeRules.ArcDegrees); emitted = true; AttackReleased?.Invoke(this); }
                if (first || phase <= activeRules.ActiveEnd) world.SweepMelee(Muzzle, AttackDirection, activeRules, vitals.Team, meleeHits, MakeHit, Equipped);
            }
            else if (!emitted)
            {
                emitted = true;
                AttackReleased?.Invoke(this);
                if (Move == WeaponMove.Trap) world.PlaceTrap(trapPoint, activeRules, MakeHit(trapPoint, AttackDirection));
                else if (Equipped == WeaponKind.Bow && Move == WeaponMove.Special)
                {
                    var center = attackOrigin + AttackDirection * catalogue.RainDistance;
                    for (int i = 0; i < catalogue.RainArrows; i++)
                    {
                        var offset = i == 0 ? Vector3.zero : Quaternion.AngleAxis((i - 1) * 360f / (catalogue.RainArrows - 1), Vector3.up) * Vector3.right * catalogue.RainRadius;
                        var origin = center + offset + Vector3.up * catalogue.RainHeight;
                        world.Launch(origin, Vector3.down, activeRules, MakeHit(origin, Vector3.down, ++sequence), Equipped);
                    }
                }
                else
                {
                    var launchDirection=world.PlayerProjectileElevation(Muzzle,AttackDirection,activeRules.Range,vitals.Team);
                    world.Launch(Muzzle,launchDirection,activeRules,MakeHit(Muzzle,launchDirection),Equipped);
                }
            }
        }
        private DamageHit MakeHit(Vector3 point, Vector3 direction) => MakeHit(point, direction, AttackId);
        private DamageHit MakeHit(Vector3 point, Vector3 direction, ulong id)
        {
            var kind = Equipped == WeaponKind.Staff ? DamageKind.Magic : DamageKind.Physical;
            if (Equipped == WeaponKind.Rapier) kind |= DamageKind.Precise;
            if (Equipped == WeaponKind.Axe && Move == WeaponMove.Special) kind |= DamageKind.Rupture;
            if (Move == WeaponMove.Trap) kind |= DamageKind.Trap; else if (Equipped == WeaponKind.Staff || Equipped == WeaponKind.Bow) kind |= DamageKind.Projectile;
            float damage = activeRules.Damage;
            if (Equipped == WeaponKind.Rapier && actions.DodgeCount != consumedDodge && clock - actions.LastDodgeTime <= catalogue.DodgeCriticalWindow)
            { damage *= catalogue.DodgeCriticalMultiplier + Progression.Level(Equipped, UpgradeBranch.Offensive) * catalogue.Upgrades.RapierCritical; kind |= DamageKind.Critical; }
            return new DamageHit(damage, gameObject, vitals.Team, id, direction, point, activeRules.DefenseDamage, kind, activeRules.StaggerSeconds);
        }
        private void OnOffered(IDamageReceiver target, DamageHit hit, bool accepted)
        { if (accepted && (hit.Kind & DamageKind.Critical) != 0) { consumedDodge = actions.DodgeCount; CriticalHits++; } }
        private float FilterIncoming(DamageHit hit, float now)
        {
            float amount = previousFilter?.Invoke(hit, now) ?? hit.Amount; if (!Blocking || actions.Busy || !vitals.Alive) return amount;
            var toward = Vector3.ProjectOnPlane(hit.Source != null ? hit.Source.transform.position - transform.position : -hit.Direction, Vector3.up);
            if (toward.sqrMagnitude < .001f || Vector3.Dot(transform.forward, toward.normalized) < .25f) return amount;
            if (!vitals.Stamina.TrySpend(vitals.StaminaCost(catalogue.BlockBaseCost + hit.Amount * catalogue.BlockCostPerDamage), now)) return amount;
            if (now - blockStarted <= catalogue.PerfectBlockWindow)
            { Parries++; OpenCounter(now); world.Ring(Muzzle, .5f, WeaponKind.Rapier);world.PlayFeedback(Edrath.Audio.GameAudioBank.Approved("parry"),Muzzle,.65f,1); Defended?.Invoke(hit, true); return 0; }
            world.PlayFeedback(Edrath.Audio.GameAudioBank.Approved("block"),Muzzle,.55f,1);
            Defended?.Invoke(hit, false);
            return amount * catalogue.BlockDamageMultiplier;
        }
        private void OnAvoided(DamageHit hit, float now) { if (actions.Action == CharacterAction.Dodge) OpenCounter(now); }
        private float hurtSoundReady;
        private void OnHurtSound(DamageHit hit,float amount){if(amount<=0||Time.time<hurtSoundReady)return;hurtSoundReady=Time.time+.2f;world.PlayFeedback(Edrath.Audio.GameAudioBank.Approved("hero-effort"),Muzzle,.48f,1);}
        private void OpenCounter(float now) => counterUntil = now + catalogue.CounterWindow + Progression.Level(WeaponKind.Rapier, UpgradeBranch.Technical) * catalogue.Upgrades.RapierCounterWindow;
        private void ActionChanged(CharacterAction next) { if (next != CharacterAction.Attack && next != CharacterAction.Charge) { ActiveAttack = false; meleeHits.Clear(); } }
        private void OnRest() { Blocking = ActiveAttack = false; queuedUntil = counterUntil = float.NegativeInfinity; consumedDodge = actions.DodgeCount; actions.MovementScale = 1; world.ClearTransients(); }
    }
}
