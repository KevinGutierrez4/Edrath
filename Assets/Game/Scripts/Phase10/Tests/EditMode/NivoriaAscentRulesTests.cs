using System.IO;
using Edrath.Exploration;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaAscentRulesTests
    {
        [Test]public void OldVersionOneSaveDoesNotInventMountainProgress()
        {
            var state=JsonUtility.FromJson<NivoriaState>("{\"version\":1}");Assert.DoesNotThrow(()=>state.Validate(null));Assert.False(state.permafrostAscent);Assert.Zero(state.ascentDefeatedMask);
        }
        [TestCase("{\"version\":1,\"ascentDefeatedMask\":8}")]
        [TestCase("{\"version\":1,\"ascentDefeatedMask\":-1}")]
        [TestCase("{\"version\":1,\"permafrostAscent\":true}")]
        public void InvalidOrUnearnedMountainProgressIsRejected(string json)=>Assert.Throws<InvalidDataException>(()=>JsonUtility.FromJson<NivoriaState>(json).Validate(null));
        [Test]public void MountainRouteFitsWalkingWithoutIntroducingJumpOrClimbControls()
        {
            Assert.GreaterOrEqual(NivoriaFrontier.AscentWaypointCount,6);for(int i=1;i<NivoriaFrontier.AscentWaypointCount;i++){var delta=NivoriaFrontier.AscentWaypoint(i)-NivoriaFrontier.AscentWaypoint(i-1);Assert.Greater(Vector3.ProjectOnPlane(delta,Vector3.up).magnitude,1);Assert.Less(Vector3.Angle(delta,Vector3.ProjectOnPlane(delta,Vector3.up)),25);Assert.GreaterOrEqual(delta.y,0);}Assert.Greater(NivoriaFrontier.AscentSummit.y-NivoriaFrontier.AscentEntry.y,18);
        }
    }
}
