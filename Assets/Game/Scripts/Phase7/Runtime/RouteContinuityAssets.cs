using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class RouteContinuityAssets:ScriptableObject
    {
        [Serializable]public sealed class Layer{public string Name;public Mesh Mesh;public Material Material;public bool Ground;}
        public Layer[] Layers;
        public void Validate(){if(Layers==null||Layers.Length!=4)throw new InvalidOperationException("Four existing continuity layers required.");foreach(var l in Layers)if(l==null||l.Mesh==null||l.Material==null||!l.Material.enableInstancing)throw new InvalidOperationException("Instanced existing mesh/material required.");}
    }
}
