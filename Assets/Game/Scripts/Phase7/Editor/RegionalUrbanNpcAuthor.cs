using System;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class RegionalUrbanNpcAuthor
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/UrbanNpcs_v001";
        const string Evidence="Docs/Phase9/Evidence/UrbanRevision_20261122_01";
        public static void Build()
        {
            try
            {
                if(AssetDatabase.IsValidFolder(Folder))throw new IOException("Preserve earlier urban NPC bank.");Directory.CreateDirectory(Folder);Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();
                var motions=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");if(motions==null)throw new InvalidOperationException("Existing approved motion source required.");
                var catalogue=ScriptableObject.CreateInstance<RegionalUrbanNpcCatalogue>();catalogue.Entries=new RegionalUrbanNpcCatalogue.Entry[4];
                var appearances=new[]{
                    new CharacterIdentity{Name="Comerciante del cruce",Skin=1,Face=1,HairStyle=5,HairColor=5,Upper=2,Lower=4,Footwear=1,Cape=2,Scarf=1,Belt=2,Accessory=1},
                    new CharacterIdentity{Name="Herrero del cruce",Skin=1,Face=2,HairStyle=3,HairColor=3,Upper=3,Lower=2,Footwear=2,Gloves=1,Belt=1,HeadShape=1},
                    new CharacterIdentity{Name="Comerciante del norte",Skin=2,Face=1,HairStyle=8,HairColor=2,Upper=5,Lower=1,Footwear=1,Cape=1,Scarf=2,Accessory=2},
                    new CharacterIdentity{Name="Herrero del norte",Skin=0,Face=2,HairStyle=4,HairColor=4,Upper=1,Lower=3,Footwear=2,Gloves=2,Belt=1,Shoulders=1,HeadShape=1}
                };
                for(int n=0;n<4;n++)
                {
                    var appearance=appearances[n];appearance.Validate();var art=ScriptableObject.CreateInstance<ActorDirectionalArt>();art.SourceId="edrath:urban-role:"+n+":modular-v001";AssetDatabase.CreateAsset(art,Folder+"/Role"+n+".asset");
                    using(var cache=new CosmeticSpriteCache())
                    {
                        cache.SetIdentity(appearance);
                        for(int pose=0;pose<2;pose++)for(int direction=0;direction<8;direction++)
                        {
                            var composite=cache.Resolve(motions.Frame(PixelGait.Idle,direction,pose*4),direction);var texture=Object.Instantiate(composite.texture);texture.name="Role"+n+"_idle"+pose+"_"+direction;texture.hideFlags=HideFlags.None;texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
                            var sprite=Sprite.Create(texture,composite.rect,composite.pivot/new Vector2(composite.rect.width,composite.rect.height),composite.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=texture.name;sprite.hideFlags=HideFlags.None;AssetDatabase.AddObjectToAsset(texture,art);AssetDatabase.AddObjectToAsset(sprite,art);
                            for(int p=pose;p<8;p+=2)art.Frames[p*8+direction]=sprite;
                        }
                    }
                    var sample=art.Frame(0,0);var pixels=sample.texture.GetPixels32();int low=sample.texture.height,high=0;
                    for(int y=0;y<sample.texture.height;y++)for(int x=0;x<sample.texture.width;x++)if(pixels[y*sample.texture.width+x].a>0){low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
                    float target=n%2==0?1.65f:1.85f;catalogue.Entries[n]=new RegionalUrbanNpcCatalogue.Entry{ServiceId="campaign:f9:town"+(n/2)+":service"+(n%2==0?0:2),Label=appearance.Name,Appearance=appearance,Art=art,TargetHeight=target,Scale=target/((high-low+1)/sample.pixelsPerUnit)};EditorUtility.SetDirty(art);
                }
                catalogue.Validate();AssetDatabase.CreateAsset(catalogue,"Assets/Game/Resources/F9UrbanNpcCatalogue.asset");AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/NpcAuthor.json",JsonUtility.ToJson(catalogue,true));File.WriteAllText(Evidence+"/NpcScope.txt","Four independent eight-direction role banks, two idle poses each, composed with existing appearance renderer and approved modular sources. No original protagonist/appearance/animation assets modified, no apothecary bank or tint-only substitution, no new canon names (role descriptions only). Human art acceptance pending.");
                Preview(catalogue);if(Application.isBatchMode)EditorApplication.Exit(0);
            }
            catch(Exception e){Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/NpcAuthor-error.txt",e.ToString());Debug.LogException(e);if(Application.isBatchMode)EditorApplication.Exit(1);else throw;}
        }
        public static void PreviewExisting()
        {var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");catalogue.Validate();Preview(catalogue);}
        static void Preview(RegionalUrbanNpcCatalogue catalogue)
        {
            // Asset contact sheet: exact source pixels, point-scaled. This is not a gameplay capture.
            const int width=1600,height=1000;var pixels=new Color32[width*height];for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(25,32,37,255);
            for(int row=0;row<4;row++)for(int direction=0;direction<8;direction++)
            {
                var sprite=catalogue.Entries[row].Art.Frame(0,direction);var rect=sprite.rect;var source=sprite.texture.GetPixels32();int w=(int)rect.width,h=(int)rect.height;
                int scale=Mathf.Max(1,Mathf.Min(180/w,220/h));int left=direction*200+(200-w*scale)/2,bottom=(3-row)*250+(250-h*scale)/2;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {var c=source[((int)rect.y+y)*sprite.texture.width+(int)rect.x+x];if(c.a<128)continue;for(int sy=0;sy<scale;sy++)for(int sx=0;sx<scale;sx++)pixels[(bottom+y*scale+sy)*width+left+x*scale+sx]=c;}
            }
            var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.SetPixels32(pixels);image.Apply();File.WriteAllBytes(Evidence+"/NpcEightDirections03.png",image.EncodeToPNG());Object.DestroyImmediate(image);
            File.WriteAllText(Evidence+"/NpcContactSheetScope.txt","Exact authored sprite pixels, point-scaled contact sheet; rows: merchant1, smith1, merchant2, smith2. Eight columns use existing PixelMotionSet.Views. Not a screenshot from the gameplay camera.");
        }
    }
}
