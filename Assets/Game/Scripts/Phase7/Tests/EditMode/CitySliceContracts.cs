using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath.Tests
{
    public sealed class CitySliceContracts
    {
        [Test]public void TenResidentsRetainFourExistingEightViewIdleAndRealWalkBanks()
        {
            var data=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");Assert.That(data,Is.Not.Null);data.Validate();Assert.That(data.Residents.Length,Is.EqualTo(10));Assert.That(data.Residents.Count(r=>r.Conversing),Is.EqualTo(4));
            Assert.That(data.Residents.Select(r=>r.Idle).Distinct().Count(),Is.EqualTo(4));
            foreach(var r in data.Residents)
            {
                Assert.That(r.Idle.Complete&&r.Walk.Complete,Is.True);Assert.That(r.Walk.Frames.Distinct().Count(),Is.EqualTo(64));
                Assert.That(r.Walk.Frame(0,0).texture.GetPixels32().SequenceEqual(r.Walk.Frame(4,0).texture.GetPixels32()),Is.False,"Real movement art, not bobbing an idle sprite");
                foreach(var frame in r.Walk.Frames)Assert.That(frame.texture.filterMode,Is.EqualTo(FilterMode.Point));
            }
        }
        [Test]public void BothLanesAreCurvedAndWideEnoughForThePreservedMotor()
        {
            var data=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");Assert.That(data.Streets.Length,Is.EqualTo(2));
            foreach(var s in data.Streets)
            {Assert.That(s.Width,Is.GreaterThanOrEqualTo(2.6f));Assert.That(s.Points.Length,Is.GreaterThan(24));var a=s.Points[0];var b=s.Points.Last();var v=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;Assert.That(s.Points.Max(p=>Vector3.Cross(v,Vector3.ProjectOnPlane(p-a,Vector3.up)).magnitude),Is.GreaterThan(.5f));}
        }
        [Test]public void AllResidentStopsAndConnectionsUseTheActualCurrentNavigation()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var data=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");
            foreach(var r in data.Residents)for(int i=0;i<r.Route.Length;i++)
            {Assert.That(NavMesh.SamplePosition(r.Route[i],out var a,.35f,NavMesh.AllAreas),Is.True,r.Id);Assert.That(NavMesh.SamplePosition(r.Route[(i+1)%r.Route.Length],out var b,.35f,NavMesh.AllAreas),Is.True);var path=new NavMeshPath();Assert.That(NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,Is.True,r.Id);}
        }
        [Test]public void PlazaLightsAreBoundedRealtimeAndPavingFacesUp()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var root=GameObject.Find("F9CityQualitySlice");Assert.That(root,Is.Not.Null);Assert.That(root.transform.IsChildOf(Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>().transform),Is.True);
            var lights=root.GetComponentsInChildren<Light>();Assert.That(lights.Length,Is.EqualTo(3));foreach(var l in lights){Assert.That(l.lightmapBakeType,Is.EqualTo(LightmapBakeType.Realtime));Assert.That(l.shadows,Is.EqualTo(LightShadows.None));Assert.That(l.range,Is.LessThanOrEqualTo(9));}
            var filter=root.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="PlazaIrregularStone");Assert.That(filter.sharedMesh.normals.Count(n=>n.y>.8f),Is.GreaterThan(filter.sharedMesh.vertexCount*.8f));
        }
        [Test]public void ThreeFocusedServiceArtsStayDistinctAndKeepAllSixPersistentIds()
        {
            var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");Assert.That(data.Services.Length,Is.EqualTo(6));Assert.That(data.Services.Select(s=>s.Id).Distinct().Count(),Is.EqualTo(6));var focused=data.Services.Where(s=>s.Id.StartsWith("campaign:f9:town0:")).ToArray();Assert.That(focused.Select(s=>s.Visual).Distinct().Count(),Is.EqualTo(3));
            foreach(var service in focused){Assert.That(service.Visual.GetComponentInChildren<Collider>(),Is.Not.Null);Assert.That(AssetDatabase.GetAssetPath(service.Visual),Does.StartWith(CitySliceFolder));}
            Assert.That(data.Buildings.Length,Is.EqualTo(52),"User-authorized larger first settlement; original40 compounds retained");
        }
        const string CitySliceFolder="Assets/Game/Data/Phase9Veldrath/SettlementPolish_20261209/";
    }
}
