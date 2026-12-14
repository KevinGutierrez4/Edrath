using System.Linq;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Atlas.Tests
{
    public sealed class AtlasShoreTests
    {
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]
        public void ShoreRibbonFacesUpAndCliffFacesWaterInsteadOfBeingBackfaceCulled(int region)
        {
            var data=AtlasCatalogue.Load().regions[region];var root=new GameObject("AtlasShoreAudit");var material=new Material(Resources.Load<Shader>("AtlasCartography"));
            try{
                AtlasRelief.Build(data,region,root.transform,material,AtlasWorldRig.Layer);
                var coast=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==data.id+"_coast").sharedMesh;Assert.That(coast.normals.All(n=>n.y>.99f),Is.True,"Water-facing shore ribbon must face the map camera above the sea");
                var land=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name==data.id+"_relief").sharedMesh;var vertices=land.vertices;var normals=land.normals;var triangles=land.triangles;int outside=0,walls=0;
                foreach(var point in vertices){var uv=new Vector2((point.x-data.worldCentre.x)/AtlasRelief.Width+.5f,(point.z-data.worldCentre.y)/AtlasRelief.Depth+.5f);if(AtlasRelief.Inside(data,uv))continue;float nearest=float.PositiveInfinity;for(int edge=0;edge<data.coast.Length;edge++){var a=data.coast[edge];var direction=data.coast[(edge+1)%data.coast.Length]-a;float t=Mathf.Clamp01(Vector2.Dot(uv-a,direction)/direction.sqrMagnitude);nearest=Mathf.Min(nearest,Vector2.Distance(uv,a+direction*t));}Assert.That(nearest,Is.LessThan(.00002f),"Land must stay on or inside its exact coastal polygon, without grid overhang");}
                for(int i=0;i<triangles.Length;i+=3){var n=normals[triangles[i]];if(Mathf.Abs(n.y)>.001f){for(int e=0;e<3;e++){var d=vertices[triangles[i+e]]-vertices[triangles[i+(e+1)%3]];Assert.That(new Vector2(d.x,d.z).magnitude,Is.LessThanOrEqualTo(1.301f),"Surface must resolve relief closely enough to keep paths above ground");}continue;}walls++;var centre=(vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3+new Vector3(n.x,0,n.z)*.04f;var uv=new Vector2((centre.x-data.worldCentre.x)/AtlasRelief.Width+.5f,(centre.z-data.worldCentre.y)/AtlasRelief.Depth+.5f);if(!AtlasRelief.Inside(data,uv))outside++;}
                Assert.That(walls,Is.GreaterThan(100));Assert.That(outside/(float)walls,Is.GreaterThan(.98f),"Cliff normals must point toward the water side");
            }finally{foreach(var filter in root.GetComponentsInChildren<MeshFilter>())Object.DestroyImmediate(filter.sharedMesh);Object.DestroyImmediate(root);Object.DestroyImmediate(material);}
        }
    }
}
