using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Mandate
{
    [Serializable] public sealed class MandateOrder
    {
        public string Id, Prompt;
        public bool Mandatory, Technical = true;
        public float ObeyAccumulation, ResistAccumulation = 15;
        public CurseEffect[] ResistEffects = { CurseEffect.ObediencePain, CurseEffect.NumbHands };
        public string ObeyConsequence = "order-accepted", ResistConsequence = "resistance-recorded";
        public string ObeyFeedback = "Obediencia registrada", ResistFeedback = "Resistencia registrada";
        public void Validate()
        {
            MandateSaveState.Id(Id);
            if (Id.Length > 200) throw new InvalidDataException("Order id exceeds decision namespace budget.");
            if (string.IsNullOrWhiteSpace(Prompt) || Prompt.Length > 1000) throw new InvalidDataException("Order prompt required.");
            MandateSaveState.Number(ObeyAccumulation, -1000000, 1000000); MandateSaveState.Number(ResistAccumulation, -1000000, 1000000);
            if (ResistEffects == null || ResistEffects.Length > 6) throw new InvalidDataException("Invalid order effects.");
            foreach (var e in ResistEffects) if (!Enum.IsDefined(typeof(CurseEffect), e)) throw new InvalidDataException("Unknown effect.");
            if (!string.IsNullOrEmpty(ObeyConsequence)) MandateSaveState.Id(ObeyConsequence);
            if (!string.IsNullOrEmpty(ResistConsequence)) MandateSaveState.Id(ResistConsequence);
            if(string.IsNullOrWhiteSpace(ObeyFeedback)||ObeyFeedback.Length>500||string.IsNullOrWhiteSpace(ResistFeedback)||ResistFeedback.Length>500)throw new InvalidDataException("Bounded decision feedback required.");
        }
        public MandateOrder Copy() => JsonUtility.FromJson<MandateOrder>(JsonUtility.ToJson(this));
    }
    [Serializable] public sealed class CurseEffectState { public CurseEffect Kind; public float Remaining; }
    [Serializable] public sealed class MandateDecision { public string OrderId, Consequence; public MandateChoice Choice; }
    [Serializable] public sealed class MandateMessage { public string Id, Text; public int Priority; public float Remaining; }

    [Serializable] public sealed class MandateSaveState
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public bool fragmentReceived, resistedPending;
        public float accumulation, mitigation;
        public CurseEffectState[] effects = Array.Empty<CurseEffectState>();
        public string[] processedEvents = Array.Empty<string>(), consequences = Array.Empty<string>();
        public MandateDecision[] decisions = Array.Empty<MandateDecision>();
        // JsonUtility inline classes cannot represent null reliably. Zero/one arrays can.
        public MandateOrder[] pendingOrders = Array.Empty<MandateOrder>();
        public MandateOrder pendingOrder { get => pendingOrders != null && pendingOrders.Length == 1 ? pendingOrders[0] : null; set => pendingOrders = value == null ? Array.Empty<MandateOrder>() : new[]{value}; }
        public MandateMessage[] messages = Array.Empty<MandateMessage>();
        public static void Number(float value, float min, float max)
        { if (!float.IsFinite(value) || value < min || value > max) throw new InvalidDataException("Invalid Mandate numeric data."); }
        public static void Id(string value)
        { if (string.IsNullOrWhiteSpace(value) || value.Length > 256 || value != value.Trim()) throw new InvalidDataException("Stable bounded id required."); }
        public void Validate()
        {
            if (version != CurrentVersion) throw new InvalidDataException("Unsupported Mandate save version.");
            Number(accumulation, 0, 1000000); Number(mitigation, 0, .95f);
            if (effects == null || effects.Length > 6 || processedEvents == null || processedEvents.Length > 8192 ||
                decisions == null || decisions.Length > 2048 || consequences == null || consequences.Length > 2048 || messages == null || messages.Length > 8 || pendingOrders == null || pendingOrders.Length > 1 || pendingOrders.Length == 1 && pendingOrders[0] == null)
                throw new InvalidDataException("Invalid Mandate collections.");
            var kinds = new HashSet<CurseEffect>();
            foreach (var e in effects)
            {
                if (e == null || !Enum.IsDefined(typeof(CurseEffect), e.Kind) || !kinds.Add(e.Kind)) throw new InvalidDataException("Duplicate/invalid effect.");
                Number(e.Remaining, .000001f, 3600);
            }
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in processedEvents) { Id(id); if (!ids.Add(id)) throw new InvalidDataException("Duplicate event id."); }
            ids.Clear(); foreach (var id in consequences) { Id(id); if (!ids.Add(id)) throw new InvalidDataException("Duplicate consequence."); }
            ids.Clear();
            foreach (var d in decisions)
            {
                if (d == null || !Enum.IsDefined(typeof(MandateChoice), d.Choice)) throw new InvalidDataException("Invalid decision.");
                Id(d.OrderId); if (!ids.Add(d.OrderId + ":" + d.Choice)) throw new InvalidDataException("Duplicate decision.");
                if (!string.IsNullOrEmpty(d.Consequence)) Id(d.Consequence);
            }
            pendingOrder?.Validate();
            if (resistedPending && (pendingOrder == null || !pendingOrder.Mandatory)) throw new InvalidDataException("Invalid pending resistance.");
            if(!fragmentReceived&&(accumulation!=0||mitigation!=0||effects.Length!=0||processedEvents.Length!=0||decisions.Length!=0||consequences.Length!=0||messages.Length!=0||pendingOrder!=null))
                throw new InvalidDataException("Curse facts require the Fragment.");
            if(pendingOrder!=null)
            {
                bool resisted=Array.Exists(decisions,d=>d.OrderId==pendingOrder.Id&&d.Choice==MandateChoice.Resist);
                if(resisted!=resistedPending||Array.Exists(decisions,d=>d.OrderId==pendingOrder.Id&&d.Choice==MandateChoice.Obey))throw new InvalidDataException("Pending order conflicts with decision history.");
            }
            ids.Clear();
            foreach (var m in messages)
            {
                if (m == null) throw new InvalidDataException("Invalid voice message.");
                Id(m.Id); if (!ids.Add(m.Id) || string.IsNullOrWhiteSpace(m.Text) || m.Text.Length > 1200 || m.Priority < 0 || m.Priority > 10) throw new InvalidDataException("Invalid voice queue.");
                Number(m.Remaining, .000001f, 60);
            }
        }
        public MandateSaveState Copy() { Validate(); return JsonUtility.FromJson<MandateSaveState>(JsonUtility.ToJson(this)); }
    }
}
