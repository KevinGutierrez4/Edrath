using System;
using System.Collections.Generic;
using Edrath.Weapons;

namespace Edrath.Inventory
{
    public enum GearSlot { Chest, Head, Gloves, Legs, Boots, LeftRing, RightRing, Amulet, Relic }
    public static class Gear
    {
        public static readonly GearSlot[] Slots=(GearSlot[])Enum.GetValues(typeof(GearSlot));
        static readonly string[] Names={"Pecho","Cabeza","Manos","Piernas","Pies","Anillo izq.","Anillo der.","Amuleto","Reliquia"};
        public static string Label(GearSlot slot)=>Names[(int)slot];
        public static bool Chest(string id)=>ForestSmith.Slot(id)==0||id=="armor.travel"||id=="armor.nivoria";
        public static bool Fits(string id,GearSlot slot)=>ForestSmith.Special(id)?ForestSmith.Slot(id)==(slot==GearSlot.RightRing?5:slot==GearSlot.Amulet?6:slot==GearSlot.Relic?-2:(int)slot):slot switch{
            GearSlot.Chest=>Chest(id),GearSlot.Head=>id=="gear.helm",GearSlot.Gloves=>id=="gear.gloves",
            GearSlot.Legs=>id=="gear.greaves",GearSlot.Boots=>id=="gear.boots",
            GearSlot.LeftRing or GearSlot.RightRing=>id=="gear.signet"||id=="gear.echo",
            GearSlot.Amulet=>id=="gear.heart",GearSlot.Relic=>id=="relic.ancient"||id=="relic.bud",_=>false};
        public static bool Wearable(string id){foreach(var slot in Slots)if(Fits(id,slot))return true;return false;}
    }
    public enum ItemCategory { Weapon, Armor, Consumable, Material, Relic, Quest }
    public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary, Mandate }
    public enum ItemEffect { None, Health, Stamina, Mana, Antidote, Thermal, Concentration, Purify, Ration, FireLance, IcePrison, ShadowVeil, ArcaneRupture, HealingCircle, Repulsion, VoidCall }
    public sealed class ItemDefinition
    {
        public readonly string Id, Name, Description;
        public readonly ItemCategory Category;
        public readonly ItemRarity Rarity;
        public readonly ItemEffect Effect;
        public readonly int Stack, Price;
        public readonly int Continent;
        public readonly UpgradeMaterial? Wallet;
        public bool Protected => ForestSmith.Supply(Id)||Id.StartsWith("forge.")|| Category == ItemCategory.Quest || Category == ItemCategory.Relic;
        public ItemDefinition(string id, string name, string description, ItemCategory category, int stack=20, int price=20,
            ItemEffect effect=ItemEffect.None, ItemRarity rarity=ItemRarity.Common, UpgradeMaterial? wallet=null,int continent=0)
        { Id=id; Name=name; Description=description; Category=category; Stack=stack; Price=price; Effect=effect; Rarity=rarity; Wallet=wallet;Continent=continent; }
    }
    // Stable semantic ids. Provisional numerical tuning is separate from canonical item effects.
    public static class ItemCatalogue
    {
        static readonly Dictionary<string,ItemDefinition> index = new Dictionary<string,ItemDefinition>(StringComparer.Ordinal);
        public static IReadOnlyCollection<ItemDefinition> All => index.Values;
        static ItemCatalogue()
        {
            Add("potion.health","Poción de vida","Recupera 45 de salud.",ItemEffect.Health);
            Add("potion.stamina","Poción de resistencia","Recupera 55 de resistencia.",ItemEffect.Stamina);
            Add("potion.mana","Elixir de maná","Recupera 40 de maná.",ItemEffect.Mana);
            Add("potion.antidote","Antídoto","Elimina el veneno activo.",ItemEffect.Antidote);
            Add("potion.thermal","Tónico térmico","Reduce frío y calor durante 30 s.",ItemEffect.Thermal);
            Add("potion.focus","Brebaje de concentración","Asistencia de puntería limitada a 6° durante 20 s; respeta obstáculos.",ItemEffect.Concentration);
            Add("potion.purifier","Frasco purificador","Reduce acumulación de maldición; requiere el Fragmento.",ItemEffect.Purify);
            Add("ration.explorer","Ración de explorador","Recuperación moderada de recursos fuera de combate.",ItemEffect.Ration);
            Add("scroll.fire","Lanza Ígnea","Proyectil de fuego de un solo uso.",ItemEffect.FireLance,60);
            Add("scroll.ice","Prisión de Hielo","Inmoviliza temporalmente a un enemigo.",ItemEffect.IcePrison,65);
            Add("scroll.shadow","Velo de Sombras","Reduce temporalmente la distancia de detección.",ItemEffect.ShadowVeil,65);
            Add("scroll.rupture","Ruptura Arcana","Debilita temporalmente los escudos mágicos.",ItemEffect.ArcaneRupture,70);
            Add("scroll.heal","Círculo Sanador","Restaura salud dentro de un área durante 4 s.",ItemEffect.HealingCircle,70);
            Add("scroll.repulsion","Sello de Repulsión","Aleja a los enemigos cercanos.",ItemEffect.Repulsion,65);
            Add("scroll.void","Llamado del Vacío","Daño elevado; aumenta la acumulación de maldición.",ItemEffect.VoidCall,95);
            string[] names={"Bastón","Hacha","Estoque","Arco"};
            for(int i=0;i<4;i++)Put(new ItemDefinition("weapon."+((WeaponKind)i).ToString().ToLowerInvariant(),names[i],"Arma existente: conserva sus controles, habilidades y ramas.",ItemCategory.Weapon,1,120));
            string[] materialNames={"Monedas","Material básico","Material de bioma","Herramienta de fabricación","Componente de élite","Componente de jefe","Núcleo de mazmorra"};
            for(int i=0;i<7;i++)Put(new ItemDefinition("material."+((UpgradeMaterial)i).ToString().ToLowerInvariant(),materialNames[i],"Recurso compartido con las mejoras de armas.",ItemCategory.Material,999, i==0?1:12+i*8,rarity:i==6?ItemRarity.Legendary:i==5?ItemRarity.Epic:i==4?ItemRarity.Rare:i==2?ItemRarity.Uncommon:ItemRarity.Common,wallet:(UpgradeMaterial)i));
            Put(new ItemDefinition("material.plant","Planta de fabricación","Para pociones y equipo. Crece en el Vergel violeta.",ItemCategory.Material,50,6));
            Put(new ItemDefinition("material.ore","Mineral de fabricación","Para piezas de equipo y anillos. Buscalo en la Cantera muda.",ItemCategory.Material,50,8));
            string[] regions={"Veldrath","Nivoria","Xal'Kora","Ignaroth"};
            for(int i=0;i<regions.Length;i++)Put(new ItemDefinition("material.region."+(i+1),"Material de "+regions[i],i==0?"Savia de Veldrath. Buscala en el Roble herido para fabricar joyas y reliquias.":"Se obtiene en su continente y se refina en una mesa de trabajo.",ItemCategory.Material,50,16,rarity:ItemRarity.Uncommon,continent:i+1));
            Put(new ItemDefinition("armor.travel","Armadura de viaje","Protección ligera; reduce el daño físico un 8%. Conserva tu atuendo.",ItemCategory.Armor,1,100));
            Put(new ItemDefinition("armor.nivoria","Abrigo de navegante","Reduce la exposición al frío un 45%. Protección física ligera. Conserva tu atuendo.",ItemCategory.Armor,1,120,continent:2));
            Put(new ItemDefinition("quest.nucleus_frost","Núcleo de Escarcha","Núcleo de la Reina del Invierno Hueco. Conserva la memoria de los portadores de Nivoria.",ItemCategory.Quest,1,0,rarity:ItemRarity.Legendary,continent:2));
            Put(new ItemDefinition("quest.nucleus_germination","Núcleo de Germinación","Núcleo de la Madre de las Esporas, guardiana del Templo de la Carne Verde.",ItemCategory.Quest,1,0,rarity:ItemRarity.Legendary,continent:3));
            void Piece(string id,string name,string text,int price)=>Put(new ItemDefinition("gear."+id,name,text,ItemCategory.Armor,1,price,rarity:ItemRarity.Uncommon,continent:1));
            Piece("helm","Yelmo de corteza","Cabeza · +3 % de protección física.",46);
            Piece("gloves","Guantes de espino","Manos · +3 % de daño físico.",55);
            Piece("greaves","Calzas de roble","Piernas · +3 % de protección física.",48);
            Piece("boots","Botas de senda","Pies · +5 de resistencia máxima.",40);
            Piece("signet","Sello del bosque","Anillo · +4 de vida máxima.",60);
            Piece("echo","Anillo del eco","Anillo · +6 de maná máximo.",60);
            Piece("heart","Corazón de savia","Amuleto · +6 de vida máxima.",75);
            ForestSmith.Install(Put);
            Put(new ItemDefinition("relic.bud","Brote sellado","Reliquia · Reduce un 4 % el coste de maná.",ItemCategory.Relic,1,95,rarity:ItemRarity.Rare,continent:1));
            Put(new ItemDefinition("relic.ancient","Reliquia antigua","Reliquia · Reduce un 4 % el coste de resistencia.",ItemCategory.Relic,1,0,rarity:ItemRarity.Epic));
            Put(new ItemDefinition("quest.proof","Objeto de misión","Prueba de entrega de ensayo; solo una entrega certificada puede consumirla.",ItemCategory.Quest,1,0));
            Put(new ItemDefinition("quest.nucleus_sap","Núcleo de Savia","Núcleo del Ciervo de las Mil Raíces. La ruta a Nivoria requiere también completar las tres mazmorras previas de Veldrath.",ItemCategory.Quest,1,0,rarity:ItemRarity.Legendary,continent:1));
            Put(new ItemDefinition("quest.veldrath_roots_ingredient","Ingrediente de raíces","Muestra para El último boticario, recogida junto a Raíces del Primer Lamento.",ItemCategory.Quest,1,0,continent:1));
            Put(new ItemDefinition("quest.veldrath_grove_ingredient","Ingrediente de arboleda","Muestra para El último boticario, recogida junto a la Arboleda de los Susurros.",ItemCategory.Quest,1,0,continent:1));
            Put(new ItemDefinition("quest.veldrath_pollen_ingredient","Ingrediente de polen","Muestra para El último boticario, recogida junto a las Catacumbas del Polen Negro.",ItemCategory.Quest,1,0,continent:1));
        }
        static void Add(string id,string name,string desc,ItemEffect effect,int price=25) => Put(new ItemDefinition(id,name,desc,ItemCategory.Consumable,id.StartsWith("scroll.",StringComparison.Ordinal)?5:20,price,effect,id.StartsWith("scroll.",StringComparison.Ordinal)?ItemRarity.Uncommon:ItemRarity.Common));
        static void Put(ItemDefinition definition) => index.Add(definition.Id,definition);
        public static ItemDefinition Get(string id) => id!=null&&index.TryGetValue(id,out var value)?value:throw new ArgumentException("Unknown item id: "+id);
        public static bool Exists(string id) => id!=null&&index.ContainsKey(id);
    }
}
