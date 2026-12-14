using System;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Edrath.Enemies;
namespace Edrath.Tests
{
    public sealed class EnemyAttackArtContracts
    {
        [Test]public void EveryReviewedMoveHasAStableMaterialAndGestureWithoutMutatingRules()
        {
            int count=0;foreach(var subject in EnemyRepertoireCatalogue.Board.items)foreach(var move in subject.actions){Check(subject.id,move);count++;}
            foreach(string key in Edrath.Xalkora.XalkoraRepertoire.Keys){var s=Edrath.Xalkora.XalkoraRepertoire.Subject("xalkora:"+key);foreach(var m in s.actions){Check(s.id,m);count++;}}
            Assert.AreEqual(109,count);
        }
        static void Check(string id,RepertoireMove move)
        {
            var a=new EnemyAttackDefinition{Label=move.name,RepertoireId=move.pattern,Delivery=EnemyDelivery.Choreography,MinimumPhase=move.phase};string before=JsonUtility.ToJson(a);var v=EnemyAttackVfxProfile.For(id,a);Assert.AreEqual(before,JsonUtility.ToJson(a));Assert.True(Enum.IsDefined(typeof(AttackVfxGesture),v.gesture));Assert.Greater(v.color.maxColorComponent,.3f);Assert.AreEqual(v.seed,EnemyAttackVfxProfile.For(id,a).seed);
        }
        [TestCase("new_auto_xk_chimera_bite",AttackVfxGesture.Bite)]
        [TestCase("new_auto_xk_devo_trample",AttackVfxGesture.Slam)]
        [TestCase("new_auto_xk_hunter_cross",AttackVfxGesture.Sweep)]
        [TestCase("new_auto_xk_crystal_loom",AttackVfxGesture.Weave)]
        [TestCase("new_auto_knight_lunge",AttackVfxGesture.Pierce)]
        public void SemanticGesturesRemainDistinct(string pattern,AttackVfxGesture expected)
        {var a=new EnemyAttackDefinition{RepertoireId=pattern,Delivery=EnemyDelivery.Choreography};Assert.AreEqual(expected,EnemyAttackVfxProfile.For("xalkora:quimera-jungla",a).gesture);}
        [Test]public void ShippedMaterialUsesSupportedUrpShaderWithoutCompilerErrors()
        {
            var mat=Resources.Load<Material>("EnemyAttackArt_v001/Filament");Assert.NotNull(mat);Assert.True(mat.shader.isSupported);foreach(var m in ShaderUtil.GetShaderMessages(mat.shader))Assert.AreNotEqual(UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error,m.severity,m.message);
        }
    }
}
