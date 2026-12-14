using System;
using System.Collections.Generic;

namespace Edrath.Inventory
{
    // Extends the existing inventory quest/reward ledger. No second save, wallet or quest state.
    public sealed partial class InventorySession
    {
        const string VeldrathFactPrefix="veldrath:story:";
        public string TrackedVeldrathQuest=>state.trackedVeldrathQuest;
        public bool TrackVeldrathQuest(VeldrathQuestDefinition q)
        {
            if(q==null){if(string.IsNullOrEmpty(state.trackedVeldrathQuest))return false;state.trackedVeldrathQuest=null;Changed?.Invoke();return true;}
            if(string.IsNullOrWhiteSpace(q.id)||q.id.Length>160)return false;
            var status=VeldrathQuestStatus(q);
            if(status==CampaignQuestStatus.Locked||status==CampaignQuestStatus.Failed||status==CampaignQuestStatus.Completed)return false;
            bool discovered=q.type!="Secreto"||QuestComplete(q.id);
            foreach(var o in q.objectives)foreach(string id in o.events)discovered|=VeldrathFact(id);
            if(!discovered)return false;
            if(state.trackedVeldrathQuest==q.id)return true;
            state.trackedVeldrathQuest=q.id;Changed?.Invoke();return true;
        }
        public bool VeldrathFact(string id)=>!string.IsNullOrWhiteSpace(id)&&quests.Contains(VeldrathFactPrefix+id);
        public bool RecordVeldrathFact(string id)
        {
            if(string.IsNullOrWhiteSpace(id)||id.Length>130||quests.Count>=10000||!quests.Add(VeldrathFactPrefix+id))return false;
            Changed?.Invoke();return true;
        }
        public bool VeldrathObjectiveComplete(VeldrathQuestObjective objective)
        {foreach(string id in objective.events)if(!VeldrathFact(id))return false;return true;}
        public CampaignQuestStatus VeldrathQuestStatus(VeldrathQuestDefinition q)
        {
            if(QuestComplete(q.id))return CampaignQuestStatus.Completed;
            foreach(string id in q.failEvents)if(VeldrathFact(id))return CampaignQuestStatus.Failed;
            foreach(string id in q.requires)if(!QuestComplete(id))return CampaignQuestStatus.Locked;
            if(!QuestAccepted(q.id))return CampaignQuestStatus.Available;
            foreach(var objective in q.objectives)if(!objective.optional&&!VeldrathObjectiveComplete(objective))return CampaignQuestStatus.Active;
            return CampaignQuestStatus.Ready;
        }
        // Existing visits and victories are grandfathered, never inferred as new rewards.
        public bool VeldrathDungeonAccess(int index,bool historicalProgress=false)
        {
            if(index<0||index>3)return false;
            return historicalProgress||VeldrathFact("enter"+index)||QuestComplete("veldrath:q:"+(index+1)+":main:2");
        }
        public VeldrathQuestDefinition PendingVeldrathRequirement(VeldrathQuestDefinition q,VeldrathQuestCatalogue data)
        {
            if(q==null)return null;
            foreach(string id in q.requires)if(!QuestComplete(id))return PendingVeldrathRequirement(data.Find(id),data);
            return q;
        }
        public bool AcceptVeldrathQuest(VeldrathQuestDefinition q)=>VeldrathQuestStatus(q)==CampaignQuestStatus.Available&&AcceptQuest(q.id);
        public bool RewardVeldrathQuest(VeldrathQuestDefinition q)
        {
            if(VeldrathQuestStatus(q)!=CampaignQuestStatus.Ready||quests.Count>=10000||rewards.Count>=10000)return false;
            string reward=q.id+":reward";
            if(rewards.Contains(reward)||!Exchange(Array.Empty<ItemStack>(),q.rewards,false))return false;
            // Exchange preflights bag and the existing weapon wallet before the single commit.
            rewards.Add(reward);quests.Add(q.id);GainExperience(q.experience);Changed?.Invoke();return true;
        }
        public bool CanCommitVeldrathChoice(VeldrathQuestNode node,int index)
        {
            // Detached preflight includes bag capacity, protected items and all seven wallets.
            // A failed grant must never leave a Mandate decision committed on its own.
            var wallet=new int[7];for(int i=0;i<7;i++)wallet[i]=readWallet((Edrath.Weapons.UpgradeMaterial)i);
            var candidate=new InventorySession(m=>wallet[(int)m],delta=>{for(int i=0;i<7;i++)if((long)wallet[i]+delta[i]<0||(long)wallet[i]+delta[i]>1000000)return false;for(int i=0;i<7;i++)wallet[i]+=delta[i];return true;},Capture());
            return candidate.CommitVeldrathChoice(node,index);
        }
        public bool CommitVeldrathChoice(VeldrathQuestNode node,int index)
        {
            if(node==null||index<0||index>=node.choices.Length||VeldrathFact("choice."+node.id)||quests.Count+8>=10000)return false;
            var choice=node.choices[index];
            // Earlier saves already reported this event before it had two branches.
            if(!string.IsNullOrEmpty(choice.witness)&&VeldrathFact(node.eventId))return false;
            foreach(var id in node.requires)if(!VeldrathFact(id))return false;
            foreach(var id in choice.requires)if(!VeldrathFact(id))return false;
            if(!Exchange(choice.costs,choice.grants,false))return false;
            quests.Add(VeldrathFactPrefix+"choice."+node.id);
            quests.Add(VeldrathFactPrefix+"choice."+node.id+"."+index);
            quests.Add(VeldrathFactPrefix+node.eventId);quests.Add(VeldrathFactPrefix+choice.eventId);
            foreach(string fact in choice.facts)quests.Add(VeldrathFactPrefix+fact);
            Changed?.Invoke();return true;
        }
        // Before this revision, the access investigation paid the whole XP allotment.
        // Credit its new preparation in old saves without paying the split allotment twice.
        // This grants no dungeon victory, inventory item or discovery fact.
        public int CreditHistoricalVeldrathPreparations(VeldrathQuestCatalogue catalogue)
        {
            int credited=0;
            foreach(var q in catalogue.quests)
            {
                if(!q.id.EndsWith(":preparation",StringComparison.Ordinal)||QuestComplete(q.id)||!QuestComplete("veldrath:q:"+(q.chain+1)+":main:2"))continue;
                if(quests.Count>=10000||rewards.Count>=10000)break;
                quests.Add(q.id);rewards.Add(q.id+":reward");credited++;
            }
            if(credited>0)Changed?.Invoke();return credited;
        }
        public int ResolveVeldrathQuests(VeldrathQuestCatalogue catalogue)
        {
            CreditHistoricalVeldrathPreparations(catalogue);
            int resolved=0;
            // At most one pass per quest in a DAG. Historical discoveries remain useful on reload.
            for(int pass=0;pass<catalogue.quests.Length;pass++)
            {
                bool changed=false;foreach(var q in catalogue.quests)
                {
                    if(q.autoAccept&&VeldrathQuestStatus(q)==CampaignQuestStatus.Available){AcceptQuest(q.id);changed=true;}
                    if(RewardVeldrathQuest(q)){resolved++;changed=true;}
                }
                if(!changed)break;
            }
            return resolved;
        }
    }
}
