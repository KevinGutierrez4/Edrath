using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class NpcNeckContracts
    {
        [Test]public void AllBakedRoleHeadsConnectAcrossBothPosesAndEightViews()
        {foreach(var role in Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries)for(int p=0;p<2;p++)for(int d=0;d<8;d++)Assert.That(NpcHeadContact.Connected(role.Art.Frame(p,d)),Is.True,role.Label+" pose"+p+" view"+d);}
        [Test]public void CurrentCompositorMatchesBanksAndKeepsTheApprovedDefault()
        {var motion=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");foreach(var role in Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries)using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(role.Appearance);for(int p=0;p<2;p++)for(int d=0;d<8;d++)Assert.That(cache.Resolve(motion.Frame(PixelGait.Idle,d,p*4),d).texture.GetPixels32(),Is.EqualTo(role.Art.Frame(p,d).texture.GetPixels32()));}using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(new CharacterIdentity());foreach(var source in Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources)Assert.That(cache.Resolve(source.Sprite,source.Direction),Is.SameAs(source.Sprite));}}
        [Test]public void OnlyTransparentNapePixelsOfTwoOriginalRearFramesChange()
        {var original=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>("Assets/Game/Data/Phase9Veldrath/UrbanNpcs_v001/Role3.asset");var current=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries[3].Art;int frames=0,total=0;for(int p=0;p<2;p++)for(int d=0;d<8;d++){var a=original.Frame(p,d);var b=current.Frame(p,d);Assert.That(b.pivot,Is.EqualTo(a.pivot));Assert.That(b.pixelsPerUnit,Is.EqualTo(a.pixelsPerUnit));var aa=a.texture.GetPixels32();var bb=b.texture.GetPixels32();var rows=new System.Collections.Generic.HashSet<int>();int changed=0;for(int i=0;i<aa.Length;i++)if(!aa[i].Equals(bb[i])){Assert.That(d,Is.EqualTo(4));Assert.That(aa[i].a,Is.Zero);Assert.That(bb[i].a,Is.EqualTo(255));rows.Add(i/a.texture.width);changed++;}if(changed>0){Assert.That(rows.Count,Is.EqualTo(1));Assert.That(changed,Is.LessThan(40));frames++;}total+=changed;}Assert.That(frames,Is.EqualTo(2));Assert.That(total,Is.GreaterThan(0));}
        [Test]public void ShortHairAndHeadShapesKeepRearContactAcrossTheNeutralViews()
        {var motion=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");for(int hair=3;hair<=8;hair++)for(int head=0;head<2;head++)using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(new CharacterIdentity{HairStyle=hair,HeadShape=head,Upper=1});for(int p=0;p<2;p++)for(int d=3;d<=5;d++)Assert.That(NpcHeadContact.Connected(cache.Resolve(motion.Frame(PixelGait.Idle,d,p*4),d)),Is.True,"hair"+hair+" head"+head+" pose"+p+" view"+d);}}
    }
}
