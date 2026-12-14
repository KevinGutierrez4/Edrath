using NUnit.Framework;
using UnityEngine;
namespace Edrath.Enemies.Tests
{
    public sealed class AttackStatusTests
    {
        [Test]public void AllTwentySignaturesHaveAnAfflictionAndWolfRoarIsNonDamaging()
        {
            foreach(var id in EnemyAbilityCatalogue.Ids){var a=EnemyAbilityCatalogue.Signature(id);a.Validate();Assert.AreNotEqual(EnemyAffliction.None,a.Affliction,id);}
            var roar=EnemyAbilityCatalogue.Signature("veldrath:lobo-corrupto");Assert.AreEqual(EnemyDelivery.StatusPulse,roar.Delivery);Assert.AreEqual(0,roar.Damage);Assert.GreaterOrEqual(roar.Cooldown,8);Assert.AreEqual(.3f,roar.StatusStrength);
        }
        [Test]public void EverySpatialEffectHasDepthNormalsAndBoundedGeometry()
        {
            var hashes=new System.Collections.Generic.HashSet<int>();
            for(int id=0;id<20;id++)
            {
                var b=new EnemyAbilityGeometry3D();var m=new Mesh();
                try{EnemyStatusGeometry3D.Build(b,id,.45f,Color.white);b.Apply(m);Assert.IsFalse(b.Overflowed);Assert.LessOrEqual(m.vertexCount,6000);Assert.AreEqual(m.vertexCount,m.normals.Length);Assert.Greater(m.bounds.size.x,.05f);Assert.Greater(m.bounds.size.y,.05f);Assert.Greater(m.bounds.size.z,.05f);int hash=17;foreach(var v in m.vertices)hash=unchecked(hash*31+v.GetHashCode());Assert.IsTrue(hashes.Add(hash),"Duplicate spatial model: "+id);}finally{Object.DestroyImmediate(m);}
            }
            var shader=Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus");Assert.NotNull(shader);Assert.IsTrue(shader.isSupported);
        }
        [Test]public void ReusableModelsAreAllRegisteredInLibrary()
        {var library=Resources.Load<AttackIdentityLibrary>("AttackIdentity_v001/Library");Assert.NotNull(library);Assert.AreEqual(20,library.Models.Length);foreach(var m in library.Models){Assert.NotNull(m);Assert.Greater(m.bounds.size.z,.05f);}}
    }
}
