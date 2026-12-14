using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Tests
{
    public sealed class WorldScaleTests
    {
        WorldScaleRevision revision;VeldrathGround ground;StudioEnvironmentIntegration state;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);revision=Object.FindAnyObjectByType<WorldScaleRevision>();ground=Object.FindAnyObjectByType<VeldrathGround>();state=Object.FindAnyObjectByType<StudioEnvironmentIntegration>();}
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void NarrowCrossingRetainsBothBanksAndOriginalFloorCentres(int index)
        {
            var original=AssetDatabase.LoadAssetAtPath<VeldrathRiverNetwork>("Assets/Game/Data/Phase9Veldrath/VisualCorrections_v001/BridgeContact_v002/RiverNetwork.asset").Bridges[index];var current=ground.RegionalSurface.RiverTerrain.Bridges[index];var record=revision.Crossings[index];
            Assert.That(record.visibleLength,Is.LessThan(record.previousLength*.75f));Assert.That(current.Left.Length,Is.EqualTo(original.Left.Length));
            for(int i=0;i<current.Left.Length;i++){Assert.That(Vector3.Distance((current.Left[i]+current.Right[i])*.5f,(original.Left[i]+original.Right[i])*.5f),Is.LessThan(.0002f));if(i>=record.firstSection&&i<=record.lastSection)Assert.That(Vector3.Distance(current.Left[i],current.Right[i]),Is.EqualTo(3.2f).Within(.02f));}
            Assert.That(Vector3.Distance(current.Left[0],original.Left[0]),Is.LessThan(.0002f));Assert.That(Vector3.Distance(current.Right.Last(),original.Right.Last()),Is.LessThan(.0002f));
            Assert.That(state.Bridges[index].Presentation.gameObject.activeInHierarchy,Is.True);Assert.That(state.Placements.Single(p=>p.Role=="Bridge"&&p.Root.name==state.Bridges[index].Presentation.transform.parent.name).Triangles,Is.LessThanOrEqualTo(30000));
        }
        [Test]public void OnlyLowHousesIncreaseAndHorizontalMetricsArePreserved()
        {
            Assert.That(revision.Houses.Length,Is.GreaterThan(40));foreach(var h in revision.Houses){Assert.That(h.afterHeight,Is.GreaterThanOrEqualTo(5.79f));Assert.That(h.factor,Is.EqualTo(Mathf.Max(1,5.8f/h.beforeHeight)).Within(.0001f));var go=GameObject.Find(h.id);Assert.That(go.transform.localScale,Is.EqualTo(Vector3.one));foreach(Transform c in go.transform)Assert.That(c.localScale.x,Is.Not.EqualTo(0));}
            Assert.That(revision.Houses.Any(h=>h.factor==1),Is.True);Assert.That(revision.Houses.Any(h=>h.factor>1.4f),Is.True);
        }
        [Test]public void NpcTargetHeightsUseOpaquePixelsWithoutChangingImages()
        {
            var c=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");c.Validate();foreach(var n in c.Entries){Assert.That(n.TargetHeight,Is.InRange(1.97f,2.23f));Assert.That(n.Scale,Is.GreaterThan(0));Assert.That(n.Art.Frame(0,7),Is.Not.Null);}
            Assert.That(Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent").ExplorerVisualScale,Is.GreaterThan(.75f));Assert.That(Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary").VisualScale,Is.GreaterThan(1));
        }
        [Test]public void NoActiveSupersededBridgeAndNavigationWasRebuilt()
        {
            Assert.That(state.Placements.Length,Is.EqualTo(100));Assert.That(state.Placements.Count(p=>p.Role=="Bridge"),Is.EqualTo(6));Assert.That(state.Presentation.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("PreviousScale_StudioBridge")).All(t=>!t.gameObject.activeInHierarchy),Is.True);
            var paths=AssetDatabase.FindAssets("t:NavMeshData",new[]{"Assets/Game/Data/Phase9Veldrath/WorldScale"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();Assert.That(paths.Length,Is.GreaterThanOrEqualTo(1));
            var surface=Object.FindAnyObjectByType<NavMeshSurface>();Assert.That(surface,Is.Not.Null);Assert.That(surface.navMeshData,Is.Not.Null);var current=AssetDatabase.GetAssetPath(surface.navMeshData);
            Assert.That(current.StartsWith("Assets/Game/Data/Phase9Veldrath/WorldScale/")||current.StartsWith("Assets/Game/Data/Phase9Veldrath/WorldPolish/"),Is.True,current);Assert.That(System.IO.File.ReadAllText(PhaseSevenScenes.Reference).Contains(AssetDatabase.AssetPathToGUID(current)),Is.True);Assert.That(revision.PorchesPreserved,Is.True);
        }
    }
}
