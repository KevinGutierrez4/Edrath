using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Character
{
    public sealed partial class CosmeticSpriteCache
    {
        private readonly Dictionary<string,Rect> accessoryWindows=new Dictionary<string,Rect>();
        private static bool ScarfTexel(int direction,float u,float v)
        {
            // The old cut also contained loose shoulder pads. Keep the neck wrap
            // and its actual front-facing tails, without reusing those pads as cloth.
            if(v>=.62f)return true;
            if(direction>=3&&direction<=5)return false;
            float center=direction==2?.20f:direction==6?.80f:direction==1?.40f:direction==7?.60f:.50f;
            return Mathf.Abs(u-center)<=.22f;
        }
        private Rect AccessoryWindow(AppearancePiece piece,Rect region,bool scarf=false)
        {
            string key=piece.Kind+":"+piece.Variant+":"+piece.Direction+":"+region+":"+scarf;
            if(accessoryWindows.TryGetValue(key,out var window))return window;
            int width=Mathf.RoundToInt(piece.Bounds.width),height=Mathf.RoundToInt(piece.Bounds.height),left=width,right=-1,bottom=height,top=-1;
            for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                float u=(x+.5f)/width,v=(y+.5f)/height;
                if(!region.Contains(new Vector2(u,v))||scarf&&!ScarfTexel(piece.Direction,u,v)||Sample(piece,u,v).a==0)continue;
                left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);
            }
            if(right<left)throw new InvalidOperationException("Missing actual accessory artwork: "+key);
            window=new Rect(left/(float)width,bottom/(float)height,(right-left+1f)/width,(top-bottom+1f)/height);accessoryWindows.Add(key,window);return window;
        }
        private void PlaceAccessory(Color32[] output,AppearancePiece piece,Rect region,Vector2 center,Vector2 up,Vector2 size,int w,int h,bool scarf=false,Color32[] support=null,AppearanceSource source=null)
        {
            var window=AccessoryWindow(piece,region,scarf);var across=new Vector2(up.y,-up.x);float radius=size.magnitude*.5f;
            for(int y=Mathf.Max(0,Mathf.FloorToInt(center.y-radius));y<Mathf.Min(h,Mathf.CeilToInt(center.y+radius));y++)for(int x=Mathf.Max(0,Mathf.FloorToInt(center.x-radius));x<Mathf.Min(w,Mathf.CeilToInt(center.x+radius));x++){
                var p=new Vector2(x+.5f,y+.5f)-center;float u=.5f+Vector2.Dot(p,across)/size.x,v=.5f+Vector2.Dot(p,up)/size.y;if(u<0||u>=1||v<0||v>=1)continue;
                u=window.x+u*window.width;v=window.y+v*window.height;if(scarf&&!ScarfTexel(piece.Direction,u,v))continue;
                int i=y*w+x;
                if(support!=null){
                    if(support[i].a==0)continue;
                    if(source!=null&&source.EmbeddedWeapon&&!SkinColors.Contains(Hex(support[i]))){
                        bool nearSkin=false;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++)nearSkin|=SkinColors.Contains(Hex(support[yy*w+xx]));
                        if(!nearSkin)continue;
                    }
                }
                var color=Sample(piece,u,v);if(piece.Kind=="Gloves")color=LegacyCosmeticSpriteCache.ResolveSkinColor(color,identity.Skin);if(color.a!=0)output[i]=color;
            }
        }
        private void PresentAccessories(Color32[][] layers,AppearanceSource source,BodyFit fit,Color32[] original,int direction,int w,int h)
        {
            var full=new Rect(0,0,1,1);bool profile=direction==2||direction==6,rear=direction>=3&&direction<=5;
            if(identity.Scarf>0)PlaceAccessory(layers[7],library.Piece("Scarf",identity.Scarf,direction),full,fit.Neck-fit.Up*(rear?3:6),fit.Up,new Vector2(profile?18:28,rear?8:18),w,h,true);
            if(identity.Belt>0)PlaceAccessory(layers[8],library.Piece("Belt",identity.Belt,direction),full,fit.Waist+fit.Up*.5f,fit.Up,new Vector2(profile?18:Mathf.Clamp(fit.Width-4,22,34),identity.Belt==1?8:9),w,h);
            if(identity.Shoulders>0){
                var piece=library.Piece("Shoulders",identity.Shoulders,direction);
                void Pad(bool anatomicalLeft){var point=fit.Shoulder(anatomicalLeft);bool left=Vector2.Dot(point-fit.Neck,fit.Across)<0;PlaceAccessory(layers[10],piece,profile?full:new Rect(left?0:.5f,0,.5f,1),point,fit.Up,new Vector2(profile?11:12,11),w,h);}
                if(profile)Pad(direction==2);else{Pad(true);Pad(false);}
            }
            if(identity.Gloves>0){
                var piece=library.Piece("Gloves",identity.Gloves,direction);
                void Glove(Vector2 hand,bool anatomicalLeft){if(!VisiblePalm(original,w,h,hand))return;var shoulder=fit.Shoulder(anatomicalLeft);var toward=shoulder-hand;var up=toward.sqrMagnitude>1?toward.normalized:fit.Up;bool left=Vector2.Dot(shoulder-fit.Neck,fit.Across)<0;PlaceAccessory(layers[9],piece,new Rect(left?0:.5f,0,.5f,1),hand+up*1.5f,up,new Vector2(9,12),w,h,false,original,source);}
                Glove(source.LeftHand,true);Glove(source.RightHand,false);
            }
            if(identity.Accessory>0&&!rear){
                // Existing generated metal medallion / knotted cloth artwork, not
                // a procedural point or line. IDs and save format remain unchanged.
                bool brooch=identity.Accessory==1;
                var piece=library.Piece(brooch?"Belt":"Scarf",brooch?3:2,0);
                var region=brooch?new Rect(.32f,0,.40f,1):new Rect(.38f,0,.40f,.62f);
                float side=profile?(direction==2?-fit.Width*.35f:fit.Width*.35f):brooch?-5:0;
                var center=fit.Neck-fit.Up*(brooch?12:15)+fit.Across*side;
                var pixels=new Color32[w*h];PlaceAccessory(pixels,piece,region,center,fit.Up,new Vector2(profile?3:brooch?9:11,brooch?10:16),w,h);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int i=y*w+x;if(pixels[i].a==0||original[i].a==0)continue;
                    bool palm=false;foreach(var hand in new[]{source.LeftHand,source.RightHand})palm|=Mathf.Abs(x+.5f-hand.x)<=5&&Mathf.Abs(y+.5f-hand.y)<=4.5f;
                    if(!palm)layers[7][i]=pixels[i];
                }
            }
        }
    }
}
