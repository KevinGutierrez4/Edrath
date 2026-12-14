using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.StudioMap.Tests
{
    public sealed class SectorGroundTests
    {
        MeshFilter[] surfaces;
        [SetUp]public void Open(){EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var root=GameObject.Find("DungeonExteriorGround_v001");Assert.IsNotNull(root);surfaces=root.GetComponentsInChildren<MeshFilter>();Assert.That(surfaces.Length,Is.EqualTo(4));}
        static Texture2D Pixels(MeshFilter f){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(f.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap"))));return t;}
        static Vector2 UV(MeshFilter f,Vector3 p)
        {var vs=f.sharedMesh.vertices;var uv=f.sharedMesh.uv;var a=vs[0];var x=vs[System.Array.FindIndex(uv,v=>v.x==1&&v.y==0)]-a;var z=vs[System.Array.FindIndex(uv,v=>v.x==0&&v.y==1)]-a;x.y=z.y=0;p-=a;p.y=0;return new Vector2(Vector3.Dot(p,x)/x.sqrMagnitude,Vector3.Dot(p,z)/z.sqrMagnitude);}
        static bool Inside(Vector2 uv)=>uv.x>=0&&uv.x<=1&&uv.y>=0&&uv.y<=1;
        [Test]public void FourGroundTreatmentsHaveActualDistinctTexturesAndIrregularEdges()
        {
            var averages=new System.Collections.Generic.List<Color>();
            foreach(var f in surfaces){var m=f.GetComponent<MeshRenderer>().sharedMaterial;Assert.That(m.shader.name,Is.EqualTo("Universal Render Pipeline/Lit"));Assert.That(m.GetFloat("_AlphaClip"),Is.EqualTo(1));Assert.That(m.IsKeywordEnabled("_ALPHATEST_ON"),Is.True);var t=Pixels(f);try{Assert.That(t.width,Is.EqualTo(512));var opaque=t.GetPixels().Where(p=>p.a>.5f).ToArray();Assert.That(opaque.Length/(float)(t.width*t.height),Is.InRange(.15f,.85f));Assert.That(t.GetPixel(0,0).a,Is.Zero);Assert.That(t.GetPixel(511,511).a,Is.Zero);averages.Add(opaque.Aggregate(Color.black,(a,b)=>a+b)/opaque.Length);}finally{Object.DestroyImmediate(t);}}
            for(int i=0;i<averages.Count;i++)for(int j=i+1;j<averages.Count;j++)Assert.That(Vector3.Distance(new Vector3(averages[i].r,averages[i].g,averages[i].b),new Vector3(averages[j].r,averages[j].g,averages[j].b)),Is.GreaterThan(.035f),"Sector ground colors must actually separate");
        }
        [Test]public void GroundFollowsExistingSupportWithNoNewPhysicsOrShadowCost()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();int triangles=0;
            foreach(var f in surfaces){Assert.That(f.GetComponentsInChildren<Collider>().Length,Is.Zero);Assert.That(f.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>().Length,Is.Zero);Assert.That(f.GetComponent<MeshRenderer>().shadowCastingMode,Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));Assert.That(f.sharedMesh.normals.Average(n=>n.y),Is.GreaterThan(.6f));triangles+=f.sharedMesh.triangles.Length/3;foreach(var p in f.sharedMesh.vertices.Where((p,i)=>i%19==0))Assert.That(p.y-ground.At(new Vector2(p.x,p.z)).y,Is.EqualTo(.055f).Within(.003f));}
            Assert.That(triangles,Is.LessThan(40000));
        }
        [Test]public void NewPaintCannotCoverTheActualRoadIncludingTheCurvedFirstApproach()
        {
            int samples=0;foreach(var s in Object.FindObjectsByType<DungeonExteriorSector>()){var f=surfaces.Single(f=>f.name.StartsWith("D"+(s.DungeonIndex+1)+"_"));var t=Pixels(f);try{foreach(var p in s.WalkPoints){var uv=UV(f,p);if(!Inside(uv))continue;Assert.That(t.GetPixelBilinear(uv.x,uv.y).a,Is.LessThan(.15f),s.name+" actual approach obscured by new ground paint");samples++;}}finally{Object.DestroyImmediate(t);}}
            Assert.That(samples,Is.GreaterThan(50));
        }
        [Test]public void RiverCenterlinesRemainUnpaintedWhereTheyCrossSectorBounds()
        {
            var river=Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface.RiverTerrain;int samples=0;
            foreach(var f in surfaces){var t=Pixels(f);try{foreach(var arm in river.Arms)for(int i=1;i<arm.Points.Length;i++)for(int n=0;n<=8;n++){var p=Vector3.Lerp(arm.Points[i-1],arm.Points[i],n/8f);var uv=UV(f,p);if(!Inside(uv))continue;Assert.That(t.GetPixelBilinear(uv.x,uv.y).a,Is.LessThan(.15f));samples++;}}finally{Object.DestroyImmediate(t);}}
            Assert.That(samples,Is.GreaterThan(0),"The test must actually sample river/sector intersections");
        }
        [Test]public void MainDoorFrontsFaceTheirRealApproachInsteadOfAnAssumedGlobalAxis()
        {
            foreach(var s in Object.FindObjectsByType<DungeonExteriorSector>().Where(s=>s.DungeonIndex>0)){var gate=s.transform.Find("Visuals/D"+(s.DungeonIndex+1)+"_NewTripo_2_0");var outward=Vector3.ProjectOnPlane(s.WalkPoints.Last()-s.transform.position,Vector3.up).normalized;Assert.That(Vector3.Dot(gate.forward,outward),Is.GreaterThan(.99f));Assert.That(gate.GetComponentsInChildren<Collider>().Length,Is.Zero);}
        }
        [Test]public void FirstEntranceStillLeavesTheCanonicalReturnRestPositionPhysicallyClear()
        {
            var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);var ground=Object.FindAnyObjectByType<VeldrathGround>();Physics.SyncTransforms();
            foreach(var offset in new[]{new Vector2(-6,-5),new Vector2(-6,-6)}){var p=ground.At(new Vector2(entry.transform.position.x+offset.x,entry.transform.position.z+offset.y));Assert.That(entry.GetComponentsInChildren<Collider>().Any(c=>Physics.OverlapCapsule(p+Vector3.up*.55f,p+Vector3.up*1.5f,.34f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Contains(c)),Is.False,"Rotated entrance must not occupy the existing rest/return position");Assert.That(Physics.RaycastAll(p+Vector3.up*18,Vector3.down,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider.transform.IsChildOf(entry.transform)).All(h=>h.point.y<p.y+.2f),Is.True,"Return must not spawn under the hollow mound surface");}
        }
    }
}
