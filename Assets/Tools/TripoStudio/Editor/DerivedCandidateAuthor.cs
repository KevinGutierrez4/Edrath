using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Edrath.TripoStudio.Editor
{
    // Local derivatives of already generated candidates. No remote calls, scene writes or source edits.
    public static class DerivedCandidateAuthor
    {
        const string Root = "Assets/Game/Art/Phase9TripoStudioCandidates_v001/";
        const float Eps = .00001f;
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        [Serializable] public sealed class Job { public string runId, outputDirectory; public string[] ids; }
        [Serializable] public sealed class Row
        {
            public string id, parent, source, prefab, recipe, collisionStatus;
            public int triangles, vertices, cutLoops, cutGraphWarnings, capTriangles;
            public bool uvComplete, normalsComplete, finiteVertices, urpMaterial, readableRestoredOff, exactMetric;
            public Vector3 size, targetSize;
            public string[] captures;
        }
        [Serializable] public sealed class Receipt
        {
            public string runId, utc, unityVersion, graphics, captureKind, error;
            public bool success, executed, campaignSceneSaved, humanArtApproved, algorithmSelfTest;
            public Row[] items;
        }
        struct V
        {
            public Vector3 p, n; public Vector2 uv;
            public V(Vector3 p, Vector3 n, Vector2 uv) { this.p = p; this.n = n; this.uv = uv; }
            public static V Lerp(V a, V b, float t) => new V(Vector3.LerpUnclamped(a.p,b.p,t),
                Vector3.LerpUnclamped(a.n,b.n,t).normalized,Vector2.LerpUnclamped(a.uv,b.uv,t));
        }
        struct Tri
        {
            public V a,b,c; public int mat;
            public Tri(V a,V b,V c,int mat) {this.a=a;this.b=b;this.c=c;this.mat=mat;}
        }
        sealed class Geo
        {
            public List<Tri> triangles = new List<Tri>();
            public int loops, warnings;
            public Bounds Bounds()
            {
                if (triangles.Count == 0) throw new InvalidDataException("Empty derived geometry.");
                var b = new Bounds(triangles[0].a.p, Vector3.zero);
                foreach (var t in triangles) {b.Encapsulate(t.a.p);b.Encapsulate(t.b.p);b.Encapsulate(t.c.p);} return b;
            }
            public Geo Copy() => new Geo { triangles = new List<Tri>(triangles), loops=loops,warnings=warnings };
            public void Transform(Matrix4x4 m)
            {
                var normal=m.inverse.transpose;
                V Apply(V v) => new V(m.MultiplyPoint3x4(v.p),normal.MultiplyVector(v.n).normalized,v.uv);
                for(int i=0;i<triangles.Count;i++) {var t=triangles[i];triangles[i]=new Tri(Apply(t.a),Apply(t.b),Apply(t.c),t.mat);}
            }
            public void Fit(Vector3 size, bool corner, bool top=false)
            {
                var b=Bounds();var s=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
                Transform(Matrix4x4.Scale(s));b=Bounds();
                var anchor=corner?new Vector3(b.min.x,top?b.max.y:b.min.y,b.min.z):new Vector3(b.center.x,b.min.y,b.center.z);
                Transform(Matrix4x4.Translate(-anchor));
            }
        }
        static Geo Read(string id)
        {
            var fbx=Root+id+"/"+id+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
            if(importer==null || importer.isReadable) throw new InvalidDataException("Expected protected, non-readable candidate source: "+id);
            importer.isReadable=true;importer.SaveAndReimport();
            GameObject clone=null;
            try
            {
                clone=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+id+"/Candidate_"+id+".prefab"));
                var result=new Geo();
                foreach(var mf in clone.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh=mf.sharedMesh;var pts=mesh.vertices;var ns=mesh.normals;var uvs=mesh.uv;
                    var m=clone.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix;var normal=m.inverse.transpose;
                    V At(int i)=>new V(m.MultiplyPoint3x4(pts[i]),normal.MultiplyVector(ns[i]).normalized,uvs[i]);
                    foreach(var sub in Enumerable.Range(0,mesh.subMeshCount))
                    {
                        var indices=mesh.GetTriangles(sub);
                        for(int i=0;i<indices.Length;i+=3) result.triangles.Add(new Tri(At(indices[i]),At(indices[i+1]),At(indices[i+2]),0));
                    }
                }
                return result;
            }
            finally {if(clone!=null) Object.DestroyImmediate(clone);importer.isReadable=false;importer.SaveAndReimport();}
        }
        static void Box(Geo g,Vector3 min,Vector3 max)
        {
            Clip(g,Vector3.right,max.x);Clip(g,Vector3.left,-min.x);
            Clip(g,Vector3.up,max.y);Clip(g,Vector3.down,-min.y);
            Clip(g,Vector3.forward,max.z);Clip(g,Vector3.back,-min.z);
        }
        // Half-space clipping interpolates source UV/normals. Only new cut faces use a plain matching material.
        static void Clip(Geo g,Vector3 n,float d)
        {
            float length=n.magnitude;n/=length;d/=length;
            var result=new List<Tri>();var segments=new List<(Vector3,Vector3)>();
            foreach(var t in g.triangles)
            {
                var source=new[]{t.a,t.b,t.c};var poly=new List<V>();var cuts=new List<Vector3>();
                for(int i=0;i<3;i++)
                {
                    var a=source[i];var b=source[(i+1)%3];float da=Vector3.Dot(n,a.p)-d,db=Vector3.Dot(n,b.p)-d;
                    bool ia=da<=Eps,ib=db<=Eps;
                    if(ia)poly.Add(a);
                    if(ia!=ib)
                    {
                        var v=V.Lerp(a,b,Mathf.Clamp01(da/(da-db)));v.p+=n*(d-Vector3.Dot(n,v.p));
                        poly.Add(v);cuts.Add(v.p);
                    }
                }
                for(int i=1;i+1<poly.Count;i++) Add(result,poly[0],poly[i],poly[i+1],t.mat);
                if(cuts.Count==2 && (cuts[0]-cuts[1]).sqrMagnitude>1e-12f)segments.Add((cuts[0],cuts[1]));
            }
            g.triangles=result;
            if(segments.Count==0)return;
            var pts=new List<Vector3>();var adjacency=new List<HashSet<int>>();
            var bins=new Dictionary<Vector3Int,List<int>>(); const float weld=.0003f;
            int Index(Vector3 p)
            {
                var key=new Vector3Int(Mathf.FloorToInt(p.x/weld),Mathf.FloorToInt(p.y/weld),Mathf.FloorToInt(p.z/weld));
                for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)
                    if(bins.TryGetValue(key+new Vector3Int(x,y,z),out var near))foreach(int q in near)
                        if((pts[q]-p).sqrMagnitude<weld*weld)return q;
                int index=pts.Count;pts.Add(p);adjacency.Add(new HashSet<int>());
                if(!bins.TryGetValue(key,out var list)){list=new List<int>();bins[key]=list;}list.Add(index);return index;
            }
            foreach(var seg in segments)
            {int a=Index(seg.Item1),b=Index(seg.Item2);if(a!=b){adjacency[a].Add(b);adjacency[b].Add(a);}}
            var visited=new HashSet<int>();
            for(int start=0;start<pts.Count;start++)
            {
                if(visited.Contains(start)||adjacency[start].Count==0)continue;
                var component=new List<int>();var queue=new Queue<int>();queue.Enqueue(start);visited.Add(start);
                while(queue.Count>0){int p=queue.Dequeue();component.Add(p);foreach(int q in adjacency[p])if(visited.Add(q))queue.Enqueue(q);}
                if(component.Any(i=>adjacency[i].Count!=2)){g.warnings++; if(Cap(g,Hull(component.Select(i=>pts[i]).ToList(),n),n))g.loops++; continue;}
                var loop=new List<Vector3>();int prev=-1,at=start;
                do {loop.Add(pts[at]);int next=adjacency[at].First(i=>i!=prev);prev=at;at=next;}while(at!=start&&loop.Count<=component.Count);
                if(at!=start){g.warnings++;continue;}
                if(Cap(g,loop,n))g.loops++;else g.warnings++;
            }
        }
        static List<Vector3> Hull(List<Vector3> points,Vector3 n)
        {
            var u=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;var v=Vector3.Cross(n,u);
            Vector2 P(Vector3 p)=>new Vector2(Vector3.Dot(p,u),Vector3.Dot(p,v));
            float Cross(Vector3 a,Vector3 b,Vector3 c){var ab=P(b)-P(a);var bc=P(c)-P(b);return ab.x*bc.y-ab.y*bc.x;}
            var sorted=points.OrderBy(p=>P(p).x).ThenBy(p=>P(p).y).ToList();var result=new List<Vector3>();
            foreach(var p in sorted){while(result.Count>=2&&Cross(result[result.Count-2],result[result.Count-1],p)<=1e-8f)result.RemoveAt(result.Count-1);result.Add(p);}
            int lower=result.Count;
            for(int i=sorted.Count-2;i>=0;i--){var p=sorted[i];while(result.Count>lower&&Cross(result[result.Count-2],result[result.Count-1],p)<=1e-8f)result.RemoveAt(result.Count-1);result.Add(p);}
            if(result.Count>1)result.RemoveAt(result.Count-1);return result;
        }
        static bool Cap(Geo g,List<Vector3> loop,Vector3 n)
        {
            if(loop.Count<3)return false;
            var u=Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;
            var v=Vector3.Cross(n,u);Vector2 P(Vector3 p)=>new Vector2(Vector3.Dot(p,u),Vector3.Dot(p,v));
            float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
            // Remove exactly collinear points before ear clipping; original side vertices/UVs remain untouched.
            bool changed=true;
            while(changed && loop.Count>3)
            {
                changed=false;
                for(int i=0;i<loop.Count;i++)
                {var a=P(loop[(i+loop.Count-1)%loop.Count]);var b=P(loop[i]);var c=P(loop[(i+1)%loop.Count]);
                 if(Mathf.Abs(Cross(b-a,c-b))<1e-7f){loop.RemoveAt(i);changed=true;break;}}
            }
            float area=0;for(int i=0;i<loop.Count;i++)area+=Cross(P(loop[i]),P(loop[(i+1)%loop.Count]));
            if(Mathf.Abs(area)<1e-9f)return true;if(area<0)loop.Reverse();
            var indices=Enumerable.Range(0,loop.Count).ToList();var caps=new List<Tri>();
            V Vert(int i)=>new V(loop[i],n,P(loop[i])*.25f);
            bool Inside(Vector2 p,Vector2 a,Vector2 b,Vector2 c)=>Cross(b-a,p-a)>1e-8f&&Cross(c-b,p-b)>1e-8f&&Cross(a-c,p-c)>1e-8f;
            while(indices.Count>3)
            {
                bool found=false;
                for(int j=0;j<indices.Count;j++)
                {
                    int a=indices[(j+indices.Count-1)%indices.Count],b=indices[j],c=indices[(j+1)%indices.Count];
                    var pa=P(loop[a]);var pb=P(loop[b]);var pc=P(loop[c]);
                    if(Cross(pb-pa,pc-pb)<=1e-9f || indices.Any(k=>k!=a&&k!=b&&k!=c&&Inside(P(loop[k]),pa,pb,pc)))continue;
                    Add(caps,Vert(a),Vert(b),Vert(c),1);indices.RemoveAt(j);found=true;break;
                }
                if(!found)return false;
            }
            Add(caps,Vert(indices[0]),Vert(indices[1]),Vert(indices[2]),1);g.triangles.AddRange(caps);return true;
        }
        static void Add(List<Tri> list,V a,V b,V c,int mat)
        {if(Vector3.Cross(b.p-a.p,c.p-a.p).sqrMagnitude>1e-14f)list.Add(new Tri(a,b,c,mat));}
        static float DeckHeight(Geo g)
        {
            var bounds=g.Bounds();var histogram=new Dictionary<int,float>();
            foreach(var t in g.triangles)
            {
                var cross=Vector3.Cross(t.b.p-t.a.p,t.c.p-t.a.p);var mid=(t.a.p+t.b.p+t.c.p)/3;
                if(cross.y<=0 || mid.y<bounds.size.y*.32f || mid.y>bounds.size.y*.8f || Mathf.Abs(mid.z)>bounds.size.z*.4f)continue;
                int bin=Mathf.RoundToInt(mid.y/.08f);histogram.TryGetValue(bin,out float area);histogram[bin]=area+cross.y;
            }
            if(histogram.Count==0)throw new InvalidDataException("Deck surface was not identified.");
            return histogram.OrderByDescending(x=>x.Value).First().Key*.08f;
        }
        static Geo Recipe(string id,Geo source,out Vector3 size,out string recipe)
        {
            var g=source.Copy();size=Vector3.one;recipe="";var b=g.Bounds();
            switch(id)
            {
                case "BridgeTimberDeckModule_v004":
                    Clip(g,Vector3.right,2.65f);Clip(g,Vector3.left,2.65f);
                    size=new Vector3(4,b.size.y,6);g.Fit(size,true);recipe="Central complete 4m bridge span; integral textured rails and piers retained, cuts X +/-2.65 outside inner posts; only mating X faces capped; six-meter width.";break;
                case "BridgeRailModule_v002":
                    float h=DeckHeight(g);Box(g,new Vector3(-2,h-.07f,1.4f),new Vector3(2,b.max.y,2.7f));
                    size=new Vector3(4,1.1f,.35f);g.Fit(size,true);recipe="Positive-Z side rail, central four-meter span above deck; exact module with base-corner pivot.";break;
                case "BridgePier_v002":
                    size=new Vector3(1.5f,4,1.5f);g.Fit(size,false);recipe="Complete textured stone abutment, normalized as capped shaft; no exposed internal cut planes, base-centre.";break;
                case "WallPillar_v002":
                    size=new Vector3(1.2f,4.2f,1.2f);g.Fit(size,false);recipe="Complete textured masonry abutment reused as tall capped pillar, base-centre; preserves all exterior UV surfaces.";break;
                case "WallCap_v002":
                    Box(g,new Vector3(-.01f,3.02f,-1),new Vector3(4.01f,4,1));
                    size=new Vector3(4,.35f,1);g.Fit(size,true);recipe="Upper stone course from wall, 4x.35x1m, corner pivot.";break;
                case "WallButtress_v002":
                    size=new Vector3(1.2f,3,1.4f);g.Fit(size,true);
                    V Taper(V v) {float factor=1-.65f*v.p.y/3;float originalZ=v.p.z;v.p.z*=factor;v.n=new Vector3(v.n.x,v.n.y+(.65f/3)*originalZ*v.n.z/factor,v.n.z/factor).normalized;return v;}
                    for(int j=0;j<g.triangles.Count;j++){var t=g.triangles[j];g.triangles[j]=new Tri(Taper(t.a),Taper(t.b),Taper(t.c),t.mat);}
                    g.Fit(size,true);recipe="Complete masonry volume tapered to 35 percent depth at its top; analytic normal transform; all original UV surfaces retained.";break;
                case "WallCorner_v002":
                    var second=source.Copy();Box(g,new Vector3(0,-.01f,-.4f),new Vector3(2,3.51f,.4f));
                    Box(second,new Vector3(0,-.01f,-.4f),new Vector3(1.2f,3.51f,.4f));
                    g.Transform(Matrix4x4.Translate(new Vector3(0,0,.4f)));
                    second.Transform(Matrix4x4.TRS(new Vector3(.4f,0,.8f),Quaternion.Euler(0,-90,0),Vector3.one));
                    g.triangles.AddRange(second.triangles);g.loops+=second.loops;g.warnings+=second.warnings;
                    size=new Vector3(2,3.5f,2);g.Fit(size,true);recipe="Two non-overlapping perpendicular wall arms, 2x2m outer footprint, 0.8m nominal thickness, corner pivot.";break;
                default:throw new InvalidDataException("Unknown explicit derivative.");
            }
            return g;
        }
        static bool SelfTest()
        {
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var mesh=cube.GetComponent<MeshFilter>().sharedMesh;var g=new Geo();var ps=mesh.vertices;var ns=mesh.normals;var uv=mesh.uv;var ix=mesh.triangles;
                V At(int i)=>new V(ps[i],ns[i],uv[i]);for(int i=0;i<ix.Length;i+=3)g.triangles.Add(new Tri(At(ix[i]),At(ix[i+1]),At(ix[i+2]),0));
                Clip(g,Vector3.right,0);
                float volume=0;foreach(var t in g.triangles)volume+=Vector3.Dot(t.a.p,Vector3.Cross(t.b.p,t.c.p))/6;
                return g.warnings==0&&g.loops==1&&Mathf.Abs(Mathf.Abs(volume)-.5f)<.0001f&&Mathf.Abs(g.Bounds().size.x-.5f)<.0001f
                    &&g.triangles.Where(t=>t.mat==1).All(t=>Vector3.Dot(Vector3.Cross(t.b.p-t.a.p,t.c.p-t.a.p),Vector3.right)>0);
            }
            finally {Object.DestroyImmediate(cube);}
        }
        static void WriteObj(Geo g,string obj)
        {
            var sb=new StringBuilder("# Local derivative; units metres. Source body UVs preserved. Cut planes have their own plain material.\nmtllib "+Path.GetFileNameWithoutExtension(obj)+".mtl\n");
            string F(float f)=>f.ToString("G9",CI);
            var vs=g.triangles.SelectMany(t=>new[]{t.a,t.b,t.c}).ToArray();
            // Unity imports OBJ with reversed X; compensate here so metric coordinates/pivot survive the native importer.
            foreach(var v in vs)sb.AppendLine("v "+F(-v.p.x)+" "+F(v.p.y)+" "+F(v.p.z));
            foreach(var v in vs)sb.AppendLine("vt "+F(v.uv.x)+" "+F(v.uv.y));
            foreach(var v in vs)sb.AppendLine("vn "+F(-v.n.x)+" "+F(v.n.y)+" "+F(v.n.z));
            foreach(int mat in new[]{0,1})
            {
                sb.AppendLine("usemtl "+(mat==0?"Body":"Cut"));
                for(int i=0;i<g.triangles.Count;i++)if(g.triangles[i].mat==mat)
                {int a=3*i+1,b=a+1,c=a+2;sb.AppendLine($"f {a}/{a}/{a} {c}/{c}/{c} {b}/{b}/{b}");}
            }
            File.WriteAllText(obj,sb.ToString());
            File.WriteAllText(Path.ChangeExtension(obj,".mtl"),"newmtl Body\nKd .5 .5 .5\nnewmtl Cut\nKd .3 .28 .23\n");
        }
        static Row Create(string id,string output)
        {
            string parent=(id=="BridgePier_v002"||id=="WallPillar_v002"||id=="WallButtress_v002")?"BridgeBankAbutment":id.StartsWith("Wall")?"WallStraight":"BridgeMainTimberSpan_v003";
            string folder=Root+id;if(Directory.Exists(folder))throw new IOException("Preserve existing derivative; revision required: "+id);
            var g=Recipe(id,Read(parent),out var size,out string recipe);
            Directory.CreateDirectory(folder);string obj=folder+"/"+id+".obj";WriteObj(g,obj);
            AssetDatabase.ImportAsset(obj,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(obj);importer.isReadable=true;importer.importAnimation=false;
            importer.addCollider=false;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.meshCompression=ModelImporterMeshCompression.Off;importer.SaveAndReimport();
            var body=AssetDatabase.LoadAssetAtPath<Material>(Root+parent+"/Materials/"+parent+"_URP.mat");
            var cut=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=id+"_Cut"};
            cut.SetColor("_BaseColor",parent.StartsWith("BridgeMain")?new Color(.23f,.15f,.085f):new Color(.28f,.28f,.24f));
            cut.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(cut,folder+"/"+id+"_Cut.mat");
            var root=new GameObject("Candidate_"+id);
            var row=new Row {id=id,parent=parent,source=obj,recipe=recipe,targetSize=size,cutLoops=g.loops,cutGraphWarnings=g.warnings,
                capTriangles=g.triangles.Count(t=>t.mat==1),finiteVertices=true,uvComplete=true,normalsComplete=true,urpMaterial=body!=null&&cut.shader.name==body.shader.name,
                collisionStatus="Visual candidate; no high-density mesh collider. Existing campaign supports/colliders not replaced."};
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(obj));visual.name="Model";visual.transform.SetParent(root.transform,false);
                foreach(var renderer in visual.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>m!=null&&m.name.Contains("Cut")?cut:body).ToArray();
                var bounds=new Bounds();bool first=true;
                foreach(var mf in visual.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh=mf.sharedMesh;row.vertices+=mesh.vertexCount;row.triangles+=mesh.triangles.Length/3;
                    row.uvComplete&=mesh.uv.Length==mesh.vertexCount;row.normalsComplete&=mesh.normals.Length==mesh.vertexCount;
                    foreach(var p in mesh.vertices)row.finiteVertices&=!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z);
                }
                foreach(var r in visual.GetComponentsInChildren<Renderer>()){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
                row.size=bounds.size;row.exactMetric=(row.size-size).magnitude<.001f;
                if(!row.exactMetric||!row.uvComplete||!row.normalsComplete||!row.finiteVertices||row.triangles<1||row.triangles>30000||!row.urpMaterial)
                    throw new InvalidDataException("Derived candidate structural/metric gate failed: "+JsonUtility.ToJson(row));
                row.prefab=folder+"/Candidate_"+id+".prefab";PrefabUtility.SaveAsPrefabAsset(root,row.prefab);
                row.captures=StudioCandidateAudit.Capture(root,id,output);
            }
            finally {Object.DestroyImmediate(root);importer.isReadable=false;importer.SaveAndReimport();}
            row.readableRestoredOff=!((ModelImporter)AssetImporter.GetAtPath(obj)).isReadable;
            File.WriteAllText(folder+"/Recipe.json",JsonUtility.ToJson(row,true));return row;
        }
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();int k=Array.IndexOf(args,"-tripoStudioDerivedJob");
            if(k<0||k+1>=args.Length)throw new ArgumentException("Fresh explicit job required.");
            var job=JsonUtility.FromJson<Job>(File.ReadAllText(args[k+1]));
            if(Directory.Exists(job.outputDirectory))throw new IOException("Preserve old evidence.");Directory.CreateDirectory(job.outputDirectory);
            var receipt=new Receipt {runId=job.runId,utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                graphics=SystemInfo.graphicsDeviceType.ToString(),executed=true,captureKind="Isolated native Unity asset renders, not campaign screenshots."};
            var rows=new List<Row>();
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Unexpected Editor version.");
                receipt.algorithmSelfTest=SelfTest();if(!receipt.algorithmSelfTest)throw new InvalidDataException("Clipping/cap volume and outward-normal self-test failed.");
                foreach(string id in job.ids)rows.Add(Create(id,job.outputDirectory));receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            receipt.items=rows.ToArray();File.WriteAllText(Path.Combine(job.outputDirectory,"receipt.json"),JsonUtility.ToJson(receipt,true));
            Debug.Log("[TRIPO-DERIVED] "+JsonUtility.ToJson(receipt));if(Application.isBatchMode)EditorApplication.Exit(receipt.success?0:2);
        }
    }
}
