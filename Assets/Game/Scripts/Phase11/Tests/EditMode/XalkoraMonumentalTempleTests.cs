using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraMonumentalTempleTests
    {
        [Test]public void AuthoredTempleImportsAsDetailedUvMappedArchitecture()
        {
            var model=Resources.Load<GameObject>("Phase11/MonumentalTemple_v001/GrandTemple");Assert.NotNull(model);
            var instance=Object.Instantiate(model);var renderers=instance.GetComponentsInChildren<Renderer>();var measured=renderers[0].bounds;foreach(var r in renderers)measured.Encapsulate(r.bounds);Object.DestroyImmediate(instance);Assert.That(measured.size.y,Is.EqualTo(59.6f).Within(.1f));Assert.That(measured.size.z,Is.EqualTo(58.05f).Within(.1f));TestContext.WriteLine("Imported model rotation="+model.transform.localEulerAngles+" scale="+model.transform.localScale+" measured dimensions="+measured.size);var filters=model.GetComponentsInChildren<MeshFilter>();Assert.IsNotEmpty(filters);int triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3);Assert.That(triangles,Is.InRange(20000,30000));
            foreach(var f in filters){Assert.AreEqual(f.sharedMesh.vertexCount,f.sharedMesh.uv.Length);Assert.IsTrue(f.sharedMesh.normals.Length>0);}
        }
    }
}
