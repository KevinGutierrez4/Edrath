using System;using System.Collections.Generic;
namespace Edrath.Character
{
    public enum AppearanceFidelity { ExactComplete, ApproximateNeedsArt }
    public readonly struct AppearanceResolution
    {
        public readonly string Look,Missing;public readonly AppearanceFidelity Fidelity;
        public bool Exact=>Fidelity==AppearanceFidelity.ExactComplete;
        public AppearanceResolution(string look,string missing){Look=look;Missing=missing;Fidelity=string.IsNullOrEmpty(missing)?AppearanceFidelity.ExactComplete:AppearanceFidelity.ApproximateNeedsArt;}
        public string Notice=>Exact?"":Look=="forest-h0"||Look=="forest-h1"?"Rasgos históricos reconstruidos. Se conservan los datos originales.":"Vista aproximada: faltan sprites completos para tus rasgos o prendas históricos. Tus datos originales se conservan sin reemplazarlos.";
    }
    public static class AppearanceCompatibility
    {
        static bool NonDefaultWardrobe(CharacterIdentity i){if(!i.HasWardrobe)return false;foreach(var item in i.Wardrobe[0].items)if(item.id!=WardrobeCatalogue.LegacyId(item.slot,0)||item.cloth!="original"||item.leather!="original"||item.trim!="original")return true;return false;}
        // Only the two recorded v0 signatures. Changing a name, voice or story
        // mark must not change art, nor should a nearby signature inherit it.
        public static bool TryHistorical(CharacterIdentity i,out string look)
        {
            look=null;
            if(i.FullLookVersion!=0 || i.CompleteOutfit!="forest" || i.Eyes!=2 ||
               i.Accessory!=0 || i.HeadShape!=0 || i.HiddenParts!=0 || i.Outfit!=0 ||
               i.Upper!=0 || i.Lower!=0 || i.Footwear!=0 || i.Cape!=0 || i.Scarf!=0 ||
               i.Belt!=0 || i.Gloves!=0 || i.Shoulders!=0 || NonDefaultWardrobe(i)) return false;
            if(i.HairStyle==2 && i.HairColor==3 && i.Skin==1 && i.Face==2)look="forest-h0";
            if(i.HairStyle==3 && i.HairColor==2 && i.Skin==2 && i.Face==0)look="forest-h1";
            return look!=null;
        }
        public static AppearanceResolution Resolve(CharacterIdentity identity)
        {
            identity.Validate();string look=CompleteOutfitLibrary.OutfitFor(identity);
            // An explicitly authored full look is authoritative, including its palette.
            if(!string.IsNullOrEmpty(identity.CompleteOutfit)&&identity.FullLookVersion==1)return new AppearanceResolution(look,"");
            if(TryHistorical(identity,out _))
                return new AppearanceResolution(look,"Reconstrucción de rasgos históricos pendiente de cotejo artístico");
            var missing=new List<string>();
            if(identity.HairStyle!=0)missing.Add("peinado "+identity.HairStyle);
            if(identity.HairColor!=0)missing.Add("color de cabello "+identity.HairColor);
            if(identity.Skin!=0)missing.Add("piel "+identity.Skin);
            if(identity.Face!=0||identity.Eyes!=0||identity.HeadShape!=0)missing.Add("rostro/ojos");
            if(identity.Accessory!=0)missing.Add("accesorio "+identity.Accessory);
            if(string.IsNullOrEmpty(identity.CompleteOutfit)&&(identity.Outfit!=0||identity.Upper!=0||identity.Lower!=0||identity.Footwear!=0||identity.Cape!=0||identity.Scarf!=0||identity.Belt!=0||identity.Gloves!=0||identity.Shoulders!=0||identity.HiddenParts!=0||NonDefaultWardrobe(identity)))missing.Add("combinación histórica de prendas");
            return new AppearanceResolution(look,string.Join(", ",missing));
        }
    }
}
