using System;
using System.Collections.Generic;
using Edrath.Weapons;

namespace Edrath.Inventory
{
    [Serializable] public sealed class ItemStack { public string id; public int count; public ItemStack(){} public ItemStack(string key,int quantity){id=key;count=quantity;} }
    [Serializable] public sealed class EquipmentUpgradeState{public string id;public int level;}
    [Serializable] public sealed partial class InventorySaveState
    {
        public const int CurrentVersion=1;
        public int version=CurrentVersion, capacity=32, experience, level=1, skillPoints,continent=1;
        public int[] attributes=new int[4];
        public string equippedArmor;
        // Chest stays in its historical field. The weapon belongs to WeaponCombat.
        public string[] worn;
        public int curveRevision;
        public string Worn(GearSlot slot)=>slot==GearSlot.Chest?equippedArmor:worn==null||worn.Length==0?null:worn[(int)slot-1];
        public ItemStack[] items=Array.Empty<ItemStack>();
        public EquipmentUpgradeState[] equipmentUpgrades=Array.Empty<EquipmentUpgradeState>();
        public string[] claimedRewards=Array.Empty<string>(), completedRecipes=Array.Empty<string>(), questFlags=Array.Empty<string>();
        public float useCooldown, thermalRemaining, focusRemaining, shadowRemaining;
        public void Validate()
        {
            if(forestLook<0||forestLook>3||forestFinish<0||forestFinish>3||forestHunt<0||forestHunt>500)throw new ArgumentException("Invalid forest collection");
            if(version!=CurrentVersion||continent<1||continent>4||capacity<1||capacity>128||level<1||level>40||experience<0||experience>100000000||skillPoints<0||skillPoints>39||attributes==null||attributes.Length!=4||items==null||claimedRewards==null||completedRecipes==null||questFlags==null)throw new ArgumentException("Invalid inventory state.");
            int spent=0;foreach(int n in attributes){if(n<0||n>39)throw new ArgumentException("Invalid attribute.");spent+=n;}
            if(spent+skillPoints!=level-1||LevelAt(experience)!=level || xpRemainder<0 || xpRemainder>=100 || Math.Abs((long)xpOrigin)>100000 || !Enum.IsDefined(typeof(Edrath.Progression.CampaignDifficulty),xpMode))throw new ArgumentException("Progression points or level inconsistent.");
            var ids=new HashSet<string>(StringComparer.Ordinal);int slots=0;
            foreach(var item in items){if(item==null||!ids.Add(item.id)||!ItemCatalogue.Exists(item.id)||item.count<=0||item.count>1000000||ItemCatalogue.Get(item.id).Wallet.HasValue)throw new ArgumentException("Invalid or duplicate stack.");if(!ForestSmith.Supply(item.id))slots+=(item.count+ItemCatalogue.Get(item.id).Stack-1)/ItemCatalogue.Get(item.id).Stack;}
            if(slots>capacity)throw new ArgumentException("Inventory exceeds capacity.");
            if(curveRevision<0||curveRevision>1||worn!=null&&worn.Length!=0&&worn.Length!=8)throw new ArgumentException("Invalid inventory revision or slot count.");
            var occupied=new HashSet<string>();
            foreach(var slot in Gear.Slots){
                var piece=Worn(slot);
                if(!string.IsNullOrEmpty(piece)&&(!ids.Contains(piece)||!Gear.Fits(piece,slot)||!occupied.Add(piece)))
                    throw new ArgumentException("Missing, duplicated or incompatible equipment.");
            }
            var gearIds=new HashSet<string>(StringComparer.Ordinal);foreach(var gear in equipmentUpgrades??Array.Empty<EquipmentUpgradeState>())if(gear==null||!ids.Contains(gear.id)||!gearIds.Add(gear.id)||!Gear.Chest(gear.id)||gear.level<1||gear.level>4)throw new ArgumentException("Invalid equipment upgrade.");
            ValidateIds(claimedRewards);ValidateIds(completedRecipes);ValidateIds(questFlags);ValidateWorldState();
            foreach(float n in new[]{useCooldown,thermalRemaining,focusRemaining,shadowRemaining})if(float.IsNaN(n)||float.IsInfinity(n)||n<0||n>3600)throw new ArgumentException("Invalid inventory clock.");
        }
        static void ValidateIds(string[] values){if(values.Length>10000)throw new ArgumentException("Too many progress facts.");var ids=new HashSet<string>(StringComparer.Ordinal);foreach(string id in values)if(string.IsNullOrWhiteSpace(id)||id.Length>160||!ids.Add(id))throw new ArgumentException("Invalid progress fact.");}
        public static int RequiredExperience(int nextLevel) => nextLevel<=1?0:50*(nextLevel-1)*nextLevel;
        public static int LevelFor(int xp){int n=1;while(n<40&&xp>=RequiredExperience(n+1))n++;return n;}

        // Offsets are used only when adopting a pre-curve campaign. Never rewrite earned XP.
        public Edrath.Progression.CampaignDifficulty xpMode;
        public int xpOrigin, xpRemainder;
        public int CostPercent => xpMode switch {
            Edrath.Progression.CampaignDifficulty.Easy => 96,
            Edrath.Progression.CampaignDifficulty.Hard => 104,
            Edrath.Progression.CampaignDifficulty.Absolute => 108, _ => 100 };
        public int GainPercent => 200 - CostPercent;
        static readonly int[] Forest={0,0,120,360,810,1510,2460,3600,4850,6150,7500};
        public static int CampaignXP(int n)
        {
            if(n<2)return 0;
            if(n<=10)return Forest[n];
            // 1360..1540 per level. Preserve the total cost of Nivoria and the later gaps.
            int k=n-10;
            return n<=20?7500+1350*k+10*k*k:RequiredExperience(n)+3000;
        }
        public static int CampaignLevel(int xp){int n=1;while(n<40&&xp>=CampaignXP(n+1))n++;return n;}
        public int Threshold(int n) => n<=1 ? 0 : (curveRevision==1?CampaignXP(n):RequiredExperience(n))*CostPercent/100 + xpOrigin;
        public int LevelAt(int total)
        {
            int n=1;
            while(n<40 && total>=Threshold(n+1)) n++;
            return n;
        }
        internal int Credit(int baseXp)
        {
            long scaled=(long)baseXp*GainPercent+xpRemainder;
            xpRemainder=(int)(scaled%100);
            return (int)(scaled/100);
        }
        public static int RecommendedContinent(int level) => Math.Min(4,Math.Max(1,(level-1)/10+1));
    }

    // All inventory mutations are preflighted on a detached snapshot before one commit.
    // Existing WeaponProgression remains the one authority for seven upgrade currencies.
    public sealed partial class InventorySession
    {
        InventorySaveState state;
        readonly Dictionary<string,int> counts=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly Dictionary<string,int> gearLevels=new Dictionary<string,int>(StringComparer.Ordinal);
        readonly HashSet<string> rewards=new HashSet<string>(StringComparer.Ordinal), recipes=new HashSet<string>(StringComparer.Ordinal), quests=new HashSet<string>(StringComparer.Ordinal);
        readonly Func<UpgradeMaterial,int> readWallet;
        readonly Func<int[],bool> exchangeWallet;
        public event Action Changed;
        public event Action<int,int,int[]> LevelIncreased;
        // Runtime epoch only: lets transient operations cancel when a checkpoint replaces state.
        public long RestoreRevision {get;private set;}
        public InventorySaveState State=>Capture();
        public int Capacity=>state.capacity;
        public int UsedSlots{get{int n=0;foreach(var p in counts)if(!ForestSmith.Supply(p.Key))n+=(p.Value+ItemCatalogue.Get(p.Key).Stack-1)/ItemCatalogue.Get(p.Key).Stack;return n;}}
        public int Level=>state.level;
        public int SkillPoints=>state.skillPoints;
        Edrath.Progression.CampaignDifficulty? campaignCurve;
        public void BindCampaignCurve(Edrath.Progression.CampaignDifficulty mode)
        {
            Edrath.Progression.CampaignChallenge.Validate(mode);
            if(campaignCurve.HasValue && campaignCurve.Value!=mode)throw new InvalidOperationException("Dificultad fijada");
            campaignCurve=mode;
            if(state.xpMode==mode&&state.curveRevision==1)return;
            if(state.xpMode!=mode&&(state.curveRevision==1||state.xpMode!=Edrath.Progression.CampaignDifficulty.Intermediate))throw new InvalidOperationException("Curva incompatible");
            // Project only the unearned portion of this level. Earned XP and attributes stay untouched.
            int n=state.level,oldStart=state.Threshold(n),oldEnd=n==40?oldStart:state.Threshold(n+1);
            state.xpMode=mode;state.curveRevision=1;state.xpOrigin=0;
            if(n==40){state.xpOrigin=oldStart-state.Threshold(40);return;}
            int start=state.Threshold(n),span=state.Threshold(n+1)-start;
            int progress=(int)((long)(state.experience-oldStart)*span/(oldEnd-oldStart));
            state.xpOrigin=state.experience-start-progress;
        }
        public string ExperienceReadout => "EXP "+Experience+(Level<40?" / "+state.Threshold(Level+1):" · MAX")+"   ·   Ganancia "+state.GainPercent+"%   ·   Coste "+state.CostPercent+"%";
        public int Experience=>state.experience;
        public int Continent=>state.continent;
        public void SetContinent(int value){if(value<1||value>4)throw new ArgumentOutOfRangeException(nameof(value));state.continent=value;Changed?.Invoke();}
        public string EquippedArmor=>state.equippedArmor;
        public int Count(string id){var item=ItemCatalogue.Get(id);return item.Wallet.HasValue?readWallet(item.Wallet.Value):counts.TryGetValue(id,out int n)?n:0;}
        public InventorySession(Func<UpgradeMaterial,int> wallet,Func<int[],bool> exchange,InventorySaveState saved=null)
        {readWallet=wallet??throw new ArgumentNullException(nameof(wallet));exchangeWallet=exchange??throw new ArgumentNullException(nameof(exchange));Restore(saved??new InventorySaveState());}
        public void Restore(InventorySaveState saved)
        {
            saved.Validate();state=UnityEngine.JsonUtility.FromJson<InventorySaveState>(UnityEngine.JsonUtility.ToJson(saved));
            if(campaignCurve.HasValue)BindCampaignCurve(campaignCurve.Value);
            ApplyAutomaticGrowth();
            counts.Clear();foreach(var p in state.items)counts.Add(p.id,p.count);gearLevels.Clear();foreach(var gear in state.equipmentUpgrades??Array.Empty<EquipmentUpgradeState>())gearLevels.Add(gear.id,gear.level);rewards.Clear();foreach(string id in state.claimedRewards)rewards.Add(id);recipes.Clear();foreach(string id in state.completedRecipes)recipes.Add(id);quests.Clear();foreach(string id in state.questFlags)quests.Add(id);RestoreRevision++;Changed?.Invoke();
        }
        public InventorySaveState Capture()
        {
            var result=UnityEngine.JsonUtility.FromJson<InventorySaveState>(UnityEngine.JsonUtility.ToJson(state));
            var ids=new List<string>(counts.Keys);ids.Sort(StringComparer.Ordinal);var items=new List<ItemStack>();foreach(string id in ids)items.Add(new ItemStack(id,counts[id]));result.items=items.ToArray();
            var gear=new List<EquipmentUpgradeState>();var gearKeys=new List<string>(gearLevels.Keys);gearKeys.Sort(StringComparer.Ordinal);foreach(string id in gearKeys)gear.Add(new EquipmentUpgradeState{id=id,level=gearLevels[id]});result.equipmentUpgrades=gear.ToArray();
            result.claimedRewards=Sorted(rewards);result.completedRecipes=Sorted(recipes);result.questFlags=Sorted(quests);return result;
        }
        static string[] Sorted(HashSet<string> values){var a=new List<string>(values);a.Sort(StringComparer.Ordinal);return a.ToArray();}
        public bool Exchange(ItemStack[] costs,ItemStack[] grants)=>Exchange(costs,grants,true);
        bool Exchange(ItemStack[] costs,ItemStack[] grants,bool notify)
        {
            if(costs==null||grants==null)return false;
            var next=new Dictionary<string,int>(counts,StringComparer.Ordinal);var delta=new long[7];
            if(!Accumulate(costs,-1,next,delta))return false;
            foreach(var p in next)if(p.Value<0)return false;
            for(int i=0;i<7;i++)if(readWallet((UpgradeMaterial)i)+delta[i]<0)return false;
            if(!Accumulate(grants,1,next,delta))return false;
            int slots=0;foreach(var pair in next){if(pair.Value<0||pair.Value>1000000)return false;if(!ForestSmith.Supply(pair.Key))slots+=(pair.Value+ItemCatalogue.Get(pair.Key).Stack-1)/ItemCatalogue.Get(pair.Key).Stack;}
            if(slots>Capacity)return false;var changes=new int[7];
            foreach(var slot in Gear.Slots){
                var id=state.Worn(slot);
                if(!string.IsNullOrEmpty(id)&&(!next.TryGetValue(id,out int remain)||remain<1))return false;
            }
            foreach(string id in gearLevels.Keys)if(!next.TryGetValue(id,out int held)||held<=0)return false;
            for(int i=0;i<7;i++){long total=readWallet((UpgradeMaterial)i)+delta[i];if(total<0||total>1000000||delta[i]<int.MinValue||delta[i]>int.MaxValue)return false;changes[i]=(int)delta[i];}
            if(!exchangeWallet(changes))return false;counts.Clear();foreach(var p in next)if(p.Value>0)counts.Add(p.Key,p.Value);if(notify)Changed?.Invoke();return true;
        }
        static bool Accumulate(ItemStack[] items,int sign,Dictionary<string,int> next,long[] wallet)
        {
            if(items.Length>256)return false;
            foreach(var p in items){if(p==null||!ItemCatalogue.Exists(p.id)||p.count<=0||p.count>1000000)return false;var d=ItemCatalogue.Get(p.id);if(d.Wallet.HasValue)wallet[(int)d.Wallet.Value]+=(long)sign*p.count;else{next.TryGetValue(p.id,out int old);long n=old+(long)sign*p.count;if(n<int.MinValue||n>int.MaxValue)return false;next[p.id]=(int)n;}}return true;
        }
        public bool Acquire(string id,int count)=>Exchange(Array.Empty<ItemStack>(),new[]{new ItemStack(id,count)});
        public bool Consume(string id,int count=1)=>Exchange(new[]{new ItemStack(id,count)},Array.Empty<ItemStack>());
        public bool Discard(string id,int count,bool confirmed)
        {if(!confirmed||!ItemCatalogue.Exists(id)||ItemCatalogue.Get(id).Protected||IsWorn(id)||ItemCatalogue.Get(id).Category==ItemCategory.Weapon)return false;return Consume(id,count);}
        public bool Buy(string id,int count)
        {if(!ItemCatalogue.Exists(id)||Gear.Wearable(id)&&(Count(id)>0||count!=1)||count<=0||count>100||ItemCatalogue.Get(id).Price<=0||ItemCatalogue.Get(id).Wallet.HasValue||ItemCatalogue.Get(id).Continent!=0&&ItemCatalogue.Get(id).Continent!=Continent)return false;return Exchange(new[]{new ItemStack("material.coins",checked(ItemCatalogue.Get(id).Price*count))},new[]{new ItemStack(id,count)});}
        public bool Sell(string id,int count)
        {if(!ItemCatalogue.Exists(id)||ItemCatalogue.Get(id).Protected||IsWorn(id)||ItemCatalogue.Get(id).Category==ItemCategory.Weapon||ItemCatalogue.Get(id).Wallet.HasValue||count<=0||count>100)return false;return Exchange(new[]{new ItemStack(id,count)},new[]{new ItemStack("material.coins",Math.Max(1,ItemCatalogue.Get(id).Price/3)*count)});}
        public string Worn(GearSlot slot)=>state.Worn(slot);
        public bool IsWorn(string id)
        {
            if(string.IsNullOrEmpty(id))return false;
            foreach(var slot in Gear.Slots)if(state.Worn(slot)==id)return true;
            return false;
        }
        public int PhysicalGuard=>(ForestSet==6?5:0)+ChestGuard(EquippedArmor)+WornValue(GearSlot.Legs)
            +(IsWorn("gear.helm")?3:0)+(IsWorn("gear.greaves")?3:0);
        public int HealthBonus=>WornValue(GearSlot.Head)+WornValue(GearSlot.Amulet)+(IsWorn("gear.heart")?6:0)+(IsWorn("gear.signet")?4:0);
        public int ManaBonus=>WornValue(GearSlot.LeftRing)+WornValue(GearSlot.RightRing)+(IsWorn("forge.mark")?10:0)+(IsWorn("gear.echo")?6:0);
        public int StaminaBonus=>WornValue(GearSlot.Boots)+(IsWorn("forge.legs")?12:0)+(IsWorn("gear.boots")?5:0);
        public bool EquipArmor(string id)=>Wear(GearSlot.Chest,id);
        public bool Wear(GearSlot slot,string id)
        {
            if((uint)slot>8)return false;
            if(!string.IsNullOrEmpty(id)&&(!Gear.Fits(id,slot)||Count(id)<1||IsWorn(id)&&Worn(slot)!=id))return false;
            if(slot==GearSlot.Chest)state.equippedArmor=id??"";
            else{
                if(state.worn==null||state.worn.Length==0)state.worn=new string[8];
                state.worn[(int)slot-1]=id??"";
            }
            Changed?.Invoke();return true;
        }
        public bool ToggleGear(string id)
        {
            foreach(var slot in Gear.Slots)if(state.Worn(slot)==id)return Wear(slot,"");
            foreach(var slot in Gear.Slots)if(Gear.Fits(id,slot)&&string.IsNullOrEmpty(Worn(slot)))return Wear(slot,id);
            foreach(var slot in Gear.Slots)if(Gear.Fits(id,slot))return Wear(slot,id);
            return false;
        }
        public bool CycleSlot(GearSlot slot)
        {
            var next=NextSlotItem(slot);
            return next!=null&&Wear(slot,next);
        }
        // null means unavailable, empty means remove the current piece.
        public string NextSlotItem(GearSlot slot)
        {
            var current=Worn(slot);
            bool past=string.IsNullOrEmpty(current);
            foreach(var d in ItemCatalogue.All){
                if(d.Id==current){past=true;continue;}
                if(past&&Gear.Fits(d.Id,slot)&&Count(d.Id)>0&&!IsWorn(d.Id))return d.Id;
            }
            return string.IsNullOrEmpty(current)?null:"";
        }
        public int ArmorLevel(string id)=>id!=null&&gearLevels.TryGetValue(id,out int level)?level:0;
        public bool UpgradeArmor(string id,WeaponProgression rules,string certifiedQuestId=null)
        {
            if(rules==null||!Gear.Chest(id)||Count(id)<=0)return false;int next=ArmorLevel(id)+1;
            if(next>4||next==4&&(string.IsNullOrEmpty(certifiedQuestId)||!QuestComplete(certifiedQuestId)))return false;
            var requested=rules.Costs(next);var costs=new List<ItemStack>();for(int i=0;i<requested.Length;i++)if(requested[i]>0)costs.Add(new ItemStack("material."+((UpgradeMaterial)i).ToString().ToLowerInvariant(),requested[i]));
            if(!Exchange(costs.ToArray(),Array.Empty<ItemStack>(),false))return false;gearLevels[id]=next;Changed?.Invoke();return true;
        }
        public bool Claim(string persistentId,int xp,ItemStack[] grants)
        {
            if(string.IsNullOrWhiteSpace(persistentId)||persistentId.Length>160||rewards.Contains(persistentId)||rewards.Count>=10000||xp<0||xp>1000000||!Exchange(Array.Empty<ItemStack>(),grants,false))return false;
            rewards.Add(persistentId);int priorLevel=state.level;var priorAttributes=(int[])state.attributes.Clone();
            state.experience=Math.Min(100000000,state.experience+state.Credit(xp));int level=state.LevelAt(state.experience);state.skillPoints+=level-state.level;state.level=level;ApplyAutomaticGrowth();Changed?.Invoke();
            if(level>priorLevel){var growth=new int[4];for(int i=0;i<4;i++)growth[i]=state.attributes[i]-priorAttributes[i];LevelIncreased?.Invoke(priorLevel,level,growth);}return true;
        }
        void GainExperience(int xp)
        {
            int prior=state.level;var old=(int[])state.attributes.Clone();state.experience=Math.Min(100000000,state.experience+state.Credit(xp));int next=state.LevelAt(state.experience);state.skillPoints+=next-state.level;state.level=next;ApplyAutomaticGrowth();
            if(next>prior){var delta=new int[4];for(int i=0;i<4;i++)delta[i]=state.attributes[i]-old[i];LevelIncreased?.Invoke(prior,next,delta);}
        }
        public bool HasClaimed(string id)=>rewards.Contains(id);
        // Kept for binary/source compatibility with historical diagnostics; no manual allocation.
        public bool Allocate(int attribute)=>false;
        void ApplyAutomaticGrowth()
        {
            // Preserve spent attributes from legacy saves. Only consume unspent points,
            // always developing the least advanced existing attribute. No new budget.
            while(state.skillPoints>0){int chosen=0;for(int i=1;i<4;i++)if(state.attributes[i]<state.attributes[chosen])chosen=i;state.attributes[chosen]++;state.skillPoints--;}
        }
        public int Attribute(int index)=>state.attributes[index];
        public bool QuestComplete(string id)=>quests.Contains(id);
        public bool DeliverQuest(string id,string item,int count)
        {if(string.IsNullOrWhiteSpace(id)||id.Length>160||quests.Count>=10000||quests.Contains(id)||!Exchange(new[]{new ItemStack(item,count)},Array.Empty<ItemStack>(),false))return false;quests.Add(id);Changed?.Invoke();return true;}
        public bool HasCrafted(string id)=>recipes.Contains(id);
        public bool Craft(string recipeId)
        {
            var recipe=CraftingCatalogue.Get(recipeId);if(recipe==null||!CanForge(recipeId)||Gear.Wearable(recipe.Output)&&Count(recipe.Output)>0||recipe.Continent!=0&&recipe.Continent!=Continent||!Exchange(recipe.Cost,new[]{new ItemStack(recipe.Output,recipe.Count)},false))return false;recipes.Add(recipeId);Changed?.Invoke();return true;
        }
        public float UseCooldown=>state.useCooldown;
        public bool Thermal=>state.thermalRemaining>0;
        public bool Focused=>state.focusRemaining>0;
        public bool Hidden=>state.shadowRemaining>0;
        public void Tick(float delta)
        {Edrath.Character.ResourcePool.RequireNonNegative(delta,nameof(delta));TickGathering(delta);state.useCooldown=Math.Max(0,state.useCooldown-delta);state.thermalRemaining=Math.Max(0,state.thermalRemaining-delta);state.focusRemaining=Math.Max(0,state.focusRemaining-delta);state.shadowRemaining=Math.Max(0,state.shadowRemaining-delta);}
        public void CommitUse(ItemEffect effect)
        {state.useCooldown=1.2f;if(effect==ItemEffect.Thermal)state.thermalRemaining=30;if(effect==ItemEffect.Concentration)state.focusRemaining=20;if(effect==ItemEffect.ShadowVeil)state.shadowRemaining=15;Changed?.Invoke();}
    }
    public sealed class CraftingRecipe
    {public readonly string Id,Output;public readonly ItemStack[] Cost;public readonly int Count,Continent;public CraftingRecipe(string id,string output,ItemStack[] cost,int count=1,int continent=0){Id=id;Output=output;Cost=cost;Count=count;Continent=continent;}}
    public static class CraftingCatalogue
    {
        static readonly Dictionary<string,CraftingRecipe> recipes=new Dictionary<string,CraftingRecipe>(StringComparer.Ordinal);
        static CraftingCatalogue(){foreach(var item in ItemCatalogue.All)if(item.Effect!=ItemEffect.None)recipes.Add(item.Id,new CraftingRecipe(item.Id,item.Id,new[]{new ItemStack("material.plant",item.Id.StartsWith("scroll.",StringComparison.Ordinal)?3:2),new ItemStack("material.coins",item.Id.StartsWith("scroll.",StringComparison.Ordinal)?20:5)}));for(int i=1;i<=4;i++)recipes.Add("refine.region."+i,new CraftingRecipe("refine.region."+i,"material.biome",new[]{new ItemStack("material.region."+i,2),new ItemStack("material.coins",5)},1,i));
            void Pattern(string item,int plant,int ore,int sap,int coins)
            {
                var cost=new List<ItemStack>();
                if(plant>0)cost.Add(new ItemStack("material.plant",plant));
                if(ore>0)cost.Add(new ItemStack("material.ore",ore));
                if(sap>0)cost.Add(new ItemStack("material.region.1",sap));
                cost.Add(new ItemStack("material.coins",coins));
                recipes.Add(item,new CraftingRecipe(item,item,cost.ToArray(),1,1));
            }
            Pattern("gear.gloves",3,0,0,8);
            Pattern("gear.boots",2,1,0,7);
            Pattern("gear.helm",1,2,0,9);
            Pattern("gear.greaves",1,2,0,9);
            Pattern("gear.signet",0,3,0,10);
            Pattern("gear.echo",0,1,2,11);
            Pattern("gear.heart",0,0,3,12);
            Pattern("relic.bud",2,1,3,15);ForestSmith.Recipes(recipes);
        }
        public static CraftingRecipe Get(string id)=>id!=null&&recipes.TryGetValue(id,out var r)?r:null;
    }
}
