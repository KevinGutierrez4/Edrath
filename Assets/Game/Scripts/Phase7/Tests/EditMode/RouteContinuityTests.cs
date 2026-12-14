using System;
using System.Linq;
using Edrath.Phase6;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.Veldrath.Tests
{
    public sealed class RouteContinuityTests
    {
        [Test]public void ExistingSerializedInventoryKindsKeepTheirNumbers(){Assert.That((int)ResourceSourceKind.Blacksmith,Is.EqualTo(6));Assert.That((int)ResourceSourceKind.Sign,Is.EqualTo(7));}
        [Test]public void ContinuityLeavesTheCentreOfTheRoadAndTheEntranceClear()
        {var plan=RouteContinuityPlan.Create(379);Assert.That(plan.Length,Is.InRange(40,320));Assert.That(plan.All(p=>Mathf.Abs(p.Lateral)>4&&p.Distance>40&&p.Distance<365),Is.True);}
        [Test]public void RootsAndMasonryAppearOnlyAsTheRouteApproachesTheRuins()
        {var plan=RouteContinuityPlan.Create(379);Assert.That(plan.Any(p=>p.Layer==2)&&plan.Any(p=>p.Layer==3),Is.True);Assert.That(plan.Where(p=>p.Layer==2).All(p=>p.Distance>379*.39f),Is.True);Assert.That(plan.Where(p=>p.Layer==3).All(p=>p.Distance>379*.64f),Is.True);}
        [Test]public void PlanIsDeterministicAndDoesNotChangeGlobalRandomState()
        {var before=UnityEngine.Random.state;var a=RouteContinuityPlan.Create(379);var b=RouteContinuityPlan.Create(379);Assert.That(a.Select(v=>(v.Layer,v.Distance,v.Lateral,v.Scale)),Is.EqualTo(b.Select(v=>(v.Layer,v.Distance,v.Lateral,v.Scale))));Assert.That(UnityEngine.Random.state,Is.EqualTo(before));}
        [Test]public void InvalidAndExcessiveRoutesAreRejected(){Assert.Throws<ArgumentException>(()=>RouteContinuityPlan.Create(float.NaN));Assert.Throws<ArgumentException>(()=>RouteContinuityPlan.Create(0));Assert.Throws<ArgumentException>(()=>RouteContinuityPlan.Create(10000));}
        [Test]public void ConfigurationReusesSmallExistingMeshesAndInstancedMaterials()
        {var data=Resources.Load<RouteContinuityAssets>("F9RouteContinuity");Assert.NotNull(data);data.Validate();Assert.That(data.Layers.Select(l=>l.Mesh).Distinct().Count(),Is.EqualTo(4));Assert.That(data.Layers.All(l=>l.Mesh.vertexCount<=64),Is.True);}
    }
}
