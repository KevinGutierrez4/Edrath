using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Enemies.Tests
{
    public class EnemyCoordinationTests
    {
        [Test] public void RepetitionPenaltyMakesALegalAlternativePreferableWithoutChangingAttackTimings()
        {
            var attack=new EnemyAttackDefinition{Damage=10,Range=2,Windup=.7f};var observation=default(EnemyCombatObservation);
            float repeated=EnemyTacticalDecision.Score(EnemyRole.Elite,attack,observation,1,true,2,.45f);
            float alternative=EnemyTacticalDecision.Score(EnemyRole.Elite,attack,observation,1,false,0,.45f);
            Assert.That(alternative,Is.GreaterThan(repeated));Assert.That(attack.Windup,Is.EqualTo(.7f));
        }
        [Test] public void VisibleGuardAndCommitmentChangeOpportunityRatherThanDamageOrSpeed()
        {
            var attack=new EnemyAttackDefinition{Damage=18,DefenseDamage=22,Range=2,Windup=1.1f};
            float idle=EnemyTacticalDecision.Score(EnemyRole.Armored,attack,default,1,false,0,.45f);
            var context=new EnemyCombatObservation{Valid=true,Cue=PlayerCombatCue.Guard|PlayerCombatCue.Strong,Weapon=WeaponKind.Axe};
            Assert.That(EnemyTacticalDecision.Score(EnemyRole.Armored,attack,context,1,false,0,.45f),Is.GreaterThan(idle));
            context.Valid=false;Assert.That(EnemyTacticalDecision.Score(EnemyRole.Armored,attack,context,1,false,0,.45f),Is.EqualTo(idle));Assert.That(attack.Damage,Is.EqualTo(18));
        }
        [Test] public void PersistedCoordinationKeepsBalancePressureAndHumanReactionFloor()
        {
            var settings=Resources.Load<CombatBalanceSettings>("CombatBalanceP0");Assert.That(settings,Is.Not.Null);settings.Validate();
            Assert.That(settings.WaitForHostileProjectiles,Is.True);Assert.That(settings.ObservationReaction,Is.GreaterThanOrEqualTo(.2f));
            Assert.That(settings.AttackSeparations,Is.EqualTo(new[]{.65f,.8f,.55f,.7f}));Assert.That(settings.RepositionSeconds,Is.LessThan(settings.RepositionCooldown));
        }
    }
}
