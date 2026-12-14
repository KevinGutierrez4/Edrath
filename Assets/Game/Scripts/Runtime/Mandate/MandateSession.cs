using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Edrath.Mandate
{
    // Session facts only: no actor, scene reference, device or wall clock is saved.
    public sealed class MandateSession
    {
        readonly MandateRules rules;
        MandateSaveState data = new MandateSaveState();
        readonly HashSet<string> processed = new HashSet<string>(StringComparer.Ordinal);
        readonly List<CurseEffectState> effects = new List<CurseEffectState>();
        readonly List<MandateDecision> decisions = new List<MandateDecision>();
        readonly HashSet<string> consequences = new HashSet<string>(StringComparer.Ordinal);
        readonly List<MandateMessage> messages = new List<MandateMessage>();
        object tickOwner;
        bool committing;
        long presentationSequence, presentationEpoch;
        public MandateRules Rules => rules;
        public bool Available { get; private set; } = true;
        public float Clock { get; private set; }
        public float Accumulation => data.accumulation;
        public float Mitigation => data.mitigation;
        public bool FragmentReceived => data.fragmentReceived;
        public MandateOrder PendingOrder => data.pendingOrder?.Copy();
        public bool AlreadyResisted => data.resistedPending;
        public MandateMessage CurrentMessage => messages.Count == 0 ? null : new MandateMessage { Id=messages[0].Id, Text=messages[0].Text, Priority=messages[0].Priority, Remaining=messages[0].Remaining };
        public int DecisionCount => decisions.Count;
        public event Action Changed;
        public event Action<float> Pain;
        public event Action<MandateDecision> DecisionCommitted;
        public event Action<int, bool> ThresholdCrossed;
        public event Action<CurseTransition> TransitionCommitted;
        public event Action PresentationReset;
        public MandateSession(MandateRules configuration) { rules = configuration ?? throw new ArgumentNullException(nameof(configuration)); rules.Validate(); }
        public void SetAvailable(bool value) => Available = value;
        public bool BindClock(object owner) { if (owner == null || tickOwner != null && !ReferenceEquals(owner, tickOwner)) return false; tickOwner = owner; return true; }
        public void UnbindClock(object owner) { if (ReferenceEquals(owner, tickOwner)) tickOwner = null; }
        public bool Has(CurseEffect effect) => effects.Exists(e => e.Kind == effect && e.Remaining > 0);
        public float Remaining(CurseEffect effect) => effects.Find(e => e.Kind == effect)?.Remaining ?? 0;
        public bool HasConsequence(string id) => consequences.Contains(id);
        public float PhysicalMultiplier => Has(CurseEffect.NumbHands) ? Mathf.Lerp(rules.Get(CurseEffect.NumbHands).Intensity, 1, Mitigation) : 1;
        public float StaminaMultiplier => Has(CurseEffect.ForcedExhaustion) ? Mathf.Lerp(rules.Get(CurseEffect.ForcedExhaustion).Intensity, 1, Mitigation) : 1;
        public float MarkMultiplier => Has(CurseEffect.ExposedMark) ? Mathf.Lerp(rules.Get(CurseEffect.ExposedMark).Intensity, 1, Mitigation) : 1;
        public float VisionIntensity => Has(CurseEffect.BrokenVision) ? rules.Get(CurseEffect.BrokenVision).Intensity * (1 - Mitigation) : 0;
        bool CanCommit => Available && !committing;
        bool TakeId(string id) { MandateSaveState.Id(id); if (processed.Contains(id) || processed.Count >= rules.EventLimit) return false; processed.Add(id); return true; }
        public bool ReceiveFragment(string id,string feedback=null)
        {
            if(feedback!=null&&(string.IsNullOrWhiteSpace(feedback)||feedback.Length>500))throw new ArgumentException("Bounded Fragment feedback required.");
            if (!CanCommit || FragmentReceived || !TakeId(id)) return false;
            data.fragmentReceived = true; Voice("fragment", feedback??"Fragmento recibido · intervención técnica del Mandato", 4); Changed?.Invoke(); return true;
        }
        public bool Apply(string id, float delta, params CurseEffect[] requested)
        {
            MandateSaveState.Number(delta, -1000000, 1000000);
            if (requested == null || requested.Any(e => !Enum.IsDefined(typeof(CurseEffect), e))) throw new ArgumentException("Canonical effects required.");
            if (!CanCommit || !FragmentReceived || !TakeId(id)) return false;
            committing = true;
            try
            {
                var signals=new List<CurseTransition>();
                float pain = ApplyCore(delta, requested, id, signals);
                Changed?.Invoke(); if (pain > 0) Pain?.Invoke(pain);
                Publish(signals); return true;
            }
            finally { committing = false; }
        }
        float ApplyCore(float delta, IEnumerable<CurseEffect> requested, string cause, List<CurseTransition> signals)
        {
            float previous = data.accumulation; data.accumulation = Mathf.Clamp(previous + delta, 0, rules.Maximum);
            var selected = new HashSet<CurseEffect>(requested);
            for (int i = 0; i < rules.Thresholds.Length; i++)
            {
                bool up = previous < rules.Thresholds[i] && data.accumulation >= rules.Thresholds[i];
                bool down = previous >= rules.Thresholds[i] && data.accumulation < rules.Thresholds[i];
                if (up) selected.Add(rules.ThresholdEffects[i]);
                if (up || down) ThresholdCrossed?.Invoke(i, up);
            }
            float pain = 0;
            foreach (var kind in selected.OrderBy(k => k))
            {
                var rule = rules.Get(kind); float remaining = rule.Seconds * (1 - Mitigation * .5f);
                var live = effects.Find(e => e.Kind == kind);
                if (live == null)
                {
                    effects.Add(new CurseEffectState { Kind=kind, Remaining=remaining });
                    signals.Add(new CurseTransition(++presentationSequence,CurseTransitionKind.Activated,1<<(int)kind,cause));
                }
                else live.Remaining = Mathf.Max(live.Remaining, remaining); // refresh, never additive penalties
                if (kind == CurseEffect.ObediencePain) pain = rule.Intensity * (1 - Mitigation);
                Voice("effect-" + kind, MandateRules.Label(kind), 2);
            }
            return pain;
        }
        public bool SetMitigation(string id, float value)
        {
            MandateSaveState.Number(value, 0, 1);
            if (!CanCommit || !FragmentReceived || !TakeId(id)) return false;
            float before=data.mitigation;
            data.mitigation = Mathf.Min(value, rules.MaximumMitigation);
            float after=data.mitigation;int mask=ReducedActiveEffects(before,after);long epoch=presentationEpoch;
            Changed?.Invoke();
            if(epoch==presentationEpoch&&mask!=0)Publish(new[]{new CurseTransition(++presentationSequence,CurseTransitionKind.Mitigated,mask,id,before,after)});
            return true;
        }
        int ReducedActiveEffects(float before,float after)
        {
            if(after<=before)return 0;
            int mask=0;
            foreach(var effect in effects)
            {
                float value=rules.Get(effect.Kind).Intensity;bool reduced=false;
                switch(effect.Kind)
                {
                    case CurseEffect.NumbHands:reduced=Mathf.Lerp(value,1,after)>Mathf.Lerp(value,1,before);break;
                    case CurseEffect.ForcedExhaustion:
                    case CurseEffect.ExposedMark:reduced=Mathf.Lerp(value,1,after)<Mathf.Lerp(value,1,before);break;
                    case CurseEffect.BrokenVision:reduced=value*(1-after)<value*(1-before);break;
                }
                if(reduced)mask|=1<<(int)effect.Kind;
            }
            return mask;
        }
        public bool Purify(string id) => Apply(id, -rules.PurifierReduction);
        public bool Notify(string id,string text,int priority=3)
        {
            MandateSaveState.Id(id);
            if(id.Length>240||string.IsNullOrWhiteSpace(text)||text.Length>1000||priority<0||priority>10)throw new ArgumentException("Bounded narrative message required.");
            if(!CanCommit||!FragmentReceived||!TakeId(id))return false;
            Voice("notice:"+id,text,priority);Changed?.Invoke();return true;
        }
        public bool Issue(MandateOrder order)
        {
            order?.Validate();
            if (order == null || !CanCommit || !FragmentReceived || data.pendingOrder != null || decisions.Exists(d => d.OrderId == order.Id)) return false;
            data.pendingOrder = order.Copy(); data.resistedPending = false;
            Voice("order-" + order.Id, (order.Technical ? "Orden técnica · " : "") + order.Prompt, 5); Changed?.Invoke(); return true;
        }
        public bool Decide(MandateChoice choice)
        {
            if (!Enum.IsDefined(typeof(MandateChoice), choice)) throw new ArgumentOutOfRangeException(nameof(choice));
            var order = data.pendingOrder;
            if (!CanCommit || order == null || decisions.Count >= rules.DecisionLimit || choice == MandateChoice.Resist && data.resistedPending) return false;
            if (!TakeId("decision:" + order.Id + ":" + choice)) return false;
            committing = true;
            try
            {
                var decision = new MandateDecision { OrderId=order.Id, Choice=choice, Consequence=choice == MandateChoice.Obey ? order.ObeyConsequence : order.ResistConsequence };
                decisions.Add(decision); if (!string.IsNullOrEmpty(decision.Consequence)) consequences.Add(decision.Consequence);
                if (choice == MandateChoice.Resist && order.Mandatory) data.resistedPending = true;
                else { data.pendingOrder = null; data.resistedPending = false; }
                var signals=new List<CurseTransition>();
                float pain = ApplyCore(choice == MandateChoice.Obey ? order.ObeyAccumulation : order.ResistAccumulation,
                    choice == MandateChoice.Obey ? Array.Empty<CurseEffect>() : order.ResistEffects,"decision:"+order.Id+":"+choice,signals);
                messages.RemoveAll(m=>m.Id=="order-"+order.Id);
                string feedback=choice==MandateChoice.Obey?order.ObeyFeedback:order.ResistFeedback+(order.Mandatory?" · la orden sigue pendiente":"");
                Voice("decision-" + order.Id + "-" + choice,feedback,6);
                Changed?.Invoke(); DecisionCommitted?.Invoke(new MandateDecision { OrderId=decision.OrderId, Choice=decision.Choice, Consequence=decision.Consequence });
                if (pain > 0) Pain?.Invoke(pain); Publish(signals); return true;
            }
            finally { committing = false; }
        }
        void Voice(string id, string text, int priority)
        {
            if (messages.Exists(m => m.Id == id)) return;
            if (messages.Count == 8)
            {
                int low = messages.FindLastIndex(m => m.Priority <= priority);
                if (low < 0) return; messages.RemoveAt(low);
            }
            var message = new MandateMessage { Id=id, Text=text, Priority=priority, Remaining=4 };
            int at = messages.FindIndex(m => m.Priority < priority); if (at < 0) messages.Add(message); else messages.Insert(at, message);
        }
        public void Tick(float delta)
        {
            MandateSaveState.Number(delta, 0, 3600); if (!Available || delta == 0) return;
            Clock += delta; bool changed = false;
            long epoch=presentationEpoch;List<CurseTransition> signals=null;
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                effects[i].Remaining -= delta;
                if (effects[i].Remaining <= 0)
                {
                    if(signals==null)signals=new List<CurseTransition>();
                    signals.Add(new CurseTransition(++presentationSequence,CurseTransitionKind.Expired,1<<(int)effects[i].Kind,"expiry"));
                    effects.RemoveAt(i); changed = true;
                }
            }
            if (messages.Count > 0) { messages[0].Remaining -= delta; if (messages[0].Remaining <= 0) {messages.RemoveAt(0);changed=true;} }
            if (changed) Changed?.Invoke();
            if(epoch==presentationEpoch&&signals!=null)Publish(signals);
        }
        void Publish(IEnumerable<CurseTransition> signals)
        {
            bool previous=committing;committing=true;
            try
            {
                foreach(var signal in signals)
                {
                    var observers=TransitionCommitted;if(observers==null)continue;
                    foreach(Action<CurseTransition> observer in observers.GetInvocationList())
                        try{observer(signal);}catch(Exception error){Debug.LogException(error);}
                }
            }
            finally{committing=previous;}
        }
        public MandateSaveState Capture()
        {
            var snapshot = new MandateSaveState { fragmentReceived=FragmentReceived, accumulation=Accumulation, mitigation=Mitigation,
                resistedPending=data.resistedPending, pendingOrder=data.pendingOrder?.Copy(), processedEvents=processed.ToArray(),
                effects=effects.Select(e => new CurseEffectState { Kind=e.Kind, Remaining=e.Remaining }).ToArray(), decisions=decisions.ToArray(), consequences=consequences.ToArray(), messages=messages.ToArray() };
            return snapshot.Copy();
        }
        public void Restore(MandateSaveState snapshot)
        {
            if (committing) throw new InvalidOperationException("Cannot restore during a decision.");
            var copy = (snapshot ?? new MandateSaveState()).Copy();
            copy.accumulation = Mathf.Min(copy.accumulation, rules.Maximum); copy.mitigation = Mathf.Min(copy.mitigation, rules.MaximumMitigation);
            data = copy; processed.Clear(); foreach (var id in copy.processedEvents) processed.Add(id);
            effects.Clear(); effects.AddRange(copy.effects); decisions.Clear(); decisions.AddRange(copy.decisions);
            consequences.Clear(); foreach (var id in copy.consequences) consequences.Add(id);
            messages.Clear(); messages.AddRange(copy.messages.OrderByDescending(m => m.Priority)); Clock = 0;
            presentationEpoch++;
            var reset=PresentationReset;
            if(reset!=null)foreach(Action observer in reset.GetInvocationList())try{observer();}catch(Exception error){Debug.LogException(error);}
            Changed?.Invoke(); // Rebuild modifiers only. Never replay pain or decisions on load.
        }
    }
}
