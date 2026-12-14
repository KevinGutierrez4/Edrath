using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Character
{
    public enum GarmentSlot { Upper, Outerwear, Lower, Feet, Cape, Scarf, Belt, Hands, Shoulders }
    [Serializable] public sealed class GarmentSelection
    {
        public GarmentSlot slot;
        public string id="", cloth="original", leather="original", trim="original";
        public GarmentSelection Copy()=>(GarmentSelection)MemberwiseClone();
    }
    [Serializable] public sealed class WardrobeState
    {
        public int version=1;
        public GarmentSelection[] items=Array.Empty<GarmentSelection>();
        public WardrobeState Copy(){var copy=new WardrobeState{version=version,items=new GarmentSelection[items.Length]};for(int i=0;i<items.Length;i++)copy.items[i]=items[i]?.Copy();return copy;}
        public void Validate()
        {
            if(version!=1||items==null||items.Length>9)throw new ArgumentException("Invalid wardrobe version or slots");
            var slots=new HashSet<GarmentSlot>();foreach(var item in items){
                if(item==null||!Enum.IsDefined(typeof(GarmentSlot),item.slot)||!slots.Add(item.slot)||!ValidId(item.id,true)||!WardrobePalette.Valid(item.cloth)||!WardrobePalette.Valid(item.leather)||!WardrobePalette.Valid(item.trim))throw new ArgumentException("Invalid wardrobe selection");
            }
        }
        public static bool ValidId(string id,bool empty=false){if(id==null||id.Length>80||(!empty&&id.Length==0))return false;foreach(char c in id)if(!(c>='a'&&c<='z'||c>='0'&&c<='9'||c=='.'||c=='-'))return false;return true;}
        public GarmentSelection Selection(GarmentSlot slot){foreach(var item in items)if(item.slot==slot)return item;return new GarmentSelection{slot=slot};}
        public void Put(GarmentSelection item){var list=new List<GarmentSelection>(items);int index=list.FindIndex(s=>s.slot==item.slot);if(index<0)list.Add(item.Copy());else list[index]=item.Copy();items=list.ToArray();}
        public static WardrobeState FromLegacy(CharacterIdentity identity)
        {
            var result=new WardrobeState();foreach(GarmentSlot slot in Enum.GetValues(typeof(GarmentSlot))){int variant=WardrobeCatalogue.LegacyVariant(identity,slot);result.Put(new GarmentSelection{slot=slot,id=WardrobeCatalogue.LegacyId(slot,variant),cloth=slot==GarmentSlot.Upper?(identity.Outfit==1?"slate":identity.Outfit==2?"earth":"original"):"original"});}return result;
        }
    }
    [Serializable] public sealed class GarmentDefinition
    {
        public string id,name,family="edrath.hero.v1",poses;
        public GarmentSlot slot;
        public int legacyVariant,occupiedSlots;
        public int Occupancy=>occupiedSlots==0?1<<(int)slot:occupiedSlots;
    }
    public sealed class WardrobeCatalogue:ScriptableObject
    {
        public int version=1,poseCount;
        public GarmentDefinition[] garments=Array.Empty<GarmentDefinition>();
        private Dictionary<string,GarmentDefinition> lookup;
        public static WardrobeCatalogue Load()=>Resources.Load<WardrobeCatalogue>("WardrobeCatalogue");
        public bool TryGet(string id,out GarmentDefinition definition){if(lookup==null){lookup=new Dictionary<string,GarmentDefinition>(StringComparer.Ordinal);foreach(var entry in garments){if(!WardrobeState.ValidId(entry.id)||lookup.ContainsKey(entry.id))throw new InvalidOperationException("Invalid/duplicate garment ID");lookup.Add(entry.id,entry);}}return lookup.TryGetValue(id??"",out definition);}
        public void Invalidate()=>lookup=null;
        public bool Compatible(WardrobeState state,out string reason)
        {
            state.Validate();int occupied=0;foreach(var item in state.items){if(string.IsNullOrEmpty(item.id))continue;if(!TryGet(item.id,out var garment)||garment.slot!=item.slot||garment.family!="edrath.hero.v1"){reason="Prenda no disponible para este personaje";return false;}if((occupied&garment.Occupancy)!=0){reason="Estas prendas ocupan la misma zona";return false;}occupied|=garment.Occupancy;}reason="";return true;
        }
        public bool TrySelect(WardrobeState current,GarmentSlot slot,string id,out WardrobeState next,out string reason)
        {
            current.Validate();next=current.Copy();reason="";
            if(!string.IsNullOrEmpty(id)&&(!TryGet(id,out var requested)||requested.slot!=slot||requested.family!="edrath.hero.v1")){reason="Prenda no disponible para este personaje";return false;}
            if(string.IsNullOrEmpty(id)&&IsBase(slot))id=LegacyId(slot,0);
            int mask=string.IsNullOrEmpty(id)?0:TryGet(id,out var definition)?definition.Occupancy:0;
            var removed=new List<string>();foreach(var other in current.items){if(other.slot==slot||string.IsNullOrEmpty(other.id)||!TryGet(other.id,out var occupied)||(occupied.Occupancy&mask)==0)continue;var restored=other.Copy();restored.id=IsBase(other.slot)&&(mask&(1<<(int)other.slot))==0?LegacyId(other.slot,0):"";next.Put(restored);removed.Add(occupied.name);}
            var entry=next.Selection(slot).Copy();entry.id=id;next.Put(entry);
            if(!Compatible(next,out reason)){next=current.Copy();return false;}reason=removed.Count>0?"Se sustituyó: "+string.Join(", ",removed):"";return true;
        }
        public static bool IsBase(GarmentSlot slot)=>slot==GarmentSlot.Upper||slot==GarmentSlot.Lower||slot==GarmentSlot.Feet;
        public WardrobeState ResolveConflicts(WardrobeState saved)
        {
            var resolved=saved.Copy();int occupied=0;var ordered=new List<GarmentSelection>(saved.items);
            ordered.Sort((a,b)=>{int x=TryGet(a.id,out var aa)?aa.Occupancy:0,y=TryGet(b.id,out var bb)?bb.Occupancy:0;return CountBits(y).CompareTo(CountBits(x));});
            foreach(var item in ordered){if(string.IsNullOrEmpty(item.id)||!TryGet(item.id,out var garment))continue;if((occupied&garment.Occupancy)!=0){var removed=item.Copy();removed.id="";resolved.Put(removed);}else occupied|=garment.Occupancy;}return resolved;
        }
        private static int CountBits(int bits){int n=0;while(bits!=0){n+=bits&1;bits>>=1;}return n;}
        public static int LegacyVariant(CharacterIdentity c,GarmentSlot slot)=>slot==GarmentSlot.Upper?c.Upper:slot==GarmentSlot.Lower?c.Lower:slot==GarmentSlot.Feet?c.Footwear:slot==GarmentSlot.Cape?c.Cape:slot==GarmentSlot.Scarf?c.Scarf:slot==GarmentSlot.Belt?c.Belt:slot==GarmentSlot.Hands?c.Gloves:slot==GarmentSlot.Shoulders?c.Shoulders:0;
        public static string LegacyId(GarmentSlot slot,int variant)=>slot==GarmentSlot.Outerwear||variant==0&&(int)slot>3?"":slot.ToString().ToLowerInvariant()+"."+variant;
    }
    [Serializable] public sealed class GarmentPoseFrame
    {
        public string key,regions,coverage;
        public Texture2D atlas;
        public RectInt rect;
        public Vector2Int offset,canvas;
    }
}
