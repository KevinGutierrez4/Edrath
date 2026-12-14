using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathMarkerRetirementContracts
    {
        [TestCase("ReturnToVeldrath",false)]
        [TestCase("SanctuaryPassage",false)]
        [TestCase("RegionalDungeonEntrance_1",false)]
        [TestCase("RegionalDungeonEntrance_2",false)]
        [TestCase("RegionalDungeonEntrance_3",false)]
        [TestCase("RegionalDungeonEntrance_4",false)]
        [TestCase("RootVault",true)]
        [TestCase("RegionalDungeonEntrance_10",true)]
        [TestCase("UnrelatedArchitecturalArch",true)]
        public void OnlyKnownTechnicalMarkersRetireAndKeepTheirTravelAnchors(string name,bool visible)
        {
            var position=new Vector3(9,2,7);var root=CanonicalSanctuaryGeometry.Portal(name,position,null,"Existing interaction label");
            var meshes=root.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();
            try
            {
                Assert.That(root.name,Is.EqualTo(name));Assert.That(root.transform.position,Is.EqualTo(position));
                var pillars=root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="RootArchPillar").ToArray();
                Assert.That(pillars.Length,Is.EqualTo(2));Assert.That(pillars.All(r=>r.enabled==visible),Is.True);
                Assert.That(meshes.All(m=>m!=null&&m.vertexCount>0),Is.True,"Existing visual binders keep valid references");
                var label=root.GetComponentInChildren<TextMesh>(true);Assert.That(label.text,Is.EqualTo("Existing interaction label"));
                Assert.That(label.GetComponent<CanonicalWorldLabel>(),Is.Not.Null);
            }
            finally{Object.DestroyImmediate(root);foreach(var mesh in meshes)Object.DestroyImmediate(mesh);}
        }
    }
}
