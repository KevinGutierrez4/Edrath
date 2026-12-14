using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Veldrath;
using UnityEditor;
using UnityEngine;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        const string NpcNeckDoc="Docs/Phase9/NpcNeck_20261127_01";
        [Serializable]sealed class NeckRow{public string role,source;public int pose,direction,differentPixels;public bool bakedConnected,liveConnected;public Vector2 head,neck;public int cut;}
        [Serializable]sealed class NeckRows{public List<NeckRow> rows=new List<NeckRow>();}
        public static bool NpcHeadAttached(Sprite sprite)
            =>NpcHeadContact.Connected(sprite);
        static void PromoteNpcNeck(string id)
        {
            string output="Assets/Game/Data/Phase9Veldrath/UrbanNpcs_Neck_v002";if(Directory.Exists(output))throw new IOException("Preserve earlier neck bank");var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var role=catalogue.Entries[3];if(role.Art.SourceId!="edrath:urban-role:3:modular-v001")throw new InvalidOperationException("Expected original role3 bank");var motion=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");Directory.CreateDirectory(output);AssetDatabase.Refresh();var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="edrath:urban-role:3:modular-v002-neck";AssetDatabase.CreateAsset(art,output+"/Role3.asset");int changedFrames=0,total=0;
            using(var cache=new CosmeticSpriteCache()){cache.SetIdentity(role.Appearance);for(int p=0;p<2;p++)for(int d=0;d<8;d++){
                var current=cache.Resolve(motion.Frame(PixelGait.Idle,d,p*4),d);if(!NpcHeadAttached(current))throw new InvalidOperationException("Live head still detached");var before=role.Art.Frame(p,d).texture.GetPixels32();var after=current.texture.GetPixels32();int changed=0;for(int i=0;i<after.Length;i++)if(!before[i].Equals(after[i])){if(before[i].a!=0||d!=4)throw new InvalidOperationException("Change outside transparent rear nape");changed++;}if(changed>0)changedFrames++;total+=changed;
                var texture=UnityEngine.Object.Instantiate(current.texture);texture.name="Role3_idle"+p+"_"+d;texture.hideFlags=HideFlags.None;texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;var sprite=Sprite.Create(texture,current.rect,current.pivot/new Vector2(current.rect.width,current.rect.height),current.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=texture.name;sprite.hideFlags=HideFlags.None;AssetDatabase.AddObjectToAsset(texture,art);AssetDatabase.AddObjectToAsset(sprite,art);for(int f=p;f<8;f+=2)art.Frames[f*8+d]=sprite;
            }}if(changedFrames!=2||total==0)throw new InvalidOperationException("Expected exactly two nape repairs");role.Art=art;EditorUtility.SetDirty(art);EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();File.WriteAllText(NpcNeckDoc+"/"+id+".json","{\"changedFrames\":"+changedFrames+",\"addedOpaquePixels\":"+total+",\"originalBankPreserved\":true}");
        }
        static void InspectNpcNeck(string id)
        {
            string folder=NpcNeckDoc+"/"+id;if(Directory.Exists(folder))throw new IOException("Fresh neck evidence required");Directory.CreateDirectory(folder);var rows=new NeckRows();var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var motion=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            foreach(var role in catalogue.Entries)using(var cache=new CosmeticSpriteCache())
            {cache.SetIdentity(role.Appearance);for(int pose=0;pose<2;pose++)for(int direction=0;direction<8;direction++){var source=motion.Frame(PixelGait.Idle,direction,pose*4);var live=cache.Resolve(source,direction);var baked=role.Art.Frame(pose,direction);var a=baked.texture.GetPixels32();var b=live.texture.GetPixels32();library.TrySource(source,out var registration);int different=0;for(int i=0;i<a.Length;i++)if(!a[i].Equals(b[i]))different++;File.WriteAllBytes(folder+"/"+role.Art.name+"-live-"+pose+"-"+direction+".png",live.texture.EncodeToPNG());rows.rows.Add(new NeckRow{role=role.Label,pose=pose,direction=direction,source=source.name,differentPixels=different,bakedConnected=NpcHeadAttached(baked),liveConnected=NpcHeadAttached(live),head=registration.Head,neck=registration.Neck,cut=registration.Cut});}}
            File.WriteAllText(folder+"/Audit.json",JsonUtility.ToJson(rows,true));
        }
    }
}
