using System;
using System.Collections.Generic;
namespace Edrath.Inventory
{
    [Serializable] public sealed class ContainerState { public string id; public ItemStack[] items=Array.Empty<ItemStack>(); }
    [Serializable] public sealed class GatherState { public string id; public float remaining; public int cycle; }
    public sealed partial class InventorySaveState
    {
        public ContainerState[] containers=Array.Empty<ContainerState>();
        public GatherState[] gathering=Array.Empty<GatherState>();
        public string[] acceptedQuests=Array.Empty<string>();
        // Optional in existing saves. Presentation preference travels with this campaign.
        public string trackedVeldrathQuest;
        void ValidateWorldState()
        {
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var c in containers??Array.Empty<ContainerState>())
            {
                if(c==null||string.IsNullOrWhiteSpace(c.id)||c.id.Length>160||!ids.Add(c.id)||c.items==null||c.items.Length>128)throw new ArgumentException("Invalid container.");
                var keys=new HashSet<string>(StringComparer.Ordinal);
                foreach(var p in c.items)if(p==null||!ItemCatalogue.Exists(p.id)||!keys.Add(p.id)||p.count<=0||p.count>1000000)throw new ArgumentException("Invalid container stack.");
            }
            ids.Clear();foreach(var g in gathering??Array.Empty<GatherState>())if(g==null||string.IsNullOrWhiteSpace(g.id)||g.id.Length>160||!ids.Add(g.id)||float.IsNaN(g.remaining)||float.IsInfinity(g.remaining)||g.remaining<0||g.remaining>3600||g.cycle<0||g.cycle>1000000)throw new ArgumentException("Invalid gathering state.");
            ValidateIds(acceptedQuests??Array.Empty<string>());
            if(trackedVeldrathQuest!=null&&(trackedVeldrathQuest.Length>160||trackedVeldrathQuest.Length>0&&string.IsNullOrWhiteSpace(trackedVeldrathQuest)))throw new ArgumentException("Invalid tracked quest.");
        }
    }
    public sealed partial class InventorySession
    {
        ContainerState Container(string id)=>Array.Find(state.containers??Array.Empty<ContainerState>(),c=>c.id==id);
        public ItemStack[] Stored(string id){var c=Container(id);var copy=new List<ItemStack>();if(c!=null)foreach(var p in c.items)copy.Add(new ItemStack(p.id,p.count));return copy.ToArray();}
        public bool EnsureContainer(string id,ItemStack[] initial)
        {
            if(string.IsNullOrWhiteSpace(id)||id.Length>160||initial==null)return false;
            if(Container(id)!=null)return true;
            var next=new List<ContainerState>(state.containers??Array.Empty<ContainerState>());if(next.Count>=10000)return false;
            next.Add(new ContainerState{id=id,items=HasClaimed(id)?Array.Empty<ItemStack>():initial});
            var candidate=Capture();candidate.containers=next.ToArray();try{candidate.Validate();}catch(ArgumentException){return false;}
            state.containers=UnityEngine.JsonUtility.FromJson<InventorySaveState>(UnityEngine.JsonUtility.ToJson(candidate)).containers;Changed?.Invoke();return true;
        }
        public bool Transfer(string containerId,string itemId,int quantity,bool deposit)
        {
            var c=Container(containerId);if(c==null||!ItemCatalogue.Exists(itemId)||quantity<=0||quantity>1000000)return false;
            var d=ItemCatalogue.Get(itemId);
            if(deposit&&(d.Protected||d.Category==ItemCategory.Weapon||IsWorn(itemId)||ArmorLevel(itemId)>0))return false;
            var entries=new Dictionary<string,int>(StringComparer.Ordinal);foreach(var p in c.items)entries[p.id]=p.count;
            entries.TryGetValue(itemId,out int held);long count=(long)held+(deposit?quantity:-quantity);
            if(count<0||count>1000000||count>0&&!entries.ContainsKey(itemId)&&entries.Count>=128)return false;
            var move=new[]{new ItemStack(itemId,quantity)};
            if(!Exchange(deposit?move:Array.Empty<ItemStack>(),deposit?Array.Empty<ItemStack>():move,false))return false;
            entries[itemId]=(int)count;var rows=new List<ItemStack>();foreach(var pair in entries)if(pair.Value>0)rows.Add(new ItemStack(pair.Key,pair.Value));rows.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));c.items=rows.ToArray();Changed?.Invoke();return true;
        }
        public bool QuestAccepted(string id)=>Array.IndexOf(state.acceptedQuests??Array.Empty<string>(),id)>=0;
        // Non-delivery objectives close only after their existing one-time reward transaction committed.
        public bool CompleteObjectiveQuest(string id,string committedReward)
        {
            if(!QuestAccepted(id)||QuestComplete(id)||!HasClaimed(committedReward)||quests.Count>=10000)return false;
            quests.Add(id);Changed?.Invoke();return true;
        }
        public bool AcceptQuest(string id)
        {
            if(string.IsNullOrWhiteSpace(id)||id.Length>160||QuestAccepted(id)||QuestComplete(id))return false;
            var entries=new List<string>(state.acceptedQuests??Array.Empty<string>());if(entries.Count>=10000)return false;entries.Add(id);state.acceptedQuests=entries.ToArray();Changed?.Invoke();return true;
        }
        public float GatherRemaining(string id){var g=Array.Find(state.gathering??Array.Empty<GatherState>(),x=>x.id==id);return g==null?(HasClaimed(id)?float.PositiveInfinity:0):g.remaining;}
        public bool Gather(string id,int xp,ItemStack[] grants,float regeneration)
        {
            if(string.IsNullOrWhiteSpace(id)||id.Length>160||xp<0||xp>1000000||float.IsNaN(regeneration)||float.IsInfinity(regeneration)||regeneration<=0||regeneration>3600||GatherRemaining(id)>0)return false;
            var g=Array.Find(state.gathering??Array.Empty<GatherState>(),x=>x.id==id);
            if(g!=null&&g.cycle>=1000000)return false;
            if(!Exchange(Array.Empty<ItemStack>(),grants,false))return false;
            if(g==null){g=new GatherState{id=id};var list=new List<GatherState>(state.gathering??Array.Empty<GatherState>());list.Add(g);state.gathering=list.ToArray();}
            g.cycle++;g.remaining=regeneration;
            if(rewards.Add(id)){GainExperience(xp);}
            Changed?.Invoke();return true;
        }
        public void TickGathering(float delta)
        {
            Edrath.Character.ResourcePool.RequireNonNegative(delta,nameof(delta));bool ready=false;
            foreach(var g in state.gathering??Array.Empty<GatherState>()){float before=g.remaining;g.remaining=Math.Max(0,g.remaining-delta);ready|=before>0&&g.remaining==0;}if(ready)Changed?.Invoke();
        }
    }
}
