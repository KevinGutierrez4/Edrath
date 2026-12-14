using System;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class VeldrathQuestNpcAuthor
    {
        const string Folder="Assets/Game/Resources/VeldrathQuests/NpcArt";
        public static void Build()
        {
            var data=Edrath.Inventory.VeldrathQuestCatalogue.Load();
            var existing=Resources.Load<RegionalUrbanNpcCatalogue>("VeldrathQuests/Npcs");
            if(existing!=null){existing.Validate();if(existing.Entries.Length!=data.npcs.Length)throw new InvalidOperationException("Preserve old NPC bank; version explicitly.");return;}
            var motions=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            if(motions==null)throw new InvalidOperationException("Approved existing modular motion source required.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var catalogue=ScriptableObject.CreateInstance<RegionalUrbanNpcCatalogue>();catalogue.Entries=new RegionalUrbanNpcCatalogue.Entry[data.npcs.Length];
            var identities=new[]{
                new CharacterIdentity{Name="Alda",Skin=1,Face=1,HairStyle=5,HairColor=2,Upper=2,Lower=1,Footwear=1,Cape=1,Scarf=2,Belt=2,Accessory=1},
                new CharacterIdentity{Name="Teren",Skin=0,Face=2,HairStyle=4,HairColor=3,Upper=1,Lower=3,Footwear=2,Cape=2,Gloves=1,Belt=1},
                new CharacterIdentity{Name="Iria",Skin=2,Face=0,HairStyle=8,HairColor=5,Upper=5,Lower=4,Footwear=1,Cape=3,Scarf=1,Accessory=2},
                new CharacterIdentity{Name="Mara",Skin=1,Face=2,HairStyle=6,HairColor=4,Upper=3,Lower=2,Footwear=3,Cape=1,Gloves=1,Belt=3},
                new CharacterIdentity{Name="Elian",Skin=2,Face=1,HairStyle=3,HairColor=1,Upper=2,Lower=3,Footwear=2,Cape=2,Shoulders=1,Belt=1},
                new CharacterIdentity{Name="Maela",Skin=0,Face=0,HairStyle=7,HairColor=2,Upper=4,Lower=1,Footwear=1,Scarf=3,Gloves=2,Belt=2},
                new CharacterIdentity{Name="Oren",Skin=1,Face=2,HairStyle=4,HairColor=2,Upper=5,Lower=4,Footwear=3,Cape=3,Shoulders=2,Belt=1},
                new CharacterIdentity{Name="Sira",Skin=2,Face=1,HairStyle=8,HairColor=4,Upper=1,Lower=2,Footwear=1,Scarf=2,Cape=1,Accessory=1},
                new CharacterIdentity{Name="Selan",Skin=0,Face=2,HairStyle=3,HairColor=5,Upper=4,Lower=3,Footwear=2,Scarf=1,Belt=1}
            };
            for(int n=0;n<data.npcs.Length;n++)
            {
                var identity=identities[n];identity.Validate();var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="edrath:veldrath-quest-npc:"+data.npcs[n].id+":v001";
                AssetDatabase.CreateAsset(art,Folder+"/"+data.npcs[n].id+".asset");
                using(var cache=new CosmeticSpriteCache())
                {
                    cache.SetIdentity(identity);
                    for(int pose=0;pose<2;pose++)for(int dir=0;dir<8;dir++)
                    {
                        var source=cache.Resolve(motions.Frame(PixelGait.Idle,dir,pose*4),dir);var texture=Object.Instantiate(source.texture);texture.name=identity.Name+"_idle"+pose+"_"+dir;texture.hideFlags=HideFlags.None;texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
                        var sprite=Sprite.Create(texture,source.rect,source.pivot/new Vector2(source.rect.width,source.rect.height),source.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=texture.name;sprite.hideFlags=HideFlags.None;
                        AssetDatabase.AddObjectToAsset(texture,art);AssetDatabase.AddObjectToAsset(sprite,art);for(int p=pose;p<8;p+=2)art.Frames[p*8+dir]=sprite;
                    }
                }
                var sample=art.Frame(0,0);int low=sample.texture.height,high=0;var pixels=sample.texture.GetPixels32();
                for(int y=0;y<sample.texture.height;y++)for(int x=0;x<sample.texture.width;x++)if(pixels[y*sample.texture.width+x].a>0){low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
                float height=n==1||n==4?1.85f:n==3?1.75f:1.7f;
                catalogue.Entries[n]=new RegionalUrbanNpcCatalogue.Entry{ServiceId=data.npcs[n].id,Label=data.npcs[n].name,Appearance=identity,Art=art,TargetHeight=height,Scale=height/((high-low+1)/sample.pixelsPerUnit)};EditorUtility.SetDirty(art);
            }
            catalogue.Validate();AssetDatabase.CreateAsset(catalogue,"Assets/Game/Resources/VeldrathQuests/Npcs.asset");AssetDatabase.SaveAssets();
            string dirOut="Docs/VeldrathQuests_20261209/Evidence";Directory.CreateDirectory(dirOut);
            File.WriteAllText(dirOut+"/NpcAuthor.json",JsonUtility.ToJson(catalogue,true));
            Debug.Log("[VeldrathQuests] Authored "+catalogue.Entries.Length+" independent modular pixel NPC banks; 8 directions, 2 poses each. Human review pending.");
        }
    }
}
