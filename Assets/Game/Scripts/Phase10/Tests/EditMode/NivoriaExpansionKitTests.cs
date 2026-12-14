using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaExpansionKitTests
    {
        [TestCase("GlacierLeft")][TestCase("GlacierRight")]
        public void GlacierFragmentsUseActualPrefabSpaceAndKeepTheirBakedSurface(string name)
        {
            var mesh=Resources.Load<Mesh>("Nivoria/EntranceExpansion/"+name);Assert.NotNull(mesh);Assert.Greater(mesh.triangles.Length/3,1000);Assert.Greater(mesh.bounds.size.x,3);Assert.Greater(mesh.bounds.size.z,8);Assert.That(mesh.bounds.min.y,Is.EqualTo(0).Within(.01f));Assert.Less(mesh.bounds.max.y,8,"Do not include the ship mast or use untransformed source-mesh coordinates");
            Assert.AreEqual(mesh.vertexCount,mesh.normals.Length);Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);Assert.AreEqual(mesh.vertexCount,mesh.tangents.Length);foreach(var p in mesh.vertices)Assert.IsFalse(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsNaN(p.z));
            var source=Resources.Load<GameObject>("Nivoria/Entrances/Models/Ship").GetComponentInChildren<MeshFilter>().sharedMesh;Assert.AreEqual(66416,source.triangles.Length/3,"Original approved ship must remain intact");
        }
    }
}
