using System;
using UnityEngine;

namespace Edrath.Enemies
{
    // Optional species identity extends authored encounters without reclassifying their AI roles.
    public static class EnemySpawnResolver
    {
        public static int FindOriginIndex(EnemySpawn[] spawns,EnemyDefinition profile,Vector3 home)
        {
            if(spawns==null||profile==null)return -1;
            return Array.FindIndex(spawns,s=>s!=null&&s.Role==profile.Role&&
                (string.IsNullOrEmpty(s.DefinitionId)||s.DefinitionId==profile.Id)&&
                Vector3.ProjectOnPlane(s.Position-home,Vector3.up).sqrMagnitude<.5f);
        }
        public static EnemyDefinition Resolve(EnemyDefinition[] profiles,EnemySpawn spawn)
        {
            if(profiles==null||spawn==null)throw new ArgumentException("Enemy profiles and spawn are required.");
            if(string.IsNullOrEmpty(spawn.DefinitionId))
            {
                var legacy=Array.Find(profiles,p=>p!=null&&p.Role==spawn.Role);
                if(legacy==null)throw new ArgumentException("Unconfigured legacy enemy role: "+spawn.Role);return legacy;
            }
            EnemyDefinition found=null;
            foreach(var profile in profiles)if(profile!=null&&profile.Id==spawn.DefinitionId)
            {if(found!=null)throw new ArgumentException("Ambiguous enemy identity: "+spawn.DefinitionId);found=profile;}
            if(found==null||found.Role!=spawn.Role)throw new ArgumentException("Unconfigured or mismatched enemy identity: "+spawn.DefinitionId);
            return found;
        }
    }
}
