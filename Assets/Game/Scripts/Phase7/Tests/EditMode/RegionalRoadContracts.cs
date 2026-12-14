using System.Linq;
using Edrath.Core;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalRoadContracts
    {
        [Test]public void SixRoutesKeepApprovedDestinationsAndSafeMetricsWithoutEnteringLegacyTerrain()
        {
            var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");Assert.That(roads,Is.Not.Null);roads.Validate();var catalogue=AtlasCatalogue.Load();
            for(int i=0;i<roads.Routes.Length;i++)
            {
                var r=roads.Routes[i];var site=catalogue.Site(r.Destination);Assert.That(site,Is.Not.Null);Assert.That(r.Width,Is.GreaterThanOrEqualTo(4));Assert.That(r.MaximumMeasuredSlope,Is.LessThanOrEqualTo(25));
                var p=r.Points.Last();Assert.That(Vector2.Distance(AtlasCatalogue.ReferenceToUV(new Vector2(p.x,p.z)),site.uv),Is.LessThan(.00001f));
                foreach(var point in r.Points)Assert.That(VeldrathRegionalTerrainGrid.InLegacy(new Vector2(point.x,point.z)),Is.False,"New road cannot repaint the protected F7 footprint");
            }
            Assert.That(roads.Routes[0].AdjustedForPhysicalSlope,Is.True,"D1's rejected cartographic centre line needs its physical detour");
        }
        [Test]public void RenderOnlyRoadMeshesFollowActualGroundTrianglesAndDoNotDuplicateCollision()
        {
            var scene=SceneManager.GetSceneByPath(PhaseSevenScenes.Reference);bool opened=!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var roads=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Single(t=>t.name=="VeldrathRegionalRoads");
                Assert.That(roads.GetComponentsInChildren<Collider>(true).Length,Is.Zero,"Existing regional floor owns collision");var filters=roads.GetComponentsInChildren<MeshFilter>();Assert.That(filters.Length,Is.EqualTo(6));
                // The original grid remains an immutable recovery source. The scene owns
                // the active riverbank/bridge surface and therefore the road contact.
                var grid=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathGround>()).Single().RegionalSurface;int triangles=0,physicsSamples=0;Physics.SyncTransforms();
                foreach(var filter in filters)
                {
                    var mesh=filter.sharedMesh;Assert.That(mesh,Is.Not.Null);triangles+=mesh.triangles.Length/3;
                    var vertices=mesh.vertices;for(int i=0;i<vertices.Length;i++){var p=filter.transform.TransformPoint(vertices[i]);Assert.That(grid.TrySample(new Vector2(p.x,p.z),out float y),Is.True);Assert.That(p.y-y,Is.EqualTo(.025f).Within(.001f),"Road follows the active physical surface");if(i%31!=0)continue;var hits=Physics.RaycastAll(p+Vector3.up*.08f,Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.point.y<=p.y+.005f).OrderBy(h=>h.distance).ToArray();Assert.That(hits.Length,Is.GreaterThan(0),"Independent physical support below road");Assert.That(p.y-hits[0].point.y,Is.EqualTo(.025f).Within(.012f));physicsSamples++;}
                }
                Assert.That(triangles,Is.GreaterThan(0));Assert.That(triangles,Is.LessThan(40000),"One-metre collision-conforming riverbank subdivision stays bounded");Assert.That(physicsSamples,Is.GreaterThan(3000));
            }
            finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
