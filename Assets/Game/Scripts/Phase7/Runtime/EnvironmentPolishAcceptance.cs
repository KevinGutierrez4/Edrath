using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Called only by the existing opt-in acceptance harness. No code runs in normal play.
    public static class EnvironmentPolishAcceptance
    {
        [Serializable]sealed class Counter{public string category,name,unit;public double median,p95,max;public bool zeroAll;}
        [Serializable]sealed class Window{public string situation,instrument,device,pipeline;public int frames,width,height,vsync,target,repeat,submittedInstances,submittedBatches;public double medianMs,p95Ms,maxMs;public string[] missing;public Counter[] counters;}
        [Serializable]sealed class Catalogue{public string[] counters;}
        static double Percentile(IEnumerable<double> values,float f){var a=values.OrderBy(v=>v).ToArray();return a[Mathf.Clamp(Mathf.CeilToInt((a.Length-1)*f),0,a.Length-1)];}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            Directory.CreateDirectory(folder);var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var natural=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();var polish=Object.FindAnyObjectByType<EnvironmentPolish>();
            var catalog=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(catalog);var available=catalog.Select(ProfilerRecorderHandle.GetDescription).ToArray();File.WriteAllText(folder+"/CounterCatalogue.json",JsonUtility.ToJson(new Catalogue{counters=available.Select(d=>d.Category.Name+"/"+d.Name+" ["+d.UnitType+"]").ToArray()},true));
            var requested=new[]{"Draw Calls Count","Triangles Count","SetPass Calls Count","GC Allocated In Frame","Main Thread"};var selected=available.Where(d=>requested.Contains(d.Name)).GroupBy(d=>d.Name).Select(g=>g.First()).ToArray();var recorders=selected.Select(d=>ProfilerRecorder.StartNew(d.Category,d.Name,1)).ToArray();
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var pos=actor.transform.position;var rot=actor.transform.rotation;bool enabled=actor.enabled,free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var views=finish.Vistas.Concat(new[]{natural.RiverViewPosition}).ToArray();var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();var draws=Object.FindObjectsByType<VeldrathGrassBatch>();
            try
            {
                actor.enabled=false;
                for(int v=0;v<views.Length;v++)
                {
                    var p=ground.At(new Vector2(views[v].x,views[v].z));var target=v<4?sectors[v].transform.position:natural.RiverViewTarget;var toward=Vector3.ProjectOnPlane(target-p,Vector3.up).normalized;actor.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(toward));rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,20);
                    for(int warm=0;warm<30;warm++)yield return null;
                    string name=v<4?"D"+(v+1):"River";VeldrathCapture.RenderInteger(rig.Output,folder+"/"+name+"-Review.png",1600,900);
                    for(int settle=0;settle<30;settle++)yield return null; // Keep capture readback outside the timed windows.
                    for(int repeat=0;repeat<3;repeat++)
                    {
                        var times=new List<double>();var samples=recorders.Select(_=>new List<double>()).ToArray();long previous=Stopwatch.GetTimestamp();
                        for(int f=0;f<90;f++){yield return null;long now=Stopwatch.GetTimestamp();times.Add((now-previous)*1000.0/Stopwatch.Frequency);previous=now;for(int k=0;k<recorders.Length;k++)if(recorders[k].Valid)samples[k].Add(recorders[k].LastValueAsDouble);}
                        var row=new Window{situation=name,instrument=Application.isEditor?"editor-batchmode-d3d11":"player-batchmode-d3d11",device=SystemInfo.graphicsDeviceName,pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,frames=90,width=Screen.width,height=Screen.height,vsync=QualitySettings.vSyncCount,target=Application.targetFrameRate,repeat=repeat,medianMs=Percentile(times,.5f),p95Ms=Percentile(times,.95f),maxMs=times.Max(),submittedInstances=draws.Sum(d=>d.SubmittedInstances),submittedBatches=draws.Sum(d=>d.SubmittedBatches),missing=requested.Where(n=>!selected.Any(d=>d.Name==n)).Concat(selected.Where((d,k)=>!recorders[k].Valid).Select(d=>d.Name)).ToArray(),counters=selected.Select((d,k)=>new Counter{category=d.Category.Name,name=d.Name,unit=d.UnitType.ToString(),median=samples[k].Count>0?Percentile(samples[k],.5f):0,p95=samples[k].Count>0?Percentile(samples[k],.95f):0,max=samples[k].Count>0?samples[k].Max():0,zeroAll=samples[k].All(x=>x==0)}).ToArray()};
                        File.AppendAllText(folder+"/Performance.jsonl",JsonUtility.ToJson(row)+"\n");
                    }
                }
                check(File.ReadAllLines(folder+"/Performance.jsonl").Length==15,"Fifteen fresh 90-frame scenery measurement windows collected");
                if(polish!=null)
                {
                    check(polish.ReliefCount>=8&&polish.SignatureDetails>=12,"Four sectors retain authored relief and distinct environmental detail");check(polish.RecomposedTrees>0&&polish.ClearedPlants>0,"2D forest composition and visibility clearances integrated");
                    int blocked=0;foreach(var batch in draws.SelectMany(d=>d.Batches).Where(b=>b.Mesh.vertexCount==4&&!b.Material.name.Contains("Tree")))foreach(var matrix in batch.Matrices)
                    {var point=(Vector3)matrix.GetColumn(3);for(int i=0;i<views.Length;i++){var origin=views[i];var target=i<4?sectors[i].transform.position:natural.RiverViewTarget;var forward=Vector3.ProjectOnPlane(target-origin,Vector3.up).normalized;var a=new Vector2(origin.x-forward.x*12,origin.z-forward.z*12);var end=new Vector2(origin.x+forward.x*2,origin.z+forward.z*2);var delta=end-a;var p2=new Vector2(point.x,point.z);if(Vector2.Distance(p2,a+delta*Mathf.Clamp01(Vector2.Dot(p2-a,delta)/delta.sqrMagnitude))<4.49f)blocked++;}}
                    var textures=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary").Entries.Where(e=>!e.Id.Contains("Tree")&&e.Sprite!=null).Select(e=>e.Sprite.texture).ToHashSet();
                    foreach(var plant in Object.FindObjectsByType<VeldrathPlantView>().Where(p=>p.Surface!=null&&p.Surface.sprite!=null&&textures.Contains(p.Surface.sprite.texture)&&p.GetComponentsInChildren<Collider>().Length==0))
                    {var point=plant.transform.position;for(int i=0;i<views.Length;i++){var origin=views[i];var target=i<4?sectors[i].transform.position:natural.RiverViewTarget;var forward=Vector3.ProjectOnPlane(target-origin,Vector3.up).normalized;var a=new Vector2(origin.x-forward.x*12,origin.z-forward.z*12);var end=new Vector2(origin.x+forward.x*2,origin.z+forward.z*2);var delta=end-a;var p2=new Vector2(point.x,point.z);if(Vector2.Distance(p2,a+delta*Mathf.Clamp01(Vector2.Dot(p2-a,delta)/delta.sqrMagnitude))<4.49f)blocked++;}}
                    check(blocked==0&&polish.RegionalPlantsRepositioned>0&&polish.IndividualPlantsRepositioned>0,"Regional and individual prefab plants leave all five view corridors clear after Start, including the river");
                }
            }
            finally{foreach(var r in recorders)r.Dispose();actor.Teleport(pos,rot);actor.enabled=enabled;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
        }
    }
}
