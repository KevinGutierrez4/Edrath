using System.Collections;
using Edrath.Nivoria;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaMapClearanceTests
    {
        [UnityTest]public IEnumerator GalleryReturnLandingStaysClearAndTheQueryDetectsABlocker()
        {
            var root=new GameObject("NivoriaMapClearanceFixture");root.transform.position=NivoriaFrontier.Origin;
            try{
                var landscape=root.AddComponent<NivoriaLandscape>();landscape.Initialise();landscape.Landmarks();Physics.SyncTransforms();
                Vector3 point=NivoriaFrontier.RouteMarker(0)+Vector3.forward*3;
                int Count()=>Physics.OverlapCapsule(point+Vector3.up*.45f,point+Vector3.up*1.5f,.32f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length;
                Assert.Zero(Count(),"Portal pillars and ice must not trap the existing gallery return landing");
                landscape.Box("PositiveControlBlocker",point-NivoriaFrontier.Origin+Vector3.up,new Vector3(1,2,1),landscape.Rock);Physics.SyncTransforms();
                Assert.Greater(Count(),0,"Probe must actually detect an obstructed landing");
            }finally{root.SetActive(false);Object.Destroy(root);}
            yield return null;
        }
    }
}
