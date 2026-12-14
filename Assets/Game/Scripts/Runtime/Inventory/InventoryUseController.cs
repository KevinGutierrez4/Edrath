using System;
using Edrath.Character;
using Edrath.Mandate;
using UnityEngine;

namespace Edrath.Inventory
{
    public enum InventoryUsePhase { Idle, Preparing, Recovery }
    // Item timing is independent of HUD refresh. Delivery adapters use the existing status,
    // projectile, perception and knockback owners; this component never moves an actor.
    [DisallowMultipleComponent,RequireComponent(typeof(CharacterVitals),typeof(CharacterActions))]
    public sealed class InventoryUseController : MonoBehaviour
    {
        CharacterVitals vitals;CharacterActions actions;MandateActorBinding mandate;
        string prepared;float remaining;
        public InventorySession Inventory { get; private set; }
        public InventoryUsePhase Phase { get; private set; }
        public Func<bool> InCombat;
        public Func<bool> HasPoison,RemovePoison;
        public Func<ItemEffect,bool> CanCast,Cast;
        public event Action<ItemEffect> Committed;
        public int Uses { get; private set; }
        public int Cancellations { get; private set; }
        public void Configure(InventorySession inventory)
        {
            Unsubscribe();Inventory=inventory??throw new ArgumentNullException(nameof(inventory));
            vitals=GetComponent<CharacterVitals>();actions=GetComponent<CharacterActions>();mandate=GetComponent<MandateActorBinding>();
            if(isActiveAndEnabled)Subscribe();
        }
        void OnEnable(){if(Inventory!=null)Subscribe();}
        void Subscribe(){vitals.Died+=Cancel;vitals.Restored+=Cancel;vitals.Damaged+=Damaged;}
        void Unsubscribe(){if(vitals!=null){vitals.Died-=Cancel;vitals.Restored-=Cancel;vitals.Damaged-=Damaged;}Cancel();}
        void OnDisable()=>Unsubscribe();
        void Damaged(DamageHit hit,float amount)=>Cancel();
        public bool CanUse(string id)=>Inventory!=null&&ItemCatalogue.Exists(id)&&Available(id)&&!actions.Busy&&Inventory.UseCooldown<=0&&Phase==InventoryUsePhase.Idle;
        public bool TryUse(string id)
        {
            if(Inventory==null||!ItemCatalogue.Exists(id)||!Available(id)||actions.Busy||Inventory.UseCooldown>0||Phase!=InventoryUsePhase.Idle)return false;
            if(!actions.TryAttack(.8f,Time.time))return false;
            actions.ConfigureAttackMotion(transform.forward,0);prepared=id;remaining=.35f;Phase=InventoryUsePhase.Preparing;return true;
        }
        // Explain a rejected use without queuing another action or spending an item.
        internal string UnavailableHint(ItemEffect effect)
        {
            if(Phase==InventoryUsePhase.Preparing)return "Usando…";
            if(!vitals.Alive)return "Sin vida";
            if(Time.timeScale<=0)return "En pausa";
            if(Inventory.UseCooldown>0)return "Espera "+Mathf.CeilToInt(Inventory.UseCooldown)+" s";
            if(Phase==InventoryUsePhase.Recovery||actions.Busy)return "En acción";
            switch(effect)
            {
                case ItemEffect.Health:return "Vida llena";
                case ItemEffect.Mana:return "Maná lleno";
                case ItemEffect.Stamina:return "Resistencia llena";
                case ItemEffect.Antidote:return "Sin veneno";
                case ItemEffect.Thermal:
                case ItemEffect.Concentration:return "Efecto activo";
                case ItemEffect.Purify:
                    if(mandate==null||!mandate.CanAct)return "Mandato inactivo";
                    if(!mandate.Session.FragmentReceived)return "Falta el Fragmento";
                    return "Sin corrupción";
                case ItemEffect.Ration:return (InCombat?.Invoke()??true)?"Fuera de combate":"Recursos llenos";
                default:return "No disponible";
            }
        }
        bool Available(string id)
        {
            if(Time.timeScale<=0||!vitals.Alive||Inventory.Count(id)<=0)return false;
            switch(ItemCatalogue.Get(id).Effect)
            {
                case ItemEffect.Health:return vitals.Health.Fraction<1;
                case ItemEffect.Stamina:return vitals.Stamina.Fraction<1;
                case ItemEffect.Mana:return vitals.Mana.Fraction<1;
                case ItemEffect.Antidote:return HasPoison?.Invoke()??false;
                case ItemEffect.Thermal:return !Inventory.Thermal;
                case ItemEffect.Concentration:return !Inventory.Focused;
                case ItemEffect.Purify:return mandate!=null&&mandate.CanAct&&mandate.Session.FragmentReceived&&mandate.Session.Accumulation>0;
                case ItemEffect.Ration:return !(InCombat?.Invoke()??true)&&(vitals.Health.Fraction<1||vitals.Stamina.Fraction<1||vitals.Mana.Fraction<1);
                case ItemEffect.None:return false;
                default:return CanCast?.Invoke(ItemCatalogue.Get(id).Effect)??false;
            }
        }
        void Update()=>Tick(Time.deltaTime);
        public void Tick(float delta)
        {
            ResourcePool.RequireNonNegative(delta,nameof(delta));if(Inventory==null||Time.timeScale<=0||!vitals.Alive)return;
            Inventory.Tick(delta);if(Phase==InventoryUsePhase.Idle)return;
            remaining-=delta;if(remaining>0)return;
            if(Phase==InventoryUsePhase.Recovery){Phase=InventoryUsePhase.Idle;return;}
            if(!Available(prepared)){Cancel();return;}
            var effect=ItemCatalogue.Get(prepared).Effect;
            if(!Inventory.Consume(prepared)){Cancel();return;}
            bool applied=Apply(effect);
            if(!applied){Inventory.Acquire(prepared,1);Cancel();return;}
            Uses++;Inventory.CommitUse(effect);prepared=null;Phase=InventoryUsePhase.Recovery;remaining=.45f;if(Committed!=null)foreach(Action<ItemEffect> observer in Committed.GetInvocationList())try{observer(effect);}catch(Exception error){Debug.LogException(error);}
        }
        bool Apply(ItemEffect effect)
        {
            switch(effect)
            {
                case ItemEffect.Health:return vitals.Health.Restore(45)>0;
                case ItemEffect.Stamina:return vitals.Stamina.Restore(55)>0;
                case ItemEffect.Mana:return vitals.Mana.Restore(40)>0;
                case ItemEffect.Antidote:return RemovePoison?.Invoke()??false;
                case ItemEffect.Thermal:case ItemEffect.Concentration:return true;
                case ItemEffect.Purify:return mandate.Purify("inventory:purifier:"+Guid.NewGuid().ToString("N"));
                case ItemEffect.Ration:vitals.Health.Restore(20);vitals.Stamina.Restore(25);vitals.Mana.Restore(15);return true;
                default:return Cast?.Invoke(effect)??false;
            }
        }
        public void Cancel()
        {
            if(Phase==InventoryUsePhase.Preparing){Cancellations++;if(actions!=null)actions.CancelPreparedAttack(Time.time);}
            prepared=null;Phase=InventoryUsePhase.Idle;remaining=0;
        }
    }
}
