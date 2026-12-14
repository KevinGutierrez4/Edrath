using NUnit.Framework;
using UnityEngine;
namespace Edrath.Enemies.Tests
{
 public sealed class RepertoireFinishContractTests
 {
  [Test]public void SpatialTextureIsAuthoredVolumeWithVisibleVariation()
  {
   var t=Resources.Load<Texture3D>("RepertoireFinish_v002/Density");Assert.NotNull(t);Assert.AreEqual(64,t.width);Assert.AreEqual(64,t.height);Assert.AreEqual(64,t.depth);Assert.AreEqual(TextureWrapMode.Repeat,t.wrapMode);
   float lo=1,hi=0;foreach(var c in t.GetPixels()){lo=Mathf.Min(lo,c.r);hi=Mathf.Max(hi,c.r);}Assert.Greater(hi-lo,.5f);
  }
  [Test]public void BothRegionsUseSupportedTexturedShaderAndShareTextureOnly()
  {
   var a=RepertoireSurface.Create("veldrath:lobo-corrupto");var b=RepertoireSurface.Create("nivoria:lobo-escarcha");
   try{Assert.AreEqual("Edrath/Combat/TexturedSpatialEffects",a.shader.name);Assert.IsTrue(a.shader.isSupported);Assert.AreSame(a.GetTexture("_DensityVolume"),b.GetTexture("_DensityVolume"));Assert.AreNotEqual(a.GetFloat("_Pattern"),b.GetFloat("_Pattern"));}
   finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
  }
 }
}
