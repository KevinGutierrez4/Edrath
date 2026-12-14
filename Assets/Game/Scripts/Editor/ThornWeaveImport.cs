using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Character;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    public sealed class ThornWeaveImport : AssetPostprocessor
    {
        const string Folder = "Assets/Game/Resources/ThornWeave/";
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder, StringComparison.Ordinal)) return;
            var texture = (TextureImporter)assetImporter;
            texture.textureType = TextureImporterType.Default;
            texture.mipmapEnabled = false;
            texture.isReadable = false;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Point;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
            texture.maxTextureSize = 4096;
            texture.alphaIsTransparency = true;
        }

        public static void Register()
        {
            try
            {
                var output = Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");
                if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("Output directory required");
                Directory.CreateDirectory(output);
                var library = CompleteOutfitLibrary.Load();
                if (!library.TrySet("slate", out var pattern) || pattern.frames.Length != 944)
                    throw new InvalidOperationException("Missing source frames");
                string[] ids = {"ember","tide","iris"};
                var all = library.sets.Where(s => !ids.Contains(CompleteOutfitLibrary.BaseFor(s.id))).ToList();
                var pages = new HashSet<string>();
                foreach (var id in CompleteOutfitLibrary.Ids.Where(k=>ids.Contains(CompleteOutfitLibrary.BaseFor(k))))
                {
                    var frames = new List<CompleteOutfitFrame>();
                    foreach (var f in pattern.frames)
                    {
                        if (!f.atlas.name.StartsWith("slate-")) throw new InvalidOperationException(f.atlas.name);
                        string page = id + f.atlas.name.Substring(5);
                        string path = Folder + page + ".png";
                        if (pages.Add(path))
                        {
                            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                            if (tex == null || tex.width != f.atlas.width || tex.height != f.atlas.height ||
                                tex.filterMode != FilterMode.Point || tex.mipmapCount != 1)
                                throw new InvalidOperationException(path);
                        }
                        frames.Add(new CompleteOutfitFrame{key=f.key, page="ThornWeave/"+page,
                            rect=f.rect, pivot=f.pivot, ppu=f.ppu});
                    }
                    all.Add(new CompleteOutfitSet{id=id,label=CompleteOutfitLibrary.Names[Array.IndexOf(CompleteOutfitLibrary.Ids,id)],frames=frames.ToArray()});
                }
                if (all.Count!=CompleteOutfitLibrary.Ids.Length-1 || pages.Count!=90 ||
                    all.Select(x=>x.id).Distinct().Count()!=all.Count) throw new InvalidOperationException("Unexpected collection");
                library.sets=all.ToArray();
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
                File.WriteAllText(Path.Combine(output,"Prepared.json"),"{\"success\":true,\"pages\":"+pages.Count+",\"sets\":"+all.Count+"}");
                EditorApplication.Exit(0);
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);}
        }
    }
}
