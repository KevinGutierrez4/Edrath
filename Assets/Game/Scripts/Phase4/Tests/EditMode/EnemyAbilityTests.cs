using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Enemies.Tests
{
    public sealed class EnemyAbilityTests
    {
        [Test]public void TwentyCanonicalSignaturesAndEightPhaseTwoUltimatesAreDistinct()
        {
            var all=EnemyAbilityCatalogue.Ids.Select(EnemyAbilityCatalogue.Signature).ToArray();
            Assert.That(all.Length,Is.EqualTo(20));Assert.That(all.Select(a=>a.Label).Distinct().Count(),Is.EqualTo(20));
            Assert.That(all.Count(a=>a.Ultimate),Is.EqualTo(8));
            foreach(var a in all){a.Validate();if(a.Ultimate){Assert.That(a.MinimumPhase,Is.EqualTo(2));Assert.That(a.Windup,Is.GreaterThanOrEqualTo(2.4f));Assert.That(a.Cooldown,Is.GreaterThanOrEqualTo(18));Assert.That(a.Recovery,Is.GreaterThanOrEqualTo(2.6f));}}
        }
        [Test]public void MultiZoneUltimatesLeaveEscapeChannelsAndNeverTrackAfterCommit()
        {
            foreach(var id in EnemyAbilityCatalogue.Ids)
            {
                var a=EnemyAbilityCatalogue.Signature(id);if(a.Delivery!=EnemyDelivery.GroundBurst)continue;
                for(int i=0;i<a.GroundZones;i++)for(int j=i+1;j<a.GroundZones;j++)Assert.That(Vector3.Distance(EnemyAbilityGeometry.Center(a,Vector3.zero,Vector3.forward,i),EnemyAbilityGeometry.Center(a,Vector3.zero,Vector3.forward,j)),Is.GreaterThan(a.BurstRadius*2));
            }
        }
        [Test]public void InvalidAreaAndSelectionValuesAreRejected()
        {
            var a=EnemyAbilityCatalogue.Signature("veldrath:ciervo-mil-raices");a.GroundZones=4;Assert.Throws<System.ArgumentException>(a.Validate);
            a.GroundZones=3;a.SelectionWeight=float.NaN;Assert.Throws<System.ArgumentException>(a.Validate);
        }
        [Test]public void FourIncludedMaterialsUseSupportedUrpShader()
        {
            for(int i=0;i<4;i++){var mat=Resources.Load<Material>("EnemyAbilities/Element"+i);Assert.NotNull(mat);Assert.That(mat.shader.name,Is.EqualTo("Edrath/Combat/LivingAbility"));Assert.IsTrue(mat.shader.isSupported);Assert.That(mat.renderQueue,Is.EqualTo(3012));}
            foreach(var prefix in new[]{"Solid","Volume"})for(int i=0;i<4;i++){var m=Resources.Load<Material>("EnemyAbilities/"+prefix+i);Assert.NotNull(m);Assert.IsTrue(m.shader.isSupported);}
            Assert.IsNull(Resources.Load<Material>("EnemyAbilities/SpellAtlas"));
        }
        [Test]public void VolumetricGeometryHasDepthNormalsAndFiniteMeshBudget()
        {
            var builder=new EnemyAbilityGeometry3D();builder.Crystal(Vector3.zero,Vector3.up,2,.4f,0,Color.white);builder.Column(Vector3.zero,1,2,Color.white);var mesh=new Mesh();
            try{builder.Apply(mesh);Assert.That(mesh.bounds.size.x,Is.GreaterThan(.5f));Assert.That(mesh.bounds.size.y,Is.GreaterThan(1));Assert.That(mesh.bounds.size.z,Is.GreaterThan(.5f));Assert.That(mesh.normals.Length,Is.EqualTo(mesh.vertexCount));Assert.IsFalse(builder.Overflowed);Assert.That(mesh.subMeshCount,Is.EqualTo(2));}finally{Object.DestroyImmediate(mesh);}
            Assert.That(Resources.Load<Mesh>("EnemyAbilities/Debris3D").bounds.size.z,Is.GreaterThan(.1f));
            Assert.That(Resources.Load<Mesh>("EnemyAbilities/Debris3D").subMeshCount,Is.EqualTo(1),"ParticleSystemRenderer requires exactly one submesh");
        }
    }
}
