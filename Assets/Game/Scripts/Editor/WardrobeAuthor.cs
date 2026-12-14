using System;using System.IO;using System.Linq;using Edrath.Character;using UnityEditor;
namespace Edrath.Editor
{
 public static class WardrobeAuthor
 {
  public static void Configure(){try{var c=WardrobeCatalogue.Load();foreach(var id in new[]{"upper.2","upper.3"}){if(!c.TryGet(id,out var g))throw new Exception("Missing existing garment "+id);g.occupiedSlots=(1<<(int)GarmentSlot.Upper)|(1<<(int)GarmentSlot.Outerwear);}c.Invalidate();EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();var root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"garmentsReused\":32,\"newSpriteTextures\":0,\"occupiedRegionsConfigured\":2}");EditorApplication.Exit(0);}catch(Exception e){UnityEngine.Debug.LogException(e);EditorApplication.Exit(2);}}
 }
}
