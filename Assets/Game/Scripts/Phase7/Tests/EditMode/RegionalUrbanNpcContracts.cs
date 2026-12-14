using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalUrbanNpcContracts
    {
        [Test]public void FourServiceIdentitiesHaveIndependentCompleteEightViewBanks()
        {
            var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");Assert.That(catalogue,Is.Not.Null);catalogue.Validate();Assert.That(catalogue.Entries.Length,Is.EqualTo(4));
            var apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");
            foreach(var entry in catalogue.Entries)
            {
                Assert.That(entry.Art,Is.Not.SameAs(apothecary.Art));Assert.That(entry.Art.SourceId,Does.StartWith("edrath:urban-role:"));
                for(int pose=0;pose<2;pose++)for(int direction=0;direction<8;direction++){var sprite=entry.Art.Frame(pose,direction);Assert.That(sprite,Is.Not.Null);Assert.That(apothecary.Art.Frames.Contains(sprite),Is.False);Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));}
            }
            Assert.That(catalogue.Entries.Select(e=>e.Art).Distinct().Count(),Is.EqualTo(4));
        }
        [Test]public void RolesDifferInActualSilhouetteAndClothingInsteadOfOnlyRendererTint()
        {
            var entries=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue").Entries;
            for(int a=0;a<entries.Length;a++)for(int b=a+1;b<entries.Length;b++)
            {
                int silhouette=0,colours=0;
                foreach(int direction in new[]{0,2,4,6})
                {
                    var first=entries[a].Art.Frame(0,direction).texture.GetPixels32();var second=entries[b].Art.Frame(0,direction).texture.GetPixels32();Assert.That(first.Length,Is.EqualTo(second.Length));
                    for(int i=0;i<first.Length;i++){if((first[i].a>0)!=(second[i].a>0))silhouette++;if(!first[i].Equals(second[i]))colours++;}
                }
                Assert.That(silhouette,Is.GreaterThan(16),entries[a].Label+" / "+entries[b].Label+" real silhouette");Assert.That(colours,Is.GreaterThan(300),"Clothing/face pixel changes");
            }
        }
        [Test]public void NpcProfilesCoverExistingServicesAndKeepTheOriginalApothecary()
        {
            var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var services=Resources.Load<VeldrathSettlementContent>("F9Settlements").Services;
            foreach(var entry in catalogue.Entries)Assert.That(services.Count(s=>s.Id==entry.ServiceId),Is.EqualTo(1));
            Assert.That(Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary").Art.Complete,Is.True);
        }
    }
}
