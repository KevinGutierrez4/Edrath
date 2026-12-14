using System.Linq;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraExteriorFinishTests
    {
        [Test]public void FourDetailedEntrancePrefabsCarryPbrAndOpenPassages()
        {
            var library=Resources.Load<XalkoraVisualLibrary>("Phase11/Entrances/Library");Assert.NotNull(library);Assert.AreEqual(4,library.entries.Length);
            foreach(var entry in library.entries){Assert.NotNull(entry.prefab);var renderers=entry.prefab.GetComponentsInChildren<Renderer>();Assert.IsTrue(renderers.Length>0);int tris=entry.prefab.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);Assert.That(tris,Is.InRange(18000,30000));foreach(var renderer in renderers){Assert.NotNull(renderer.sharedMaterial.GetTexture("_BaseMap"));Assert.NotNull(renderer.sharedMaterial.GetTexture("_BumpMap"));Assert.NotNull(renderer.sharedMaterial.GetTexture("_OcclusionMap"));}Assert.IsEmpty(entry.prefab.GetComponentsInChildren<Collider>());}
        }
        [Test]public void NewSpursAndShortcutsHaveContinuousGround()
        {
            for(int id=0;id<5;id++)for(int side=0;side<2;side++){var loop=XalkoraArchipelagoLayout.ExplorationLoops(id)[side];foreach(var segment in new[]{new[]{loop[2],loop[4]},new[]{loop[4],XalkoraArchipelagoLayout.SpurEnd(id,side)}}){var previous=segment[0];previous.y=XalkoraArchipelagoLayout.Height(id,previous);for(int step=1;step<=64;step++){var p=Vector3.Lerp(segment[0],segment[1],step/64f);Assert.Less(XalkoraArchipelagoLayout.Coast(id,p),.94f);p.y=XalkoraArchipelagoLayout.Height(id,p);Assert.That(p.y,Is.EqualTo(XalkoraArchipelagoLayout.TrailHeight(id,p)).Within(.02f));Assert.Less(Mathf.Abs(p.y-previous.y)/Vector3.ProjectOnPlane(p-previous,Vector3.up).magnitude,.45f);previous=p;}}}
        }
    }
}
