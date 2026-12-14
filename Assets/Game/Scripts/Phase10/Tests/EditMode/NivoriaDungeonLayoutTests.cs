using System.Collections.Generic;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests {
 public sealed class NivoriaDungeonLayoutTests {
  [Test]public void EachDungeonHasADistinctWingFootprint(){var unique=new HashSet<string>();for(int id=0;id<4;id++)Assert.True(unique.Add(NivoriaDungeonLayouts.WingRoom(id,1)+"/"+NivoriaDungeonLayouts.WingRoom(id,2)));}
  [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]public void RoomsAndConnectionsHaveCampaignClearances(int id){
   for(int room=0;room<3;room++){var p=NivoriaDungeonLayouts.WingRoom(id,room);Assert.True(NivoriaFrontier.DungeonExpeditionContains(p));Assert.GreaterOrEqual(NivoriaDungeonLayouts.WingWidth(id,room),26);Assert.Greater(p.x-NivoriaDungeonLayouts.WingWidth(id,room)*.5f,-180);if(room<2){var next=NivoriaDungeonLayouts.WingRoom(id,room+1);Assert.Greater(next.z-p.z,30);var path=NivoriaDungeonLayouts.WingConnection(id,room);Assert.Greater(Vector3.Distance(path[0],p),5);Assert.Greater(Vector3.Distance(path[3],next),5);for(int n=0;n<3;n++){var d=path[n+1]-path[n];if(d.sqrMagnitude<.001f)continue;Assert.Less(Mathf.Abs(Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg),30);}}}
  }
 }
}
