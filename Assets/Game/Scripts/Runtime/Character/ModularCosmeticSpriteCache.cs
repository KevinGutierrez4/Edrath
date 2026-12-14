using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Character
{
    // Shared frame renderer: reusable part assets; no persistent combination sprites.
    // Only the preview and hand-occlusion sampling request a transient composite.
    public sealed partial class CosmeticSpriteCache : IDisposable
    {
        public sealed class Frame
        {
            public Sprite Source, Composite;
            public Sprite[] Layers;
            internal readonly List<UnityEngine.Object> Owned = new List<UnityEngine.Object>();
        }
        private readonly LegacyCosmeticSpriteCache legacy = new LegacyCosmeticSpriteCache();
        private readonly Dictionary<string, Frame> frames = new Dictionary<string, Frame>();
        private readonly Queue<string> order = new Queue<string>();
        private readonly Dictionary<Sprite, Color32[]> templates = new Dictionary<Sprite, Color32[]>();
        private readonly Dictionary<string,Color32[]> posedHairTemplates=new Dictionary<string,Color32[]>();
        private CharacterIdentity identity = new CharacterIdentity();
        private ModularAppearanceLibrary library;
        private readonly Dictionary<int,AppearanceSource> neutralShoulders=new Dictionary<int,AppearanceSource>();
        private static readonly HashSet<uint> SkinColors=Colors("704B43","A8755F","CEA184","EDC8A0"),
            HairColors=Colors("2A2324","45352D","674B38","916C49"),
            ClothColors=Colors("172A25","284235","3F5B42","64805A","273743","3C5362","607A85","93AAAC");
        private static readonly Color32[][] HairRamps = {
            Ramp("2A2324","45352D","674B38","916C49"), Ramp("45352D","674B38","916C49","CEA184"),
            Ramp("303940","66716F","8A958A","B1BBA4"), Ramp("11151D","1E242B","303940","4B555B"),
            Ramp("2A2324","704B43","A8755F","CEA184"), Ramp("674B38","916C49","B1BBA4","D9DFC4") };
        public void SetIdentity(CharacterIdentity value)
        {
            value.Validate(); Dispose(); identity=value.Copy();
            if(identity.HasWardrobe){wardrobe=identity.Wardrobe[0].Copy();catalogue=WardrobeCatalogue.Load();if(catalogue!=null)wardrobe=catalogue.ResolveConflicts(wardrobe);identity.Wardrobe=null;identity.Upper=identity.Lower=identity.Footwear=identity.Cape=identity.Scarf=identity.Belt=identity.Gloves=identity.Shoulders=identity.Outfit=0;}
            var old=identity.Copy(); old.Wardrobe=null; old.HairStyle=Mathf.Min(2,old.HairStyle); if(value.HairStyle>=3) old.HairStyle=0;
            old.HairColor=Mathf.Min(2,old.HairColor); if(value.HairColor>=3) old.HairColor=0;
            old.Upper=old.Lower=old.Footwear=old.Cape=old.Scarf=old.Belt=old.Gloves=old.Shoulders=old.HeadShape=old.HiddenParts=0;
            old.Accessory=0; // Details are actual layered artwork, never legacy chest marks.
            legacy.SetIdentity(old);
        }
        public Sprite Resolve(Sprite source, int direction)
        {
            if(source==null)return source;
            if(wardrobe!=null)return ResolveWardrobe(source,direction);
            if(identity.IsDefault)return source;
            if(!identity.UsesModules)return legacy.Resolve(source,direction);
            var frame=ResolveParts(source,direction); if(frame.Composite!=null)return frame.Composite;
            int w=(int)frame.Source.rect.width,h=(int)frame.Source.rect.height;var pixels=new Color32[w*h];
            // Cape is behind a frontal actor and in front of a rear-facing actor.
            foreach(int layer in LayerOrder(direction)) if(frame.Layers[layer]!=null) {
                var part=frame.Layers[layer].texture.GetPixels32();for(int i=0;i<pixels.Length;i++)if(part[i].a!=0)pixels[i]=part[i];
            }
            frame.Composite=Make(frame,pixels,frame.Source.name);return frame.Composite;
        }
        public Frame ResolveParts(Sprite sprite,int direction)
        {
            if(library==null)library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            if(library==null||!library.TrySource(sprite,out var registered))throw new InvalidOperationException("Missing modular registration for "+sprite?.name);
            string key=registered.Sprite.name;if(frames.TryGetValue(key,out var found))return found;
            while(frames.Count>=48){string oldest=order.Dequeue();Release(frames[oldest]);frames.Remove(oldest);}
            var source=registered.Sprite;int w=(int)source.rect.width,h=(int)source.rect.height;
            var original=source.texture.GetPixels32();var colored=legacy.Resolve(source,direction).texture.GetPixels32();
            registered=ClothingAnatomy(registered,original,w,h);
            var frame=new Frame{Source=source,Layers=new Sprite[11]};var layers=new Color32[11][];for(int n=0;n<11;n++)layers[n]=new Color32[w*h];
            int cut=AnatomicalCut(registered);float hx=registered.Head.x,top=registered.Head.y;
            var fit=BodyFit.For(registered,cut,NeutralShoulders(registered.Direction));
            var palms=VisiblePalmPixels(original,w,h,registered);
            var body=registered.EmbeddedWeapon?ApparelBodySupport(original,w,h,registered,fit):null;
            float maximumLegDepth=1;for(int i=0;i<original.Length;i++)if(original[i].a!=0&&HairColors.Contains(Hex(original[i]))&&(body==null||body[i]))maximumLegDepth=Mathf.Max(maximumLegDepth,Vector2.Dot(new Vector2(i%w+.5f,i/w+.5f)-fit.Waist,-fit.Up));
            float bootDepth=maximumLegDepth*.53f;
            bool Skin(Color32 p)=>SkinColors.Contains(Hex(p));
            bool Hair(Color32 p)=>HairColors.Contains(Hex(p));
            bool Cloth(Color32 p)=>ClothColors.Contains(Hex(p));
            var pose=registered.HeadPose;var foreground=new HashSet<int>();
            var canonicalHeadMask=new bool[w*h];var faceAboveNeck=new bool[w*h];
            if(pose.Enabled&&pose.Foreground!=null)foreach(var p in pose.Foreground)foreground.Add(p.y*w+p.x);
            var reference=pose.Enabled?TemplatePixels(pose.Reference):null;
            int rw=pose.Enabled?(int)pose.Reference.rect.width:0,rh=pose.Enabled?(int)pose.Reference.rect.height:0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;if(original[i].a==0&&colored[i].a==0)continue;var p=original[i].a!=0?original[i]:colored[i];AppearanceLayer layer=AppearanceLayer.Body;
                float legDepth=Vector2.Dot(new Vector2(x+.5f,y+.5f)-fit.Waist,-fit.Up);bool apparel=(body==null||body[i])&&!palms[i];
                var local=pose.Enabled?pose.ReferencePixel(x,y):new Vector2Int(x,y);
                float headTop=pose.Enabled?pose.ReferenceHead.y:top,headX=pose.Enabled?pose.ReferenceHead.x:hx;
                int headCut=pose.Enabled?pose.ReferenceCut:cut;
                bool inHead=local.y>=headCut&&local.y<=headTop+2&&Mathf.Abs(local.x-headX)<=25;
                if(pose.Enabled)inHead&=!foreground.Contains(i)&&local.x>=0&&local.x<rw&&local.y>=0&&local.y<rh&&(reference[local.y*rw+local.x].a!=0||original[i].a==0&&colored[i].a!=0);
                if(inHead){
                    canonicalHeadMask[i]=true;faceAboveNeck[i]=local.y>=headCut+3;
                    bool nearSkin=false;for(int yy=Mathf.Max(pose.Enabled?0:cut,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++)nearSkin|=Skin(original[yy*w+xx]);
                    bool ink=Inks.Contains(Hex(p));
                    layer=Hair(p)||(ink&&!nearSkin&&local.y>=headTop-23)?AppearanceLayer.Hair:AppearanceLayer.Head;
                }
                // The approved shirt also uses the earth ramp. Material color alone
                // left those chest pixels in Body, showing the old shirt through new clothes.
                // Restrict the additional material to the registered torso above the waist;
                // head/skin and the original appearance continue through their existing paths.
                else if(apparel&&(Cloth(p)||SleeveClothing(registered,p,new Vector2(x+.5f,y+.5f))||(Inks.Contains(Hex(p))||(identity.Upper>0||wardrobe!=null)&&Hair(p)&&legDepth<=0)&&
                    (registered.EmbeddedWeapon?registered.Torso.Contains(new Vector2(x,y)):
                    fit.ChestContains(new Vector2(x+.5f,y+.5f)))))layer=AppearanceLayer.Upper;
                else if(apparel&&(Hair(p)||Inks.Contains(Hex(p)))&&legDepth>=0&&legDepth<bootDepth)layer=AppearanceLayer.Lower;
                else if(apparel&&(Hair(p)||Inks.Contains(Hex(p)))&&legDepth>=bootDepth)layer=AppearanceLayer.Boots;
                layers[(int)layer][i]=colored[i];
                if(palms[i]&&!inHead)layers[(int)AppearanceLayer.Gloves][i]=colored[i];
            }
            if(identity.Upper>0){var upper=library.Piece("Upper",identity.Upper,direction);
                TailorSourceArtwork(layers[2],upper,fit,original,layers[1],registered,canonicalHeadMask,palms,w,h);
            }
            if(identity.Lower>0)Dress(layers[(int)AppearanceLayer.Lower],library.Piece("Lower",identity.Lower,direction),w,h);
            if(identity.Lower==4){var lower=library.Piece("Lower",4,direction);float width=direction==2||direction==6?Mathf.Clamp(registered.Torso.width,10,18):fit.Width;StampOriented(layers[1],lower,fit.Waist-fit.Up*8,fit.Up,new Vector2(width,22),w,h,new Rect(0,.60f,1,.40f));KeepAttached(layers[1],original,w,h);}
            if(identity.Footwear>0)Dress(layers[(int)AppearanceLayer.Boots],library.Piece("Boots",identity.Footwear,direction),w,h);
            if(identity.HeadShape==1){
                layers[3]=pose.Enabled?ScalePosedHead(layers[3],w,h,pose.Pivot):ScaleHead(layers[3],w,h,hx,cut);
                layers[4]=pose.Enabled?ScalePosedHead(layers[4],w,h,pose.Pivot):ScaleHead(layers[4],w,h,hx,cut);top-=2;
            }
            if(identity.HairStyle>=3){var nape=direction>=3&&direction<=5?(Color32[])layers[4].Clone():null;Array.Clear(layers[4],0,w*h);var hair=library.Piece("Hair",identity.HairStyle-2,direction);
                if(pose.Enabled)StampPosedHair(layers[4],hair,pose,w,h);
                else Stamp(layers[4],hair,new Rect(hx-hair.Bounds.width/2,top-hair.Bounds.height+1,hair.Bounds.width,hair.Bounds.height),w,h);
                // Long hair may cross a raised palm. Preserve the visible hand patch in
                // front of that hair, just as equipment grips preserve the source fist.
                // The canonical head is excluded so a near-face landmark cannot cut hair.
                foreach(var hand in new[]{registered.LeftHand,registered.RightHand})
                    for(int y=Mathf.Max(0,Mathf.FloorToInt(hand.y)-3);y<=Mathf.Min(h-1,Mathf.FloorToInt(hand.y)+4);y++)
                    for(int x=Mathf.Max(0,Mathf.FloorToInt(hand.x)-4);x<=Mathf.Min(w-1,Mathf.FloorToInt(hand.x)+4);x++){
                        int i=y*w+x;if(original[i].a==0)continue;bool canonicalHead;
                        if(pose.Enabled){var p=pose.ReferencePixel(x,y);canonicalHead=p.x>=0&&p.x<rw&&p.y>=pose.ReferenceCut&&p.y<rh&&reference[p.y*rw+p.x].a!=0&&!foreground.Contains(i);}
                        else canonicalHead=y>=cut&&y<=top+2&&Mathf.Abs(x-hx)<=25;
                        if(!canonicalHead)layers[4][i]=new Color32(0,0,0,0);
                    }
                if(nape!=null)RestoreMissingNapeRows(layers,nape,registered,cut,w,h);
            }
            if(identity.HairStyle>=3||identity.HairColor>=3)for(int i=0;i<w*h;i++)if(layers[4][i].a!=0){var p=layers[4][i];float l=(p.r*.2126f+p.g*.7152f+p.b*.0722f);int tone=l<48?0:l<69?1:l<105?2:3;layers[4][i]=HairRamps[identity.HairColor][tone];}
            if(identity.Cape>0){var cape=library.Piece("Capes",identity.Cape,direction);int f=ParseFrame(source.name);float sway=CapeSway(source.name,f);StampOriented(layers[6],cape,fit.Neck-fit.Up*(cape.Bounds.height/2-2)+fit.Across*sway,fit.Up,cape.Bounds.size,w,h);}
            PresentAccessories(layers,registered,fit,original,direction,w,h);
            for(int n=7;n<11;n++){
                // Accessory order is above Head. An occluded/far-hand landmark near
                // the face must never turn a glove or shoulder pad into a face overlay.
                // The scarf may cover the lowest three anatomical neck rows.
                for(int i=0;i<w*h;i++)if(n==7?faceAboveNeck[i]:canonicalHeadMask[i])layers[n][i]=new Color32(0,0,0,0);
                KeepNearBody(layers[n],original,w,h);KeepAttached(layers[n],original,w,h,n==9?1:3);
            }
            for(int n=0;n<11;n++){
                if((identity.HiddenParts&(1<<n))!=0)Array.Clear(layers[n],0,w*h);
                if(n==0||HasPixels(layers[n]))frame.Layers[n]=Make(frame,layers[n],source.name);
            }
            frames.Add(key,frame);order.Enqueue(key);return frame;
        }
        private static bool VisiblePalm(Color32[] pixels,int w,int h,Vector2 hand){for(int y=Mathf.Max(0,(int)hand.y-6);y<=Mathf.Min(h-1,(int)hand.y+6);y++)for(int x=Mathf.Max(0,(int)hand.x-6);x<=Mathf.Min(w-1,(int)hand.x+6);x++)if(pixels[y*w+x].a!=0&&SkinColors.Contains(Hex(pixels[y*w+x])))return true;return false;}
        private static bool[] VisiblePalmPixels(Color32[] pixels,int w,int h,AppearanceSource source){var result=new bool[pixels.Length];foreach(var hand in new[]{source.LeftHand,source.RightHand}){if(!VisiblePalm(pixels,w,h,hand))continue;for(int y=Mathf.Max(0,(int)hand.y-6);y<=Mathf.Min(h-1,(int)hand.y+6);y++)for(int x=Mathf.Max(0,(int)hand.x-6);x<=Mathf.Min(w-1,(int)hand.x+6);x++){int i=y*w+x;var p=pixels[i];if(p.a==0||Vector2.Distance(new Vector2(x+.5f,y+.5f),hand)>5.5f)continue;if(SkinColors.Contains(Hex(p))){result[i]=true;continue;}if(!Inks.Contains(Hex(p))&&!HairColors.Contains(Hex(p)))continue;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++)if(pixels[yy*w+xx].a!=0&&SkinColors.Contains(Hex(pixels[yy*w+xx])))result[i]=true;}}return result;}
        private static bool[] ApparelBodySupport(Color32[] pixels,int w,int h,AppearanceSource source,BodyFit fit)
        {
            // Per-frame opaque body component, with the grip removed. Embedded
            // props attached through the palms remain in the original body image.
            var result=new bool[pixels.Length];var queue=new Queue<int>();
            bool Grip(int x,int y){var p=new Vector2(x+.5f,y+.5f);return Vector2.Distance(p,source.LeftHand)<6||Vector2.Distance(p,source.RightHand)<6;}
            void Seed(Vector2 center,int r){for(int y=Mathf.Max(0,(int)center.y-r);y<=Mathf.Min(h-1,(int)center.y+r);y++)for(int x=Mathf.Max(0,(int)center.x-r);x<=Mathf.Min(w-1,(int)center.x+r);x++){int i=y*w+x;if(result[i]||pixels[i].a==0||Grip(x,y))continue;result[i]=true;queue.Enqueue(i);}}
            Seed(fit.Waist,5);Seed(fit.Waist+fit.Up*12,6);Seed(fit.Waist-fit.Up*12,7);
            while(queue.Count>0){int i=queue.Dequeue(),x=i%w,y=i/w;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++){int next=yy*w+xx;if(result[next]||pixels[next].a==0||Grip(xx,yy))continue;result[next]=true;queue.Enqueue(next);}}
            return result;
        }
        private bool SleeveClothing(AppearanceSource s,Color32 p,Vector2 at)
        {
            if(wardrobe==null&&identity.Upper==0||SkinColors.Contains(Hex(p)))return false;
            bool fabric=ClothColors.Contains(Hex(p));if(!fabric&&(s.EmbeddedWeapon||!HairColors.Contains(Hex(p))&&!Inks.Contains(Hex(p))))return false;
            foreach(bool left in new[]{true,false}){var a=left?s.ShoulderLeft:s.ShoulderRight;var b=left?s.LeftHand:s.RightHand;var delta=b-a;float sq=delta.sqrMagnitude;if(sq<9)continue;float t=Vector2.Dot(at-a,delta)/sq;if(t<-.12f||t>1.08f)continue;if(!fabric&&Vector2.Distance(at,b)<5)continue;var near=a+delta*Mathf.Clamp01(t);if(Vector2.Distance(at,near)<=6)return true;}return false;
        }
        public static float CapeSway(string frameName,int frame)
        {
            // Periodic, integer texels: no three-pixel reset half way through a stride.
            float amplitude=frameName.StartsWith("Run_")?1.4f:frameName.StartsWith("Walk_")?.8f:0;
            return Mathf.Round(Mathf.Sin((frame%8)*Mathf.PI*.25f)*amplitude);
        }
        private int AnatomicalCut(AppearanceSource source)
        {
            if(source.HeadPose.Enabled)return source.Cut;
            // Use the measured neck of the approved neutral, translated with this frame's
            // registered head. The old 35px head box included ten rows of shirt.
            string neutral="Idle_"+Edrath.ArtTests.PixelMotionSet.Views[source.Direction]+"_0";
            foreach(var s in library.Sources)if(s.Sprite.name==neutral)
                return Mathf.RoundToInt(source.Head.y-s.Head.y+(source.Direction==4?109:110));
            throw new InvalidOperationException("Missing anatomical neutral: "+neutral);
        }
        private static void RestoreMissingNapeRows(Color32[][] layers,Color32[] reference,AppearanceSource source,int cut,int w,int h)
        {
            // A short haircut is an overlay, not the anatomical base of the skull.
            // Keep an approved nape row only when clearing/replacing Hair left that
            // whole anatomical row transparent. No new colour or silhouette is drawn.
            var pose=source.HeadPose;int start=pose.Enabled?pose.ReferenceCut:cut;float cx=pose.Enabled?pose.ReferenceHead.x:source.Head.x;int first=int.MaxValue;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){if(layers[4][y*w+x].a==0)continue;var p=pose.Enabled?pose.ReferencePixel(x,y):new Vector2Int(x,y);if(p.y>=start&&Mathf.Abs(p.x-cx)<=25)first=Mathf.Min(first,p.y);}
            if(first==int.MaxValue||first<=start||first-start>16)return;int depth=first-start;var occupied=new bool[depth];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var p=pose.Enabled?pose.ReferencePixel(x,y):new Vector2Int(x,y);int row=p.y-start;if(row<0||row>=depth||Mathf.Abs(p.x-cx)>25)continue;int i=y*w+x;
                for(int n=0;n<=5;n++)occupied[row]|=layers[n][i].a!=0;
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;if(reference[i].a==0||layers[4][i].a!=0)continue;var p=pose.Enabled?pose.ReferencePixel(x,y):new Vector2Int(x,y);int row=p.y-start;
                if(row>=0&&row<depth&&!occupied[row]&&Mathf.Abs(p.x-cx)<=25)layers[4][i]=reference[i];
            }
        }
        private AppearanceSource NeutralShoulders(int direction)
        {
            if(neutralShoulders.TryGetValue(direction,out var found))return found;
            string name="Idle_"+Edrath.ArtTests.PixelMotionSet.Views[direction]+"_0";
            foreach(var source in library.Sources)if(source.Sprite.name==name){neutralShoulders.Add(direction,source);return source;}
            throw new InvalidOperationException("Missing anatomical shoulder reference: "+name);
        }
        public static Vector2 RegisteredShoulder(AppearanceSource source,bool left,AppearanceSource neutral)
        {
            // Approved neutral registrations are anatomical, including overlapping
            // profile shoulders. V3 locomotion stored generic screen-left/right
            // offsets: inherit the approved view's offsets at the posed neck.
            bool locomotion=source.HeadPose.Enabled&&source.Sprite!=null&&(source.Sprite.name.StartsWith("Walk_")||source.Sprite.name.StartsWith("Run_"));
            if(locomotion&&neutral!=null)return source.Neck+(left?neutral.ShoulderLeft:neutral.ShoulderRight)-neutral.Neck;
            return left?source.ShoulderLeft:source.ShoulderRight;
        }
        private readonly struct BodyFit
        {
            public readonly Vector2 Neck,Waist,Up,Across;public readonly float Length,Width;
            private readonly AppearanceSource Source,Neutral;
            private BodyFit(AppearanceSource source,AppearanceSource neutral,Vector2 neck,Vector2 waist,float width){Source=source;Neutral=neutral;Neck=neck;Waist=waist;var delta=neck-waist;Length=Mathf.Max(8,delta.magnitude);Up=delta.sqrMagnitude>1?delta.normalized:Vector2.up;Across=new Vector2(Up.y,-Up.x);Width=width;}
            public static BodyFit For(AppearanceSource source,int cut,AppearanceSource neutral)=>new BodyFit(source,neutral,source.HeadPose.Enabled?(Vector2)source.HeadPose.Pivot:new Vector2(source.Neck.x,cut),source.Waist,source.Direction==2||source.Direction==6?24:Mathf.Clamp(source.Torso.width+8,28,40));
            public bool ChestContains(Vector2 point){var p=point-Waist;float along=Vector2.Dot(p,Up);return along>=-7&&along<Length&&Mathf.Abs(Vector2.Dot(p,Across))<=Width/2;}
            public Vector2 Shoulder(bool left)
            {
                // A crossed wrist does not change which shoulder owns the arm.
                return RegisteredShoulder(Source,left,Neutral);
            }
            public Vector2 Uv(Vector2 point,int hem){var p=point-Waist;return new Vector2(.5f+Vector2.Dot(p,Across)/Mathf.Clamp(Source.Torso.width,20,34),(Vector2.Dot(p,Up)+hem)/(Length+hem));}
        }
        private void TailorUpper(Color32[] output,AppearancePiece piece,BodyFit fit,int hem,int w,int h,Color32[] original)
        {
            // One continuous garment mapping from neck to hem. Re-stamping a complete
            // torso into a second waist rectangle duplicated necklines and straps.
            var support=(Color32[])output.Clone();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;var uv=fit.Uv(new Vector2(x+.5f,y+.5f),hem);
                bool lowerPanel=hem>0&&original[i].a!=0&&uv.y>=0&&uv.y<hem/(fit.Length+hem)&&uv.x>=0&&uv.x<1;
                if(output[i].a==0&&!lowerPanel)continue;
                // The donor contains a torso AND two sleeves. Sampling its full
                // width here squeezed cuffs into the chest and duplicated details.
                // A fixed donor torso panel follows the posed torso axis instead.
                float inset=piece.Direction==2||piece.Direction==6?.12f:.22f;
                var color=OpaqueGarmentSample(piece,Mathf.Lerp(inset,1-inset,Mathf.Clamp01(uv.x)),uv.y);
                if(color.a!=0)output[i]=PreserveOuterContour(original,w,h,x,y,FabricFold(color,original[i]));
            }
            KeepAttached(output,support,w,h,1);
        }
        private static Color32[] ScaleHead(Color32[] source,int w,int h,float cx,int cut)
        {
            var output=new Color32[w*h];for(int y=cut;y<h;y++)for(int x=0;x<w;x++){int sx=Mathf.RoundToInt(cx+(x-cx)/.94f),sy=cut+Mathf.RoundToInt((y-cut)/.94f);if(sx>=0&&sx<w&&sy<h)output[y*w+x]=source[sy*w+sx];}return output;
        }
        private static Color32[] ScalePosedHead(Color32[] source,int w,int h,Vector2Int pivot)
        {
            var output=new Color32[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int sx=Mathf.RoundToInt(pivot.x+(x-pivot.x)/.94f),sy=Mathf.RoundToInt(pivot.y+(y-pivot.y)/.94f);
                if(sx>=0&&sx<w&&sy>=0&&sy<h)output[y*w+x]=source[sy*w+sx];
            }return output;
        }
        private void StampPosedHair(Color32[] output,AppearancePiece piece,AppearanceHeadPose pose,int w,int h)
        {
            int rw=(int)pose.Reference.rect.width,rh=(int)pose.Reference.rect.height;
            string key=pose.Reference.name+"|"+piece.Sprite.name;
            if(!posedHairTemplates.TryGetValue(key,out var canonical)){
                canonical=new Color32[rw*rh];float top=pose.ReferenceHead.y-(identity.HeadShape==1?2:0);
                Stamp(canonical,piece,new Rect(pose.ReferenceHead.x-piece.Bounds.width/2,top-piece.Bounds.height+1,piece.Bounds.width,piece.Bounds.height),rw,rh);posedHairTemplates.Add(key,canonical);
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                var p=pose.ReferencePixel(x,y);if(p.x>=0&&p.x<rw&&p.y>=0&&p.y<rh)output[y*w+x]=canonical[p.y*rw+p.x];
            }
        }
        private Color32[] TemplatePixels(Sprite sprite)
        {
            if(sprite==null)throw new InvalidOperationException("Missing head reference sprite.");
            if(!templates.TryGetValue(sprite,out var pixels)){pixels=sprite.texture.GetPixels32();templates.Add(sprite,pixels);}return pixels;
        }
        private void Dress(Color32[] pixels,AppearancePiece piece,int w,int h)
        {
            int left=w,right=-1,bottom=h,top=-1;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*w+x].a!=0){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            if(right<left)return;for(int y=bottom;y<=top;y++)for(int x=left;x<=right;x++)if(pixels[y*w+x].a!=0){var p=OpaqueGarmentSample(piece,(x-left+.5f)/(right-left+1),(y-bottom+.5f)/(top-bottom+1));if(p.a!=0)pixels[y*w+x]=PreserveOuterContour(pixels,w,h,x,y,p);}
        }
        private static void KeepAttached(Color32[] layer,Color32[] support,int w,int h,int minimumPixels=3)
        {
            var seen=new bool[layer.Length];for(int i=0;i<layer.Length;i++){
                if(seen[i]||layer[i].a==0)continue;var points=new List<int>{i};seen[i]=true;bool attached=false;
                for(int k=0;k<points.Count;k++){int x=points[k]%w,y=points[k]/w;for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++){int n=yy*w+xx;attached|=support[n].a!=0;if(!seen[n]&&layer[n].a!=0){seen[n]=true;points.Add(n);}}}
                if(!attached||points.Count<minimumPixels)foreach(int n in points)layer[n]=new Color32(0,0,0,0);
            }
        }
        private static void KeepNearBody(Color32[] layer,Color32[] support,int w,int h)
        {
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;if(layer[i].a==0)continue;bool near=false;
                for(int yy=Mathf.Max(0,y-1);yy<=Mathf.Min(h-1,y+1);yy++)for(int xx=Mathf.Max(0,x-1);xx<=Mathf.Min(w-1,x+1);xx++)near|=support[yy*w+xx].a!=0;
                if(!near)layer[i]=new Color32(0,0,0,0);
            }
        }
        private void Sleeve(Color32[] output,AppearancePiece piece,Vector2 shoulder,Vector2 hand,bool left,int radius,int w,int h,Color32[] support,int cut,AppearanceSource source)
        {
            var delta=hand-shoulder;float length=delta.magnitude;if(length<10)return;var axis=delta/length;var across=new Vector2(-axis.y,axis.x);
            // A bent bare forearm can be close to its shoulder. Sleeve length
            // along a straight axis cannot decide whether that skin is cloth.
            // Preserve the actual connected skin reaching either palm for the
            // rolled-sleeve designs; disconnected shirt highlights remain cloth.
            var exposed=new HashSet<int>();
            if(identity.Upper<=3){var skin=new bool[w*h];for(int i=0;i<skin.Length;i++)skin[i]=support[i].a!=0&&SkinColors.Contains(Hex(support[i]));foreach(var palm in new[]{source.LeftHand,source.RightHand})exposed.UnionWith(SleeveSkinRegion(skin,w,h,palm,source.LeftHand,source.RightHand,cut));}
            for(int t=0;t<Mathf.CeilToInt(length-7);t++)for(int k=-radius;k<=radius;k++){
                var point=shoulder+axis*t+across*k;int x=Mathf.RoundToInt(point.x),y=Mathf.RoundToInt(point.y);if(x<0||x>=w||y<0||y>=h)continue;
                // Fit the actual limb silhouette instead of drawing a straight floating
                // band across transparent space, the face, a palm or a held weapon.
                int i=y*w+x;if(support[i].a==0||y>=cut&&Mathf.Abs(x-source.Head.x)<25)continue;
                bool NearPalm(Vector2 p)=>Mathf.Abs(x+.5f-p.x)<=4.5f&&Mathf.Abs(y+.5f-p.y)<=4;
                bool palm=NearPalm(source.LeftHand)||NearPalm(source.RightHand);
                bool originalBareSkin=identity.Upper<=3&&SkinColors.Contains(Hex(support[i]))&&
                    (exposed.Contains(i)||Vector2.Distance(new Vector2(x+.5f,y+.5f),source.LeftHand)<14||Vector2.Distance(new Vector2(x+.5f,y+.5f),source.RightHand)<14);
                if(palm||originalBareSkin)continue;
                bool bare=SkinColors.Contains(Hex(support[i]));
                float sleeveEnd=identity.Upper==4||identity.Upper==5?.93f:identity.Upper==3?.48f:.62f;
                if(bare&&t/length>sleeveEnd)continue;
                var colorKey=Hex(support[i]);if(source.EmbeddedWeapon&&!SkinColors.Contains(colorKey)&&output[i].a==0)continue;
                // Donor side is a screen-space decision, not anatomical left:
                // side views and crossed arms must not sample the opposite cuff.
                bool screenLeft=shoulder.x<source.Neck.x;
                float u=(screenLeft?.12f:.88f)+k/(float)(radius*2)*.14f,v=.86f-t/length*.45f;
                var color=OpaqueGarmentSample(piece,u,v);if(color.a!=0)output[i]=PreserveOuterContour(support,w,h,x,y,FabricFold(color,support[i],true));
            }
            // A straight shoulder-to-wrist strip misses the outside of a bent
            // elbow. Follow the existing connected skin silhouette instead of
            // drawing extra geometry or stretching the arm into that strip.
            if(!source.EmbeddedWeapon&&identity.Upper>3){
                var skin=new bool[w*h];for(int i=0;i<skin.Length;i++)skin[i]=support[i].a!=0&&SkinColors.Contains(Hex(support[i]));
                foreach(int i in SleeveSkinRegion(skin,w,h,hand,source.LeftHand,source.RightHand,cut)){
                    var p=new Vector2(i%w+.5f,i/w+.5f);float t=Mathf.Clamp01(Vector2.Dot(p-shoulder,axis)/length);
                    float sleeveEnd=identity.Upper==4||identity.Upper==5?.93f:identity.Upper==3?.48f:.62f;if(t>sleeveEnd)continue;
                    var color=OpaqueGarmentSample(piece,shoulder.x<source.Neck.x?.12f:.88f,.86f-t*.45f);if(color.a!=0)output[i]=PreserveOuterContour(support,w,h,i%w,i/w,FabricFold(color,support[i],true));
                }
            }
        }
        private static Color32 PreserveOuterContour(Color32[] original,int w,int h,int x,int y,Color32 color)
        {
            var p=original[y*w+x];uint key=Hex(p);if(p.a==0||key!=0x11151D&&key!=0x1E242B)return color;
            if(x==0||y==0||x==w-1||y==h-1||original[y*w+x-1].a==0||original[y*w+x+1].a==0||original[(y-1)*w+x].a==0||original[(y+1)*w+x].a==0)return p;
            return color;
        }
        private static readonly Color32[][] FabricRamps={Ramp("172A25","284235","3F5B42","64805A"),Ramp("273743","3C5362","607A85","93AAAC"),Ramp("66716F","8A958A","B1BBA4","D9DFC4")};
        private static Color32 FabricFold(Color32 donor,Color32 source,bool sleeve=false)
        {
            // Retain the existing pixel artist's broad fabric folds while keeping
            // donor straps, buckles and trim intact. No source ink seam is copied.
            int material=-1,tone=0;uint key=Hex(donor);for(int r=0;r<(sleeve?3:2);r++)for(int n=0;n<4;n++)if(Hex(FabricRamps[r][n])==key){material=r;tone=n;}
            if(material<0)return donor;byte region=WardrobePalette.Region(source);int sourceTone=(region&15)-1;if(sourceTone<0){uint original=Hex(source);if(Inks.Contains(original))sourceTone=0;else if(sleeve)sourceTone=original==0x704B43?0:original==0xA8755F?1:original==0xCEA184?2:original==0xEDC8A0?3:-1;}if(sourceTone<0)return donor;
            return FabricRamps[material][Mathf.Clamp((tone+sourceTone+1)/2,0,3)];
        }
        private Color32 OpaqueGarmentSample(AppearancePiece piece,float u,float v)
        {
            u=Mathf.Clamp01(u);v=Mathf.Clamp01(v);var color=Sample(piece,u,v);if(color.a!=0)return color;
            // Replace old clothing inside its actual silhouette; never enlarge it.
            int w=Mathf.RoundToInt(piece.Bounds.width),h=Mathf.RoundToInt(piece.Bounds.height),cx=Mathf.Clamp(Mathf.FloorToInt(u*w),0,w-1),cy=Mathf.Clamp(Mathf.FloorToInt(v*h),0,h-1);
            for(int r=1;r<Mathf.Max(w,h);r++)for(int y=Mathf.Max(0,cy-r);y<=Mathf.Min(h-1,cy+r);y++)for(int x=Mathf.Max(0,cx-r);x<=Mathf.Min(w-1,cx+r);x++){
                if(Mathf.Max(Mathf.Abs(x-cx),Mathf.Abs(y-cy))!=r)continue;color=Sample(piece,(x+.5f)/w,(y+.5f)/h);if(color.a!=0)return color;
            }
            return default;
        }
        public static List<int> SleeveSkinRegion(bool[] skin,int w,int h,Vector2 hand,Vector2 leftHand,Vector2 rightHand,int cut)
        {
            var seen=new bool[skin.Length];var pending=new Queue<int>();var result=new List<int>();
            for(int y=Mathf.Max(0,(int)hand.y-3);y<=Mathf.Min(h-1,(int)hand.y+3);y++)for(int x=Mathf.Max(0,(int)hand.x-3);x<=Mathf.Min(w-1,(int)hand.x+3);x++)
                if(skin[y*w+x]&&!seen[y*w+x]){seen[y*w+x]=true;pending.Enqueue(y*w+x);}
            while(pending.Count>0){int i=pending.Dequeue(),x=i%w,y=i/w;if(y>=cut)continue;
                bool palm=(Mathf.Abs(x+.5f-leftHand.x)<=4.5f&&Mathf.Abs(y+.5f-leftHand.y)<=4)||(Mathf.Abs(x+.5f-rightHand.x)<=4.5f&&Mathf.Abs(y+.5f-rightHand.y)<=4);
                if(!palm)result.Add(i);
                void Visit(int xx,int yy){if(xx<0||xx>=w||yy<0||yy>=h)return;int next=yy*w+xx;if(seen[next]||!skin[next])return;seen[next]=true;pending.Enqueue(next);}
                Visit(x-1,y);Visit(x+1,y);Visit(x,y-1);Visit(x,y+1);
            }
            return result;
        }
        private void Accessory(Color32[] output,string kind,int variant,int direction,Rect target,Rect uv,int w,int h)=>Stamp(output,library.Piece(kind,variant,direction),target,w,h,uv);
        private void StampOriented(Color32[] output,AppearancePiece piece,Vector2 center,Vector2 up,Vector2 size,int w,int h,Rect? uv=null)
        {
            var crop=uv??new Rect(0,0,1,1);var across=new Vector2(up.y,-up.x);float radius=size.magnitude/2;
            for(int y=Mathf.Max(0,Mathf.FloorToInt(center.y-radius));y<Mathf.Min(h,Mathf.CeilToInt(center.y+radius));y++)for(int x=Mathf.Max(0,Mathf.FloorToInt(center.x-radius));x<Mathf.Min(w,Mathf.CeilToInt(center.x+radius));x++){
                var p=new Vector2(x+.5f,y+.5f)-center;float u=.5f+Vector2.Dot(p,across)/size.x,v=.5f+Vector2.Dot(p,up)/size.y;if(u<0||u>=1||v<0||v>=1)continue;
                var color=Sample(piece,crop.x+u*crop.width,crop.y+v*crop.height);if(color.a!=0)output[y*w+x]=color;
            }
        }
        private void Stamp(Color32[] output,AppearancePiece piece,Rect target,int w,int h,Rect? uv=null)
        {
            var crop=uv??new Rect(0,0,1,1);for(int y=Mathf.Max(0,Mathf.RoundToInt(target.y));y<Mathf.Min(h,Mathf.RoundToInt(target.yMax));y++)for(int x=Mathf.Max(0,Mathf.RoundToInt(target.x));x<Mathf.Min(w,Mathf.RoundToInt(target.xMax));x++){
                float u=crop.x+(x-target.x+.5f)/target.width*crop.width,v=crop.y+(y-target.y+.5f)/target.height*crop.height;var p=Sample(piece,u,v);if(p.a!=0)output[y*w+x]=p;
            }
        }
        private Color32 Sample(AppearancePiece piece,float u,float v)
        {
            if(!templates.TryGetValue(piece.Sprite,out var pixels)){pixels=piece.Sprite.texture.GetPixels32();templates.Add(piece.Sprite,pixels);}
            int w=piece.Sprite.texture.width,x=Mathf.Clamp(Mathf.FloorToInt(piece.Bounds.x+u*piece.Bounds.width),0,w-1),y=Mathf.Clamp(Mathf.FloorToInt(piece.Bounds.y+v*piece.Bounds.height),0,piece.Sprite.texture.height-1);return pixels[y*w+x];
        }
        private static uint Hex(Color32 p)=>(uint)(p.r<<16|p.g<<8|p.b);
        private static readonly HashSet<uint> Inks=Colors("11151D","1E242B","303940","4B555B"),MidInks=Colors("303940","4B555B");
        private static HashSet<uint> Colors(params string[] values)=>new HashSet<uint>(Array.ConvertAll(values,s=>Convert.ToUInt32(s,16)));
        private static bool HasPixels(Color32[] p){foreach(var c in p)if(c.a!=0)return true;return false;}
        private static int ParseFrame(string name){int start=name.LastIndexOf('_');return int.TryParse(name.Substring(start+1),out int n)?n:0;}
        public static int[] LayerOrder(int direction)=>direction>=3&&direction<=5?new[]{0,1,2,5,6,3,4,7,8,10,9}:new[]{6,0,1,2,5,3,4,7,8,10,9};
        private Sprite Make(Frame frame,Color32[] pixels,string name)
        {
            int w=(int)frame.Source.rect.width,h=(int)frame.Source.rect.height;var texture=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name=name+"_ModularRuntime"};texture.SetPixels32(pixels);texture.Apply(false,false);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),frame.Source.pivot/new Vector2(w,h),frame.Source.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=name;frame.Owned.Add(sprite);frame.Owned.Add(texture);return sprite;
        }
        private static Color32[] Ramp(params string[] values)=>Array.ConvertAll(values,s=>{ColorUtility.TryParseHtmlString("#"+s,out var c);return(Color32)c;});
        private static void Release(Frame frame){foreach(var o in frame.Owned)if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}
        public void Dispose(){DisposeWardrobe();foreach(var frame in frames.Values)Release(frame);frames.Clear();order.Clear();templates.Clear();posedHairTemplates.Clear();accessoryWindows.Clear();neutralShoulders.Clear();legacy.Dispose();}
    }
}
