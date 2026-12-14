using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Character
{
    public sealed partial class CosmeticSpriteCache
    {
        private WardrobeState wardrobe;
        private WardrobeCatalogue catalogue;
        private readonly Dictionary<string,GarmentPoseLibrary> garmentLibraries=new Dictionary<string,GarmentPoseLibrary>();
        public int CachedPoseCount=>frames.Count;
        public long CachedTextureBytes { get { long bytes=0;foreach(var f in frames.Values)foreach(var o in f.Owned)if(o is Texture2D t)bytes+=(long)t.width*t.height*4;return bytes; } }
        public int CachedPaletteCount=>legacy.CachedSpriteCount;
        public const long WardrobeTextureBudget=24*1024*1024;
        public static int LayerFor(GarmentSlot slot)=>slot==GarmentSlot.Upper||slot==GarmentSlot.Outerwear?2:slot==GarmentSlot.Lower?1:slot==GarmentSlot.Feet?5:slot==GarmentSlot.Cape?6:slot==GarmentSlot.Scarf?7:slot==GarmentSlot.Belt?8:slot==GarmentSlot.Hands?9:10;
        private Sprite ResolveWardrobe(Sprite source,int direction)
        {
            var frame=ResolveParts(source,direction);if(frame.Composite!=null)return frame.Composite;
            if(catalogue==null)catalogue=WardrobeCatalogue.Load();
            int w=(int)frame.Source.rect.width,h=(int)frame.Source.rect.height;
            var pixels=new Color32[w*h];var outer=new Color32[w*h];
            foreach(int layer in LayerOrder(direction)){
                
                GarmentSlot? slot=layer==1?GarmentSlot.Lower:layer==2?GarmentSlot.Upper:layer==5?GarmentSlot.Feet:layer>=6?(GarmentSlot?)(layer==6?GarmentSlot.Cape:layer==7?GarmentSlot.Scarf:layer==8?GarmentSlot.Belt:layer==9?GarmentSlot.Hands:GarmentSlot.Shoulders):null;
                var plane=frame.Layers[layer]!=null?frame.Layers[layer].texture.GetPixels32():null;
                if(slot.HasValue){var selection=EffectiveSelection(slot.Value);if(catalogue!=null&&catalogue.TryGet(selection.id,out var original)&&original.legacyVariant==0&&WardrobeCatalogue.IsBase(slot.Value)){if(plane!=null)for(int i=0;i<plane.Length;i++)plane[i]=WardrobePalette.Tint(plane[i],WardrobePalette.Region(plane[i]),selection);}else if(slot.Value==GarmentSlot.Hands&&string.IsNullOrEmpty(selection.id)){}else if(TryPlane(selection,frame.Source.name,w,h,out var baked))plane=baked;}
                if((identity.HiddenParts&(1<<layer))==0&&plane!=null)Overlay(pixels,plane);
                // The legacy brooch/ribbon shares the scarf plane, but is a separate choice.
                if(layer==7&&identity.Accessory>0&&(identity.HiddenParts&(1<<7))==0&&frame.Layers[7]!=null)Overlay(pixels,frame.Layers[7].texture.GetPixels32());
                if(layer==2&&(identity.HiddenParts&(1<<2))==0){TryPlane(wardrobe.Selection(GarmentSlot.Outerwear),frame.Source.name,w,h,out outer);Overlay(pixels,outer);}
            }
            frame.Composite=Make(frame,pixels,frame.Source.name);
            // Includes readable CPU copies: two copies per RGBA32 runtime texture.
            while(CachedTextureBytes*2>WardrobeTextureBudget&&frames.Count>1){string oldest=order.Dequeue();if(oldest==frame.Source.name){order.Enqueue(oldest);continue;}Release(frames[oldest]);frames.Remove(oldest);}
            return frame.Composite;
        }
        private GarmentSelection EffectiveSelection(GarmentSlot slot)
        {
            var chosen=wardrobe.Selection(slot).Copy();if(!string.IsNullOrEmpty(chosen.id)||!WardrobeCatalogue.IsBase(slot))return chosen;
            foreach(var other in wardrobe.items)if(other.slot!=slot&&catalogue!=null&&catalogue.TryGet(other.id,out var garment)&&(garment.Occupancy&(1<<(int)slot))!=0)return chosen;
            chosen.id=WardrobeCatalogue.LegacyId(slot,0);return chosen;
        }
        private bool TryPlane(GarmentSelection selection,string key,int w,int h,out Color32[] plane)
        {
            plane=null;
            if(string.IsNullOrEmpty(selection.id)){plane=new Color32[w*h];return true;}
            if(catalogue==null||!catalogue.TryGet(selection.id,out var definition)||definition.slot!=selection.slot||definition.family!="edrath.hero.v1")return false;
            if(!garmentLibraries.TryGetValue(selection.id,out var poses)){poses=Resources.Load<GarmentPoseLibrary>(definition.poses);garmentLibraries[selection.id]=poses;}
            if(poses==null||!poses.TryFrame(key,out var pose)||pose.canvas!=new Vector2Int(w,h)||pose.atlas==null)throw new InvalidOperationException("Missing or misaligned garment frame: "+selection.id+" / "+key);
            var r=pose.rect;if(r.x<0||r.y<0||r.xMax>pose.atlas.width||r.yMax>pose.atlas.height||pose.offset.x<0||pose.offset.y<0||pose.offset.x+r.width>w||pose.offset.y+r.height>h)return false;
            plane=new Color32[w*h];var regions=WardrobePalette.Unpack(pose.regions,r.width*r.height);
            var colors=pose.atlas.GetPixels(r.x,r.y,r.width,r.height);
            for(int y=0;y<r.height;y++)for(int x=0;x<r.width;x++){int i=y*r.width+x;var color=WardrobePalette.Tint((Color32)colors[i],regions[i],selection);if(selection.slot==GarmentSlot.Hands)color=LegacyCosmeticSpriteCache.ResolveSkinColor(color,identity.Skin);plane[(y+pose.offset.y)*w+x+pose.offset.x]=color;}
            return true;
        }
        private static void Overlay(Color32[] destination,Color32[] source){if(source==null)return;for(int i=0;i<destination.Length;i++)if(source[i].a!=0)destination[i]=source[i];}
        private void DisposeWardrobe(){wardrobe=null;garmentLibraries.Clear();catalogue=null;}
    }
}
