using System.IO;
using Edrath.Exploration;
using Edrath.Xalkora;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class XalkoraArchipelagoRulesTests
    {
        [Test]public void IslandsRemainSeparateAndTravelUsesWater()
        {
            for(int z=-200;z<1100;z+=10)for(int x=-580;x<680;x+=10){int land=0;for(int id=0;id<5;id++)if(XalkoraArchipelagoLayout.Coast(id,new Vector3(x,0,z))<1.05f)land++;Assert.LessOrEqual(land,1,"Island shores must not merge");}
            for(int from=0;from<5;from++)for(int to=from+1;to<5;to++){var route=XalkoraArchipelagoLayout.SeaRoute(from,to);Assert.Greater(route.Length,3);for(int i=1;i<route.Length;i++)for(int sample=0;sample<=6;sample++){var p=Vector3.Lerp(route[i-1],route[i],sample/6f);Assert.True(XalkoraArchipelagoLayout.Navigable(p),"Boat route cannot cross land: "+from+"/"+to+" "+p);}}
        }
        [Test]public void DocksAndTrailsHaveGroundAndLegacyProgressStartsAtArrival()
        {
            for(int id=0;id<5;id++)foreach(var p in XalkoraArchipelagoLayout.Trail(id))Assert.That(XalkoraArchipelagoLayout.Height(id,p),Is.EqualTo(XalkoraArchipelagoLayout.TrailHeight(id,p)).Within(.02f),"Protected walking approach");
            var legacy=JsonUtility.FromJson<XalkoraState>("{\"version\":1,\"dungeon\":-1}");Assert.AreEqual(0,legacy.dock);legacy.Validate(false);legacy.dock=1;Assert.Throws<InvalidDataException>(()=>legacy.Validate(false));
        }
        [Test]public void SideCircuitsHaveContinuousGroundAndGentleGrades()
        {
            for(int id=0;id<5;id++){Assert.Greater(XalkoraArchipelagoLayout.Radii[id].x,110);Assert.AreEqual(2,XalkoraArchipelagoLayout.ExplorationLoops(id).Length);foreach(var loop in XalkoraArchipelagoLayout.ExplorationLoops(id))for(int segment=1;segment<loop.Length;segment++){Vector3 previous=loop[segment-1];previous.y=XalkoraArchipelagoLayout.Height(id,previous);for(int sample=1;sample<=32;sample++){var point=Vector3.Lerp(loop[segment-1],loop[segment],sample/32f);Assert.Less(XalkoraArchipelagoLayout.Coast(id,point),.9f);point.y=XalkoraArchipelagoLayout.Height(id,point);Assert.That(point.y,Is.EqualTo(XalkoraArchipelagoLayout.TrailHeight(id,point)).Within(.02f));float horizontal=Vector3.ProjectOnPlane(point-previous,Vector3.up).magnitude;Assert.Less(Mathf.Abs(point.y-previous.y)/horizontal,.45f,"Side routes cannot turn into unclimbable slopes");previous=point;}}}
        }
    }
}
