using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Character
{
    // Optional runtime palette/layer variants. Never writes approved textures or animation assets.
    public sealed class LegacyCosmeticSpriteCache : IDisposable
    {
        private readonly Dictionary<Sprite, Sprite> sprites = new Dictionary<Sprite, Sprite>();
        private readonly List<Texture2D> textures = new List<Texture2D>();
        private readonly HashSet<Sprite> derived = new HashSet<Sprite>();
        public int CachedSpriteCount=>sprites.Count;
        private CharacterIdentity identity = new CharacterIdentity();
        private ModularAppearanceLibrary appearanceLibrary;
        private CosmeticSpriteCache accessoryRenderer;
        private static readonly Color32[] Skin = Ramp("704B43", "A8755F", "CEA184", "EDC8A0");
        private static readonly Color32[] Earth = Ramp("2A2324", "45352D", "674B38", "916C49");
        private static readonly Color32[] Ink = Ramp("11151D", "1E242B", "303940", "4B555B");
        private static readonly Color32[] Forest = Ramp("172A25", "284235", "3F5B42", "64805A");
        private static readonly Color32[] Cloth = Ramp("273743", "3C5362", "607A85", "93AAAC");
        private static readonly Color32[] Stone = Ramp("66716F", "8A958A", "B1BBA4", "D9DFC4");
        public void SetIdentity(CharacterIdentity value) { value.Validate(); Dispose(); identity = value.Copy(); }
        public Sprite Resolve(Sprite source, int direction)
        {
            if (source == null || identity.IsDefault) return source;
            if(identity.Accessory!=0){
                if(accessoryRenderer==null){accessoryRenderer=new CosmeticSpriteCache();accessoryRenderer.SetIdentity(identity);}
                return accessoryRenderer.Resolve(source,direction);
            }
            if (derived.Contains(source)) return source;
            if (sprites.TryGetValue(source, out var cached)) return cached;
            int w = (int)source.rect.width, h = (int)source.rect.height;
            var pixels = source.texture.GetPixels32();
            // Every registered source is a standalone 160x160 texture, never an atlas rectangle.
            if (pixels.Length != w * h) throw new InvalidOperationException("Cosmetic source must be an unpacked single sprite.");
            var output = (Color32[])pixels.Clone(); int top = 0, left = w, right = 0;
            if(appearanceLibrary==null)appearanceLibrary=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            AppearanceSource registration=null;
            if(appearanceLibrary!=null)appearanceLibrary.TrySource(source,out registration);
            var pose=registration!=null?registration.HeadPose:default;
            // Cinematic registrations already contain their own posed head pixels.
            // Apply classic options directly there; recursively resolving that same
            // frame would recurse forever. Other poses still use their neutral reference.
            bool directHead=pose.Enabled&&pose.Reference!=null&&pose.Reference.name==source.name;bool posedHead=pose.Enabled&&!directHead;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (pixels[y * w + x].a != 0) { top = y; left = Mathf.Min(left, x); right = Mathf.Max(right, x); }
            // Head follows the currently displayed pose, including lowered dodge/hurt/death poses.
            int headBottom = Mathf.Max(0, top - 31), cx = 0, count = 0;
            for (int y = Mathf.Max(0, top - 12); y <= top; y++) for (int x = 0; x < w; x++) if (pixels[y * w + x].a != 0) { cx += x; count++; }
            cx = count == 0 ? w / 2 : Mathf.RoundToInt((float)cx / count);
            if (Edrath.ArtTests.SpriteLandmarkRegistry.TryHead(source, out var registeredHead))
            { top = Mathf.RoundToInt(registeredHead.y); cx = Mathf.RoundToInt(registeredHead.x); headBottom = Mathf.Max(0, top - 31); }
            if(directHead){headBottom=pose.ReferenceCut;top=Mathf.RoundToInt(pose.ReferenceHead.y);cx=Mathf.RoundToInt(pose.ReferenceHead.x);}
            bool faceVisible = direction <= 2 || direction >= 6;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = y * w + x; var p = pixels[i]; if (p.a == 0) continue;
                int skin = Index(Skin, p), forest = Index(Forest, p), hair = Index(Earth, p);
                if (skin >= 0 && identity.Skin != 0) output[i] = ResolveSkinColor(p,identity.Skin);
                if (forest >= 0 && identity.Outfit != 0) output[i] = (identity.Outfit == 1 ? Cloth : Earth)[forest];
                if (!posedHead && y >= headBottom && hair >= 0)
                {
                    if (identity.HairColor != 0) output[i] = identity.HairColor == 1 ? Earth[Mathf.Min(3, hair + 1)] : Stone[hair];
                    // Conservative cut/collect of side locks; head/face colours stay intact.
                    if (identity.HairStyle != 0 && y < top - 15 && Mathf.Abs(x - cx) > (identity.HairStyle == 1 ? 7 : 5)) output[i] = new Color32(0, 0, 0, 0);
                }
            }
            void Put(int x, int y, Color32 color) { if (x >= 0 && x < w && y >= 0 && y < h) output[y * w + x] = color; }
            if(posedHead)ApplyPosedHead(output,w,h,direction,pose);
            if (!posedHead && identity.HairStyle == 1)
            {
                for (int y = top - 2; y <= top + 2; y++) for (int x = cx - 2; x <= cx + 1; x++) Put(x, y, identity.HairColor == 2 ? Stone[1] : Earth[1]);
                for (int x = cx - 3; x <= cx + 2; x++) Put(x, top - 3, Cloth[2]);
            }
            if (!posedHead && faceVisible && identity.Eyes != 0)
            {
                int ex = direction == 2 ? cx - 7 : direction == 6 ? cx + 7 : cx - 4;
                Put(ex, top - 15, identity.Eyes == 1 ? Forest[3] : Stone[2]);
                if (direction == 0) Put(cx + 4, top - 15, identity.Eyes == 1 ? Forest[3] : Stone[2]);
            }
            if (!posedHead && faceVisible && identity.Face != 0)
            {
                Put(cx + (direction == 2 ? -5 : 4), top - (identity.Face == 1 ? 13 : 19), identity.Face == 1 ? Ink[1] : Skin[0]);
                if (identity.Face == 2) Put(cx + (direction == 2 ? -5 : 4), top - 20, Skin[0]);
            }
            if(sprites.Count>=48)Dispose();
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = source.name + "_CosmeticRuntime", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(output); texture.Apply(false, false); textures.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), source.pivot / new Vector2(w, h), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = source.name; sprites.Add(source, sprite); derived.Add(sprite); return sprite;
        }
        private void ApplyPosedHead(Color32[] output,int w,int h,int direction,AppearanceHeadPose pose)
        {
            if(pose.Reference==null)throw new InvalidOperationException("Posed head is missing its approved reference.");
            // Reference is an unposed neutral frame; the existing classic options operate there
            // once, then eyes/face/cut/color follow the same pose as the registered head artwork.
            var original=pose.Reference.texture.GetPixels32();var customized=Resolve(pose.Reference,direction).texture.GetPixels32();
            int rw=(int)pose.Reference.rect.width,rh=(int)pose.Reference.rect.height;
            var foreground=new HashSet<int>();if(pose.Foreground!=null)foreach(var p in pose.Foreground)foreground.Add(p.y*w+p.x);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int i=y*w+x;if(foreground.Contains(i))continue;var p=pose.ReferencePixel(x,y);
                if(p.x<0||p.x>=rw||p.y<pose.ReferenceCut||p.y>=rh)continue;int k=p.y*rw+p.x;
                if(original[k].a!=0||customized[k].a!=0)output[i]=customized[k];
            }
        }
        public static Color32 ResolveSkinColor(Color32 color,int tone){int skin=Index(Skin,color);return skin<0||tone==0?color:tone==1?(skin==3?Skin[2]:skin==0?Earth[2]:Skin[skin-1]):Skin[Mathf.Min(3,skin+1)];}
        private static int Index(Color32[] ramp, Color32 p) { for (int i = 0; i < ramp.Length; i++) if (ramp[i].r == p.r && ramp[i].g == p.g && ramp[i].b == p.b) return i; return -1; }
        private static Color32[] Ramp(params string[] values) => Array.ConvertAll(values, s => { ColorUtility.TryParseHtmlString("#" + s, out var c); return (Color32)c; });
        public void Dispose()
        {
            accessoryRenderer?.Dispose();accessoryRenderer=null;
            foreach (var s in sprites.Values) Release(s); foreach (var t in textures) Release(t); sprites.Clear(); derived.Clear(); textures.Clear();
        }
        private static void Release(UnityEngine.Object value) { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
    }
}
