using System;
using System.Linq;
using Edrath.Core;
using Edrath.StudioMap.Editor;
using Edrath.Veldrath;
using Edrath.Veldrath.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Tests
{
    public sealed class StudioMapGeometryTests
    {
        StudioEnvironmentIntegration integration;VeldrathGround ground;
        [SetUp]public void OpenCurrentCampaign()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            integration=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<StudioEnvironmentIntegration>(true)).Single();
            ground=Object.FindAnyObjectByType<VeldrathGround>();
        }
        [Test]public void CollectionIsUniqueAndUsesNativeUrpPresentationWithPrimitiveProxies()
        {
            Assert.That(integration.Bridges.Length,Is.EqualTo(6));Assert.That(integration.Placements.Select(p=>p.SourceId).Distinct().Count(),Is.EqualTo(27));
            Assert.That(integration.Placements.Select(p=>p.Root).Distinct().Count(),Is.EqualTo(integration.Placements.Length));
            foreach(var p in integration.Placements)
            {
                Assert.That(p.Root.transform.localScale,Is.EqualTo(Vector3.one),p.Root.name);
                int actual=p.Root.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));
                Assert.That(actual,Is.EqualTo(p.Triangles));Assert.That(actual,Is.LessThanOrEqualTo(30000));
                foreach(var r in p.Root.GetComponentsInChildren<MeshRenderer>())Assert.That(r.sharedMaterials.All(m=>m!=null&&m.shader.name=="Universal Render Pipeline/Lit"),Is.True);
            }
            Assert.That(integration.GetComponentsInChildren<Collider>().All(c=>c is BoxCollider),Is.True,"New art uses simple proxies, no dense collision mesh");
            Assert.That(integration.PreviousRenderers.All(r=>r!=null&&!r.enabled),Is.True);
        }
        float FloorError(int index,float offset=0)
        {
            var fit=integration.Bridges[index];var b=ground.RegionalSurface.RiverTerrain.Bridges[index];var filters=fit.Presentation.transform.parent.GetComponentsInChildren<MeshFilter>();
            var copies=filters.Select(f=>StudioMapIntegrationAuthor.CopyReadable(f.sharedMesh)).ToArray();float worst=0;
            try
            {
                for(int sample=1;sample<20;sample++)
                {
                    float q=sample/20f*(b.Left.Length-1);int k=Mathf.Min((int)q,b.Left.Length-2);float u=q-k;
                    foreach(float lane in new[]{.1f,.5f,.9f})
                    {
                        var target=Vector3.Lerp(Vector3.Lerp(b.Right[k],b.Right[k+1],u),Vector3.Lerp(b.Left[k],b.Left[k+1],u),lane);float nearest=1000;
                        for(int f=0;f<filters.Length;f++)
                        {
                            var v=copies[f].vertices.Select(p=>filters[f].transform.TransformPoint(p)+Vector3.up*offset).ToArray();var t=copies[f].triangles;
                            for(int i=0;i<t.Length;i+=3)
                            {var a=v[t[i]];var c=v[t[i+1]];var d=v[t[i+2]];if(Vector3.Cross(c-a,d-a).normalized.y<.5f)continue;
                             if(VeldrathRiverNetwork.Triangle(new Vector2(target.x,target.z),a,c,d,out float y))nearest=Mathf.Min(nearest,Mathf.Abs(y-target.y));}
                        }
                        worst=Mathf.Max(worst,nearest);
                    }
                }
                return worst;
            }
            finally{foreach(var m in copies)Object.DestroyImmediate(m);}
        }
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void ActualVisibleDeckMatchesSharedCollisionProfile(int index)
        {
            Assert.That(FloorError(index),Is.LessThan(.1f),"Independent visible triangle samples, not author receipt");
            Assert.That(integration.Bridges[index].Presentation.sharedMesh.isReadable,Is.False);
            var old=GameObject.Find("VeldrathBridge_"+(index+1));Assert.That(old.GetComponents<Collider>().Any(c=>c.enabled),Is.True,"Original physical crossing retained");
        }
        [Test]public void FloorInstrumentRejectsFortyCentimetrePresentationDrift()
        {Assert.That(FloorError(0,.4f),Is.GreaterThan(.2f),"Negative control shifts sampled points only; no source/scene mutation");}
        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void GuardSilhouetteRetainsHeightAndDoesNotExpandFarOutsideTheWalkway(int index)
        {
            var b=ground.RegionalSurface.RiverTerrain.Bridges[index];var filter=integration.Bridges[index].Presentation;var mesh=StudioMapIntegrationAuthor.CopyReadable(filter.sharedMesh);
            try
            {
                var forward=Vector3.ProjectOnPlane((b.Left.Last()+b.Right.Last())-(b.Left[0]+b.Right[0]),Vector3.up).normalized;var across=Vector3.Cross(forward,Vector3.up);int k=b.Left.Length/2;var centre=(b.Left[k]+b.Right[k])*.5f;
                float FloorAtLongitudinalPosition(Vector3 p)
                {
                    float closest=float.PositiveInfinity,height=centre.y;
                    for(int segment=0;segment<b.Left.Length-1;segment++)
                    {
                        var a=(b.Left[segment]+b.Right[segment])*.5f;var d=(b.Left[segment+1]+b.Right[segment+1])*.5f-a;
                        var xz=new Vector2(d.x,d.z);float u=Mathf.Clamp01(Vector2.Dot(new Vector2(p.x-a.x,p.z-a.z),xz)/xz.sqrMagnitude);var at=a+d*u;float gap=new Vector2(p.x-at.x,p.z-at.z).sqrMagnitude;if(gap>=closest)continue;
                        var normal=Vector3.Cross(b.Right[segment]-b.Left[segment],b.Left[segment+1]-b.Left[segment]);if(Mathf.Abs(normal.y)<.0001f)continue;
                        closest=gap;var from=p-b.Left[segment];height=b.Left[segment].y-(normal.x*from.x+normal.z*from.z)/normal.y;
                    }
                    return height;
                }
                var raised=mesh.vertices.Select(filter.transform.TransformPoint).Select(p=>(point:p,distance:Mathf.Abs(Vector3.Dot(p-centre,across)),height:p.y-FloorAtLongitudinalPosition(p))).Where(p=>p.height>.45f&&Mathf.Abs(Vector3.Dot(p.point-centre,forward))<b.Length*.35f).ToArray();
                Assert.That(raised.Length,Is.GreaterThan(30));Assert.That(raised.Max(p=>p.distance),Is.LessThan(b.Width*.95f),"Reject width calibration based on a plank seam rather than the deck boundary");
                Assert.That(raised.Max(p=>p.height),Is.GreaterThan(.85f),"Guard silhouette remains above the local walking surface, including the sloping third bridge");
            }
            finally{Object.DestroyImmediate(mesh);}
        }
        [Test]public void PresentationComparisonDoesNotChangePhysics()
        {
            var all=Object.FindObjectsByType<Collider>(FindObjectsInactive.Include);var states=all.Select(c=>c.enabled).ToArray();
            try{integration.SetPresentation(false);Assert.That(all.Select(c=>c.enabled).ToArray(),Is.EqualTo(states));Assert.That(integration.PreviousRenderers.Where((r,i)=>integration.PreviousRendererEnabled[i]).All(r=>r.enabled),Is.True);}
            finally{integration.SetPresentation(true);}
        }
    }
}
