using System;
using Edrath.InputSystem;
using Edrath.Player;
using UnityEngine;

namespace Edrath.Character
{
    public enum CharacterAction { None, Attack, Dodge, Hurt, Death, Charge }

    // Owns gameplay time and intent, never the Transform or Animator.
    [DefaultExecutionOrder(80), DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterVitals), typeof(ProtagonistController))]
    public sealed class CharacterActions : MonoBehaviour
    {
        private CharacterVitals vitals;
        private ProtagonistController actor;
        private Vector3 dodgeDirection;
        private float started, duration, dodgeReady = float.NegativeInfinity, clock;
        private Vector3 attackFacing;
        private float attackMovement;
        public CharacterAction Action { get; private set; }
        public float NormalizedTime => duration <= 0 ? 0 : Mathf.Clamp01((clock - started) / duration);
        public float Elapsed => Mathf.Max(0, clock - started);
        public bool Busy => Action != CharacterAction.None;
        public bool DodgeRecovery => Action == CharacterAction.None && clock < dodgeReady;
        public bool Invulnerable => Action == CharacterAction.Dodge && Elapsed >= vitals.Profile.DodgeInvulnerabilityStart && Elapsed <= vitals.Profile.DodgeInvulnerabilityEnd;
        public float LastDodgeTime { get; private set; } = float.NegativeInfinity;
        public int DodgeCount { get; private set; }
        public float MovementScale { get; set; } = 1;
        public float DodgeCostMultiplier { get; set; } = 1;
        public Vector3 PresentationFacing => (Action == CharacterAction.Attack || Action == CharacterAction.Charge) && attackFacing.sqrMagnitude > .0001f ? attackFacing : transform.forward;
        public Func<InputCommand, GameplayInputFrame, float, bool> CommandHandler { get; set; }
        public Func<bool> AttackCompletionReady { get; set; }
        public event Action<CharacterAction> Changed;
        private void Awake()
        {
            vitals = GetComponent<CharacterVitals>(); actor = GetComponent<ProtagonistController>();
            vitals.ActionInvulnerability = () => Invulnerable;
            vitals.Damaged += OnDamaged; vitals.Died += OnDied; vitals.Restored += ResetActions;
        }
        private void OnDestroy()
        {
            if (vitals == null) return;
            vitals.ActionInvulnerability = null; vitals.Damaged -= OnDamaged; vitals.Died -= OnDied; vitals.Restored -= ResetActions;
        }
        private void Update()
        {
            if (vitals.Profile == null || !actor.isActiveAndEnabled) return;
            Tick(Time.time);
            if (actor.InputSource == null) return;
            var commands = actor.InputSource.ConsumePressed();
            if (actor.InputSuspended) return;
            if (CommandHandler?.Invoke(commands, actor.InputSource.Frame, Time.time) ?? false) return;
            if ((commands & InputCommand.Dodge) != 0) TryDodge(actor.InputSource.Frame.Move, Time.time);
            else if ((commands & InputCommand.AttackBasic) != 0) TryAttack(vitals.Profile.UnarmedAttackDuration, Time.time);
        }
        public void Tick(float now)
        {
            if (float.IsNaN(now) || float.IsInfinity(now)) throw new ArgumentOutOfRangeException(nameof(now));
            clock = now;
            if (Action != CharacterAction.None && Action != CharacterAction.Death && Action != CharacterAction.Charge && now >= started + duration &&
                (Action != CharacterAction.Attack || (AttackCompletionReady?.Invoke() ?? true))) Set(CharacterAction.None, 0, now);
        }
        public bool TryDodge(Vector2 movement, float now)
        {
            Tick(now);
            if (!vitals.Alive || (vitals.CombatDebuffs?.ActionsLocked??false) || Busy || actor.InputSuspended || now < dodgeReady || !actor.Motor.Grounded || !vitals.Stamina.TrySpend(vitals.StaminaCost(vitals.Profile.DodgeCost * DodgeCostMultiplier), now)) return false;
            dodgeDirection = actor.ResolveMovementIntent(movement);
            if (dodgeDirection.sqrMagnitude < .0001f) dodgeDirection = actor.transform.forward;
            dodgeDirection = Vector3.ProjectOnPlane(dodgeDirection, Vector3.up).normalized;
            dodgeReady = now + vitals.Profile.DodgeCooldown; LastDodgeTime = now; DodgeCount++;
            Set(CharacterAction.Dodge, vitals.Profile.DodgeDuration, now); return true;
        }
        public bool TryAttack(float seconds, float now)
        {
            ResourcePool.RequireNonNegative(seconds, nameof(seconds)); if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            Tick(now); if (!vitals.Alive || (vitals.CombatDebuffs?.ActionsLocked??false) || Busy || DodgeRecovery || actor.InputSuspended) return false;
            Set(CharacterAction.Attack, seconds, now); return true;
        }
        public bool CanBeginAttack(float now) { Tick(now); return vitals.Alive && !(vitals.CombatDebuffs?.ActionsLocked??false) && !Busy && !DodgeRecovery && !actor.InputSuspended; }
        public bool TryBeginCharge(Vector3 facing, float now)
        {
            if (!CanBeginAttack(now)) return false; Set(CharacterAction.Charge, 1, now); ConfigureAttackMotion(facing, 0); return true;
        }
        public void CancelCharge(float now) { if (Action == CharacterAction.Charge) Set(CharacterAction.None, 0, now); }
        public void CancelPreparedAttack(float now)
        { if (Action == CharacterAction.Attack || Action == CharacterAction.Charge) Set(CharacterAction.None, 0, now); }
        public void ConfigureAttackMotion(Vector3 facing, float movement)
        {
            ResourcePool.RequireNonNegative(movement, nameof(movement)); if (movement > 1) throw new ArgumentOutOfRangeException(nameof(movement));
            attackFacing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized; attackMovement = movement;
        }
        public bool TryGetMotionOverride(out Vector3 velocity, out Vector3 facing)
            => TryGetMotionOverride(Vector3.zero, out velocity, out facing);
        public bool TryGetMotionOverride(Vector3 desiredVelocity, out Vector3 velocity, out Vector3 facing)
        {
            velocity = Vector3.zero; facing = Vector3.zero;
            if(vitals.CombatDebuffs?.ActionsLocked??false)return true;
            if (Action == CharacterAction.Dodge) { velocity = dodgeDirection * vitals.Profile.DodgeSpeed; facing = dodgeDirection; return true; }
            if (Action == CharacterAction.Attack) { velocity = desiredVelocity * attackMovement; facing = attackFacing; return true; }
            if (Action == CharacterAction.Charge) { facing = attackFacing; return true; }
            return Busy || DodgeRecovery || !vitals.Alive;
        }
        public void ResetActions()
        {
            dodgeReady = float.NegativeInfinity; dodgeDirection = Vector3.zero;
            Set(CharacterAction.None, 0, Time.time); if (actor != null) actor.ResetIntent();
        }
        private void OnDamaged(DamageHit hit, float amount) { if (vitals.Alive) Set(CharacterAction.Hurt, vitals.Profile.HurtDuration, Time.time); }
        private void OnDied() => Set(CharacterAction.Death, vitals.Profile.DeathDuration, Time.time);
        private void Set(CharacterAction next, float seconds, float now)
        {
            Action = next; started = clock = now; duration = seconds; attackFacing = Vector3.zero; attackMovement = 0; Changed?.Invoke(next);
        }
    }
}
