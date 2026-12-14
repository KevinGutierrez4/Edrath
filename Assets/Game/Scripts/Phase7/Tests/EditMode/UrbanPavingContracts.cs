using Edrath.Core;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class UrbanPavingContracts
    {
        const string MeshPath="Assets/Game/Data/Phase9Veldrath/UrbanPaving_v001/FirstCityContinuousStone.asset";
        static readonly Vector2 Centre=new Vector2(249.6f,21.6f);
        [Test]public void StoneCoversTheInteriorToTheWallAndStopsOutside()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);Assert.That(mesh,Is.Not.Null);
            var probe=new GameObject("Temporary surface query");var collider=probe.AddComponent<MeshCollider>();collider.sharedMesh=mesh;
            try
            {
                int samples=0;foreach(float radius in new[]{12f,28f,45f,52.5f})for(int i=0;i<32;i++)
                {
                    float angle=(i+.37f)*Mathf.PI*2/32;var p=Centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                    // Exclude the six planted soil pockets and the existing river bed from urban paving.
                    var gardens=new[]{new Vector2(-10,-9),new Vector2(-8,-16),new Vector2(10,9),new Vector2(17,9),new Vector2(29,12),new Vector2(8,-27)};
                    if(gardens.Any(g=>Vector2.Distance(p,Centre+g)<3))continue;
                    if(ground.RegionalSurface.RiverTerrain.Nearest(p,out _,out float gap)&&gap<ground.RegionalSurface.RiverTerrain.WaterHalfWidth+2)continue;
                    Assert.That(collider.Raycast(new Ray(new Vector3(p.x,200,p.y),Vector3.down),out _,400),Is.True,"Missing interior stone at "+p);samples++;
                }
                Assert.That(samples,Is.GreaterThan(100));
                for(int i=0;i<32;i++){float a=i*Mathf.PI/16;var p=Centre+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*55;Assert.That(collider.Raycast(new Ray(new Vector3(p.x,200,p.y),Vector3.down),out _,400),Is.False,"Paving escaped the wall");}
            }
            finally{Object.DestroyImmediate(probe);}
        }
        [Test]public void GardenSoilAndRiverRemainOpenAndEveryTriangleFacesUp()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var ground=Object.FindAnyObjectByType<VeldrathGround>();var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);var v=mesh.vertices;var t=mesh.triangles;
            Assert.That(v.All(p=>Vector2.Distance(new Vector2(p.x,p.z),Centre)<=54.001f),Is.True);
            foreach(var p in v){Assert.That(p.y-ground.At(new Vector2(p.x,p.z)).y,Is.EqualTo(.044f).Within(.002f));if(ground.RegionalSurface.RiverTerrain.Nearest(new Vector2(p.x,p.z),out _,out float gap))Assert.That(gap,Is.GreaterThanOrEqualTo(ground.RegionalSurface.RiverTerrain.WaterHalfWidth+.649f));}
            for(int i=0;i<t.Length;i+=3)Assert.That(Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).y,Is.GreaterThan(0));
            var probe=new GameObject("Temporary garden query");var collider=probe.AddComponent<MeshCollider>();collider.sharedMesh=mesh;
            try{foreach(var g in new[]{new Vector2(-10,-9),new Vector2(-8,-16),new Vector2(10,9),new Vector2(17,9),new Vector2(29,12),new Vector2(8,-27)}){var p=Centre+g;Assert.That(collider.Raycast(new Ray(new Vector3(p.x,200,p.y),Vector3.down),out _,400),Is.False,"Garden paved over");}}
            finally{Object.DestroyImmediate(probe);}
        }
        [Test]public void OriginalBlanketIsRetainedHiddenAndFocusedPlazaAndLanesAreVisible()
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var floor=GameObject.Find("FirstCityContinuousStone");Assert.That(floor,Is.Not.Null);Assert.That(floor.GetComponentsInChildren<Collider>(),Is.Empty);
            Assert.That(floor.GetComponent<MeshRenderer>().sharedMaterial,Is.EqualTo(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/CitySlice_v001/WornPlazaStone.mat")));
            Assert.That(floor.GetComponent<MeshRenderer>().enabled,Is.False);Assert.That(GameObject.Find("CityStreetNetwork0").GetComponent<MeshRenderer>().enabled,Is.False);Assert.That(GameObject.Find("FirstCityStoneAnnex").GetComponent<MeshRenderer>().enabled,Is.False);
            foreach(string name in new[]{"PlazaIrregularStone","MarketLane_Stone","WorkshopLane_Stone"}){var previous=GameObject.Find(name);Assert.That(previous,Is.Not.Null);Assert.That(previous.GetComponent<MeshRenderer>().enabled,Is.True);}
            Assert.That(GameObject.Find("CityStreetNetwork1").GetComponent<MeshRenderer>().enabled,Is.True,"Other settlement preserved");
        }
    }
}
