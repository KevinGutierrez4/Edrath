using System;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Phase6;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class VeldrathExteriorContent:ScriptableObject
    {
        [Serializable]public sealed class Zone
        {public string Id,Label;public Vector3 Centre;public int SuggestedLevel,CompletionExperience;public EnemySpawn[] Enemies;}
        [Serializable]public sealed class Resource
        {public string Id,Label;public Vector3 Position;public ResourceSourceKind Kind;public ItemStack[] Grants;public int Experience;}
        public EnemyDefinition[] Profiles=Array.Empty<EnemyDefinition>();
        public Zone[] Zones=Array.Empty<Zone>();
        public Resource[] Resources=Array.Empty<Resource>();
        public void Validate()
        {
            if(Profiles.Length!=6||Zones.Length!=8)throw new ArgumentException("Six canonical families and eight persistent exterior zones required.");
            foreach(var p in Profiles)p.Validate();var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var z in Zones)
            {
                if(z==null||!ids.Add(z.Id)||z.SuggestedLevel<1||z.SuggestedLevel>10||z.CompletionExperience<0||z.Enemies==null||z.Enemies.Length<1||z.Enemies.Length>4)throw new ArgumentException("Invalid exterior zone.");
                foreach(var spawn in z.Enemies)EnemySpawnResolver.Resolve(Profiles,spawn);
            }
            foreach(var r in Resources)if(r==null||!ids.Add(r.Id)||r.Kind!=ResourceSourceKind.Plant&&r.Kind!=ResourceSourceKind.Mineral||r.Experience<0)throw new ArgumentException("Invalid regional resource.");
        }
    }
}
