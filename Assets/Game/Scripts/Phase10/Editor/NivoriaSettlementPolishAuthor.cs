using System.IO;
using UnityEngine;
using UnityEditor;
namespace Edrath.Nivoria.Editor
{
    public static class NivoriaSettlementPolishAuthor
    {
        public static void Create()
        {
            const string folder="Assets/Game/Resources/Nivoria/SettlementPolish",pack="Assets/EmaceArt/Slavic World Free/Prefabs/";
            if(File.Exists(folder+"/Dressing.asset"))throw new IOException("Preserve previous authored dressing");
            var data=ScriptableObject.CreateInstance<NivoriaSettlementDressing>();
            data.Cauldron=AssetDatabase.LoadAssetAtPath<GameObject>(pack+"Items/Crockery/EA_Items_House_cauldron_soup_01a_PRE.prefab");
            data.Fence=AssetDatabase.LoadAssetAtPath<GameObject>(pack+"Fence/Plank2/EA03_Fence_Plank_02a_PRE.prefab");
            data.Basket=AssetDatabase.LoadAssetAtPath<GameObject>(pack+"Prop/Container/EA03_Prop_Vegetable_Basket_01a_PRE.prefab");
            if(data.Cauldron==null||data.Fence==null||data.Basket==null)throw new IOException("Existing licensed dressing prefabs missing");
            AssetDatabase.CreateAsset(data,folder+"/Dressing.asset");AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/Phase10/SettlementPolish_20261207/AuthorResult.json","{\"success\":true,\"existingProps\":3,\"importedPackages\":0}");
        }
    }
}
