using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class CanonicalGeometryLifetime:MonoBehaviour
    {
        readonly List<Mesh> owned=new List<Mesh>();
        public void Track(Mesh mesh)=>owned.Add(mesh);
        void OnDestroy(){foreach(var mesh in owned)if(mesh!=null)Destroy(mesh);owned.Clear();}
    }
}
