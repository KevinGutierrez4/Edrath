using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class ImportedMenuBackgroundTests
    {
        [Test] public void EightStatesHaveLinearClampedMotionDataIncludingAlpha()
        {
            foreach(var region in new[]{"Veldrath","Nivoria","XalKora","Ignaroth"})
            foreach(var state in new[]{"normal","mandato"})
            foreach(var kind in new[]{"mask","flow"})
            {
                var map=Resources.Load<Texture2D>("UICinematic/ImportedMasks/"+region+"_"+state+"_"+kind);
                Assert.That(map,Is.Not.Null);
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                Assert.That(importer.sRGBTexture,Is.False);
                Assert.That(importer.mipmapEnabled,Is.False);
                Assert.That(importer.alphaIsTransparency,Is.False);
                Assert.That(importer.wrapMode,Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(map.width,Is.GreaterThan(512));
            }
            var shader=Resources.Load<Shader>("UICinematic/CinematicPlate");
            Assert.That(ShaderUtil.ShaderHasError(shader),Is.False);
            var material=new Material(shader);
            try {foreach(var property in new[]{"_NormalMask","_NormalFlow","_RuinMask","_RuinFlow"})Assert.That(material.HasProperty(property),Is.True);}
            finally {Object.DestroyImmediate(material);}
        }
    }
}
