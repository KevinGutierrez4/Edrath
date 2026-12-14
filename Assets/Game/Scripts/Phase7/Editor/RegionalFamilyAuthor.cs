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
        static readonly string[] FamilyNames={"Espora","Acechador","Druida","Bestia"};
        static readonly float[] FamilyHeights={1.1f,1.25f,1.9f,1.7f};
        [Serializable]sealed class FamilyRegistration{public string family;public int pixelsPerUnit,referenceOpaqueHeight;public float targetHeight;}
        [Serializable]sealed class FamilyArtReceipt{public string scope;public FamilyRegistration[] registrations;}
        static int ImportFamilyBanks()
        {
            var result=new FamilyArtReceipt{scope="D2 prototype banks; registration derived from idle-front opaque height, same PPU across all64 cells in each bank. Not human animation approval.",registrations=new FamilyRegistration[4]};
            int total=0;
            for(int i=0;i<FamilyNames.Length;i++)
            {
                string name=FamilyNames[i],slug=name.ToLowerInvariant(),directory="ArtDirection/candidates/Phase9Veldrath/"+slug+"-image-v001";
                var data=JsonUtility.FromJson<CellsInput>(File.ReadAllText(directory+"/cells.json"));var frame=data.cells[0];
                int height=frame.height-frame.margins[2]-frame.margins[3],ppu=Mathf.RoundToInt(height/FamilyHeights[i]);
                string bankPath=Art+"/"+name+".asset",texturePath=Art+"/"+slug+".png",lineage="phase9/families/"+slug+"-cells-v001";
                var existing=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(bankPath);
                if(existing!=null)
                {
                    if(!existing.Complete||existing.SourceId!=lineage||Mathf.Abs(existing.Frames[0].pixelsPerUnit-ppu)>.001f)throw new InvalidDataException("Existing candidate differs; preserve and inspect.");
                    using(var hasher=System.Security.Cryptography.SHA256.Create())using(var file=File.OpenRead(texturePath))
                        if(BitConverter.ToString(hasher.ComputeHash(file)).Replace("-","").ToLowerInvariant()!=data.sha256)throw new InvalidDataException("Existing candidate source differs.");
                    total+=64;
                }
                else total+=ImportSeparatedCandidate(directory+"/source.png",directory+"/cells.json",texturePath,bankPath,name,lineage,ppu);
                result.registrations[i]=new FamilyRegistration{family=name,pixelsPerUnit=ppu,referenceOpaqueHeight=height,targetHeight=FamilyHeights[i]};
            }
            File.WriteAllText(Evidence+"/FamilyArtRegistration.json",JsonUtility.ToJson(result,true));return total;
        }
        static void BuildFamilyProfiles()
        {
            const string profilesFolder=Folder+"/FamilyProfiles",cataloguePath="Assets/Game/Resources/F9EnemyFamilies.asset";
            if(File.Exists(cataloguePath)||Directory.Exists(profilesFolder))throw new IOException("Family profiles exist; preserve and inspect.");
            foreach(var name in FamilyNames){var bank=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/"+name+".asset");if(bank==null||!bank.Complete)throw new InvalidDataException("Import all four approved silhouette candidates first.");}
            Directory.CreateDirectory(profilesFolder);AssetDatabase.Refresh();
            EnemyDefinition Create(string file,string id,string label,EnemyRole role,float health,float height,float radius,float speed,int coins)
            {
                var p=ScriptableObject.CreateInstance<EnemyDefinition>();p.Id="veldrath:"+id;p.DisplayName=label;p.Role=role;p.PrototypeOnly=false;
                p.CanonicalDesignReference="GDD v3 §8.1; D2 silhouette base; existing F4 AI archetype, configurable provisional P0; no final art/balance approval";
                p.DirectionalArt=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/"+file+".asset");p.Views=Enumerable.Range(0,8).Select(n=>p.DirectionalArt.Frame(0,n)).ToArray();
                p.Height=height;p.Radius=radius;p.ChaseSpeed=speed;p.SightRange=9;p.KeepSightRange=12;p.SightAngle=150;p.KeepSightAngle=210;p.LeashRadius=15;
                p.Coins=coins;p.BasicMaterials=1;
                var v=ScriptableObject.CreateInstance<CharacterGameplayProfile>();v.MaximumHealth=health;v.DamageProtection=.05f;p.Vitals=v;
                AssetDatabase.CreateAsset(v,profilesFolder+"/"+file+"VitalsP0.asset");AssetDatabase.CreateAsset(p,profilesFolder+"/"+file+"P0.asset");return p;
            }
            var spore=Create("Espora","espora-saltarina","Espora Saltarina",EnemyRole.Afflicter,30,FamilyHeights[0],.4f,2.3f,6);
            spore.PreferredDistance=2.8f;spore.Attacks=new[]{new EnemyAttackDefinition{Label="Pulso de esporas",Delivery=EnemyDelivery.Radial,Damage=3,Range=4,Windup=1.1f,ActiveSeconds=.2f,Recovery=1,Cooldown=1.2f,ProjectileCount=5,ProjectileSpeed=5,ProjectileRadius=.13f,ProjectileRange=5,RadialOriginHeight=.65f,Kind=DamageKind.Magic|DamageKind.Projectile,Affliction=EnemyAffliction.Poison,StatusDuration=2.5f,StatusDamage=1.5f}};
            var stalker=Create("Acechador","acechador-raices","Acechador de Raíces",EnemyRole.Normal,45,FamilyHeights[1],.45f,3.2f,8);
            stalker.ReactionSeconds=.18f;stalker.Attacks=new[]{Attack("Garras de raíces",11,2.2f,85,.65f,.2f,.85f)};
            var druid=Create("Druida","druida-marchito","Druida Marchito",EnemyRole.Support,60,FamilyHeights[2],.35f,2.4f,12);
            druid.PreferredDistance=7;druid.Attacks=new[]{new EnemyAttackDefinition{Label="Restauración marchita",Delivery=EnemyDelivery.HealAllies,Damage=8,Range=8,Windup=1.2f,ActiveSeconds=.2f,Recovery=1.1f,Cooldown=4,Kind=DamageKind.Magic},new EnemyAttackDefinition{Label="Descarga de ramas",Delivery=EnemyDelivery.Projectile,Damage=8,Range=12,Windup=1,ActiveSeconds=.2f,Recovery=1.1f,Cooldown=1,ProjectileSpeed=7,ProjectileRadius=.15f,ProjectileRange=13,Kind=DamageKind.Magic|DamageKind.Projectile}};
            var beast=Create("Bestia","bestia-savia","Bestia de Savia",EnemyRole.Armored,150,FamilyHeights[3],.65f,2,18);
            beast.MaximumDefense=35;beast.BasicMaterials=2;beast.EliteMaterials=1;beast.Attacks=new[]{new EnemyAttackDefinition{Label="Zarpazo de savia",Damage=16,DefenseDamage=12,Range=3,ArcDegrees=120,Windup=1.2f,ActiveSeconds=.3f,Recovery=1.3f,Cooldown=.8f,Kind=DamageKind.Physical|DamageKind.Rupture}};
            var old=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");old.Validate();var catalogue=ScriptableObject.CreateInstance<VeldrathEnemyCatalogue>();
            catalogue.Profiles=new[]{old.Wolf,old.BarkGuardian,spore,stalker,druid,beast};
            foreach(var p in new[]{spore,stalker,druid,beast}){p.Validate();EditorUtility.SetDirty(p);}catalogue.Validate();AssetDatabase.CreateAsset(catalogue,cataloguePath);AssetDatabase.SaveAssets();
        }
    }
}
