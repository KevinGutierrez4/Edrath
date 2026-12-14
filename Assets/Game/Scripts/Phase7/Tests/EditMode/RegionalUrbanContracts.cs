using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalUrbanContracts
    {
        [OneTimeSetUp]public void Scene()=>EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);
        [Test]public void CitiesUseActualStoreHousesAndSupportedLocalMaterials()
        {
            var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");data.Validate();
            Assert.That(data.Buildings.Count(b=>b.Settlement==0),Is.EqualTo(32),"Larger first settlement, retaining its original20 houses");
            Assert.That(data.Buildings.Count(b=>b.Settlement==1),Is.EqualTo(20),"Smaller second settlement retains its20 houses");
            Assert.That(data.FirstBoundaryRadius,Is.EqualTo(68));Assert.That(data.SecondBoundaryRadius,Is.EqualTo(54));
            foreach(var spec in data.Buildings)
            {
                var go=GameObject.Find(spec.Id);Assert.That(go,Is.Not.Null,spec.Id);Assert.That(go.transform.IsChildOf(Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().transform),Is.True,"Existing navigation collects child colliders");Assert.That(go.GetComponentInChildren<LODGroup>(),Is.Not.Null);
                Assert.That(go.GetComponentsInChildren<MeshFilter>().Any(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Assets/EmaceArt/")),Is.True,"Actual Store geometry");
                Assert.That(go.GetComponentsInChildren<Collider>().Any(c=>c.enabled),Is.True);
                foreach(var renderer in go.GetComponentsInChildren<MeshRenderer>())foreach(var material in renderer.sharedMaterials)
                {Assert.That(material,Is.Not.Null);Assert.That(material.shader.isSupported&&!ShaderUtil.ShaderHasError(material.shader),Is.True);var path=AssetDatabase.GetAssetPath(material);Assert.That(path.StartsWith("Assets/Game/Data/Phase9Veldrath/UrbanRevision_")||path.StartsWith("Assets/Game/Data/Phase9Veldrath/SettlementPolish_20261209/")||path=="Assets/Game/Data/Phase9Veldrath/Settlements_v001/ColdStone.mat",Is.True,"Existing local house palette or authored contour foundation");}
            }
            Assert.That(GameObject.Find("VeldrathStoreCities"),Is.Not.Null);
        }
        [Test]public void RegionalRoadsRemainConnectedAcrossCityWalls()
        {
            var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var centres=new[]{new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};
            foreach(var route in roads.Routes)
            {
                for(int i=1;i<route.Points.Length;i++)
                {
                    var a=route.Points[i-1];var b=route.Points[i];if(!centres.Any(c=>Vector2.Distance(c,new Vector2(a.x,a.z))<80||Vector2.Distance(c,new Vector2(b.x,b.z))<80))continue;
                    Assert.That(NavMesh.SamplePosition(a,out var start,1,NavMesh.AllAreas),Is.True,route.Id+" start");Assert.That(NavMesh.SamplePosition(b,out var end,1,NavMesh.AllAreas),Is.True,route.Id+" end");
                    var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,route.Id+" through city");
                }
            }
        }
        [Test]public void SixExistingServiceApproachesAndApothecaryStayReachable()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");Assert.That(data.Services.Length,Is.EqualTo(6));
            foreach(var service in data.Services)
            {
                int town=service.Id.Contains("town0")?0:1;var centre=ground.At(town==0?new Vector2(249.6f,21.6f):new Vector2(297.6f,357.6f));var customer=service.Position+Vector3.back*1.6f;
                Assert.That(NavMesh.SamplePosition(centre,out var a,1,NavMesh.AllAreas),Is.True);Assert.That(NavMesh.SamplePosition(customer,out var b,.7f,NavMesh.AllAreas),Is.True,service.Id);
                var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,service.Id);
            }
            var apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");Assert.That(apothecary.Art.Complete,Is.True);
        }
        [Test]public void GroundCoverUsesTheDownloadedTextureAndBatchesInsteadOfPerBladeObjects()
        {
            var go=GameObject.Find("StoreGroundCoverInstances");var grass=go.GetComponent<VeldrathGrassBatch>();Assert.That(go.GetComponentsInChildren<Transform>().Length,Is.EqualTo(1));Assert.That(go.GetComponents<Collider>().Length,Is.Zero);
            Assert.That(grass.TotalInstances,Is.GreaterThan(60000));Assert.That(grass.RenderDistance,Is.EqualTo(42));
            foreach(var batch in grass.Batches)
            {Assert.That(batch.Matrices.Length,Is.InRange(1,400));Assert.That(AssetDatabase.GetAssetPath(batch.Material.GetTexture("_MainTex")),Does.StartWith("Assets/ALP_Assets/GrassFlowersFREE/"));Assert.That(batch.Material.enableInstancing,Is.True);foreach(var m in batch.Matrices)Assert.That(batch.Bounds.Contains((Vector3)m.GetColumn(3)),Is.True);}
            var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");Assert.That(forest.Placements.Count(p=>p.Solid),Is.EqualTo(3500));Assert.That(forest.Placements.Count(p=>!p.Solid),Is.EqualTo(11821));
        }
        [Test]public void FourRiverArmsRetainTheirExistingNaturalWaterShader()
        {
            var water=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name.StartsWith("River_")).ToArray();Assert.That(water.Length,Is.EqualTo(4));
            foreach(var r in water){Assert.That(r.sharedMaterial.shader.name,Is.EqualTo("Edrath/NaturalRiverFlow"));Assert.That(r.sharedMaterial.shader.isSupported&&!ShaderUtil.ShaderHasError(r.sharedMaterial.shader),Is.True);if(r.sharedMaterial.HasProperty("Boolean_d3c978b0d14a4f66be175a9b89855be0"))Assert.That(r.sharedMaterial.GetFloat("Boolean_d3c978b0d14a4f66be175a9b89855be0"),Is.Zero);}
        }
    }
}
