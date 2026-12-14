using System;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        [Serializable]sealed class ApothecarySpriteRegistration{public int pose,direction;public float ppu,pivotX,pivotY;public int opaqueBottom,footCentre;}
        [Serializable]sealed class ApothecaryImportReceipt{public string scope;public int uniqueSprites,referenceSlots,width,height;public float ppu;public List<ApothecarySpriteRegistration> sprites;}
        static int ImportApothecary()
        {
            const string source="ArtDirection/candidates/Phase9Veldrath/apothecary-image-v002/source.png",metadata="ArtDirection/candidates/Phase9Veldrath/apothecary-image-v002/cells.json";
            const string texturePath=Art+"/apothecary-v001.png",bankPath=Art+"/Apothecary_v001.asset",definitionPath="Assets/Game/Resources/F9Apothecary.asset";
            if(File.Exists(texturePath)||File.Exists(bankPath)||File.Exists(definitionPath))throw new IOException("Preserve existing apothecary assets; inspect instead of duplicating.");
            var data=JsonUtility.FromJson<CellsInput>(File.ReadAllText(metadata));if(data?.cells==null||data.cells.Length!=16)throw new InvalidDataException("Two rows/eight actual views required.");
            using(var hash=System.Security.Cryptography.SHA256.Create())using(var stream=File.OpenRead(source))if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=data.sha256)throw new InvalidDataException("Candidate differs from inspected metadata.");
            File.Copy(source,texturePath);AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=4096;importer.isReadable=true;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(texture.width!=data.width||texture.height!=data.height)throw new InvalidDataException("Sprite source was rescaled.");var pixels=texture.GetPixels32();if(pixels[0].a!=0)throw new InvalidDataException("Real alpha required.");
            float ppu=Mathf.RoundToInt((data.cells[0].height-data.cells[0].margins[2]-data.cells[0].margins[3])/1.75f);
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="phase9/npc/apothecary-cells-v001";AssetDatabase.CreateAsset(bank,bankPath);var actual=new Sprite[16];var receipt=new ApothecaryImportReceipt{width=texture.width,height=texture.height,ppu=ppu,uniqueSprites=16,referenceSlots=64,sprites=new List<ApothecarySpriteRegistration>(),scope="16 actual sprites:8 idle and8 speaking poses, not64 unique frames. Existing bank's64 slots reuse these references. Foot pivots measured from lowest opaque pixels; no source pixel editing. Higher source density candidate: game-scale review/human art approval still required."};
            for(int i=0;i<16;i++)
            {
                var cell=data.cells[i];int bottom=int.MaxValue;for(int y=cell.y;y<cell.y+cell.height;y++)for(int x=cell.x;x<cell.x+cell.width;x++)if(pixels[y*texture.width+x].a>=128)bottom=Mathf.Min(bottom,y);
                if(bottom==int.MaxValue||cell.margins[0]<3||cell.margins[1]<3||cell.margins[2]<3||cell.margins[3]<3)throw new InvalidDataException("Empty or clipped NPC pose.");
                int left=int.MaxValue,right=-1;for(int y=bottom;y<=Mathf.Min(bottom+4,cell.y+cell.height-1);y++)for(int x=cell.x;x<cell.x+cell.width;x++)if(pixels[y*texture.width+x].a>=128){left=Mathf.Min(left,x);right=Mathf.Max(right,x);}
                int centre=Mathf.RoundToInt((left+right)*.5f);var pivot=new Vector2((centre-cell.x)/(float)cell.width,(bottom-cell.y)/(float)cell.height);
                var sprite=Sprite.Create(texture,new Rect(cell.x,cell.y,cell.width,cell.height),pivot,ppu,0,SpriteMeshType.FullRect);sprite.name="Apothecary_pose"+cell.pose+"_dir"+cell.direction;AssetDatabase.AddObjectToAsset(sprite,bank);actual[i]=sprite;
                receipt.sprites.Add(new ApothecarySpriteRegistration{pose=cell.pose,direction=cell.direction,ppu=ppu,pivotX=pivot.x,pivotY=pivot.y,opaqueBottom=bottom,footCentre=centre});
            }
            for(int pose=0;pose<8;pose++)for(int dir=0;dir<8;dir++)bank.Frames[pose*8+dir]=actual[(pose>=4&&(pose&1)==1?8:0)+dir];EditorUtility.SetDirty(bank);
            var definition=ScriptableObject.CreateInstance<VeldrathApothecaryDefinition>();definition.Art=bank;definition.Validate();AssetDatabase.CreateAsset(definition,definitionPath);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/ApothecaryImport.json",JsonUtility.ToJson(receipt,true));return 16;
        }
    }
}
