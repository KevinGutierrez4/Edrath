using UnityEngine;
namespace Edrath.Inventory
{
    public static partial class ItemCatalogue
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void RegisterXalkoraItems()
        {
            if(!Exists("quest.nucleus_germination"))Put(new ItemDefinition("quest.nucleus_germination","Núcleo de Germinación","Núcleo de la Madre de las Esporas, guardiana del Templo de la Carne Verde.",ItemCategory.Quest,1,0,rarity:ItemRarity.Legendary,continent:3));
        }
    }
}
