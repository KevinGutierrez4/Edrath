using System.Linq;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalRiverContracts
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/WaterAndBridges_v001";
        VeldrathRiverNetwork Net=>AssetDatabase.LoadAssetAtPath<VeldrathRiverNetwork>(Folder+"/RiverNetwork.asset");
        [Test]public void FourArmsDescendFromOneSourceAndRetainOriginalGrid()
        {
            var n=Net;Assert.That(n,Is.Not.Null);n.Validate();Assert.That(n.OriginalGrid.RiverTerrain,Is.Null);Assert.That(n.Arms.Select(a=>a.Id),Is.EquivalentTo(new[]{"north","south","west","east"}));
            foreach(var arm in n.Arms){Assert.That(Vector3.Distance(arm.Points[0],n.Arms[0].Points[0]),Is.LessThan(.001f));for(int i=1;i<arm.Points.Length;i++)Assert.That(arm.Points[i].y,Is.LessThanOrEqualTo(arm.Points[i-1].y+.001f));}
        }
        [Test]public void CarvedBankSamplesNeverRaiseOrTouchTheProtectedTerrain()
        {
            var n=Net;Assert.That(n.TerrainCells.Length,Is.GreaterThan(100));foreach(var c in n.TerrainCells)
            {Assert.That(n.OriginalGrid.LegacyCell(c.X,c.Z),Is.False);Assert.That(c.Heights.Length,Is.EqualTo(25));for(int z=0;z<5;z++)for(int x=0;x<5;x++){var p=n.OriginalGrid.VertexXZ(c.X,c.Z)+new Vector2(x,z);Assert.That(VeldrathRegionalTerrainGrid.InLegacy(p),Is.False);if(n.OriginalGrid.TrySample(p,out float original))Assert.That(c.Heights[z*5+x],Is.LessThanOrEqualTo(original+.001f));}}
        }
        [Test]public void WaterIsBelowRealBankTrianglesAcrossAllFourArms()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var ground=Object.FindAnyObjectByType<VeldrathGround>();var n=ground.RegionalSurface.RiverTerrain;Assert.That(n,Is.Not.Null);int samples=0;
            foreach(var arm in n.Arms)for(int i=1;i<arm.Points.Length-1;i+=3)
            {
                var p=arm.Points[i];var d=(arm.Points[i+1]-arm.Points[i-1]).normalized;var side=new Vector3(-d.z,0,d.x).normalized;
                foreach(float offset in new[]{-3.8f,-2f,0f,2f,3.8f})
                {var q=p+side*offset;if(!ground.RegionalSurface.TrySample(VeldrathRiverNetwork.XZ(q),out float bed))continue;Assert.That(bed,Is.LessThan(p.y-.025f),arm.Id+" "+i+"/"+offset+" water must cover its actual interpolated bank surface");samples++;}
            }
            Assert.That(samples,Is.GreaterThan(1000));
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void BridgeColliderMatchesItsExplicitSupportAndHasBothLandings(int index)
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);Physics.SyncTransforms();var ground=Object.FindAnyObjectByType<VeldrathGround>();var n=ground.RegionalSurface.RiverTerrain;var bridge=n.Bridges[index];var go=GameObject.Find("VeldrathBridge_"+(index+1));Assert.That(go.GetComponent<MeshCollider>().sharedMesh,Is.Not.Null);
            for(int i=0;i<bridge.Left.Length;i++)
            {
                var p=(bridge.Left[i]+bridge.Right[i])*.5f;Assert.That(bridge.TryHeight(VeldrathRiverNetwork.XZ(p),out float expected),Is.True);Assert.That(expected,Is.EqualTo(p.y).Within(.002f));
                Assert.That(ground.At(VeldrathRiverNetwork.XZ(p)).y,Is.EqualTo(expected).Within(.002f));
                var hits=Physics.RaycastAll(p+Vector3.up*1,Vector3.down,3).Where(h=>h.collider==go.GetComponent<MeshCollider>()).ToArray();Assert.That(hits.Length,Is.EqualTo(1),"Deck must face up and have one collision surface");Assert.That(hits[0].point.y,Is.EqualTo(expected).Within(.005f));
            }
            foreach(int i in new[]{0,bridge.Left.Length-1}){var p=(bridge.Left[i]+bridge.Right[i])*.5f;Assert.That(ground.RegionalSurface.TrySample(VeldrathRiverNetwork.XZ(p),out float bank),Is.True);Assert.That(p.y-bank,Is.InRange(0,.16f),"Both ends must meet the bank within the preserved motor step");}
            Assert.That(bridge.Width,Is.GreaterThanOrEqualTo(4));
        }
    }
}
