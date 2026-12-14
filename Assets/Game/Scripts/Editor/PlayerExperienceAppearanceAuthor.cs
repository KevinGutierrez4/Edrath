using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    // Offline palette production only. Never cuts, moves or reassembles anatomy.
    public static class PlayerExperienceAppearanceAuthor
    {
        // Editor only. Transfer historical head and skin pixels to authored full outfits.
        public static void BakeHistoricalLooks()
        {
            const string folder = "Assets/Game/Resources/LegacyReturn";
            try
            {
                var evidence = Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
                Directory.CreateDirectory(evidence);
                Directory.CreateDirectory(folder);
                var library = CompleteOutfitLibrary.Load();
                var sources = Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources
                    .Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(x=>x.Sprite.name).ToDictionary(g=>g.Key,g=>g.First());
                var output = library.sets.Where(s=>!s.id.EndsWith("-h0")&&!s.id.EndsWith("-h1")).ToList();
                var audit = new List<string>{"Look,Key,Changed"};
                foreach (string basis in new[]{"forest","slate"})
                for (int slot=0;slot<2;slot++)
                {
                    string id=basis+"-h"+slot;
                    var identity = new CharacterIdentity { Skin=slot+1,HairStyle=slot+2,HairColor=3-slot,Face=slot==0?2:0,Eyes=2 };
                    identity.Wardrobe=new[]{WardrobeState.FromLegacy(identity)};
                    var frames=new List<CompleteOutfitFrame>();
                    var template=library.sets.Single(s=>s.id==basis);
                    using(var painter=new CosmeticSpriteCache())
                    {
                        painter.SetIdentity(identity);
                        int number=0;
                        foreach(var group in template.frames.GroupBy(f=>f.atlas))
                        {
                            var tex=group.Key;
                            var data=tex.GetPixels32();
                            string page="LegacyReturn/"+id+"-"+(number++).ToString("00");
                            foreach(var frame in group)
                            {
                                var source=sources[frame.key];
                                var legacy=painter.Resolve(source.Sprite,source.Direction).texture.GetPixels32();
                                int w=frame.rect.width,h=frame.rect.height;
                                if(legacy.Length!=w*h)throw new InvalidDataException(frame.key);
                                var head=WardrobePalette.Unpack(frame.headMask,w*h);
                                var skin=WardrobePalette.Unpack(frame.skinMask,w*h);
                                int count=0;
                                for(int i=0;i<w*h;i++)
                                {
                                    int j=(frame.rect.y+i/w)*tex.width+frame.rect.x+i%w;
                                    var old=data[j];
                                    if(head[i]!=0 || (old.a==0 && legacy[i].a!=0))
                                        data[j]=legacy[i];
                                    else if(skin[i]!=0)
                                        data[j]=LegacyCosmeticSpriteCache.ResolveSkinColor(old,identity.Skin);
                                    if(!data[j].Equals(old))count++;
                                }
                                if(count==0)throw new InvalidDataException("Missing historical detail "+frame.key);
                                audit.Add(id+","+frame.key+","+count);
                                frames.Add(new CompleteOutfitFrame{key=frame.key,rect=frame.rect,ppu=frame.ppu,pivot=frame.pivot,page=page});
                            }
                            var result=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false);
                            result.SetPixels32(data);result.Apply();
                            string file="Assets/Game/Resources/"+page+".png";
                            File.WriteAllBytes(file,result.EncodeToPNG());
                            UnityEngine.Object.DestroyImmediate(result);
                            AssetDatabase.ImportAsset(file);
                            var importer=(TextureImporter)AssetImporter.GetAtPath(file);
                            importer.mipmapEnabled=false;
                            importer.filterMode=FilterMode.Point;
                            importer.wrapMode=TextureWrapMode.Clamp;
                            importer.textureCompression=TextureImporterCompression.Uncompressed;
                            importer.maxTextureSize=2048;
                            importer.alphaIsTransparency=true;
                            importer.SaveAndReimport();
                        }
                    }
                    if(frames.Count!=944)throw new InvalidDataException(id);
                    output.Add(new CompleteOutfitSet{id=id,label="Histórico "+id,frames=frames.ToArray()});
                }
                File.WriteAllLines(evidence+"/Art.csv",audit);
                library.sets=output.ToArray();
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
                File.WriteAllText(evidence+"/Prepared.json",JsonUtility.ToJson(new BakeResult{success=true,frames=audit.Count-1,sets=4}));
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
        }
        public static void RegisterSilverKnot()
        {
            try
            {
                var library = CompleteOutfitLibrary.Load();
                var sets = library.sets.Where(s => !s.id.EndsWith("-silver")).ToList();
                var paths = new HashSet<string>();
                foreach (string basis in CompleteOutfitLibrary.BaseIds)
                {
                    string id = CompleteOutfitLibrary.LookId(basis, 3);
                    var source = sets.Single(s => s.id == basis + "-copper");
                    if (source.frames.Length != 944) throw new InvalidDataException(id);
                    var frames = new List<CompleteOutfitFrame>();
                    foreach (var f in source.frames)
                    {
                        string page = "SilverKnot/" + Path.GetFileName(f.page).Replace("-copper", "-silver");
                        if (paths.Add(page))
                        {
                            var importer = AssetImporter.GetAtPath("Assets/Game/Resources/" + page + ".png") as TextureImporter;
                            if (importer == null || importer.filterMode != FilterMode.Point)
                                throw new InvalidDataException(page);
                        }
                        frames.Add(new CompleteOutfitFrame { key=f.key, rect=f.rect, pivot=f.pivot, ppu=f.ppu, page=page });
                    }
                    sets.Add(new CompleteOutfitSet { id=id, label=CompleteOutfitLibrary.Names[Array.IndexOf(CompleteOutfitLibrary.Ids,id)], frames=frames.ToArray() });
                }
                if (paths.Count != 72) throw new InvalidDataException("Incomplete silver atlas");
                library.sets = sets.ToArray();
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
                string folder = Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(Path.Combine(folder, "Prepared.json"), JsonUtility.ToJson(new BakeResult { success=true, frames=6*944, sets=6 }));
                }
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
        }

        public static void DeferPalettePages()
        {
            try
            {
                var library=CompleteOutfitLibrary.Load();
                var paths=new HashSet<string>();
                int count=0;
                foreach(var set in library.sets.Where(x=>!x.id.EndsWith("-h0")&&!x.id.EndsWith("-h1")&&!x.id.EndsWith("-silver")&&Bases.Contains(CompleteOutfitLibrary.BaseFor(x.id))&&x.id!=CompleteOutfitLibrary.BaseFor(x.id)))
                foreach(var row in set.frames)
                {
                    string path=row.atlas!=null?AssetDatabase.GetAssetPath(row.atlas):"Assets/Game/Resources/"+row.page+".png";
                    if(!path.StartsWith(Folder+"/",StringComparison.Ordinal)||!File.Exists(path))throw new InvalidOperationException(path);
                    paths.Add(path);
                    row.page=path.Substring("Assets/Game/Resources/".Length,path.Length-"Assets/Game/Resources/".Length-4);
                    row.atlas=null;
                    count++;
                }
                if(count!=6*944||paths.Count!=84)throw new InvalidOperationException("Unexpected baked profiles");
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
                string output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
                Directory.CreateDirectory(output);
                File.WriteAllText(output+"/Prepared.json",JsonUtility.ToJson(new BakeResult{success=true,frames=count,sets=6}));
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(2);}
        }
        const string Folder="Assets/Game/Resources/CompleteLooks_20261212";
        static readonly string[] Bases={"original","slate","forest"};
        static readonly string[] Hair={"2A2324","45352D","674B38","916C49"};
        static readonly string[][] Tints={new[]{"36262A","674034","965B3F","B6845E"},new[]{"292E32","454D55","6D797E","9BA49D"}};
        static Color32 Color(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        static int Rgb(Color32 p)=>(p.r<<16)|(p.g<<8)|p.b;
        public static void Bake()
        {
            string evidence=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
            try
            {
                Directory.CreateDirectory(evidence);Directory.CreateDirectory(Folder);
                var library=CompleteOutfitLibrary.Load();if(library==null||!library.TrySet("slate",out var neutral))throw new Exception("Missing existing complete outfits");
                var sources=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Concat(WeaponPresentationLibrary.Load().Sources).GroupBy(s=>s.Sprite.name).Select(g=>g.First()).OrderBy(s=>s.Sprite.name,StringComparer.Ordinal).ToArray();
                var sets=library.sets.Where(s=>s.id.EndsWith("-h0")||s.id.EndsWith("-h1")||s.id.EndsWith("-silver")||!Bases.Contains(CompleteOutfitLibrary.BaseFor(s.id))||s.id==CompleteOutfitLibrary.BaseFor(s.id)).ToList();int total=0,changed=0;var pages=new List<string>();
                int cellW=sources.Max(s=>(int)s.Sprite.rect.width)+8,cellH=sources.Max(s=>(int)s.Sprite.rect.height)+8;
                int columns=2048/cellW,rowsPerPage=2048/cellH,perPage=columns*rowsPerPage;if(perPage<=0)throw new Exception("Registered frame exceeds atlas");
                foreach(string basis in Bases)for(int profile=0;profile<2;profile++)
                {
                    string id=basis+(profile==0?"-copper":"-ash");var rows=new List<CompleteOutfitFrame>();Texture2D page=null;string pagePath=null;int pageIndex=0;
                    void Flush()
                    {
                        if(page==null)return;page.Apply();File.WriteAllBytes(pagePath,page.EncodeToPNG());UnityEngine.Object.DestroyImmediate(page);page=null;
                        AssetDatabase.ImportAsset(pagePath);var importer=(TextureImporter)AssetImporter.GetAtPath(pagePath);importer.textureType=TextureImporterType.Default;importer.isReadable=false;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Point;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.alphaIsTransparency=true;importer.SaveAndReimport();
                        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(pagePath);if(texture==null)throw new InvalidOperationException(pagePath);
                        foreach(var row in rows)if(string.IsNullOrEmpty(row.page))row.page="CompleteLooks_20261212/"+texture.name;pages.Add(pagePath);
                    }
                    for(int n=0;n<sources.Length;n++)
                    {
                        if(n%perPage==0){Flush();page=new Texture2D(2048,2048,TextureFormat.RGBA32,false);page.SetPixels32(new Color32[2048*2048]);pagePath=Folder+"/"+id+"-"+(pageIndex++).ToString("00")+".png";}
                        var source=sources[n].Sprite;int w=(int)source.rect.width,h=(int)source.rect.height;
                        if(!neutral.TryFrame(source.name,out var masks))throw new Exception("Missing masks "+source.name);
                        CompleteOutfitFrame f=masks;Color32[] pixels;
                        if(basis=="original")pixels=source.texture.GetPixels32();
                        else{if(!library.TrySet(basis,out var existing)||!existing.TryFrame(source.name,out f))throw new Exception("Incomplete existing appearance");pixels=Array.ConvertAll(f.atlas.GetPixels(f.rect.x,f.rect.y,w,h),c=>(Color32)c);}
                        var alpha=pixels.Select(p=>p.a).ToArray();var head=WardrobePalette.Unpack(masks.headMask,w*h);var skin=WardrobePalette.Unpack(masks.skinMask,w*h);var material=WardrobePalette.Unpack(f.materials,w*h);var dye=new GarmentSelection{cloth=profile==0?"earth":"stone",leather="original",trim="original"};
                        for(int i=0;i<pixels.Length;i++)
                        {
                            var old=pixels[i];if(old.a==0)continue;
                            if(basis!="original")pixels[i]=WardrobePalette.Tint(pixels[i],material[i],dye);
                            if(skin[i]!=0)pixels[i]=LegacyCosmeticSpriteCache.ResolveSkinColor(pixels[i],profile+1);
                            if(head[i]!=0)for(int shade=0;shade<4;shade++)if(Rgb(old)==Convert.ToInt32(Hair[shade],16)){pixels[i]=Color(Tints[profile][shade]);break;}
                            if(pixels[i].a!=alpha[i])throw new Exception("Silhouette changed");if(Rgb(old)!=Rgb(pixels[i]))changed++;
                        }
                        int slot=n%perPage,x=(slot%columns)*cellW+4,y=(slot/columns)*cellH+4;page.SetPixels(x,y,w,h,Array.ConvertAll(pixels,p=>(UnityEngine.Color)p));
                        rows.Add(new CompleteOutfitFrame{key=source.name,rect=new RectInt(x,y,w,h),pivot=source.pivot,ppu=source.pixelsPerUnit});total++;
                    }
                    Flush();sets.Add(new CompleteOutfitSet{id=id,label=basis+" · "+(profile==0?"Cobre y tierra":"Ceniza y piedra"),frames=rows.ToArray()});
                }
                library.sets=sets.ToArray();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
                File.WriteAllText(evidence+"/Prepared.json",JsonUtility.ToJson(new BakeResult{success=true,sets=6,frames=total,sourceFrames=sources.Length,changedPixels=changed,pages=pages.ToArray()},true));EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(2);}
        }
        [Serializable]sealed class BakeResult{public bool success;public int sets,frames,sourceFrames,changedPixels;public string[] pages;}
    }
}
