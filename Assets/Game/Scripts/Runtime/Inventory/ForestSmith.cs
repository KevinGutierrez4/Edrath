using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Inventory
{
    public static class ForestSmith
    {
        public static readonly string[] Parts={"hide","spore","bark","rune","ember","heart","thread","marrow","crown","shard","fang","thorn","shield","ash","husk"};
        public static readonly string[] Names={"Piel curtida","Espora vítrea","Corteza viva","Runas de hilo","Ámbar de caza","Corazón del Vigía","Seda de la Viuda","Médula micelar","Asta del Ciervo","Esquirla de hierro","Colmillo de carbón","Espina mellada","Placa de ámbar","Huso de bruma","Bronce quebrado"};
        public static readonly string[] Sources={"Lobos y acechadores","Esporas saltarinas","Guardianes y bestias","Druidas marchitos","Cacerías de minijefes","Vigía de Corteza","Viuda Musgosa","Sepulturero Micelar","Ciervo de las Mil Raíces","Desmontar equipo","Colmillo de hollín","El Desollarramas","Coraza de ámbar","El Tejedor de bruma","La Quebrantacampanas"};
        public static readonly string[] Tiles={"Peto","Yelmo","Guantes","Grebas","Botas","Anillo","Amuleto"};
        public static readonly string[] Forged={"forge.chest","forge.helm","forge.gloves","forge.legs","forge.boots","forge.ring","forge.mark","forge.oath"};
        public static readonly string[] SetNames={"Peto del Vigía","Yelmo marchito","Garras de la Viuda","Grebas del Polen","Botas de savia","Anillo de la Arboleda","Corazón del Mandato","Anillo de los Cinco"};
        static readonly string[] Lore={"15% de protección física.","+20 de vida máxima.","+8% de daño físico.","+12 de resistencia.","+6% de velocidad al caminar.","+10% de regeneración de maná.","+12 de vida y +10 de maná.","+18 de maná. Cinco cacerías de Veldrath."};
        static readonly Dictionary<string,(int slot,int stat)> pieces=new();
        public static bool Special(string id)=>id!=null&&(id.StartsWith("find.",StringComparison.Ordinal)||id.StartsWith("forge.",StringComparison.Ordinal));
        public static bool Supply(string id)=>id!=null&&id.StartsWith("trophy.",StringComparison.Ordinal);
        public static int Slot(string id)=>id!=null&&pieces.TryGetValue(id,out var p)?p.slot:-1;
        public static int Value(string id)=>id!=null&&pieces.TryGetValue(id,out var p)?p.stat:0;
        public static string Drop(int lv,int tier,int slot)=>"find."+lv+"."+tier+"."+slot;
        public static void Install(Action<ItemDefinition> put)
        {
            for(int i=0;i<Parts.Length;i++)put(new ItemDefinition("trophy."+Parts[i],Names[i],Sources[i]+" · Bolsa de materiales",ItemCategory.Material,999999,0,rarity:i>=5&&i<=8?ItemRarity.Legendary:i==4?ItemRarity.Epic:ItemRarity.Uncommon,continent:1));
            string[] units={"% de protección física"," de vida","% de daño físico","% de protección física"," de resistencia"," de maná"," de vida"};
            for(int lv=1;lv<=10;lv++)for(int tier=0;tier<4;tier++)for(int slot=0;slot<7;slot++){
                string id=Drop(lv,tier,slot);
                int power=1+(lv-1)/3+tier;
                int stat=slot==0?4+power:slot==1||slot==6?power*2:slot==3||slot==2?1+power/2:power+2;
                pieces.Add(id,(slot,stat));
                put(new ItemDefinition(id,Tiles[slot]+new[]{" de viaje"," del lindero"," de bruma"," de espino"}[tier]+" · "+lv,"Nivel "+lv+" · +"+stat+units[slot]+".",ItemCategory.Armor,1,0,rarity:(ItemRarity)tier,continent:1));
            }
            int[] stats={15,20,8,0,0,0,12,18};
            for(int i=0;i<Forged.Length;i++){
                pieces.Add(Forged[i],(i==7?5:i,stats[i]));
                put(new ItemDefinition(Forged[i],SetNames[i],Lore[i]+(i<6?" Guardián Marchito.":""),ItemCategory.Armor,1,0,rarity:i==6?ItemRarity.Mandate:ItemRarity.Legendary,continent:1));
            }
        }
        // Keep trophies renewable. Boss materials certify a recipe and are never consumed.
        public static readonly int[] Seal={0,0,1,2,1,2,3,2};
        public static readonly int[] Visits={3,2,5,7,4,6,10,15};
        public static void Recipes(Dictionary<string,CraftingRecipe> book)
        {
            void Add(int i,int coins,params ItemStack[] parts){
                var cost=new List<ItemStack>(parts){new ItemStack("material.coins",coins)};
                book.Add(Forged[i],new CraftingRecipe(Forged[i],Forged[i],cost.ToArray(),1,1));
            }
            ItemStack P(int p,int n)=>new ItemStack("trophy."+Parts[p],n);
            book.Add("trophy.ember",new CraftingRecipe("trophy.ember","trophy.ember",new[]{P(9,4)},1,1));
            Add(0,90,P(0,3),P(2,3),new ItemStack("material.ore",4));
            Add(1,50,P(0,2),new ItemStack("material.plant",3));
            Add(2,65,P(0,2),P(1,3),P(3,1));
            Add(3,70,P(2,4),P(1,2),new ItemStack("material.region.1",3));
            Add(4,45,P(0,2),P(1,2));
            Add(5,75,P(3,3),P(4,1),new ItemStack("material.ore",2));
            Add(7,150,P(10,1),P(11,1),P(12,1),P(13,1),P(14,1));
            Add(6,120,P(3,3),P(4,3),P(2,3));
        }
        public static int Part(string species)=>species.Contains("espora")?1:species.Contains("druida")?3:species.Contains("guardian")||species.Contains("bestia")?2:0;
        public static int Boss(string s)=>s.Contains("vigia")?0:s.Contains("viuda")?1:s.Contains("sepulturero")?2:s.Contains("ciervo")?3:-1;
        static readonly int[][] Odds={new[]{15,2,0,0},new[]{22,8,1,0},new[]{25,18,8,1},new[]{0,35,25,8},new[]{0,0,100,20}};
        public static int[] Rates(int rank)=>Odds[Mathf.Clamp(rank-1,0,4)];
        public static string Bestiary(string species,int rank)
        {
            if(!species.StartsWith("veldrath:"))return "";
            int part=rank==5&&Boss(species)>=0?5+Boss(species):rank>=4?4:Part(species);
            string result="\n\n"+Names[part]+(rank>=4?" · garantizado":" · 65%, seguro al tercer intento de la familia");
            string[] tags={"Común","Poco común","Raro","Épico"};
            var odds=Rates(rank);for(int i=0;i<4;i++)if(odds[i]>0)result+="\n"+tags[i]+" · "+odds[i]+"%";
            return result;
        }
    }
    public sealed partial class InventorySaveState
    {
        public int roadSeed;public float daylightSeconds;
        public int forestSeed,forestKills,forestDry,forestHunt;
        public int[] forestMiss;
        public int forestLook,forestFinish;
    }
    public sealed partial class InventorySession
    {
        public int RoadSeed {get{if(state.roadSeed==0)state.roadSeed=1+(Guid.NewGuid().GetHashCode()&3);return state.roadSeed;}}
        public float ForestHour=>Mathf.Repeat(9+state.daylightSeconds/60f,24);
        public void AdvanceSky(float seconds){if(seconds>0&&float.IsFinite(seconds))state.daylightSeconds=Mathf.Repeat(state.daylightSeconds+seconds,1440);}
        public int FindSerial=>state.forestKills;
        public string LastFind{get;private set;}
        public int PatrolCycle=>state.forestHunt;
        public void RenewPatrol(){if(state.forestHunt<500)state.forestHunt++;Changed?.Invoke();}
        public void NextStyle(bool finish){
            int n=SealOwned(3)?4:SealOwned(1)?3:SealOwned(0)?2:1;
            if(finish)state.forestFinish=(state.forestFinish+1)%n;
            else state.forestLook=(state.forestLook+1)%n;
            Changed?.Invoke();
        }
        public int OutfitStyle=>state.forestLook;
        public int WeaponFinish=>state.forestFinish;
        public int ExploredTrades{get{int n=0;foreach(var id in rewards)if(id.StartsWith("veldrath:trade:")&&id.LastIndexOf(':')==14)n++;return n;}}
        public bool SealOwned(int i)=>VeldrathFact("d"+i+".boss")||Count("trophy."+ForestSmith.Parts[5+i])>0;
        public bool CanForge(string id){
            int k=Array.IndexOf(ForestSmith.Forged,id);
            return k<0||SealOwned(ForestSmith.Seal[k])&&ExploredTrades>=ForestSmith.Visits[k]&&(k!=6||VeldrathFact("s.secret")||VeldrathFact("s.alternative"));
        }
        public string ForgeHint(string id){
            int k=Array.IndexOf(ForestSmith.Forged,id);if(k<0)return "";
            int boss=ForestSmith.Seal[k];
            return (SealOwned(boss)?"✓ ":"Falta ")+ForestSmith.Names[5+boss]+" · Parajes "+Math.Min(ExploredTrades,ForestSmith.Visits[k])+"/"+ForestSmith.Visits[k]+(k==6?"\nTambién requiere un secreto del Santuario.":"");
        }
        public int ForestSet{get{int n=0;for(int i=0;i<6;i++)if(IsWorn(ForestSmith.Forged[i]))n++;return n;}}
        public int WornValue(GearSlot slot)=>ForestSmith.Value(Worn(slot));
        public int ChestGuard(string id)=>string.IsNullOrEmpty(id)?0:(ForestSmith.Special(id)?ForestSmith.Value(id):8)+2*ArmorLevel(id);
        public bool Recycle(string id){
            if(!ForestSmith.Special(id)||!id.StartsWith("find.")||IsWorn(id)||ArmorLevel(id)>0)return false;
            return Exchange(new[]{new ItemStack(id,1)},new[]{new ItemStack("trophy.shard",1+(int)ItemCatalogue.Get(id).Rarity)});
        }
        public bool ClaimForest(string key,int xp,List<ItemStack> grants,string species,int level,int rank,bool repeat)
        {
            if(HasClaimed(key))return false;
            if(state.forestSeed==0)state.forestSeed=Guid.NewGuid().GetHashCode()|1;
            int seed=state.forestSeed;
            unchecked{foreach(char c in key)seed=seed*31+c;}
            var dice=new System.Random(seed);
            var misses=state.forestMiss?.Length==4?(int[])state.forestMiss.Clone():new int[4];
            int part=ForestSmith.Part(species),boss=ForestSmith.Boss(species);
            var reward=repeat?new List<ItemStack>():new List<ItemStack>(grants);
            var notes=new List<string>();
            void Give(int index,int amount){
                reward.Add(new ItemStack("trophy."+ForestSmith.Parts[index],amount));
                notes.Add(ForestSmith.Names[index]+" ×"+amount);
            }
            if(rank==5&&boss>=0)Give(5+boss,1);
            else if(rank>=4)Give(4,1);
            else if(dice.Next(100)<65||misses[part]>=2){Give(part,1);misses[part]=0;}
            else misses[part]++;
            int spare=Capacity-UsedSlots, dry=state.forestDry+1;
            var rates=ForestSmith.Rates(rank);
            for(int tier=3;tier>=0;tier--){
                if(dice.Next(100)>=rates[tier]&&!(tier==0&&dry>=7))continue;
                string id=ForestSmith.Drop(Mathf.Clamp(level,1,10),tier,dice.Next(7));
                if(Count(id)>0||spare<=4)Give(9,1+tier);
                else{reward.Add(new ItemStack(id,1));notes.Insert(0,ItemCatalogue.Get(id).Name);spare--;}
                dry=0;
            }
            if(!Claim(key,repeat?0:xp,reward.ToArray()))return false;
            state.forestMiss=misses;state.forestDry=dry;state.forestKills++;
            LastFind=string.Join(" · ",notes);Changed?.Invoke();return true;
        }
    }
}

