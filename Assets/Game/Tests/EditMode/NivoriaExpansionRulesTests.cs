using System;
using System.IO;
using Edrath.Exploration;
using Edrath.Inventory;
using NUnit.Framework;
namespace Edrath.Tests
{
    public sealed class NivoriaExpansionRulesTests
    {
        [TestCase(0,0,true)][TestCase(0,1,false)][TestCase(1,0,false)][TestCase(1,1,true)][TestCase(1,2,false)][TestCase(3,2,true)][TestCase(7,2,false)][TestCase(0,-1,false)][TestCase(0,3,false)]
        public void IceProgressionCannotSkipOrDuplicateASeal(int mask,int index,bool allowed)=>Assert.That(NivoriaGalleryRules.CanMelt(mask,index),Is.EqualTo(allowed));
        [Test]public void DrainingBeforeDeshieloAvoidsFlood(){var s=new NivoriaState();for(int i=0;i<3;i++){NivoriaGalleryRules.Drain(s,i);NivoriaGalleryRules.Melt(s,i);}Assert.That(s.meltedMask,Is.EqualTo(7));Assert.Less(s.water,.7f);}
        [Test]public void RecklessDeshieloRaisesWaterButEveryDrainCanRecover(){var s=new NivoriaState();for(int i=0;i<3;i++)NivoriaGalleryRules.Melt(s,i);Assert.That(s.water,Is.EqualTo(1));for(int i=0;i<3;i++)NivoriaGalleryRules.Drain(s,i);Assert.That(s.water,Is.Zero);}
        [Test]public void RepeatingMeltThrowsWithoutChangingWater(){var s=new NivoriaState();NivoriaGalleryRules.Melt(s,0);float water=s.water;Assert.Throws<InvalidOperationException>(()=>NivoriaGalleryRules.Melt(s,0));Assert.That(s.water,Is.EqualTo(water));}
        [TestCase(0,0)][TestCase(34,0)][TestCase(35,1)][TestCase(70,2)][TestCase(100,3)]public void ColdWarningsAreGraduated(float cold,int warning)=>Assert.That(NivoriaCold.Warning(cold),Is.EqualTo(warning));
        [Test]public void EquipmentAndActualThermalFlagMultiplyExposureProtection(){Assert.That(NivoriaCold.ProtectedRate(2,.45f,true),Is.EqualTo(.385f).Within(.0001));Assert.That(NivoriaCold.ProtectedRate(2,0,false),Is.EqualTo(2));Assert.Throws<ArgumentException>(()=>NivoriaCold.ProtectedRate(2,2,false));}
        [Test]public void OldFrontierDtoGetsEmptyGalleryProgress(){var s=UnityEngine.JsonUtility.FromJson<NivoriaState>("{\"version\":1}");s.Validate(null);Assert.False(s.galleryInside);Assert.Zero(s.meltedMask);}
        [TestCase(-1,0)][TestCase(8,0)][TestCase(2,0)][TestCase(0,8)]public void CorruptProgressIsRejected(int melted,int drained)=>Assert.Throws<InvalidDataException>(()=>new NivoriaState{meltedMask=melted,drainMask=drained}.Validate(null));
        [Test]public void CaptainCannotBeDefeatedBeforeThePassageIsOpen()=>Assert.Throws<InvalidDataException>(()=>new NivoriaState{captainDefeated=true}.Validate(null));
        [Test]public void NavigatorCoatIsARealInventoryArmor(){Assert.That(ItemCatalogue.Get("armor.nivoria").Category,Is.EqualTo(ItemCategory.Armor));Assert.That(ItemCatalogue.Get("armor.nivoria").Continent,Is.EqualTo(2));}
    }
}
