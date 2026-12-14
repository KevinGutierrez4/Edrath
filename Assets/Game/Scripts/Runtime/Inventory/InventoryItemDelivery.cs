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
            candidate.GainExperience(experience);
            var committed=candidate.Capture();committed.Validate();int prior=state.level;var old=(int[])state.attributes.Clone();Restore(committed);
            if(state.level>prior){var growth=new int[4];for(int i=0;i<4;i++)growth[i]=state.attributes[i]-old[i];LevelIncreased?.Invoke(prior,state.level,growth);}return true;
        }
    }
}
