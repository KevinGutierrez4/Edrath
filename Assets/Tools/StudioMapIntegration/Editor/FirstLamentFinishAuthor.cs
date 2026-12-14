using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    { public static void BuildFirstLamentFinish(string id) => BuildIntegratedCampaign(id, FirstLamentArchitectureAuthor.FinishDoc); }
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string FinishDoc = "Docs/Phase9/FirstLamentFinish_20261128_01";
        public const string FinishArt = "Assets/Game/Art/Phase9FirstLamentFinish_v001";
        [Serializable] sealed class FinishReceipt
        { public string id, action, utc, error; public bool success, physicsPreserved, navigationPreserved; public int triangles, branches, ferns, rubble, renderers, sources; }
        public static void FinishRunBatch()
        {
            var args = Environment.GetCommandLineArgs(); string action = args[Array.IndexOf(args, "-first-lament-action") + 1], id = args[Array.IndexOf(args, "-first-lament-id") + 1];
            Directory.CreateDirectory(FinishDoc + "/Runs"); string output = FinishDoc + "/Runs/" + id + ".json";
            if (File.Exists(output)) throw new IOException("Fresh evidence required");
            var r = new FinishReceipt { id = id, action = action, utc = DateTime.UtcNow.ToString("O") };
            try
            {
                if (Application.unityVersion != "6000.5.5f1") throw new IOException("Preserve Unity version");
                if (action == "apply") ApplyFirstLamentFinish(r);
                else if (action == "finish") RefineFirstLamentFinish(r);
                else if (action == "build") StudioMapIntegrationAuthor.BuildFirstLamentFinish(id);
                else throw new ArgumentException(action);
                r.success = true;
            }
            catch (Exception e) { r.error = e.ToString(); Debug.LogException(e); }
            File.WriteAllText(output, JsonUtility.ToJson(r, true)); EditorApplication.Exit(r.success ? 0 : 2);
        }
        static Material FinishMaterial(string name, Material source, Color tint, float smoothness)
        {
            var m = new Material(source) { name = name }; m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, FinishArt + "/" + name + ".mat"); return m;
        }
        static void FinishSave(Geo geo, string name, Transform parent, Material material, bool smooth = false)
        {
            if (geo.t.Count == 0) return;
            var mesh = geo.Mesh(name); if (smooth) SmoothTarget(mesh);
            AssetDatabase.CreateAsset(mesh, FinishArt + "/" + name + ".asset");
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
        }
        static void FinishTube(Geo geo, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius)
        {
            const int steps = 18, sides = 8; var rings = new Vector3[steps + 1, sides]; var centers = new Vector3[steps + 1];
            Vector3 Point(float t) { float u = 1 - t; return u*u*u*a + 3*u*u*t*b + 3*u*t*t*c + t*t*t*d; }
            var last = Vector3.zero;
            for (int j = 0; j <= steps; j++)
            {
                float t = j / (float)steps; var p = Point(t); centers[j] = p;
                var tangent = (Point(Mathf.Min(1, t + .01f)) - Point(Mathf.Max(0, t - .01f))).normalized;
                var u = last == Vector3.zero ? Vector3.Cross(tangent, Vector3.forward).normalized : Vector3.ProjectOnPlane(last, tangent).normalized;
                if (u.sqrMagnitude < .1f) u = Vector3.Cross(tangent, Vector3.right).normalized;
                last = u; var v = Vector3.Cross(tangent, u).normalized;
                float r = radius * Mathf.Pow(1 - t, .72f) + .004f;
                for (int k = 0; k < sides; k++) { float angle = k * Mathf.PI * 2 / sides; rings[j,k] = p + r * (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)); }
            }
            for (int j = 0; j < steps; j++) for (int k = 0; k < sides; k++)
            { int n = (k+1)%sides; geo.Quad(rings[j,k], rings[j,n], rings[j+1,n], rings[j+1,k]); }
            for (int k = 0; k < sides; k++) { int n = (k+1)%sides; geo.Tri(centers[0],rings[0,n],rings[0,k]); geo.Tri(centers[steps],rings[steps,k],rings[steps,n]); }
        }
        static void FinishFern(Geo g, Vector3 center, Vector3 right, Vector3 inward, float height)
        {
            for (int frond = 0; frond < 5; frond++)
            {
                float angle = (frond - 2) * .6f; var spread = right * Mathf.Sin(angle) + inward * Mathf.Cos(angle);
                var top = center + spread * height * .8f + Vector3.up * height;
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 7f; var stem = Vector3.Lerp(center, top, t); float width = height * .27f * Mathf.Sin(t * Mathf.PI);
                    foreach (float sign in new[] { -1f, 1f })
                    { var tip = stem + right * sign * width + spread * height * .12f; var back = stem - Vector3.up * height * .09f; g.Tri(stem, tip, back); g.Tri(back, tip, stem); }
                }
            }
        }
        static AudioClip FinishAudio(string name, int kind)
        {
            const int rate = 22050, count = rate * 12, fade = rate / 2;
            var data = new float[count + fade]; var random = new System.Random(731 + kind); float low = 0, mid = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, noise = (float)random.NextDouble() * 2 - 1;
                low += .018f * (noise - low); mid += .14f * (noise - mid);
                float sample = kind == 0 ? low * (.5f + .15f*Mathf.Sin(t*.8f)) : kind == 3 ? mid * (.2f+.7f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*5.1f)),8)) : low * .1f;
                if (kind == 1)
                {
                    float x = Mathf.Repeat(t + .7f, 2.83f); float envelope = Mathf.Exp(-x*14) * Mathf.Min(1,x*180);
                    sample += Mathf.Sin(x*2*Mathf.PI*(900-150*x))*envelope*.26f;
                }
                if (kind == 2)
                { float x = Mathf.Repeat(t + 1.4f, 5.3f); float e = Mathf.Clamp01(x*3)*Mathf.Exp(-x*2.6f); sample += .15f*e*Mathf.Sin(2*Mathf.PI*(95*t+2*Mathf.Sin(t*4))); }
                data[i] = sample;
            }
            for (int i = 0; i < fade; i++) { float a = .5f-.5f*Mathf.Cos(Mathf.PI*i/(fade-1f)); data[i] = Mathf.Lerp(data[count+i],data[i],a); }
            float mean = data.Take(count).Average(), peak = data.Take(count).Max(v => Mathf.Abs(v-mean));
            string file = FinishArt + "/" + name + ".wav";
            using (var writer = new BinaryWriter(File.Create(file)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36+count*2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate*2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count*2);
                for (int i=0;i<count;i++) writer.Write((short)(Mathf.Clamp((data[i]-mean)/Mathf.Max(.01f,peak)*.68f,-1,1)*32767));
            }
            AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            var importer=(AudioImporter)AssetImporter.GetAtPath(file); var settings=importer.defaultSampleSettings;
            settings.loadType=AudioClipLoadType.CompressedInMemory; settings.compressionFormat=AudioCompressionFormat.Vorbis; settings.quality=.65f; settings.preloadAudioData=true;
            settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate; importer.defaultSampleSettings=settings; importer.forceToMono=true; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(file);
        }
        static void ApplyFirstLamentFinish(FinishReceipt receipt)
        {
            var scene=Open(); if (All<FirstLamentFinish>(scene).Any() || Directory.Exists(FinishArt)) throw new IOException("Finish already exists; resume it");
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c)); var nav=File.ReadAllBytes(Navigation);
            Directory.CreateDirectory(FinishArt); AssetDatabase.Refresh();
            var shell=All<FirstLamentArchitecture>(scene).Single(); var group=new GameObject("FirstLamentDetailedFinish"); group.transform.SetParent(shell.Presentation.transform,false);
            var state=group.AddComponent<FirstLamentFinish>(); state.DetailRoot=group;
            var stone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat"); var bark=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RidgedRootBark.mat");
            var floor=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WornFlagstone.mat");
            var moss=FinishMaterial("DampMoss",floor,new Color(.20f,.255f,.135f),.12f);
            var rubble=FinishMaterial("FracturedLimestone",stone,new Color(.49f,.51f,.44f),.1f);
            var damp=FinishMaterial("MoistStone",floor,new Color(.27f,.30f,.27f),.52f);
            var colors=new[]{new Color(.60f,.64f,.57f),new Color(.69f,.70f,.61f),new Color(.51f,.58f,.49f),new Color(.60f,.63f,.61f)};
            var names=new[]{"Entry","Mural","Sap","Guardian"}; var plans=OrganicPlan(); var details=new List<GameObject>();
            // Keep source assets and topology; weather just the visible copy by <3cm.
            var approved=shell.Presentation.transform.Find("ApprovedConceptPresentation");
            for(int room=0;room<4;room++)
            {
                var material=FinishMaterial(names[room]+"Stone",stone,colors[room],.13f);
                foreach(string prefix in new[]{"StoneRoomChunk","UpperRoomChunk"})
                {
                    var f=approved.Find(prefix+room).GetComponent<MeshFilter>(); var mesh=Object.Instantiate(f.sharedMesh); mesh.name=names[room]+prefix+"Weathered";
                    var vertices=mesh.vertices; for(int i=0;i<vertices.Length;i++){var p=vertices[i];float w=.018f*Mathf.Sin(p.x*2.7f+p.y*1.8f+p.z*.6f);vertices[i]=p+new Vector3(w*.7f,w*.4f,w*.65f);}
                    mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,FinishArt+"/"+mesh.name+".asset");f.sharedMesh=mesh;f.GetComponent<Renderer>().sharedMaterial=material;
                }
                var area=plans.Single(a=>a.Name==names[room]); var roomGo=new GameObject(names[room]+"Finish");roomGo.transform.SetParent(group.transform,false);details.Add(roomGo);
                var branches=new Geo();var green=new Geo();var stones=new Geo();var stains=new Geo();
                // Sample actual trunk rings, not a guessed generic socket or an unrelated wall.
                var source=approved.Find("SculpturalRootMasses").GetComponent<MeshFilter>().sharedMesh.vertices;
                const int massVertices=46*84+2*28*84;
                Vector3 Station(int mass,int step)=>Enumerable.Range(0,14).Select(k=>source[mass*massVertices+step*84+k*6]).Aggregate(Vector3.zero,(a,b)=>a+b)/14;
                Vector3 Surface(Vector3 p,float inset)
                {
                    var q=new Vector2(p.x,p.z);float best=float.MaxValue;Vector2 hit=q,normal=Vector2.zero;
                    for(int e=0;e<area.Points.Length;e++){var a=area.Points[e];var b=area.Points[(e+1)%area.Points.Length];var d=b-a;var nearest=a+d*Mathf.Clamp01(Vector2.Dot(q-a,d)/d.sqrMagnitude);float distance=(q-nearest).sqrMagnitude;if(distance<best){best=distance;hit=nearest;d.Normalize();normal=new Vector2(-d.y,d.x);}}
                    return new Vector3(hit.x+normal.x*inset,p.y,hit.y+normal.y*inset);
                }
                for(int trunk=0;trunk<4;trunk++)
                {
                    int mass=room*4+trunk;var origin=Station(mass,0);var s=Surface(origin,.20f);var normal=Vector3.ProjectOnPlane(s-Surface(origin,0),Vector3.up).normalized;var tangent=Vector3.Cross(Vector3.up,normal);
                    for(int branch=0;branch<9;branch++)
                    {
                        int step=5+branch*4;var a=Station(mass,step)+normal*.14f;float sign=branch%2==0?-1:1;
                        var b=Surface(a+tangent*sign*.7f+Vector3.up*.3f,.16f);
                        var c=Surface(a+tangent*sign*(1.3f+branch*.13f)+Vector3.up*(branch%3==0?-.7f:.85f),.10f);
                        var d=Surface(c+tangent*sign*.65f+Vector3.up*.65f,.025f);
                        FinishTube(branches,a,b,c,d,.09f+(.015f*(branch%3)));receipt.branches++;
                    }
                    // Fine basal roots stay below the existing motor step height and hug the margin.
                    for(int k=0;k<3;k++)
                    {
                        var a=origin+normal*.12f;a.y=.11f;var b=a+tangent*(k-1)*.65f+normal*.3f;b.y=.08f;var c=b+tangent*(k-1)*.5f+normal*.16f;c.y=.035f;var d=c+tangent*(k-1)*.35f;d.y=.01f;
                        FinishTube(branches,a,b,c,d,.055f);receipt.branches++;
                    }
                    FinishFern(green,Surface(origin+tangent*.85f,.22f)+Vector3.up*.015f,tangent,normal,.38f);receipt.ferns++;
                }
                for(int i=0;i<area.Points.Length;i+=4)
                {
                    var p=area.Points[i];var q=area.Points[(i+1)%area.Points.Length];var along=(q-p).normalized;var normal=new Vector3(-along.y,0,along.x);
                    var center=new Vector3(p.x,.025f,p.y)+normal*.28f;
                    if (plans.Any(a=>a!=area&&Inside(new Vector2(center.x,center.z),a.Points))) continue;
                    for(int k=0;k<3;k++){var at=center+new Vector3(along.x,0,along.y)*k*.23f;TargetBlock(stones,at+Vector3.up*.025f,new Vector3(along.x,0,along.y),normal,.12f+.045f*(i%3),.065f,.13f,.015f);receipt.rubble++;}
                    var patch=new List<Vector2>();for(int k=0;k<9;k++){float angle=k*Mathf.PI*2/9;float radius=.28f+.09f*Mathf.Sin(k*4+i);var v=center+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius*.6f);patch.Add(new Vector2(v.x,v.z));}Polygon(stains,patch,.007f);
                }
                FinishSave(branches,names[room]+"RootFiligree",roomGo.transform,bark,true);FinishSave(green,names[room]+"FernGrowth",roomGo.transform,moss);FinishSave(stones,names[room]+"EdgeRubble",roomGo.transform,rubble);FinishSave(stains,names[room]+"Moisture",roomGo.transform,damp);
            }
            // Carved collars and intertwining natural motifs on the six existing thresholds.
            var trim=new Geo();var motif=new Geo();
            foreach(var door in new[]{new Vector3(0,0,13.6f),new Vector3(2,0,18.5f),new Vector3(0,0,41.6f),new Vector3(0,0,51.5f),new Vector3(0,0,69.4f),new Vector3(0,0,82f)})
            foreach(float sign in new[]{-1f,1f})
            {
                foreach(float y in new[]{.17f,2.72f,2.96f})TargetBlock(trim,door+new Vector3(sign*3.4f,y,-.47f),Vector3.right,Vector3.back,.87f,.12f,.13f,.035f);
                for(int n=0;n<3;n++)
                {var a=door+new Vector3(sign*3.4f,.42f+n*.7f,-.51f);FinishTube(motif,a,a+new Vector3(-.2f,.25f,0),a+new Vector3(.2f,.4f,0),a+new Vector3(0,.58f,0),.025f);}
            }
            FinishSave(trim,"CarvedArchCollars",group.transform,rubble);FinishSave(motif,"ArchRootRelief",group.transform,rubble,true);
            RenderSettings.ambientLight=new Color(.235f,.25f,.235f);
            var main=All<Light>(scene).Single(l=>l.name=="Directional Light");main.intensity=.30f;
            foreach(var entry in new[]{("Entry",new Vector3(0,4.5f,4),new Color(.63f,.72f,.68f)),("Sap",new Vector3(0,4.6f,59),new Color(.57f,.70f,.58f)),("Guardian",new Vector3(0,5.4f,95),new Color(.63f,.72f,.73f))})
            {var go=new GameObject(entry.Item1+"SoftBounce");go.transform.SetParent(group.transform,false);go.transform.position=entry.Item2;var l=go.AddComponent<Light>();l.type=LightType.Point;l.range=12;l.intensity=2.5f;l.color=entry.Item3;l.shadows=LightShadows.None;}
            var clips=new[]{FinishAudio("AirBed",0),FinishAudio("StoneDrips",1),FinishAudio("RootCreak",2),FinishAudio("BrazierCrackle",3)};
            var positions=new[]{new Vector3(0,2,0),new Vector3(-8,2,28),new Vector3(6,2,61),new Vector3(-6,3,97),new Vector3(-7.1f,.6f,39),new Vector3(7.1f,.6f,39)};
            var indices=new[]{0,1,1,2,3,3};var volumes=new[]{.055f,.12f,.12f,.09f,.11f,.11f};var sources=new List<AudioSource>();
            for(int i=0;i<positions.Length;i++)
            {var go=new GameObject("LamentAmbience"+i);go.transform.SetParent(group.transform,false);go.transform.position=positions[i];var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.clip=clips[indices[i]];source.volume=volumes[i];source.priority=220;source.spatialBlend=i==0?0:1;source.minDistance=2;source.maxDistance=13;source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;sources.Add(source);}
            state.Ambience=sources.ToArray();state.BaseVolumes=volumes;state.FineBranches=receipt.branches;state.Ferns=receipt.ferns;state.RubblePieces=receipt.rubble;
            state.AddedTriangles=group.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);receipt.triangles=state.AddedTriangles;receipt.renderers=group.GetComponentsInChildren<Renderer>().Length;receipt.sources=sources.Count;
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));
            if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Presentation changed physics/navigation");
            EditorUtility.SetDirty(state);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
