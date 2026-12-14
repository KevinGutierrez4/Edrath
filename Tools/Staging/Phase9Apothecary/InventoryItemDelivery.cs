using System;

namespace Edrath.Inventory
{
    public sealed partial class InventorySession
    {
        // Item-only delivery. Reuses the existing exchange/capacity rules on a detached
        // snapshot, then commits once. Live wallet callbacks never see a half transaction.
        public bool CompleteItemDeliveryQuest(string questId,string rewardId,ItemStack[] costs,int experience,ItemStack[] grants)
        {
            if(string.IsNullOrWhiteSpace(questId)||questId.Length>160||string.IsNullOrWhiteSpace(rewardId)||rewardId.Length>160||
                !QuestAccepted(questId)||QuestComplete(questId)||HasClaimed(rewardId)||quests.Count>=10000||rewards.Count>=10000||
                experience<0||experience>1000000||costs==null||grants==null||costs.Length==0)return false;
            foreach(var list in new[]{costs,grants})foreach(var item in list)
                if(item==null||!ItemCatalogue.Exists(item.id)||ItemCatalogue.Get(item.id).Wallet.HasValue)return false;
            var candidate=new InventorySession(readWallet,delta=>Array.TrueForAll(delta,n=>n==0),Capture());
            if(!candidate.Exchange(costs,grants,false))return false;
            candidate.rewards.Add(rewardId);candidate.quests.Add(questId);
            candidate.state.experience=Math.Min(100000000,candidate.state.experience+experience);
            int level=InventorySaveState.LevelFor(candidate.state.experience);candidate.state.skillPoints+=level-candidate.state.level;candidate.state.level=level;
            var committed=candidate.Capture();committed.Validate();Restore(committed);return true;
        }
    }
}
