using System;
using Edrath.Phase6;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored geometry and service locations; existing inventory remains the only transaction owner.
    public sealed class VeldrathSettlementContent:ScriptableObject
    {
        [Serializable]public sealed class Building {public string Id;public int Settlement;public Vector3 Position;public float Yaw;public Vector2 Size;}
        [Serializable]public sealed class Service {public string Id,Label;public ResourceSourceKind Kind;public Vector3 Position;public GameObject Visual;}
        public Building[] Buildings=Array.Empty<Building>();
        public Service[] Services=Array.Empty<Service>();
        public float FirstBoundaryRadius=54,SecondBoundaryRadius=54;
        public float BoundaryRadius(int settlement)=>settlement==0?FirstBoundaryRadius:SecondBoundaryRadius;
        public void Validate()
        {
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var b in Buildings)if(b==null||!ids.Add(b.Id)||b.Size.x<4||b.Size.y<4||b.Settlement<0||b.Settlement>1)throw new ArgumentException("Invalid regional building.");
            foreach(var s in Services)if(s==null||!ids.Add(s.Id)||s.Visual==null||s.Kind<ResourceSourceKind.Merchant)throw new ArgumentException("Invalid settlement service.");
        }
    }
}
