using System;
using Edrath.Enemies;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class VeldrathEnemyCatalogue:ScriptableObject
    {
        public EnemyDefinition[] Profiles=Array.Empty<EnemyDefinition>();
        public EnemyDefinition Find(string id)=>Array.Find(Profiles,p=>p!=null&&p.Id==id);
        public void Validate()
        {
            string[] ids={"veldrath:lobo-corrupto","veldrath:guardian-corteza","veldrath:espora-saltarina","veldrath:acechador-raices","veldrath:druida-marchito","veldrath:bestia-savia"};
            if(Profiles==null||Profiles.Length!=ids.Length)throw new ArgumentException("Exactly the six GDD Veldrath families are required.");
            foreach(var id in ids)
            {
                var profile=Find(id);if(profile==null||Array.FindAll(Profiles,p=>p!=null&&p.Id==id).Length!=1)throw new ArgumentException("Missing/duplicate Veldrath species.");
                profile.Validate();if(profile.PrototypeOnly||string.IsNullOrWhiteSpace(profile.CanonicalDesignReference))throw new ArgumentException("Training names cannot replace a canonical family.");
            }
        }
    }
}
