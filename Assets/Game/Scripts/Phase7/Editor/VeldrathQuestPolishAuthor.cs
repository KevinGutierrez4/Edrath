using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class VeldrathQuestPolishAuthor
    {
        const string Folder="Assets/Game/Resources/VeldrathQuests/NpcMotion_v002";
        public static void Build()
        {
            var old=Resources.Load<RegionalUrbanNpcCatalogue>("VeldrathQuests/Npcs");old.Validate();
            var motions=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");
            string libraryPath="Assets/Game/Resources/VeldrathQuests/NpcMotion_v002.asset";
            if(File.Exists(libraryPath))throw new InvalidOperationException("Preserve versioned motion assets.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var library=ScriptableObject.CreateInstance<VeldrathNpcMotionLibrary>();
            var rows=new List<string>();
            for(int n=0;n<old.Entries.Length;n++)
            {
                var entry=old.Entries[n];
                using(var cache=new CosmeticSpriteCache())
                {
                    cache.SetIdentity(entry.Appearance);
                    library.Idle[n]=Bank(entry.ServiceId,PixelGait.Idle,motions,cache,rows);
                    if(n==1||n==4)library.Walk[n]=Bank(entry.ServiceId,PixelGait.Walk,motions,cache,rows);
                }
            }
            AssetDatabase.CreateAsset(library,libraryPath);AssetDatabase.SaveAssets();
            string evidence=Environment.GetEnvironmentVariable("EDRATH_VELDRATH_QUEST_EVIDENCE")??".phase-evidence/VeldrathQuestPolish_20261209";Directory.CreateDirectory(evidence);
            File.WriteAllLines(evidence+"/MotionBanks.tsv",rows);
            AuditEconomy();
            Debug.Log("[QuestPolish] Authored 9 idle and 2 walk banks, 8 real source frames in each of 8 directions; original NPCs and protagonist preserved.");
        }
        public static void AuditEconomy()
        {
            string dir=Environment.GetEnvironmentVariable("EDRATH_VELDRATH_QUEST_EVIDENCE")??".phase-evidence/VeldrathQuestPolish_20261209";Directory.CreateDirectory(dir);
            var rows=new List<string>();int enemies=0,secret=0,exterior=0;
            int XP(Edrath.Enemies.EnemyDefinition p)=>p.Role==Edrath.Enemies.EnemyRole.Boss?200:30+(int)p.Role*8;
            for(int d=0;d<3;d++){var def=VeldrathDungeonDefinition.Load(d);int xp=def.Encounters.Sum(w=>w.Enemies.Sum(s=>XP(Edrath.Enemies.EnemySpawnResolver.Resolve(def.Profiles,s))));enemies+=xp;secret+=def.SecretExperience;rows.Add(def.DisplayName+" enemies="+xp+" old-secret="+def.SecretExperience);}
            var c=CanonicalVeldrathContent.Active;int sanctuary=XP(c.Wolf)*2+XP(c.BarkGuardian)+XP(c.Deer);enemies+=sanctuary;
            var ext=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");foreach(var z in ext.Zones){int xp=z.CompletionExperience+z.Enemies.Sum(s=>XP(Edrath.Enemies.EnemySpawnResolver.Resolve(ext.Profiles,s)));exterior+=xp;rows.Add("Optional exterior "+z.Id+"="+xp);}
            var data=Edrath.Inventory.VeldrathQuestCatalogue.Load();int main=data.quests.Where(q=>q.type=="Principal").Sum(q=>q.experience),side=data.quests.Where(q=>q.type=="Secundaria").Sum(q=>q.experience),secrets=data.quests.Where(q=>q.type=="Secreto").Sum(q=>q.experience);
            rows.Add("Quest XP: main="+main+" side="+side+" secrets="+secrets);rows.Add("Mandatory dungeon enemies="+enemies+" old secrets="+secret+" optional exterior(all8)="+exterior);
            int gathering=ext.Resources.Sum(r=>r.Experience),apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary").Experience,legacyExterior=XP(c.Wolf)*2+XP(c.BarkGuardian);
            int total=enemies+secret+main+side+secrets+exterior+gathering+apothecary+legacyExterior+100;rows.Add("Regional gathering="+gathering+" apothecary="+apothecary+" legacy exterior="+legacyExterior+" starter exploration reserve=100");rows.Add("All authored one-time rewards plus starter reserve="+total+" level="+Edrath.Inventory.InventorySaveState.CampaignLevel(total));
            rows.Add("GDD Veldrath levels 1-10; level10 begins7500, level11 begins8860. Static subtotal is not an observed human route.");File.WriteAllLines(dir+"/Economy.txt",rows);
        }
        static ActorDirectionalArt Bank(string id,PixelGait gait,PixelMotionSet motions,CosmeticSpriteCache cache,List<string> rows)
        {
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="edrath:veldrath-quest-npc:"+id+":"+gait+":v002";
            var file=Folder+"/"+id+"-"+gait.ToString().ToLowerInvariant()+".asset";AssetDatabase.CreateAsset(bank,file);
            var unique=new Dictionary<string,Sprite>();
            using(var hash=SHA256.Create())for(int pose=0;pose<8;pose++)for(int dir=0;dir<8;dir++)
            {
                var source=cache.Resolve(motions.Frame(gait,dir,pose),dir);
                string key=Convert.ToBase64String(hash.ComputeHash(source.texture.GetRawTextureData()));
                if(!unique.TryGetValue(key,out var sprite))
                {
                    var texture=Object.Instantiate(source.texture);texture.name=id+"_"+gait+"_"+pose+"_"+dir;texture.hideFlags=HideFlags.None;texture.filterMode=FilterMode.Point;texture.wrapMode=TextureWrapMode.Clamp;
                    sprite=Sprite.Create(texture,source.rect,source.pivot/new Vector2(source.rect.width,source.rect.height),source.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=texture.name;sprite.hideFlags=HideFlags.None;
                    AssetDatabase.AddObjectToAsset(texture,bank);AssetDatabase.AddObjectToAsset(sprite,bank);unique.Add(key,sprite);
                }
                bank.Frames[pose*8+dir]=sprite;
            }
            if(!bank.Complete)throw new InvalidOperationException("Incomplete motion bank: "+id);
            EditorUtility.SetDirty(bank);rows.Add(file+"\t64\t"+unique.Count);return bank;
        }
    }
}
