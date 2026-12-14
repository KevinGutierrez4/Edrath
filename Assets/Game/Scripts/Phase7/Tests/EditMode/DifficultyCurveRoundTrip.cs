using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Inventory;
using Edrath.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class DifficultyCurveRoundTrip
    {
        // Pure inventory transactions. No player profile, campaign flag or reward source is touched.
        [TestCase(CampaignDifficulty.Easy,96)]
        [TestCase(CampaignDifficulty.Intermediate,100)]
        [TestCase(CampaignDifficulty.Hard,104)]
        [TestCase(CampaignDifficulty.Absolute,108)]
        public void EveryThresholdSurvivesReload(CampaignDifficulty mode, int cost)
        {
            var rows = new List<string>{"Level,Required,Step,BaseCredited,Credited,GainPercent,CostPercent,Attributes"};
            InventorySession Create(InventorySaveState data)
            {
                var session=new InventorySession(_=>0,delta=>delta.All(x=>x==0),data);
                session.BindCampaignCurve(mode);
                return session;
            }
            var bag=Create(new InventorySaveState());
            int paid=0,last=0;
            int gain=200-cost;
            for(int level=1;level<=40;level++)
            {
                int threshold=cost*level*(level-1)/2;
                int requiredBase=(threshold*100+gain-1)/gain;
                string key="curve-"+level;
                if(level>1)
                {
                    int before=requiredBase-paid-1;
                    Assert.True(bag.Claim(key+"-partial",before,Array.Empty<ItemStack>()));
                    Assert.AreEqual(level-1,bag.Level);
                    bag=Create(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));
                    Assert.True(bag.Claim(key,1,Array.Empty<ItemStack>()));
                    Assert.False(bag.Claim(key,1,Array.Empty<ItemStack>()));
                    paid=requiredBase;
                }
                var saved=bag.Capture();
                saved.Validate();
                Assert.AreEqual(threshold,saved.Threshold(level));
                Assert.AreEqual(level,saved.level);
                Assert.AreEqual(paid*gain/100,saved.experience);
                Assert.AreEqual(paid*gain%100,saved.xpRemainder);
                Assert.AreEqual(level-1,saved.attributes.Sum());
                Assert.AreEqual(0,saved.skillPoints);
                bag=Create(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(saved)));
                CollectionAssert.AreEqual(saved.attributes,bag.Capture().attributes);
                Assert.AreEqual(saved.experience,bag.Experience);
                rows.Add($"{level},{threshold},{threshold-last},{paid},{bag.Experience},{gain},{cost},{saved.attributes.Sum()}");
                last=threshold;
            }
            Assert.True(bag.Claim("cap",500,Array.Empty<ItemStack>()));
            Assert.AreEqual(40,bag.Level);
            Assert.AreEqual(39,bag.Capture().attributes.Sum());
            Assert.Throws<InvalidOperationException>(()=>bag.BindCampaignCurve(mode==CampaignDifficulty.Easy?CampaignDifficulty.Hard:CampaignDifficulty.Easy));
            var folder=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            if(!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
                File.WriteAllLines(Path.Combine(folder,mode+".csv"),rows);
            }
        }
    }
}
