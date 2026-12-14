using System.IO;
using Edrath.Exploration;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaDungeonExpeditionTests
    {
        [Test]public void LegacySavesHaveNoUnearnedExpeditionRewards(){var s=JsonUtility.FromJson<NivoriaState>("{\"version\":1}");s.Validate(null);Assert.Zero(s.dungeonWingMask);Assert.Zero(s.dungeonWingDefeatedMask);Assert.Zero(s.dungeonWingRewardMask);}
        [TestCase("{\"dungeonWingMask\":4096}")][TestCase("{\"dungeonWingMask\":2}")][TestCase("{\"dungeonWingMask\":4}")][TestCase("{\"dungeonWingMask\":7}")][TestCase("{\"dungeonWingDefeatedMask\":256}")][TestCase("{\"dungeonWingRewardMask\":16}")][TestCase("{\"dungeonWingRewardMask\":1}")]public void CorruptOrUnearnedExpeditionStateIsRejected(string json)=>Assert.Throws<InvalidDataException>(()=>JsonUtility.FromJson<NivoriaState>(json).Validate(null));
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void WingStaysSeparateFromMainGatesAndNeighbouringDungeons(int id){var origin=NivoriaFrontier.DungeonInteriorOrigin(id);for(int s=0;s<3;s++){var p=NivoriaFrontier.ExpeditionStation(id,s)-origin;Assert.True(NivoriaFrontier.DungeonExpeditionContains(p));Assert.Less(p.x,-30);Assert.AreEqual(s==2?3.05f:.05f,p.y,.001f);}Assert.False(NivoriaFrontier.DungeonExpeditionContains(new Vector3(-230,0,40)));Assert.False(NivoriaFrontier.DungeonExpeditionContains(new Vector3(-43,-4,40)));}
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)][TestCase(6)][TestCase(7)][TestCase(8)][TestCase(9)][TestCase(10)][TestCase(11)][TestCase(12)][TestCase(13)][TestCase(14)][TestCase(15)]public void AllSixteenStudioPropsHaveUvNormalsAndPbrMaterial(int index){var prefab=Resources.Load<GameObject>("Nivoria/DungeonExpansion/Models/Prop"+index.ToString("00"));Assert.NotNull(prefab);foreach(var f in prefab.GetComponentsInChildren<MeshFilter>()){Assert.Greater(f.sharedMesh.vertexCount,100);Assert.AreEqual(f.sharedMesh.vertexCount,f.sharedMesh.uv.Length);Assert.AreEqual(f.sharedMesh.vertexCount,f.sharedMesh.normals.Length);}foreach(var r in prefab.GetComponentsInChildren<MeshRenderer>()){Assert.AreEqual("Universal Render Pipeline/Lit",r.sharedMaterial.shader.name);Assert.NotNull(r.sharedMaterial.GetTexture("_BaseMap"));Assert.NotNull(r.sharedMaterial.GetTexture("_BumpMap"));Assert.NotNull(r.sharedMaterial.GetTexture("_MetallicGlossMap"));}Assert.Zero(prefab.GetComponentsInChildren<Collider>().Length,"Collision remains owned by the authored walkable rooms");}
    }
}
