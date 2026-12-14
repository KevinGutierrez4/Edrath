using System.Collections.Generic;
using System.IO;
using Edrath.Exploration;
using Edrath.Ignaroth;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class IgnarothDungeonLayoutTests
    {
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)]
        public void AllRoomsAndStationsAreConnectedByWalkableCells(int id)
        {
            var reached=new HashSet<Vector2Int>{Vector2Int.zero};
            var queue=new Queue<Vector2Int>();queue.Enqueue(Vector2Int.zero);
            var directions=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
            while(queue.Count>0)
            {
                var cell=queue.Dequeue();
                foreach(var direction in directions)
                {
                    var next=cell+direction;
                    if(next.x< -17||next.x>17||next.y< -4||next.y>44||reached.Contains(next)
                        ||!IgnarothDungeonLayout.Contains(id,new Vector2(next.x*4,next.y*4)))continue;
                    Assert.Less(Mathf.Abs(IgnarothDungeonLayout.Height(id,cell.x*4,cell.y*4)
                        -IgnarothDungeonLayout.Height(id,next.x*4,next.y*4)),1,"Unsafe grade");
                    reached.Add(next);queue.Enqueue(next);
                }
            }
            foreach(var room in IgnarothDungeonLayout.Rooms[id])
                Assert.Contains(new Vector2Int(Mathf.RoundToInt(room.Centre.x/4),Mathf.RoundToInt(room.Centre.z/4)),
                    new List<Vector2Int>(reached),room.Name);
            for(int station=0;station<3;station++)
            {
                var point=IgnarothDungeonLayout.Station(id,station);
                Assert.True(IgnarothDungeonLayout.Contains(id,new Vector2(point.x,point.z)));
            }
        }
        [Test]public void FourLayoutsHaveDifferentFloorPlans()
        {
            var plans=new HashSet<string>();
            for(int id=0;id<4;id++)
            {
                var cells=new List<string>();
                for(int z=-4;z<=44;z++)for(int x=-17;x<=17;x++)
                    if(IgnarothDungeonLayout.Contains(id,new Vector2(x*4,z*4)))cells.Add(x+","+z);
                Assert.True(plans.Add(string.Join("|",cells)),"Duplicated dungeon footprint");
            }
        }
        [Test]public void LegacyExteriorDefaultsToOutsideAndNewProgressCopiesIndependently()
        {
            var old=JsonUtility.FromJson<IgnarothState>("{\"version\":1,\"visited\":true,\"inside\":true,\"checkpoint\":true}");
            Assert.AreEqual(-1,old.Dungeon);Assert.DoesNotThrow(()=>old.Validate(true));
            var current=new IgnarothState{visited=true,inside=true,interior=3,mechanisms=7<<6,carryingEnergy=true};
            Assert.DoesNotThrow(()=>current.Validate(true));
            var copy=current.Copy();copy.mechanisms=0;copy.interior=0;
            Assert.AreEqual(7,current.MechanismMask(2));Assert.AreEqual(2,current.Dungeon);
        }
        [Test]public void InvalidInteriorAndLegacyInteriorProgressAreRejected()
        {
            Assert.Throws<InvalidDataException>(()=>new IgnarothState{interior=1}.Validate(false));
            Assert.Throws<InvalidDataException>(()=>new IgnarothState{visited=true,inside=true,interior=5}.Validate(true));
            Assert.Throws<InvalidDataException>(()=>new IgnarothState{visited=true,inside=true,carryingEnergy=true}.Validate(true));
            Assert.Throws<InvalidDataException>(()=>new IgnarothState{version=1,visited=true,inside=true,interior=1}.Validate(true));
        }
    }
}
