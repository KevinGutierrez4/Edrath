using System;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    [DisallowMultipleComponent,RequireComponent(typeof(CharacterVitals))]
    public sealed class EnemyDefense:MonoBehaviour
    {
        private EnemyDefinition definition;private CharacterVitals vitals;private Func<DamageHit,float,float> previousFilter;private bool subscribed;
        public float Defense{get;private set;}
        public int DefenseBreaks{get;private set;}
        public int CriticalHitsReceived{get;private set;}
        float magicExposureUntil=float.NegativeInfinity;
        public bool MagicShieldWeakened=>Time.time<magicExposureUntil;
        public bool WeakenMagicShield(float seconds)
        {ResourcePool.RequireNonNegative(seconds,nameof(seconds));if(Time.timeScale<=0||vitals==null||!vitals.Alive||seconds<=0)return false;magicExposureUntil=Mathf.Max(magicExposureUntil,Time.time+seconds);return true;}
        public void Configure(EnemyDefinition data){definition=data;Defense=data.MaximumDefense;vitals=GetComponent<CharacterVitals>();if(isActiveAndEnabled)Subscribe();}
        private void OnEnable(){if(definition!=null)Subscribe();}
        private void Subscribe(){if(subscribed)return;previousFilter=vitals.DamageFilter;vitals.DamageFilter=Filter;vitals.Damaged+=OnDamaged;subscribed=true;}
        private void OnDisable(){if(!subscribed)return;if(vitals.DamageFilter==Filter)vitals.DamageFilter=previousFilter;vitals.Damaged-=OnDamaged;subscribed=false;}
        public bool RecoveryVulnerable=>definition!=null&&definition.Role==EnemyRole.Boss&&GetComponent<EnemyAttackController>()?.Stage==EnemyAttackStage.Recovery;
        private float Filter(DamageHit hit,float now)
        {
            float amount=(previousFilter?.Invoke(hit,now)??hit.Amount)*((hit.Kind&DamageKind.Magic)!=0?definition.MagicMultiplier:definition.PhysicalMultiplier);
            if(amount<=0)return 0;
            float before=Defense;Defense=Mathf.Max(0,Defense-hit.DefenseDamage);if(before>0&&Defense<=0)DefenseBreaks++;
            // A critical is already priced into DamageHit.Amount by WeaponCombat. Never multiply twice.
            bool recovery=GetComponent<EnemyAttackController>()?.Stage==EnemyAttackStage.Recovery;
            float armor=(hit.Kind&DamageKind.Magic)!=0?definition.MagicArmorMultiplier:definition.ArmoredDamageMultiplier;
            if((hit.Kind&DamageKind.Magic)!=0&&MagicShieldWeakened)armor=Mathf.Lerp(armor,1,.65f);
            if(recovery)armor=Mathf.Max(armor,RecoveryVulnerable?1:definition.RecoveryArmorMultiplier);
            float precise=recovery&&(hit.Kind&DamageKind.Precise)!=0?definition.PreciseRecoveryMultiplier:1;
            return amount*(Defense>0?armor:1)*precise;
        }
        private void OnDamaged(DamageHit hit,float amount){if((hit.Kind&DamageKind.Critical)!=0)CriticalHitsReceived++;}
    }
}
