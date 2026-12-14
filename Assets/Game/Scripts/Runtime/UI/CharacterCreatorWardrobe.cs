using System;
using Edrath.Character;
namespace Edrath.UI
{
    public sealed partial class CharacterCreatorView
    {
        private int dyeSlot;
        public void SelectCompleteOutfit(string id){if(Array.IndexOf(CompleteOutfitLibrary.Ids,id)<0)throw new ArgumentException("Unknown complete outfit");Draft.CompleteOutfit=id;Draft.FullLookVersion=1;compareInitial=false;RefreshPreview();}
        public void SelectPaletteProfile(int profile){profile=System.Math.Max(0,System.Math.Min(CompleteOutfitLibrary.Profiles.Length-1,profile));Draft.FullLookVersion=1;Draft.Skin=profile==3?1:profile;Draft.HairColor=profile==1?4:profile==2?2:0;Draft.CompleteOutfit=CompleteOutfitLibrary.LookId(CompleteOutfitLibrary.OutfitFor(Draft),profile);compareInitial=false;RefreshPreview();}
        public bool SelectGarment(GarmentSlot slot,string id,out string reason)
        {
            var catalogue=WardrobeCatalogue.Load();reason="Catálogo no disponible";if(catalogue==null)return false;
            var current=Draft.HasWardrobe?Draft.Wardrobe[0]:WardrobeState.FromLegacy(Draft);
            if(!catalogue.TrySelect(current,slot,id,out var next,out reason))return false;
            Draft.Wardrobe=new[]{next};Draft.CompleteOutfit="";compareInitial=false;RefreshPreview();return true;
        }
        private string SelectedDye(string channel){var s=(Draft.HasWardrobe?Draft.Wardrobe[0]:WardrobeState.FromLegacy(Draft)).Selection((GarmentSlot)dyeSlot);return channel=="cloth"?s.cloth:channel=="leather"?s.leather:s.trim;}
        public void SetGarmentDye(GarmentSlot slot,string channel,string dye)
        {
            if(!WardrobePalette.Valid(dye)||channel!="cloth"&&channel!="leather"&&channel!="trim")throw new ArgumentException("Invalid dye channel");
            var state=Draft.HasWardrobe?Draft.Wardrobe[0].Copy():WardrobeState.FromLegacy(Draft);var entry=state.Selection(slot).Copy();
            if(channel=="cloth")entry.cloth=dye;else if(channel=="leather")entry.leather=dye;else entry.trim=dye;
            state.Put(entry);Draft.Wardrobe=new[]{state};RefreshPreview();
        }
    }
}
