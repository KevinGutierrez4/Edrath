using Edrath.Character;
using UnityEngine;

namespace Edrath.Mandate
{
    [DisallowMultipleComponent, DefaultExecutionOrder(70)]
    public sealed class MandateActorBinding : MonoBehaviour, ICharacterAfflictions
    {
        CharacterVitals vitals;
        bool bound, demo;
        MandateHud hud;
        public MandateSession Session { get; private set; }
        public static event System.Action<MandateActorBinding> PresentationConnected, PresentationDisconnected;
        public CharacterVitals Vitals => vitals;
        public bool CanAct => bound && isActiveAndEnabled && vitals != null && vitals.Alive && Time.timeScale > 0;
        public float PhysicalDamageMultiplier => vitals != null && vitals.Alive ? Session.PhysicalMultiplier : 1;
        public float StaminaCostMultiplier => vitals != null && vitals.Alive ? Session.StaminaMultiplier : 1;
        public bool MagicBlocked => vitals != null && vitals.Alive && Session.Has(CurseEffect.ArcaneSilence);
        public void Configure(MandateSession session, bool technicalDemo = false)
        {
            Release(); Session = session ?? throw new System.ArgumentNullException(nameof(session));
            vitals = GetComponent<CharacterVitals>(); demo = technicalDemo;
            if (vitals == null) throw new System.InvalidOperationException("Mandate needs the existing character vitals.");
            if (isActiveAndEnabled) Connect();
        }
        void OnEnable() { if (Session != null) Connect(); }
        void Connect()
        {
            if (bound) return;
            if (vitals.Afflictions != null && !ReferenceEquals(vitals.Afflictions, this)) throw new System.InvalidOperationException("Affliction adapter already owned.");
            if (!Session.BindClock(this)) throw new System.InvalidOperationException("Only one actor may advance the Mandate session.");
            vitals.Afflictions = this; Session.Pain += Pain; vitals.Died += Context; vitals.Restored += Context;
            bound = true; Context(); hud = MandateHud.Create(this, demo);
            NotifyPresentation(PresentationConnected);
        }
        void Context() { if (Session != null) Session.SetAvailable(CanAct); }
        void Pain(float amount) { if (CanAct) vitals.ApplyInternalDamage(amount, Time.time); Context(); }
        void Update() { if (!bound) return; Context(); Session.Tick(Time.deltaTime); }
        public bool ReceiveFragment(string id) { Context(); return CanAct && Session.ReceiveFragment(id); }
        public bool Apply(string id, float delta, params CurseEffect[] effects) { Context(); return CanAct && Session.Apply(id, delta, effects); }
        public bool Purify(string id) { Context(); return CanAct && Session.Purify(id); }
        public bool Mitigate(string id, float amount) { Context(); return CanAct && Session.SetMitigation(id, amount); }
        public bool Issue(MandateOrder order) { Context(); return CanAct && Session.Issue(order); }
        public bool Decide(MandateChoice choice) { Context(); return CanAct && Session.Decide(choice); }
        public bool Notify(string id,string text,int priority=3) { Context(); return CanAct && Session.Notify(id,text,priority); }
        public float Incoming(DamageHit hit, float amount)
        {
            if (vitals == null || !vitals.Alive || !Session.Has(CurseEffect.ExposedMark) || hit.Source == null) return amount;
            var source = hit.Source.GetComponentInParent<CursedDamageSource>();
            return source != null && source.isActiveAndEnabled ? amount * Session.MarkMultiplier : amount;
        }
        void Release()
        {
            if (!bound) return;
            NotifyPresentation(PresentationDisconnected);
            Session.Pain -= Pain; Session.SetAvailable(false); Session.UnbindClock(this);
            if (vitals != null) { vitals.Died -= Context; vitals.Restored -= Context; if (ReferenceEquals(vitals.Afflictions, this)) vitals.Afflictions = null; }
            if (hud != null) Destroy(hud.gameObject); bound = false;
        }
        void OnDisable() => Release();
        void OnDestroy() => Release();
        void NotifyPresentation(System.Action<MandateActorBinding> observers)
        {
            if(observers==null)return;
            foreach(System.Action<MandateActorBinding> observer in observers.GetInvocationList())
                try{observer(this);}catch(System.Exception error){Debug.LogException(error);}
        }
    }
}
