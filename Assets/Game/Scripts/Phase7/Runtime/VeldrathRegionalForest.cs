using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Placement data only. Existing batched foliage renders it; the motor owns all movement.
    public sealed class VeldrathRegionalForest:ScriptableObject
    {
        [Serializable]public sealed class Placement
        {public string Family;public Vector3 Position;public bool Solid;}
        public int Seed=94201;
        public Placement[] Placements;
        public void Validate()
        {
            if(Placements==null||Placements.Length<1000||Placements.Length>15500)throw new ArgumentException("Regional forest placement budget.");
            int trees=0;
            foreach(var p in Placements)
            {
                if(p==null||string.IsNullOrEmpty(p.Family)||!float.IsFinite(p.Position.x)||!float.IsFinite(p.Position.y)||!float.IsFinite(p.Position.z)||VeldrathRegionalTerrainGrid.InLegacy(new Vector2(p.Position.x,p.Position.z)))throw new ArgumentException("Invalid forest placement or protected footprint.");
                if(p.Solid)trees++;
            }
            if(trees<500||trees>3500||Placements.Length-trees>12000)throw new ArgumentException("Tree/undergrowth budget.");
        }
    }
}
