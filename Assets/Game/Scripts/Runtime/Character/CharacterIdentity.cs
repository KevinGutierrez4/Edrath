using System;

namespace Edrath.Character
{
    [Serializable]
    public sealed class CharacterIdentity
    {
        public string Name = "Errante";
        public int Skin, Face, HairStyle, HairColor, Eyes, Outfit, Accessory, Mark, Voice;
        // Additive v1 fields: old saves select the original appearance (all zero).
        public int Upper, Lower, Footwear, Cape, Scarf, Belt, Gloves, Shoulders, HeadShape, HiddenParts;
        public WardrobeState[] Wardrobe;
        public string CompleteOutfit = "";
        public int FullLookVersion;
        public bool HasWardrobe => Wardrobe != null && Wardrobe.Length == 1 && Wardrobe[0] != null;
        public bool UsesModules => !string.IsNullOrEmpty(CompleteOutfit) || HasWardrobe || HairStyle >= 3 || HairColor >= 3 || Upper != 0 || Lower != 0 || Footwear != 0 || Cape != 0 || Scarf != 0 || Belt != 0 || Gloves != 0 || Shoulders != 0 || Accessory != 0 || HeadShape != 0 || HiddenParts != 0;
        public bool IsDefault => Skin == 0 && Face == 0 && HairStyle == 0 && HairColor == 0 && Eyes == 0 && Outfit == 0 && Accessory == 0 && Mark == 0 && !UsesModules;
        public CharacterIdentity Copy() { var copy=(CharacterIdentity)MemberwiseClone(); if(Wardrobe!=null){copy.Wardrobe=new WardrobeState[Wardrobe.Length];for(int i=0;i<Wardrobe.Length;i++)copy.Wardrobe[i]=Wardrobe[i]?.Copy();}return copy; }
        public void Validate()
        {
            if(FullLookVersion<0||FullLookVersion>1)throw new ArgumentException("Unsupported full look version");
            if(!string.IsNullOrEmpty(CompleteOutfit)&&Array.IndexOf(CompleteOutfitLibrary.Ids,CompleteOutfit)<0)throw new ArgumentException("Conjunto completo no disponible");
            if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length > 24) throw new ArgumentException("El nombre debe tener entre 1 y 24 caracteres.");
            foreach (char c in Name) if (char.IsControl(c)) throw new ArgumentException("El nombre contiene caracteres de control.");
            foreach (int value in new[] { Skin, Face, Eyes, Outfit, Accessory, Mark, Voice })
                if (value < 0 || value > 2) throw new ArgumentOutOfRangeException(nameof(CharacterIdentity));
            Limit(HairStyle, 8); Limit(HairColor, 5); Limit(Upper, 5); Limit(Lower, 4);
            foreach (int value in new[] { Footwear, Cape, Scarf, Belt, Gloves, Shoulders }) Limit(value, 3);
            if(Wardrobe!=null){if(Wardrobe.Length>1)throw new ArgumentException("Invalid wardrobe payload");foreach(var wardrobe in Wardrobe){if(wardrobe==null)throw new ArgumentException("Null wardrobe");wardrobe.Validate();}}
            Limit(HeadShape, 1); Limit(HiddenParts, (1 << 11) - 1);
        }
        private static void Limit(int value, int maximum) { if (value < 0 || value > maximum) throw new ArgumentOutOfRangeException(nameof(CharacterIdentity)); }
    }
}
