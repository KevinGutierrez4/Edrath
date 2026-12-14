using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Enemies;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        static int ImportDruidDeath()
        {
            const string directory="ArtDirection/candidates/Phase9Veldrath/druida-death-v002";
            const string texturePath=Art+"/druida-death-v002.png",bankPath=Art+"/Druida_v002.asset";
            if(File.Exists(texturePath)||File.Exists(bankPath))throw new IOException("Preserve existing death correction; inspect instead.");
            var original=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/Druida.asset");
            var profile=AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Folder+"/FamilyProfiles/DruidaP0.asset");
            if(original==null||!original.Complete||profile==null||profile.DirectionalArt!=original)throw new InvalidDataException("Original candidate references required.");
            var metadata=JsonUtility.FromJson<CellsInput>(File.ReadAllText(directory+"/cells.json"));
            if(metadata?.cells==null||metadata.cells.Length!=64)throw new InvalidDataException("Separated8x8 source required.");
            using(var hasher=System.Security.Cryptography.SHA256.Create())using(var file=File.OpenRead(directory+"/source.png"))
                if(BitConverter.ToString(hasher.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=metadata.sha256)throw new InvalidDataException("Source changed after metadata.");
            File.Copy(directory+"/source.png",texturePath);AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.isReadable=true;importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(texture.width!=metadata.width||texture.height!=metadata.height)throw new InvalidDataException("Imported dimensions changed.");
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="phase9/families/druida-death-cells-v002";AssetDatabase.CreateAsset(bank,bankPath);
            for(int i=0;i<56;i++)bank.Frames[i]=original.Frames[i];
            for(int direction=0;direction<8;direction++)
            {
                var cell=metadata.cells[56+direction];if(cell.pose!=7||cell.direction!=direction||cell.margins.Min()<3)throw new InvalidDataException("Unsafe death rectangle.");
                var sprite=Sprite.Create(texture,new Rect(cell.x,cell.y,cell.width,cell.height),new Vector2(cell.pivotX,cell.pivotY),original.Frames[0].pixelsPerUnit,0,SpriteMeshType.FullRect);
                sprite.name="Druida_v002_pose7_dir"+direction;AssetDatabase.AddObjectToAsset(sprite,bank);bank.Frames[56+direction]=sprite;
            }
            EditorUtility.SetDirty(bank);if(!bank.Complete)throw new InvalidDataException("Incomplete bank.");
            profile.DirectionalArt=bank;EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
            if(!Enumerable.Range(0,56).All(i=>bank.Frames[i]==original.Frames[i]))throw new InvalidDataException("Non-death references changed.");
            File.WriteAllText(Evidence+"/DruidDeathImport.json",JsonUtility.ToJson(new DruidDeathReceipt{passed=true,keptOriginalSpriteReferences=56,newDeathSprites=8,
                scope="Only death row imported. Original bank/PNG and profile mechanics unchanged;56 exact existing Sprite references. Candidate, no human approval."},true));return 8;
        }
        [Serializable]sealed class DruidDeathReceipt{public bool passed;public int keptOriginalSpriteReferences,newDeathSprites;public string scope;}
    }
}
