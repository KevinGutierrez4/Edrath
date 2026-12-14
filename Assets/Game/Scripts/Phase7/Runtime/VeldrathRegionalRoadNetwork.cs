using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class VeldrathRegionalRoadNetwork:ScriptableObject
    {
        [Serializable]public sealed class Route
        {public string Id,Destination;public float Width=6,Length,MaximumMeasuredSlope;public Vector3[] Points;public bool AdjustedForPhysicalSlope;}
        public Route[] Routes;
        public void Validate()
        {
            if(Routes==null||Routes.Length!=6)throw new ArgumentException("Six connected regional routes required.");
            var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var r in Routes)
            {
                if(r==null||!ids.Add(r.Id)||string.IsNullOrEmpty(r.Id)||r.Width<4||r.Points==null||r.Points.Length<2||!float.IsFinite(r.MaximumMeasuredSlope)||r.MaximumMeasuredSlope>25.01f)throw new ArgumentException("Invalid route metrics.");
                foreach(var p in r.Points)if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z))throw new ArgumentException("Non-finite road point.");
            }
        }
    }
}
