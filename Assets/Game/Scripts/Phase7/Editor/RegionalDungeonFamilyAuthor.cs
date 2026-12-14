using System;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVeldrathAuthor
    {
        static void IntegrateDungeonFamilies()
        {
            var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");catalogue.Validate();
            var definitions=Enumerable.Range(0,3).Select(VeldrathDungeonDefinition.Load).ToArray();
            foreach(var d in definitions)
            {
                d.Validate();if(d.Encounters.SelectMany(w=>w.Enemies).Any(s=>!string.IsNullOrEmpty(s.DefinitionId)))
                    throw new InvalidDataException("Species already integrated; preserve and inspect before repeating.");
            }
            EnemySpawn Spawn(string id,Vector3 point,float yaw=180)
            {var p=catalogue.Find("veldrath:"+id);return new EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=point,Yaw=yaw};}
            void Replace(VeldrathDungeonDefinition d,int wave,int index,string id)
            {var s=d.Encounters[wave].Enemies[index];d.Encounters[wave].Enemies[index]=Spawn(id,s.Position,s.Yaw);}
            // Preserve room layout, thresholds, guardians, fact/reward indices and legacy F7.
            Replace(definitions[0],0,1,"acechador-raices");Replace(definitions[0],1,1,"espora-saltarina");
            Replace(definitions[1],0,0,"acechador-raices");Replace(definitions[1],0,1,"espora-saltarina");
            var supportPoint=definitions[1].Encounters[1].Enemies[0].Position;
            definitions[1].Encounters[1].Enemies=new[]{Spawn("druida-marchito",supportPoint+Vector3.right*3),Spawn("lobo-corrupto",supportPoint+Vector3.back*2)};
            Replace(definitions[2],0,1,"espora-saltarina");Replace(definitions[2],1,0,"bestia-savia");
            foreach(var d in definitions)
            {
                var guardian=d.Profiles.Single(p=>p.Role==EnemyRole.Boss);
                d.Profiles=catalogue.Profiles.Concat(new[]{guardian}).ToArray();
                foreach(var wave in d.Encounters)foreach(var spawn in wave.Enemies)
                    if(string.IsNullOrEmpty(spawn.DefinitionId))spawn.DefinitionId=EnemySpawnResolver.Resolve(d.Profiles,spawn).Id;
                d.Validate();EditorUtility.SetDirty(d);
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText(Evidence+"/DungeonFamilyIntegration.json",JsonUtility.ToJson(new DungeonFamilyReceipt{passed=true,
                scope="Only F9 ordinary encounters updated. Original F7 exterior/Sanctuary and all3 guardians unchanged. Explicit species IDs; provisional P0, integration journeys pending."},true));
        }
        [Serializable]sealed class DungeonFamilyReceipt{public bool passed;public string scope;}
    }
}
