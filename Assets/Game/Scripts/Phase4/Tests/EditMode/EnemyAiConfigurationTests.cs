using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Enemies.Tests
{
    public class EnemyAiConfigurationTests
    {
        EnemyDefinition profile;
        [SetUp] public void Setup() => profile = UnityEngine.Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Game/Data/Phase4Demo/Normal.asset"));
        [TearDown] public void Cleanup() => UnityEngine.Object.DestroyImmediate(profile);

        [Test] public void RouteAndPerPointWaitsMustBeFiniteAndConsistent()
        {
            profile.PatrolOffsets = new[] { Vector3.zero, Vector3.right };
            profile.PatrolWaits = new[] { .2f };
            Assert.Throws<ArgumentException>(profile.Validate);
            profile.PatrolWaits = new[] { .2f, .4f }; Assert.DoesNotThrow(profile.Validate);
            profile.PatrolOffsets[0] = new Vector3(float.NaN, 0, 0);
            Assert.Throws<ArgumentException>(profile.Validate);
        }

        [Test] public void EmptyRouteHoldsPostAndRecoveryBudgetsCannotBeUnbounded()
        {
            profile.PatrolOffsets = Array.Empty<Vector3>(); profile.PatrolWaits = Array.Empty<float>();
            Assert.DoesNotThrow(profile.Validate);
            profile.NavigationRetryCount = -1; Assert.Throws<ArgumentException>(profile.Validate);
            profile.NavigationRetryCount = 2; profile.StuckSeconds = 0; Assert.Throws<ArgumentException>(profile.Validate);
        }

        [Test] public void NewInvestigationStatePreservesExistingPresentationStateNumbers()
        {
            Assert.That((int)EnemyState.Windup, Is.EqualTo(3));
            Assert.That((int)EnemyState.Dead, Is.EqualTo(9));
            Assert.That((int)EnemyState.Investigate, Is.EqualTo(10));
        }
    }
}
