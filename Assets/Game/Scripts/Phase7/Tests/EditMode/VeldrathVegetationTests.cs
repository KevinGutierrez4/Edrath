using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathVegetationTests
    {
        [Test]public void AllTwentyOneFamiliesAndFourVariantsAreRealTransparentPixelSprites()
        {
            var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");Assert.That(library,Is.Not.Null);Assert.That(library.Entries.Length,Is.EqualTo(25));Assert.That(library.Entries.Select(e=>e.Id).Distinct().Count(),Is.EqualTo(25));
            foreach(var entry in library.Entries)
            {
                Assert.That(entry.Sprite,Is.Not.Null,entry.Id);Assert.That(entry.Prefab,Is.Not.Null,entry.Id);var texture=entry.Sprite.texture;
                Assert.That(texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(entry.Sprite.pixelsPerUnit,Is.EqualTo(64));var pixels=texture.GetPixels32();Assert.That(pixels.Any(p=>p.a==0),Is.True,entry.Id);Assert.That(pixels.Count(p=>p.a==255),Is.GreaterThan(12),entry.Id);Assert.That(pixels.All(p=>p.a==0||p.a==255),Is.True,"Soft edge "+entry.Id);
                var surface=entry.Prefab.GetComponentInChildren<SpriteRenderer>();Assert.That(surface.sharedMaterial.shader.name,Is.EqualTo("Edrath/VeldrathFoliageCutout"));Assert.That(surface.sharedMaterial.GetFloat("_Cutoff"),Is.EqualTo(.5f));Assert.That(ShaderUtil.GetShaderMessages(surface.sharedMaterial.shader).Any(m=>m.severity.ToString()=="Error"),Is.False);
                Assert.That(entry.Prefab.GetComponentsInChildren<SpriteRenderer>().Length,Is.EqualTo(1));
                if(entry.Id.Contains("Tree"))Assert.That(entry.Prefab.GetComponent<CapsuleCollider>(),Is.Not.Null);
                if(entry.Ground)Assert.That(surface.sharedMaterial.GetFloat("_WindStrength"),Is.Zero);
                Assert.That(surface.sharedMaterial.GetFloat("_WindHeight"),Is.EqualTo(entry.Height).Within(.001f));
            }
        }
    }
}
