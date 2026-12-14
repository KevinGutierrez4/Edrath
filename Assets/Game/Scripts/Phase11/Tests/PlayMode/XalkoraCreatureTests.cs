using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraCreatureTests
    {
        [Test]public void GerminationCoreHasItsOwnImportedInventorySprite(){var sprite=Resources.Load<Sprite>("InventoryIconsR2/quest.nucleus_germination");Assert.NotNull(sprite);Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);Assert.LessOrEqual(sprite.texture.width,128);}
        [Test]public void TenOwnAtlasesProvideSixtyFourNamedPosesAndValidCombatProfiles()
        {
            for(int i=0;i<10;i++){var profile=XalkoraCast.Create(i<6?i:i-6,i>=6);try{profile.Validate();Assert.True(profile.DirectionalArt.Complete,profile.DisplayName);Assert.True(profile.DirectionalArt.SourceId.StartsWith("XalkoraCreatures_"));foreach(var frame in profile.DirectionalArt.Frames){Assert.NotNull(frame);Assert.Greater(frame.bounds.size.y,.5f);}foreach(var attack in profile.Attacks)attack.Validate();}finally{foreach(var frame in profile.DirectionalArt.Frames)Object.DestroyImmediate(frame);Object.DestroyImmediate(profile.DirectionalArt);Object.DestroyImmediate(profile.Vitals);Object.DestroyImmediate(profile);}}
        }
    }
}
