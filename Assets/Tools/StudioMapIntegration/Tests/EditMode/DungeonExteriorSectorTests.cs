using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.StudioMap.Tests
{
    public sealed class DungeonExteriorSectorTests
    {
        DungeonExteriorSector[] sectors;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();Assert.That(sectors.Length,Is.EqualTo(4));}
        [Test]public void FourDistinctSectorsExtendAlongTheirActualApproachRoads()
        {
            float[] lengths={65,80,70,105},widths={60,70,65,90};var ground=Object.FindAnyObjectByType<VeldrathGround>();
            for(int i=0;i<4;i++)
            {
                var s=sectors[i];Assert.That(s.DungeonIndex,Is.EqualTo(i));Assert.That(s.ApproachLength,Is.EqualTo(lengths[i]));Assert.That(s.Width,Is.EqualTo(widths[i]));
                Assert.That(s.transform.position,Is.EqualTo(ground.At(VeldrathRegionalLocations.ExteriorXZ(i))));Assert.That(s.WalkPoints.Length,Is.GreaterThan(15));
                float distance=s.WalkPoints.Zip(s.WalkPoints.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum();Assert.That(distance,Is.InRange(lengths[i]-2.7f,lengths[i]+(i==0?20:-2.3f)),"D1 curves around the retained south-facing facade; other roads terminate within E range");
                Assert.That(s.NewModelInstances,Is.GreaterThanOrEqualTo(10));Assert.That(s.SourceTriangles,Is.GreaterThan(100000));
            }
        }
        [Test]public void NewModelsAreRealSeparatedMeshesWithOwnUrpMaterialsAndSourcePreserved()
        {
            for(int code=1;code<=4;code++)for(int part=0;part<6;part++)
            {
                string path="Assets/Game/Art/DungeonExteriorSectors_v001/D"+code+"/Part"+part+".prefab";var p=AssetDatabase.LoadAssetAtPath<GameObject>(path);Assert.IsNotNull(p,path);
                Assert.That(p.GetComponentsInChildren<MeshFilter>().Length,Is.EqualTo(1));Assert.That(p.GetComponent<LODGroup>().lodCount,Is.EqualTo(1));
                foreach(var r in p.GetComponentsInChildren<Renderer>()){Assert.That(r.sharedMaterial.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));Assert.That(AssetDatabase.GetAssetPath(r.sharedMaterial),Does.StartWith("Assets/Game/Art/DungeonExteriorSectors_v001/"));Assert.IsNotNull(r.sharedMaterial.GetTexture("_BaseMap"));Assert.IsNotNull(r.sharedMaterial.GetTexture("_BumpMap"));}
                Assert.That(p.GetComponentsInChildren<Collider>().Length,Is.Zero);
            }
        }
        [Test]public void TreesStaySpriteBillboardsAndCollisionNeverOccupiesTheRoadOrRest()
        {
            Physics.SyncTransforms();
            foreach(var s in sectors)
            {
                var trees=s.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("BillboardTree_")).ToArray();Assert.That(trees.Length,Is.EqualTo(s.BillboardTrees));Assert.That(trees.Length,Is.GreaterThan(20));
                foreach(var tree in trees){Assert.That(tree.GetComponentsInChildren<SpriteRenderer>().Length,Is.EqualTo(1));Assert.IsNotNull(tree.GetComponent<VeldrathPlantView>());Assert.That(tree.GetComponentsInChildren<MeshFilter>().Length,Is.Zero);}
                Assert.That(s.transform.Find("Visuals").GetComponentsInChildren<Collider>().Length,Is.Zero);
                var colliders=s.GetComponentsInChildren<Collider>();var positions=s.WalkPoints.Concat(new[]{s.transform.position+new Vector3(-6,0,-5),s.transform.position+new Vector3(8,0,-10)});
                foreach(var p in positions)foreach(var c in colliders)Assert.That(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(c.ClosestPoint(new Vector3(p.x,c.bounds.center.y,p.z)).x,c.ClosestPoint(new Vector3(p.x,c.bounds.center.y,p.z)).z)),Is.GreaterThan(1.1f),s.name+" collision clearance "+p);
            }
        }
    }
}
