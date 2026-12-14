using System.Collections;
using Edrath.Nivoria;
using Edrath.Exploration;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaApproachGeometryTests
    {
        [UnityTest]public IEnumerator AllFourApproachesRemainClearWithARealBlockerPositiveControl()
        {
            var root=new GameObject("RegionalApproachFixture");root.transform.position=NivoriaFrontier.Origin;
            try{var landscape=root.AddComponent<NivoriaLandscape>();landscape.Initialise();landscape.Terrain();landscape.Landmarks();for(int i=0;i<4;i++)landscape.Signpost(NivoriaFrontier.RouteMarker(i)-NivoriaFrontier.Origin+Vector3.right*2+Vector3.back*3);Physics.SyncTransforms();
                bool Blocked(Vector3 a,Vector3 b){var delta=b-a;bool hit=Physics.CapsuleCast(a+Vector3.up*.75f,a+Vector3.up*1.8f,.42f,delta.normalized,out var obstruction,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);if(hit)Debug.Log("Atlas road blocker: "+obstruction.collider.name+" at "+obstruction.point);return hit;}
                foreach(var route in NivoriaAtlasLayout.RoutesUV)for(int i=1;i<route.Length;i++)Assert.False(Blocked(NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[i-1]),NivoriaFrontier.Origin+NivoriaAtlasLayout.FromUV(route[i])),"Authored road blocked");
                var from=NivoriaFrontier.Origin+NivoriaAtlasLayout.Arrival;landscape.Box("ApproachPositiveControl",NivoriaAtlasLayout.Arrival+new Vector3(0,1,5),new Vector3(4,2,1),landscape.Rock);Physics.SyncTransforms();Assert.True(Blocked(from,from+Vector3.forward*10),"Probe must detect a real obstruction");
            }finally{root.SetActive(false);Object.Destroy(root);}yield return null;
        }
    }
}
