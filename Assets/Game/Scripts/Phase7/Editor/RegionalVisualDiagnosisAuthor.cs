using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        [Serializable]sealed class RoadContactReport{public string scope;public int vertices,triangles,actualGridErrors,legacyGridErrors,physicsSamples,physicsErrors;public float maxActualGridError,maxLegacyGridError,maxPhysicsError;public string witness;}
        public static void InspectRoadContact()
        {
            Saved();var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);Physics.SyncTransforms();var ground=All<VeldrathGround>(scene).Single();var old=AssetDatabase.LoadAssetAtPath<VeldrathRegionalTerrainGrid>("Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002/RegionalTerrainGrid.asset");var report=new RoadContactReport{scope="Read-only independent active terrain versus historic grid comparison. Physics samples record nearest collider below road, including any legitimate paving/bridge surface; diagnostic, no geometry change."};
                foreach(var f in All<MeshFilter>(scene).Where(f=>f.name.StartsWith("RegionalRoad_")))
                {report.triangles+=f.sharedMesh.triangles.Length/3;var points=f.sharedMesh.vertices;for(int i=0;i<points.Length;i++){var p=f.transform.TransformPoint(points[i]);var xz=new Vector2(p.x,p.z);if(!ground.RegionalSurface.TrySample(xz,out float y))throw new InvalidDataException("Road outside active surface");float error=Mathf.Abs(p.y-y-.025f);report.vertices++;report.maxActualGridError=Mathf.Max(report.maxActualGridError,error);if(error>.0011f)report.actualGridErrors++;if(old.TrySample(xz,out float former)){float before=Mathf.Abs(p.y-former-.025f);report.maxLegacyGridError=Mathf.Max(report.maxLegacyGridError,before);if(before>.0011f)report.legacyGridErrors++;}if(i%31!=0)continue;var hits=Physics.RaycastAll(p+Vector3.up*.08f,Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.point.y<=p.y+.005f).OrderBy(h=>h.distance).ToArray();if(hits.Length==0)continue;report.physicsSamples++;float physical=Mathf.Abs(p.y-hits[0].point.y-.025f);if(physical>report.maxPhysicsError){report.maxPhysicsError=physical;report.witness=f.name+" "+p+" collider="+PathOf(hits[0].collider.transform);}if(physical>.012f)report.physicsErrors++;}}
                File.WriteAllText(Evidence+"/RoadContactIndependent.json",JsonUtility.ToJson(report,true));
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void InspectAccessCollision()
        {
            Saved();var setup=EditorSceneManager.GetSceneManagerSetup();try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);Physics.SyncTransforms();var rows=new List<string>();var feet=new Vector3(257.33f,5.03f,10.32f);
                foreach(var h in Physics.CapsuleCastAll(feet+Vector3.up*.3f,feet+Vector3.up*1.5f,.28f,Vector3.right,1.6f,~0,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))rows.Add(PathOf(h.collider.transform)+" distance="+h.distance+" point="+h.point+" normal="+h.normal+" bounds="+h.collider.bounds);
                File.WriteAllLines(Evidence+"/AccessCollisionDiagnosis.txt",rows);var house=GameObject.Find("F9Town1Building1");var access=All<VeldrathHouseAccess>(scene).Single(a=>a.gameObject.activeInHierarchy);var entry=access.Landings.First(a=>a.BuildingId==house.name);var go=new GameObject("Access probe camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=48;RenderSettings.fog=false;camera.transform.position=entry.Platform+(entry.Approach-entry.Platform).normalized*6+Vector3.up*2;camera.transform.LookAt(entry.Platform);VeldrathCapture.Render(camera,Evidence+"/AccessCollisionDiagnosis.png",1280,720);
            }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        [Serializable]sealed class WaterFaceRow{public string arm;public int aboveChangedPixels,belowChangedPixels;}
        [Serializable]sealed class WaterFaceReport{public string scope;public bool shadowsDisabled;public string[] actualShadowModes;public List<WaterFaceRow> samples=new List<WaterFaceRow>();}
        static int PixelDifference(string a,string b)
        {
            var x=new Texture2D(2,2);var y=new Texture2D(2,2);
            try{x.LoadImage(File.ReadAllBytes(a));y.LoadImage(File.ReadAllBytes(b));var first=x.GetPixels32();var second=y.GetPixels32();return first.Where((p,i)=>Math.Abs(p.r-second[i].r)+Math.Abs(p.g-second[i].g)+Math.Abs(p.b-second[i].b)>12).Count();}
            finally{Object.DestroyImmediate(x);Object.DestroyImmediate(y);}
        }
        public static void InspectWaterFaces(bool isolateShadows=false,string suffix="")
        {
            Saved();string output=Evidence+(isolateShadows?"/WaterFaceDiagnosis02":"/WaterFaceDiagnosis")+suffix;if(Directory.Exists(output))throw new IOException("Preserve water face diagnosis.");Directory.CreateDirectory(output);var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();var rivers=All<MeshRenderer>(scene).Where(r=>r.name.StartsWith("River_")&&r.gameObject.activeInHierarchy).ToArray();var enabled=rivers.Select(r=>r.enabled).ToArray();var go=new GameObject("Transient water face camera");SceneManager.MoveGameObjectToScene(go,scene);var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=60;camera.aspect=16f/9;camera.nearClipPlane=.01f;camera.farClipPlane=16;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.17f,.16f);RenderSettings.fog=false;
                var report=new WaterFaceReport{scope="Actual current URP water from0.2m above/below with water disabled controls. Diagnostic camera only; not a gameplay camera change. Positive above control required to interpret a zero below.",shadowsDisabled=isolateShadows,actualShadowModes=rivers.Select(r=>r.shadowCastingMode.ToString()).ToArray()};
                var shadows=rivers.Select(r=>r.shadowCastingMode).ToArray();if(isolateShadows)foreach(var r in rivers)r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach(var arm in ground.RegionalSurface.RiverTerrain.Arms)
                {
                    var p=arm.Points[arm.Points.Length*2/3];var row=new WaterFaceRow{arm=arm.Id};
                    foreach(bool below in new[]{false,true})
                    {
                        camera.transform.position=p+Vector3.up*(below?-.2f:.2f);camera.transform.LookAt(p+Vector3.forward*3);string label=arm.Id+(below?"-below":"-above"),on=output+"/"+label+"-on.png",off=output+"/"+label+"-off.png";
                        foreach(var r in rivers)r.enabled=true;VeldrathCapture.Render(camera,on,640,360);foreach(var r in rivers)r.enabled=false;VeldrathCapture.Render(camera,off,640,360);int difference=PixelDifference(on,off);if(below)row.belowChangedPixels=difference;else row.aboveChangedPixels=difference;
                    }
                    report.samples.Add(row);
                }
                for(int i=0;i<rivers.Length;i++){rivers[i].enabled=enabled[i];rivers[i].shadowCastingMode=shadows[i];}File.WriteAllText(output+"/Result.json",JsonUtility.ToJson(report,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        [Serializable]sealed class PorchRow{public string house,path;public Bounds bounds;public Vector3 position;public List<string> blockingProxies=new List<string>();}
        [Serializable]sealed class PorchReport{public string scope;public List<PorchRow> porches=new List<PorchRow>();}
        public static void InspectHouseAccesses()
        {
            Saved();string output=Evidence+"/HouseAccessDiagnosis";if(Directory.Exists(output))throw new IOException("Preserve access diagnosis.");Directory.CreateDirectory(output);var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var report=new PorchReport{scope="Actual imported porch bounds and overlap with current house collision proxies. Closed exteriors remain closed; this does not invent interiors."};
                var go=new GameObject("Transient porch camera");SceneManager.MoveGameObjectToScene(go,scene);var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=52;camera.aspect=16f/9;camera.nearClipPlane=.05f;camera.farClipPlane=100;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;RenderSettings.fog=false;
                foreach(var spec in Resources.Load<VeldrathSettlementContent>("F9Settlements").Buildings)
                {
                    var house=GameObject.Find(spec.Id);int count=0;
                    foreach(var porch in house.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Porch")&&!t.name.Contains("LOD")&&t.GetComponentsInChildren<MeshRenderer>().Length>0))
                    {
                        if(porch.parent!=null&&porch.parent.name.Contains("Porch"))continue;var bounds=BoundsOf(porch.gameObject);var row=new PorchRow{house=spec.Id,path=PathOf(porch),position=porch.position,bounds=bounds};
                        foreach(var c in house.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled))if(c.bounds.Intersects(bounds))row.blockingProxies.Add(PathOf(c.transform)+" centre="+c.bounds.center+" size="+c.bounds.size);
                        report.porches.Add(row);var outward=Vector3.ProjectOnPlane(bounds.center-house.transform.position,Vector3.up).normalized;if(outward.sqrMagnitude<.1f)outward=-house.transform.forward;camera.transform.position=bounds.center+outward*7+Vector3.up*2.5f;camera.transform.LookAt(bounds.center);VeldrathCapture.Render(camera,output+"/"+spec.Id+"-porch"+(count++)+".png",1280,720);
                    }
                }
                File.WriteAllText(output+"/Result.json",JsonUtility.ToJson(report,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
