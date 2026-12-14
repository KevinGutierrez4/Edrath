using System;
using Edrath.Character;
using Edrath.Inventory;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class VeldrathApothecaryDefinition:ScriptableObject
    {
        public ActorDirectionalArt Art;
        public float VisualScale=1;
        public string[] IngredientItems={"quest.veldrath_roots_ingredient","quest.veldrath_grove_ingredient","quest.veldrath_pollen_ingredient"};
        public ItemStack[] Reward={new ItemStack("potion.health",2),new ItemStack("potion.mana",1),new ItemStack("potion.antidote",1)};
        public int Experience=200;
        public string Scope="D1-B: unnamed apothecary, three regional ingredients, potions/XP; configurable provisional P0. No new narrative outcome or final art approval.";
        public void Validate()
        {
            if(Art==null||!Art.Complete||IngredientItems==null||IngredientItems.Length!=3||Reward==null||Reward.Length==0||Experience<0||Experience>1000000)throw new ArgumentException("Incomplete apothecary configuration.");
            var ids=new System.Collections.Generic.HashSet<string>();foreach(string id in IngredientItems)if(!ids.Add(id)||!ItemCatalogue.Exists(id)||ItemCatalogue.Get(id).Category!=ItemCategory.Quest)throw new ArgumentException("Three distinct item ingredients required.");
            foreach(var grant in Reward)if(grant==null||grant.count<1||!ItemCatalogue.Exists(grant.id)||ItemCatalogue.Get(grant.id).Category!=ItemCategory.Consumable)throw new ArgumentException("D1-B reward is consumables and configurable experience.");
        }
    }
}
