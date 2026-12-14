using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Inventory
{
    public enum CampaignQuestStatus { Locked, Available, Active, Ready, Completed, Failed }
    [Serializable] public sealed class VeldrathQuestObjective
    {
        public string text, location;
        public string[] events=Array.Empty<string>();
        public bool optional;
    }
    [Serializable] public sealed class VeldrathQuestDefinition
    {
        public string id,name,type,description,story,motivation,giver,failure,completion;
        public int chain,experience;
        public bool narrativeProposal=true,autoAccept;
        public string[] requires=Array.Empty<string>(),failEvents=Array.Empty<string>();
        public string[] linkedNodes=Array.Empty<string>();
        public VeldrathQuestObjective[] objectives=Array.Empty<VeldrathQuestObjective>();
        public ItemStack[] rewards=Array.Empty<ItemStack>();
    }
    [Serializable] public sealed class VeldrathQuestChoice
    {
        public string label,reply,consequence,eventId;
        public string witness,at,followUp;
        public string[] requires=Array.Empty<string>(),facts=Array.Empty<string>();
        public ItemStack[] costs=Array.Empty<ItemStack>(),grants=Array.Empty<ItemStack>();
        public bool resistMandate;
    }
    [Serializable] public sealed class VeldrathQuestNode
    {
        public string id,label,scene,kind,speaker,text,eventId,repeatText;
        public string[] requires=Array.Empty<string>(),accepts=Array.Empty<string>();
        public int chain,npc=-1,minimumEncounters;
        public float x,z;
        public bool hiddenUntilPrerequisite;
        public VeldrathQuestChoice[] choices=Array.Empty<VeldrathQuestChoice>();
    }
    [Serializable] public sealed class VeldrathQuestNpc
    {
        public string id,name,personality,history,motivation,relationship;
        public int artRole,voice;
        public Color tint=Color.white;
    }
    [Serializable] public sealed class VeldrathQuestCatalogue
    {
        public int version=1;
        public string narrativeStatus;
        public VeldrathQuestDefinition[] quests;
        public VeldrathQuestNode[] nodes;
        public VeldrathQuestNpc[] npcs;
        static VeldrathQuestCatalogue cached;
        public static VeldrathQuestCatalogue Load()
        {
            if(cached!=null)return cached;
            var text=Resources.Load<TextAsset>("VeldrathQuests/Campaign");
            if(text==null)throw new InvalidOperationException("Missing authored Veldrath quest catalogue.");
            var value=JsonUtility.FromJson<VeldrathQuestCatalogue>(text.text);value.Validate();return cached=value;
        }
        public VeldrathQuestDefinition Find(string id)=>Array.Find(quests,q=>q.id==id);
        public void Validate()
        {
            if(version!=1||quests==null||nodes==null||npcs==null)throw new ArgumentException("Invalid quest catalogue.");
            var ids=new HashSet<string>(StringComparer.Ordinal);int main=0,side=0,secret=0;
            foreach(var q in quests)
            {
                if(q==null||string.IsNullOrWhiteSpace(q.id)||!ids.Add(q.id)||q.chain<0||q.chain>3||!q.narrativeProposal||
                    string.IsNullOrWhiteSpace(q.name)||string.IsNullOrWhiteSpace(q.story)||string.IsNullOrWhiteSpace(q.motivation)||
                    string.IsNullOrWhiteSpace(q.giver)||string.IsNullOrWhiteSpace(q.failure)||q.objectives==null||q.objectives.Length==0||q.experience<0)
                    throw new ArgumentException("Incomplete quest.");
                foreach(var o in q.objectives)if(o==null||string.IsNullOrWhiteSpace(o.text)||string.IsNullOrWhiteSpace(o.location)||o.events==null||o.events.Length==0)throw new ArgumentException("Incomplete objective: "+q.id);
                foreach(var item in q.rewards)if(!ItemCatalogue.Exists(item.id)||item.count<1)throw new ArgumentException("Unknown quest reward.");
                if(q.type=="Principal")main++;else if(q.type=="Secundaria")side++;else if(q.type=="Secreto")secret++;else throw new ArgumentException("Unknown quest type.");
            }
            if(main!=32||side!=24||secret!=18)throw new ArgumentException("Expected 32 main, 20 side quests and 18 secrets.");
            foreach(var q in quests)foreach(var pre in q.requires)if(!ids.Contains(pre))throw new ArgumentException("Broken quest prerequisite: "+pre);
            var visited=new HashSet<string>();var visiting=new HashSet<string>();foreach(var q in quests)Visit(q,visiting,visited);
            ids.Clear();foreach(var n in nodes)
            {
                if(n==null||!ids.Add(n.id)||string.IsNullOrWhiteSpace(n.text)||string.IsNullOrWhiteSpace(n.eventId)||n.npc>=npcs.Length||n.choices.Length>3)throw new ArgumentException("Invalid quest interaction.");
                foreach(string accept in n.accepts)if(Find(accept)==null)throw new ArgumentException("Unknown offered quest.");
                foreach(var c in n.choices)if(string.IsNullOrWhiteSpace(c.label)||string.IsNullOrWhiteSpace(c.consequence)||string.IsNullOrWhiteSpace(c.reply)||string.IsNullOrWhiteSpace(c.eventId))throw new ArgumentException("Incomplete choice.");
            }
        }
        void Visit(VeldrathQuestDefinition q,HashSet<string> visiting,HashSet<string> visited)
        {
            if(visited.Contains(q.id))return;if(!visiting.Add(q.id))throw new ArgumentException("Cyclic quest prerequisites.");
            foreach(string id in q.requires)Visit(Find(id),visiting,visited);visiting.Remove(q.id);visited.Add(q.id);
        }
    }
}
