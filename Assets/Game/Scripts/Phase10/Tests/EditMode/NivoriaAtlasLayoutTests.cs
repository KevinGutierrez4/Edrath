using Edrath.Exploration;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaAtlasLayoutTests
    {
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void PhysicalDungeonAnchorsMatchApprovedAtlas(int id)
        {
            var region=AtlasCatalogue.Load().Region("nivoria");var uv=NivoriaAtlasLayout.ToUV(NivoriaFrontier.RouteMarker(id)-NivoriaFrontier.Origin);
            Assert.Less(Vector2.Distance(region.sites[id].uv,uv),.00001f);Assert.True(NivoriaAtlasLayout.Inside(uv));
        }
        [Test]public void ExpandedWorldKeepsOriginalActorScaleAndDoesNotOverlapInteriors()
        {
            Assert.AreEqual(320,NivoriaAtlasLayout.Width);Assert.AreEqual(400,NivoriaAtlasLayout.Depth);Assert.Greater(NivoriaAtlasLayout.Width*NivoriaAtlasLayout.Depth,128*280*3.5f);
            Assert.Greater(NivoriaFrontier.GalleryOrigin.x-NivoriaFrontier.Origin.x-NivoriaAtlasLayout.HalfWidth,70);
            Assert.Less(NivoriaAtlasLayout.Dungeon(1).x,0);Assert.Greater(NivoriaAtlasLayout.Dungeon(2).x,0);
        }
        [Test]public void RoutesStayOnApprovedLandAndProvideFlatTravelCorridors()
        {
            foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int i=1;i<route.Length;i++)for(int sample=0;sample<=20;sample++)
            {
                var uv=Vector2.Lerp(route[i-1],route[i],sample/20f);Assert.True(NivoriaAtlasLayout.Inside(uv),"Route leaves approved coastline at "+uv);
                Assert.AreEqual(0,NivoriaAtlasLayout.Height(NivoriaAtlasLayout.FromUV(uv)),.0001f,"Authored travel corridor must remain traversable");
            }
        }
        [Test]public void PhysicalObservationRequiresRegionalAccessAndDoesNotRevealRemoteSites()
        {
            var session=new ExplorationSession();var town=NivoriaAtlasLayout.ToUV(NivoriaAtlasLayout.Town);
            Assert.False(session.ObserveConnectedRegion("nivoria",town,.035f));Assert.False(session.Visited("nivoria"));
            for(int i=1;i<=4;i++)Assert.True(session.RecordDungeonCompletion("veldrath.dungeon."+i,i==4));
            Assert.True(session.ObserveConnectedRegion("nivoria",town,.035f));Assert.True(session.Visited("nivoria"));Assert.True(session.Discovered("nivoria.proposal.settlement.1"));Assert.False(session.Discovered("nivoria.dungeon.2"));
            Assert.True(session.ObserveConnectedRegion("nivoria",NivoriaAtlasLayout.ToUV(NivoriaAtlasLayout.Dungeon(1)),.035f));Assert.True(session.Discovered("nivoria.dungeon.2"));
            var copy=session.Capture();var restored=new ExplorationSession();restored.Restore(copy);Assert.True(restored.Discovered("nivoria.dungeon.2"));
        }
        [TestCase(-.1f,.5f)][TestCase(1.1f,.5f)][TestCase(.5f,-.1f)][TestCase(.5f,1.1f)]public void InvalidMapCoordinatesCannotCreateDiscovery(float x,float y)
        {var session=new ExplorationSession();Assert.False(session.ObserveConnectedRegion("nivoria",new Vector2(x,y),.035f));Assert.AreEqual(0,session.DiscoveredCount);}
    }
}
