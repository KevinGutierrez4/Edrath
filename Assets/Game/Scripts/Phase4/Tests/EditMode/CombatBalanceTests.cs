using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Enemies.Tests
{
    public class CombatBalanceTests
    {
        EnemyDefinition Profile(EnemyRole role)=>AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/Phase4Demo/"+role+".asset");
        [Test] public void PersistedPacingAndProfilesOfferBoundedReactionAndCounterplay()
        {
            var settings=Resources.Load<CombatBalanceSettings>("CombatBalanceP0");Assert.That(settings,Is.Not.Null);Assert.DoesNotThrow(settings.Validate);
            foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))
            {
                var p=Profile(role);p.Validate();foreach(var a in p.Attacks){Assert.That(a.Windup,Is.GreaterThanOrEqualTo(.6f));Assert.That(a.Recovery,Is.GreaterThanOrEqualTo(.5f));}
                if(p.MaximumDefense>0){Assert.That(p.MagicArmorMultiplier,Is.GreaterThan(p.ArmoredDamageMultiplier));Assert.That(p.RecoveryArmorMultiplier,Is.EqualTo(1));Assert.That(p.PreciseRecoveryMultiplier,Is.GreaterThan(1));}
            }
            var support=Profile(EnemyRole.Support);var heal=support.Attacks.Single(a=>a.Delivery==EnemyDelivery.HealAllies);
            Assert.That(heal.Damage/(heal.Windup+heal.ActiveSeconds+heal.Recovery+heal.Cooldown),Is.LessThan(1.5f));
            var boss=Profile(EnemyRole.Boss);Assert.That(boss.Attacks.Single(a=>a.MinimumPhase==2).Recovery,Is.GreaterThanOrEqualTo(2));
        }
        [Test] public void DamageKindsAndCriticalsArePricedOnceAndRuptureStillBreaksArmor()
        {
            foreach(var role in new[]{EnemyRole.Armored,EnemyRole.Elite,EnemyRole.Boss})
            {
                var p=Profile(role);var root=new GameObject("Balance receiver");
                try
                {
                    var v=root.AddComponent<CharacterVitals>();v.Configure(p.Vitals,2);var defense=root.AddComponent<EnemyDefense>();defense.Configure(p);
                    float start=v.Health.Value;v.ReceiveAt(new DamageHit(10,sourceTeam:1,kind:DamageKind.Physical),0);float physical=start-v.Health.Value;
                    start=v.Health.Value;v.ReceiveAt(new DamageHit(10,sourceTeam:1,kind:DamageKind.Magic),1);Assert.That(start-v.Health.Value,Is.GreaterThan(physical));
                    start=v.Health.Value;v.ReceiveAt(new DamageHit(16,sourceTeam:1,kind:DamageKind.Physical|DamageKind.Precise|DamageKind.Critical),2);
                    Assert.That(start-v.Health.Value,Is.EqualTo(16*p.PhysicalMultiplier*p.ArmoredDamageMultiplier).Within(.001));
                    v.ReceiveAt(new DamageHit(1,sourceTeam:1,defenseDamage:100,kind:DamageKind.Physical|DamageKind.Rupture),3);Assert.That(defense.Defense,Is.Zero);Assert.That(defense.DefenseBreaks,Is.EqualTo(1));
                }
                finally{Object.DestroyImmediate(root);}
            }
        }
        [Test] public void InvalidPacingAndRecoveryValuesAreRejected()
        {
            var settings=ScriptableObject.CreateInstance<CombatBalanceSettings>();var p=Object.Instantiate(Profile(EnemyRole.Normal));
            try{settings.AttackSeparations[0]=float.NaN;Assert.Throws<ArgumentOutOfRangeException>(settings.Validate);p.PreciseRecoveryMultiplier=3;Assert.Throws<ArgumentException>(p.Validate);}
            finally{Object.DestroyImmediate(settings);Object.DestroyImmediate(p);}
        }
        [Serializable] class Row{public string weapon,enemy,move;public float rawDps,damage,defenseDamage,seconds,stamina,mana,range,commitment,remainingHealth;public int hits,arrows;public bool killed;}
        [Serializable] class Report{public string utc,assumptions;public Row[] rows;}
        [Test] public void ReproducibleSixtyFourMatchupModelUsesActualDefenseAndPayments()
        {
            var catalogue=Resources.Load<WeaponCatalogue>("WeaponCatalogueP0");var playerProfile=AssetDatabase.LoadAssetAtPath<CharacterGameplayProfile>("Assets/Game/Data/Character/CharacterP0.asset");
            var rows=new System.Collections.Generic.List<Row>();
            foreach(var weapon in catalogue.Weapons)foreach(EnemyRole role in Enum.GetValues(typeof(EnemyRole)))foreach(var move in new[]{WeaponMove.Basic,WeaponMove.Strong})
            {
                var p=Profile(role);var rules=weapon.Rules(move);var target=new GameObject("Model receiver");var user=new GameObject("Model resources");
                try
                {
                    var v=target.AddComponent<CharacterVitals>();v.Configure(p.Vitals,2);target.AddComponent<EnemyDefense>().Configure(p);var payer=user.AddComponent<CharacterVitals>();payer.Configure(playerProfile,1);var ammo=new AmmunitionReserve(99,99);
                    float now=0,lastAxe=float.NegativeInfinity;int hits=0,combo=-1;var row=new Row{weapon=weapon.Kind.ToString(),enemy=role.ToString(),move=move.ToString(),damage=rules.Damage,defenseDamage=rules.DefenseDamage,stamina=rules.Stamina,mana=rules.Mana,range=rules.Range,commitment=rules.Duration+(move==WeaponMove.Strong&&weapon.ChargesStrong?rules.ChargeMaximum:0)};row.rawDps=rules.Damage/row.commitment;
                    while(v.Alive&&now<120)
                    {
                        if(WeaponPayment.TryPay(payer,ammo,rules,now))
                        {
                            float amount=rules.Damage;if(weapon.Kind==WeaponKind.Axe&&move==WeaponMove.Basic){combo=now-lastAxe>catalogue.ComboResetTime?0:(combo+1)%weapon.BasicComboMultipliers.Length;amount*=weapon.BasicComboMultipliers[combo];lastAxe=now;}
                            var kind=weapon.Kind==WeaponKind.Staff?DamageKind.Magic:DamageKind.Physical;v.ReceiveAt(new DamageHit(amount,sourceTeam:1,defenseDamage:rules.DefenseDamage,kind:kind),now);hits++;
                            float end=now+row.commitment;while(now<end){float dt=Mathf.Min(.05f,end-now);now+=dt;payer.Tick(dt,now);}
                        }
                        else{now+=.05f;payer.Tick(.05f,now);if(!ammo.CanSpend(rules.Arrows))break;}
                    }
                    row.seconds=now;row.hits=hits;row.arrows=99-ammo.Count;row.remainingHealth=v.Health.Value;row.killed=!v.Alive;rows.Add(row);Assert.That(row.killed,Is.True,weapon.Kind+"/"+role+"/"+move);
                }
                finally{Object.DestroyImmediate(target);Object.DestroyImmediate(user);}
            }
            string output="Docs/Phase4/Evidence/CombatBalance/model-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".json";
            File.WriteAllText(output,JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("O"),assumptions="64 deterministic stationary single targets, unupgraded P0, all hits, no enemy retaliation/heal/recovery vulnerability/critical, full charge for strong staff/bow, 99 arrows, actual defense/filter/payment and .05s resource integration. Includes full attack duration after lethal impact. No travel, aim or miss time: lower-bound comparison, not human difficulty or a live encounter.",rows=rows.ToArray()},true));Debug.Log("[BALANCE-MODEL] "+output+" rows="+rows.Count);
        }
    }
}
