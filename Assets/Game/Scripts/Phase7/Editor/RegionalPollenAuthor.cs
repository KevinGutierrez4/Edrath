using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        [Serializable]sealed class CellsInput{public string sha256;public int width,height;public CandidateCell[] cells;}
        [Serializable]sealed class CandidateCell{public int pose,direction,x,y,width,height;public float pivotX,pivotY;public int[] margins;}
        static int ImportSepulturero()
        {
            const string source="ArtDirection/candidates/Phase9Veldrath/sepulturero-image-v002/source.png";
            const string metadata="ArtDirection/candidates/Phase9Veldrath/sepulturero-image-v002/cells.json";
            const string texturePath=Art+"/sepulturero.png",bankPath=Art+"/Sepulturero.asset";
            return ImportSeparatedCandidate(source,metadata,texturePath,bankPath,"Sepulturero","phase9/canonical/sepulturero-cells-v001",40);
        }
        static int ImportSeparatedCandidate(string source,string metadata,string texturePath,string bankPath,string label,string lineage,float pixelsPerUnit)
        {
            if(File.Exists(texturePath)||File.Exists(bankPath))throw new IOException(label+" candidate already imported; preserve and inspect.");
            if(!float.IsFinite(pixelsPerUnit)||pixelsPerUnit<=0)throw new ArgumentException("Positive sprite registration density required.");
            var data=JsonUtility.FromJson<CellsInput>(File.ReadAllText(metadata));
            if(data?.cells==null||data.cells.Length!=64)throw new InvalidDataException("Exactly64 isolated frame rectangles required.");
            using(var hasher=System.Security.Cryptography.SHA256.Create())using(var file=File.OpenRead(source))
                if(BitConverter.ToString(hasher.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=data.sha256)throw new InvalidDataException("Cell metadata source changed.");
            for(int i=0;i<64;i++)
            {
                var cell=data.cells[i];if(cell.pose!=i/8||cell.direction!=i%8||cell.width<20||cell.height<20||cell.x<0||cell.y<0||
                    cell.x+cell.width>data.width||cell.y+cell.height>data.height||cell.pivotX<0||cell.pivotX>1||cell.pivotY<0||cell.pivotY>1)
                    throw new InvalidDataException("Invalid frame metadata.");
            }
            File.Copy(source,texturePath);AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.isReadable=true;importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(texture.width!=data.width||texture.height!=data.height)throw new InvalidDataException("Imported dimensions changed.");
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId=lineage;AssetDatabase.CreateAsset(bank,bankPath);
            foreach(var cell in data.cells)
            {
                var sprite=Sprite.Create(texture,new Rect(cell.x,cell.y,cell.width,cell.height),new Vector2(cell.pivotX,cell.pivotY),pixelsPerUnit,0,SpriteMeshType.FullRect);
                sprite.name=label+"_pose"+cell.pose+"_dir"+cell.direction;AssetDatabase.AddObjectToAsset(sprite,bank);bank.Frames[cell.pose*8+cell.direction]=sprite;
            }
            EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();if(!bank.Complete)throw new InvalidDataException("Incomplete candidate bank.");return 64;
        }

        static void BuildBlackPollen(Receipt result)
        {
            if(File.Exists(PhaseSevenScenes.BlackPollen)||File.Exists("Assets/Game/Resources/F9Dungeon3.asset"))throw new IOException("Catacombs already exist; preserve and inspect.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            var art=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/Sepulturero.asset");if(art==null||!art.Complete)throw new InvalidDataException("Sepulturero bank required.");
            var content=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");content.Validate();
            var stone=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase7Canonical/SanctuaryStone.asset");
            var pollen=ScriptableObject.CreateInstance<PollenHazardProfile>();pollen.Validate();AssetDatabase.CreateAsset(pollen,Folder+"/PollenHazardP0.asset");
            var boss=ScriptableObject.CreateInstance<EnemyDefinition>();boss.Id="veldrath:sepulturero-micelar";boss.DisplayName="Sepulturero Micelar";boss.Role=EnemyRole.Boss;
            boss.PrototypeOnly=false;boss.CanonicalDesignReference="GDD v3 §8.1; D2 mycelial gravekeeper silhouette; art candidate and configurable P0";
            boss.DirectionalArt=art;boss.Views=Enumerable.Range(0,8).Select(i=>art.Frame(0,i)).ToArray();boss.Radius=.8f;boss.Height=2.6f;boss.ChaseSpeed=2.1f;boss.MaximumDefense=25;
            boss.SightRange=13;boss.KeepSightRange=16;boss.SightAngle=240;boss.KeepSightAngle=280;boss.LeashRadius=12;
            boss.Coins=55;boss.BasicMaterials=3;boss.EliteMaterials=1;boss.BossMaterials=1;
            boss.Attacks=new[]{Attack("Manos micelares",15,3.2f,125,1,.28f,1.1f),Attack(SepultureroSectorPattern.AttackLabel,0,5.5f,360,pollen.SectorWarningSeconds,.3f,1.8f)};
            var vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();vitals.MaximumHealth=300;vitals.DamageProtection=.05f;boss.Vitals=vitals;
            AssetDatabase.CreateAsset(vitals,Folder+"/SepultureroVitalsP0.asset");AssetDatabase.CreateAsset(boss,Folder+"/SepultureroP0.asset");boss.Validate();
            var definition=ScriptableObject.CreateInstance<VeldrathDungeonDefinition>();definition.Index=2;definition.DisplayName="Catacumbas del Polen Negro";
            definition.MechanismClue="Los conductos I y III extraen el polen. El II introduce aire limpio.\n\nE alterna extracción/entrada; calibra los tres. Las cámaras con borde ámbar exponen al polen; los refugios y pasos laterales son seguros. Al salir puede persistir brevemente el veneno. Despeja las criptas antes de manipular sus válvulas.";
            definition.Pollen=pollen;definition.Profiles=new[]{content.Wolf,content.BarkGuardian,boss};
            EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=new Vector3(x,0,z),Yaw=180};
            definition.Encounters=new[]{new ArenaWave{Label="Primera cripta",Enemies=new[]{Spawn(EnemyRole.Normal,-4,28),Spawn(EnemyRole.Normal,4,31)}},new ArenaWave{Label="Cámara central del vivero",Enemies=new[]{Spawn(EnemyRole.Elite,0,60)}},new ArenaWave{Label="Sepulturero Micelar",Enemies=new[]{Spawn(EnemyRole.Boss,0,124)}}};
            definition.EncounterTriggers=new[]{new Vector3(0,0,19),new Vector3(0,0,51),new Vector3(0,0,112)};
            definition.MechanismPositions=BlackPollenLayout.Valves;definition.RequiredMechanismForEncounter=new[]{0,0,3};
            definition.MuralPosition=new Vector3(-12,0,28);definition.SecretPosition=new Vector3(8,0,92);definition.GatePosition=new Vector3(0,0,104);definition.GateWidth=12;
            definition.SecretReward=new[]{new ItemStack("material.coins",70),new ItemStack("material.biome",3)};definition.Validate();
            BuildRegionalScene(result,definition,BlackPollenLayout.Cells(),PhaseSevenScenes.BlackPollen,"BlackPollen",BlackPollenLayout.ThresholdRest,content,stone);
        }
    }
}
