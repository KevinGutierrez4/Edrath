using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class VeldrathPerformance
    {
        public static string Summary{get;private set;}
        [Serializable]sealed class Window{public string site,mode;public int samples,submittedInstances,submittedDraws;public double medianMs,p95Ms,worstMs,medianFps;public long memoryBytes;public List<Counter> counters=new List<Counter>();}
        [Serializable]sealed class Counter{public string name,unit;public long median,p95;}
        [Serializable]sealed class Report{public string limitation="Uncapped native frame intervals; same scene/art and view. GPU timing only if available. Projected alpha layers ignore depth: overlap upper bound, not hardware early-Z overdraw.";public int oldVsync,oldTarget;public List<string> available=new List<string>();public List<Window> windows=new List<Window>();public List<Overlap> overlaps=new List<Overlap>();}
        [Serializable]sealed class Overlap{public string site;public int width,height,covered,grassCovered;public float meanCovered,p95Covered,max,coverage,negativeMax,oneMax,twoMax,grassMax,sumError;}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var report=new Report{oldVsync=QualitySettings.vSyncCount,oldTarget=Application.targetFrameRate};var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);var recordings=new List<(ProfilerRecorder recorder,string name,string unit)>();
            foreach(var h in handles){var d=ProfilerRecorderHandle.GetDescription(h);report.available.Add(d.Name+" ["+d.UnitType+"]");if(new[]{"Draw Calls Count","Batches Count","SetPass Calls Count","Triangles Count","Main Thread","Render Thread","GC Allocated In Frame","Total Used Memory"}.Contains(d.Name)){var r=ProfilerRecorder.StartNew(d.Category,d.Name,1);if(r.Valid)recordings.Add((r,d.Name,d.UnitType.ToString()));}}
            var grass=Object.FindObjectsByType<VeldrathGrassBatch>().Single(g=>g.name=="VeldrathGrass");var ground=Object.FindAnyObjectByType<VeldrathGround>();var binding=world.Host.Arena.Binding;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            try
            {
                string[] sites={"entry","dense-west","north-clearing"};Vector2[] locations={new Vector2(0,-5),new Vector2(-24,31),new Vector2(0,78)};
                for(int s=0;s<sites.Length;s++)
                {
                    world.Host.Arena.Player.Teleport(ground.At(locations[s])+Vector3.up*.035f,Quaternion.identity);binding.CameraRig.SnapToTarget();if(binding.CameraRig.IsFreeOrbit)binding.CameraRig.SetOrbitAngles(s==1?90:0,17);
                    for(int mode=0;mode<2;mode++)
                    {
                        grass.IndividualDrawDiagnostic=mode==0;for(int warm=0;warm<45;warm++)yield return null;
                        for(int run=0;run<3;run++)
                        {
                            var times=new List<double>();var values=recordings.Select(_=>new List<long>()).ToArray();double previous=Time.realtimeSinceStartupAsDouble;
                            for(int frame=0;frame<90;frame++){yield return null;double now=Time.realtimeSinceStartupAsDouble;times.Add((now-previous)*1000);previous=now;for(int c=0;c<recordings.Count;c++)values[c].Add(recordings[c].recorder.LastValue);}
                            times.Sort();var w=new Window{site=sites[s],mode=mode==0?"individual diagnostic":"instanced production",samples=90,medianMs=times[45],p95Ms=times[85],worstMs=times[89],medianFps=1000/times[45],submittedInstances=grass.SubmittedInstances,submittedDraws=grass.SubmittedBatches,memoryBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()};
                            for(int c=0;c<values.Length;c++){values[c].Sort();w.counters.Add(new Counter{name=recordings[c].name,unit=recordings[c].unit,median=values[c][45],p95=values[c][85]});}report.windows.Add(w);
                        }
                    }
                    grass.IndividualDrawDiagnostic=false;for(int i=0;i<12;i++)yield return null;
                    var overlap=MeasureOverlap(binding.CameraRig.Output,grass,ground.Ground,Path.Combine(folder,"overlap-"+sites[s]+".png"));overlap.site=sites[s];report.overlaps.Add(overlap);check(overlap.negativeMax<.01f&&Mathf.Abs(overlap.oneMax-1)<.03f&&Mathf.Abs(overlap.twoMax-2)<.03f,"Projected alpha negative/one/two layer controls: "+sites[s]);check(overlap.covered>100,"Actual vegetation alpha coverage: "+sites[s]);check(overlap.grassCovered>16,"Grass-only render witness: "+sites[s]);check(overlap.sumError<.03f,"Combined alpha equals separate sprites plus grass: "+sites[s]);
                }
                check(report.windows.Count==18&&report.windows.All(w=>w.samples==90&&w.medianMs>0),"Eighteen real 90-frame native performance windows");var measured=report.windows.Where(w=>w.site=="dense-west"&&w.mode=="instanced production").OrderBy(w=>w.medianMs).ElementAt(1);Summary="MEDICIÓN NATIVA · BOSQUE OESTE\nMediana "+measured.medianFps.ToString("F1")+" FPS · "+measured.medianMs.ToString("F2")+" ms\np95 "+measured.p95Ms.ToString("F2")+" ms · "+(measured.memoryBytes/1048576f).ToString("F1")+" MiB Unity\nHierba visible: "+measured.submittedInstances+" / "+measured.submittedDraws+" envíos · 3 × 90 fotogramas";
            }
            finally{grass.IndividualDrawDiagnostic=false;QualitySettings.vSyncCount=report.oldVsync;Application.targetFrameRate=report.oldTarget;foreach(var r in recordings)r.recorder.Dispose();File.WriteAllText(Path.Combine(folder,"performance.json"),JsonUtility.ToJson(report,true));}
        }
        static Overlap MeasureOverlap(Camera source,VeldrathGrassBatch grass,Terrain terrain,string path)
        {
            var shader=Shader.Find("Edrath/Diagnostics/VeldrathProjectedAlphaLayers");if(shader==null)throw new InvalidOperationException("Alpha diagnostic shader missing");var plants=Object.FindObjectsByType<VeldrathPlantView>().Where(p=>p.Surface.enabled).ToArray();var plantSet=new HashSet<Renderer>(plants.Select(p=>(Renderer)p.Surface));var others=Object.FindObjectsByType<Renderer>().Where(r=>!plantSet.Contains(r)).ToArray();var flags=others.Select(r=>r.forceRenderingOff).ToArray();var materials=plants.Select(p=>p.Surface.sharedMaterial).ToArray();var oldGrass=grass.Batches.Select(b=>b.Material).ToArray();var clones=new List<Material>();bool ground=terrain.drawHeightmap,individual=grass.IndividualDrawDiagnostic;
            Material Clone(Material old){var m=new Material(shader){enableInstancing=false};m.SetTexture("_MainTex",old.GetTexture("_MainTex"));foreach(string property in new[]{"_GpuBillboard","_WindStrength","_WindRate","_WindHeight"})m.SetFloat(property,old.GetFloat(property));clones.Add(m);return m;}
            Color[] Render(int control)
            {
                var go=new GameObject("ProjectedAlphaDiagnostic");var camera=go.AddComponent<Camera>();camera.CopyFrom(source);camera.enabled=false;camera.allowHDR=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);var target=RenderTexture.GetTemporary(512,288,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);var active=RenderTexture.active;Texture2D pixels=null;Mesh quad=null;Material controlMaterial=null;
                try
                {
                    camera.targetTexture=target;foreach(var p in plants)p.Surface.forceRenderingOff=control>=0||control==-2;
                    // The measurement uses per-instance draws to avoid an unobserved/stripped
                    // instanced diagnostic variant. Production and FPS windows stay instanced.
                    if(control==-1||control==-2)grass.Submit(camera);
                    if(control>0){quad=new Mesh{vertices=new[]{new Vector3(-1,-1,0),new Vector3(1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0)},uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},triangles=new[]{0,2,1,2,3,1}};quad.RecalculateBounds();controlMaterial=new Material(shader);controlMaterial.SetFloat("_WindStrength",0);var matrix=Matrix4x4.TRS(camera.transform.position+camera.transform.forward*3,camera.transform.rotation,Vector3.one);var draw=new RenderParams(controlMaterial){camera=camera,worldBounds=new Bounds(camera.transform.position+camera.transform.forward*3,Vector3.one*5),shadowCastingMode=ShadowCastingMode.Off};for(int i=0;i<control;i++)Graphics.RenderMesh(draw,quad,0,matrix);}
                    camera.Render();RenderTexture.active=target;pixels=new Texture2D(512,288,TextureFormat.RGBAFloat,false,true);pixels.ReadPixels(new Rect(0,0,512,288),0,0);pixels.Apply();return pixels.GetPixels();
                }
                finally{RenderTexture.active=active;camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);if(pixels!=null)Object.Destroy(pixels);if(quad!=null)Object.Destroy(quad);if(controlMaterial!=null)Object.Destroy(controlMaterial);Object.Destroy(go);}
            }
            try
            {
                for(int i=0;i<others.Length;i++)others[i].forceRenderingOff=true;terrain.drawHeightmap=false;for(int i=0;i<plants.Length;i++)plants[i].Surface.sharedMaterial=Clone(materials[i]);var cache=new Dictionary<Material,Material>();for(int i=0;i<grass.Batches.Length;i++){if(!cache.TryGetValue(oldGrass[i],out var m)){m=Clone(oldGrass[i]);cache.Add(oldGrass[i],m);}grass.Batches[i].Material=m;}
                grass.IndividualDrawDiagnostic=true;var negative=Render(0);var one=Render(1);var two=Render(2);var spritesOnly=Render(-3);var grassOnly=Render(-2);var positive=Render(-1);var counts=positive.Select(c=>c.r*16).Where(v=>v>.01f).OrderBy(v=>v).ToArray();float sumError=0;for(int i=0;i<positive.Length;i++)sumError=Mathf.Max(sumError,Mathf.Abs(positive[i].r-spritesOnly[i].r-grassOnly[i].r)*16);var r=new Overlap{width=512,height=288,negativeMax=negative.Max(c=>c.r)*16,oneMax=one.Max(c=>c.r)*16,twoMax=two.Max(c=>c.r)*16,grassCovered=grassOnly.Count(c=>c.r>.0001f),grassMax=grassOnly.Max(c=>c.r)*16,sumError=sumError,covered=counts.Length,coverage=counts.Length/(512f*288),meanCovered=counts.Length>0?counts.Average():0,p95Covered=counts.Length>0?counts[(int)((counts.Length-1)*.95f)]:0,max=counts.Length>0?counts.Last():0};
                var heat=new Texture2D(512,288,TextureFormat.RGB24,false);heat.SetPixels(positive.Select(c=>{float n=c.r*16;return n<.01f?Color.black:n<2?new Color(.1f,.6f,.3f):n<4?new Color(.8f,.55f,.1f):new Color(1,.1f,.1f);}).ToArray());heat.Apply();File.WriteAllBytes(path,heat.EncodeToPNG());heat.SetPixels(grassOnly.Select(c=>c.r>.0001f?Color.green:Color.black).ToArray());heat.Apply();File.WriteAllBytes(Path.ChangeExtension(path,null)+"-grass-only.png",heat.EncodeToPNG());Object.Destroy(heat);return r;
            }
            finally{for(int i=0;i<others.Length;i++)if(others[i]!=null)others[i].forceRenderingOff=flags[i];for(int i=0;i<plants.Length;i++)if(plants[i]!=null){plants[i].Surface.sharedMaterial=materials[i];plants[i].Surface.forceRenderingOff=false;}for(int i=0;i<grass.Batches.Length;i++)grass.Batches[i].Material=oldGrass[i];grass.IndividualDrawDiagnostic=individual;grass.Bind(source);terrain.drawHeightmap=ground;foreach(var m in clones)Object.Destroy(m);}
        }
    }
}
