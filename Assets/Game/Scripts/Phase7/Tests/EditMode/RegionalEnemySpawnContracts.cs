using System;
using Edrath.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalEnemySpawnContracts
    {
        [Test]public void RewardOriginUsesSpeciesAtSharedPositionAndKeepsLegacyPositionRule()
        {
            var wolf=ScriptableObject.CreateInstance<EnemyDefinition>();var root=ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                wolf.Id="wolf";root.Id="root";wolf.Role=root.Role=EnemyRole.Normal;
                var spawns=new[]{new EnemySpawn{DefinitionId="wolf",Role=EnemyRole.Normal},new EnemySpawn{DefinitionId="root",Role=EnemyRole.Normal}};
                Assert.That(EnemySpawnResolver.FindOriginIndex(spawns,wolf,Vector3.zero),Is.EqualTo(0));Assert.That(EnemySpawnResolver.FindOriginIndex(spawns,root,Vector3.zero),Is.EqualTo(1));
                Assert.That(EnemySpawnResolver.FindOriginIndex(new[]{new EnemySpawn{Role=EnemyRole.Normal}},root,Vector3.zero),Is.EqualTo(0));
                Assert.That(EnemySpawnResolver.FindOriginIndex(spawns,root,Vector3.one*4),Is.EqualTo(-1));
            }
            finally{UnityEngine.Object.DestroyImmediate(wolf);UnityEngine.Object.DestroyImmediate(root);}
        }
        [Test]public void ExplicitSpeciesCanShareRoleAndEmptyIdKeepsLegacyChoice()
        {
            var wolf=ScriptableObject.CreateInstance<EnemyDefinition>();var root=ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                wolf.Id="wolf";wolf.Role=EnemyRole.Normal;root.Id="root";root.Role=EnemyRole.Normal;var profiles=new[]{wolf,root};
                Assert.That(EnemySpawnResolver.Resolve(profiles,new EnemySpawn{Role=EnemyRole.Normal,DefinitionId="root"}),Is.SameAs(root));
                Assert.That(EnemySpawnResolver.Resolve(profiles,new EnemySpawn{Role=EnemyRole.Normal}),Is.SameAs(wolf));
                Assert.That(EnemySpawnResolver.Resolve(profiles,new EnemySpawn{Role=EnemyRole.Normal,DefinitionId=""}),Is.SameAs(wolf));
            }
            finally{UnityEngine.Object.DestroyImmediate(wolf);UnityEngine.Object.DestroyImmediate(root);}
        }
        [Test]public void ExplicitTyposDuplicatesAndRoleMismatchNeverSilentlySpawnAnotherSpecies()
        {
            var first=ScriptableObject.CreateInstance<EnemyDefinition>();var second=ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                first.Id="root";first.Role=EnemyRole.Normal;second.Id="root";second.Role=EnemyRole.Normal;
                Assert.Throws<ArgumentException>(()=>EnemySpawnResolver.Resolve(new[]{first},new EnemySpawn{Role=EnemyRole.Normal,DefinitionId="typo"}));
                Assert.Throws<ArgumentException>(()=>EnemySpawnResolver.Resolve(new[]{first},new EnemySpawn{Role=EnemyRole.Support,DefinitionId="root"}));
                Assert.Throws<ArgumentException>(()=>EnemySpawnResolver.Resolve(new[]{first,second},new EnemySpawn{Role=EnemyRole.Normal,DefinitionId="root"}));
                Assert.Throws<ArgumentException>(()=>EnemySpawnResolver.Resolve(new[]{first},new EnemySpawn{Role=EnemyRole.Normal,DefinitionId=" "}));
            }
            finally{UnityEngine.Object.DestroyImmediate(first);UnityEngine.Object.DestroyImmediate(second);}
        }
    }
}
