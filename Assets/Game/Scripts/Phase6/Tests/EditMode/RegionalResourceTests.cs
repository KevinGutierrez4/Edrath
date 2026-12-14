using Edrath.Inventory;
using NUnit.Framework;
namespace Edrath.Phase6.Tests
{
    public sealed class RegionalResourceTests
    {
        [TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)]public void MerchantAndRefiningKeepContinentExclusiveResources(int region)
        {
            int[] wallet={100,0,0,0,0,0,0};var session=new InventorySession(k=>wallet[(int)k],d=>{for(int i=0;i<7;i++)if(wallet[i]+d[i]<0)return false;for(int i=0;i<7;i++)wallet[i]+=d[i];return true;});session.SetContinent(region);
            Assert.That(session.Buy("material.region."+region,2),Is.True);Assert.That(session.Buy("material.region."+(region%4+1),1),Is.False);Assert.That(session.Craft("refine.region."+region),Is.True);Assert.That(session.Count("material.region."+region),Is.Zero);Assert.That(wallet[2],Is.EqualTo(1));Assert.That(session.Capture().continent,Is.EqualTo(region));
        }
    }
}
