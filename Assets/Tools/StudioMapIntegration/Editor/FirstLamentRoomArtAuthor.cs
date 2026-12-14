using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor { public static void BuildFirstLamentRooms(string id)=>BuildIntegratedCampaign(id,FirstLamentRoomArtAuthor.Doc); }
    public static class FirstLamentRoomArtAuthor
    {
        public const string Doc="Docs/Phase9/FirstLamentRoomArt_20261127_01",Art="Assets/Game/Art/Phase9FirstLamentRooms_v001";
        [Serializable]sealed class Receipt{public string id,action,utc,error;public bool success;public int authoredTriangles,reusedTriangles,cells,walls,collidersBefore,collidersAfter;}
        [Serializable]sealed class LightRow{public string name,type,mode,shadows;public bool enabled;public float intensity,range;public Color color;}
        [Serializable]sealed class AuditRow{public string utc,pipeline;public float ambientIntensity,fogDensity;public Color ambient;public int lightmaps;public LightRow[] lights;public string[] cameras;}
        static Scene Open(){for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scene");return EditorSceneManager.OpenScene(PhaseSevenScenes.FirstLament,OpenSceneMode.Single);}
        static IEnumerable<T> All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
        public static void RunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];Directory.CreateDirectory(Doc+"/Runs");var r=new Receipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};string file=Doc+"/Runs/"+id+".json";if(File.Exists(file))throw new IOException("Fresh receipt required");
            try{if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Preserve Editor");if(action=="audit")Audit(Open(),id);else if(action=="apply")Apply(r);else if(action=="refine"){var s=Open();RefineVisuals(s,r);EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Audit(s,id);Verify(s);}else if(action=="signal"){var s=Open();AddReadingSpot(All<FirstLamentRoomArt>(s).Single());AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);Audit(s,id);Verify(s);}else if(action=="verify")Verify(Open());else if(action=="build")StudioMapIntegrationAuthor.BuildFirstLamentRooms(id);else throw new ArgumentException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogException(e);}File.WriteAllText(file,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        static void Audit(Scene s,string id)
        {
            File.WriteAllText(Doc+"/"+id+"-lighting.json",JsonUtility.ToJson(new AuditRow{utc=DateTime.UtcNow.ToString("O"),pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,ambientIntensity=RenderSettings.ambientIntensity,ambient=RenderSettings.ambientLight,fogDensity=RenderSettings.fogDensity,lightmaps=LightmapSettings.lightmaps.Length,lights=All<Light>(s).Select(l=>new LightRow{name=l.name,type=l.type.ToString(),mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),enabled=l.enabled,intensity=l.intensity,range=l.range,color=l.color}).ToArray(),cameras=All<Camera>(s).Select(c=>EditorJsonUtility.ToJson(c)).ToArray()},true));
        }
        sealed class Geometry
        {
            public List<Vector3> vertices=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<int> triangles=new List<int>();readonly List<Vector3> tubeNormals=new List<Vector3>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {int n=vertices.Count;vertices.AddRange(new[]{a,b,c,d});float w=Vector3.Distance(a,d),h=Vector3.Distance(a,b);uv.AddRange(new[]{Vector2.zero,new Vector2(0,h),new Vector2(w,h),new Vector2(w,0)});triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            public void Box(Vector3 center,Vector3 size)
            {
                var a=center-size*.5f;var b=center+size*.5f;
                Quad(new Vector3(a.x,b.y,a.z),new Vector3(a.x,b.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,b.y,a.z));
                Quad(new Vector3(a.x,a.y,a.z),new Vector3(a.x,b.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,a.y,a.z));
                Quad(new Vector3(b.x,a.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,a.y,b.z));
                Quad(new Vector3(a.x,a.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,b.y,a.z),new Vector3(a.x,a.y,a.z));
                Quad(new Vector3(b.x,a.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,a.y,b.z));
            }
            public void Paver(float x,float z,float w,float h,float y,float inset)
            {
                var a=new Vector3(x+inset,y,z+inset);var b=new Vector3(x+inset,y,z+h-inset);var c=new Vector3(x+w-inset,y,z+h-inset);var d=new Vector3(x+w-inset,y,z+inset);
                Quad(a,b,c,d);var aa=new Vector3(x,-.02f,z);var bb=new Vector3(x,-.02f,z+h);var cc=new Vector3(x+w,-.02f,z+h);var dd=new Vector3(x+w,-.02f,z);Quad(aa,bb,b,a);Quad(bb,cc,c,b);Quad(cc,dd,d,c);Quad(dd,aa,a,d);
            }
            public void Tube(Vector3[] points,float radius,int sides=7)
            {
                var curve=new List<Vector3>();for(int k=0;k<points.Length-1;k++)for(int j=0;j<6;j++){float t=j/6f;var a=points[Mathf.Max(0,k-1)];var b=points[k];var c=points[k+1];var d=points[Mathf.Min(points.Length-1,k+2)];curve.Add(.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t));}curve.Add(points[points.Length-1]);points=curve.ToArray();
                for(int i=1;i<points.Length;i++)
                {
                    var direction=(points[i]-points[i-1]).normalized;var u=Vector3.Cross(direction,Mathf.Abs(direction.y)>.9f?Vector3.forward:Vector3.up).normalized;var v=Vector3.Cross(direction,u).normalized;
                    for(int n=0;n<sides;n++){float a=n*Mathf.PI*2/sides,b=(n+1)*Mathf.PI*2/sides;float r0=Mathf.Lerp(radius,radius*.06f,(i-1)/(float)(points.Length-1)),r1=Mathf.Lerp(radius,radius*.06f,i/(float)(points.Length-1));var p0=u*Mathf.Cos(a)+v*Mathf.Sin(a);var p1=u*Mathf.Cos(b)+v*Mathf.Sin(b);Quad(points[i-1]+p0*r0,points[i-1]+p1*r0,points[i]+p1*r1,points[i]+p0*r1);tubeNormals.AddRange(new[]{p0,p1,p1,p0});}
                }
            }
            public void Disc(Vector3 center,float x,float z,int seed)
            {
                var random=new System.Random(seed);const int n=18;var ring=Enumerable.Range(0,n).Select(i=>{float a=i*Mathf.PI*2/n,r=.83f+(float)random.NextDouble()*.17f;return center+new Vector3(Mathf.Cos(a)*x*r,0,Mathf.Sin(a)*z*r);}).ToArray();for(int i=0;i<n;i++){int index=vertices.Count;vertices.AddRange(new[]{center,ring[(i+1)%n],ring[i]});uv.AddRange(new[]{new Vector2(.5f,.5f),new Vector2(ring[(i+1)%n].x,ring[(i+1)%n].z),new Vector2(ring[i].x,ring[i].z)});triangles.AddRange(new[]{index,index+1,index+2});}
            }
            public int Save(string name,Transform parent,Material material)
            {
                if(vertices.Count==0)return 0;var mesh=Mesh(name);AssetDatabase.CreateAsset(mesh,Art+"/"+name+".asset");var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;return triangles.Count/3;
            }
            Mesh Mesh(string name){var mesh=new Mesh{name=name,indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);if(tubeNormals.Count==vertices.Count)mesh.SetNormals(tubeNormals);else mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;}
            public void Replace(string name){var original=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/"+name+".asset");if(original==null)throw new InvalidOperationException("Missing generated mesh");var next=Mesh(name);EditorUtility.CopySerialized(next,original);EditorUtility.SetDirty(original);Object.DestroyImmediate(next);}
        }
        static Material Material(string name,Color color,float smoothness,Texture2D stone,Texture2D normal=null,Color? emission=null)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smoothness);if(stone!=null)m.SetTexture("_BaseMap",stone);if(normal!=null){m.SetTexture("_BumpMap",normal);m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.35f);}if(emission.HasValue){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission.Value);}AssetDatabase.CreateAsset(m,Art+"/"+name+".mat");return m;
        }
        static Texture2D Noise(string name,bool normal)
        {
            const int size=512;var image=new Texture2D(size,size,TextureFormat.RGB24,false);var colors=new Color[size*size];float Height(float x,float y)=>Mathf.PerlinNoise(x*6.5f,y*6.5f)*.65f+Mathf.PerlinNoise(x*34,y*34)*.23f+Mathf.PerlinNoise(x*101,y*101)*.12f;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){float a=x/(float)size,b=y/(float)size;if(normal){float dx=Height(a+.002f,b)-Height(a-.002f,b),dy=Height(a,b+.002f)-Height(a,b-.002f);var n=new Vector3(-dx*2,-dy*2,1).normalized;colors[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f);}else{float v=.65f+Height(a,b)*.35f;colors[y*size+x]=new Color(v,v*.985f,v*.955f);}}
            image.SetPixels(colors);image.Apply();string p=Art+"/"+name+".png";File.WriteAllBytes(p,image.EncodeToPNG());Object.DestroyImmediate(image);AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(p);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=!normal;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=true;importer.maxTextureSize=512;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static int CopyProp(FirstLamentMapIntegration kit,string id,Transform parent,Vector3 pos,float yaw,float height)
        {
            var source=kit.Placements.Single(p=>p.PartId==id);var go=Object.Instantiate(source.Root,parent);go.name="Dressing_"+id;go.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*(height/source.TargetHeight);return source.Triangles;
        }
        static void Light(Transform parent,string name,Vector3 p,Color color,float intensity,float range,bool spot=false)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=p;go.transform.rotation=Quaternion.Euler(90,0,0);var l=go.AddComponent<Light>();l.type=spot?LightType.Spot:LightType.Point;l.spotAngle=95;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;l.lightmapBakeType=LightmapBakeType.Realtime;}
        static void Apply(Receipt report)
        {
            var scene=Open();if(All<FirstLamentRoomArt>(scene).Any()||Directory.Exists(Art))throw new IOException("Preserve existing room art");Audit(scene,report.id+"-before");Directory.CreateDirectory(Art);
            var before=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));report.collidersBefore=before.Count;var nav=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single().navMeshData;
            var root=new GameObject("FirstLamentEntryMuralArt");var state=root.AddComponent<FirstLamentRoomArt>();state.VisualRoot=new GameObject("RoomPresentation");state.VisualRoot.transform.SetParent(root.transform,false);var visuals=state.VisualRoot.transform;
            state.LegacyRenderers=All<MeshRenderer>(scene).Where(r=>(r.name=="RootboundFlagstone"||r.name=="MossyRuinsWall")&&r.transform.position.z<=42).Cast<Renderer>().ToArray();state.LegacyEnabled=state.LegacyRenderers.Select(r=>r.enabled).ToArray();
            var stone=Noise("WeatheredStone",false);var normal=Noise("WeatheredStone_Normal",true);var floor=new[]{Material("Floor_A",new Color(.48f,.50f,.41f),.16f,stone,normal),Material("Floor_B",new Color(.44f,.46f,.37f),.13f,stone,normal),Material("Floor_C",new Color(.53f,.53f,.44f),.15f,stone,normal)};
            var wall=Material("RuinsLimestone",new Color(.64f,.65f,.55f),.12f,stone,normal);var earth=Material("DampEarth",new Color(.22f,.24f,.17f),.06f,stone);var moss=Material("Moss",new Color(.28f,.34f,.16f),.08f,stone);var bark=Material("Roots",new Color(.29f,.23f,.16f),.12f,stone,normal);var sap=Material("Sap",new Color(.36f,.43f,.17f),.72f,stone,null,new Color(.025f,.04f,.006f));var glow=Material("MuralInlay",new Color(.63f,.71f,.38f),.3f,null,null,new Color(.12f,.18f,.045f));
            var bed=new Geometry();var floorGeo=new[]{new Geometry(),new Geometry(),new Geometry()};var walls=new Geometry();var mossGeo=new Geometry();var rootGeo=new Geometry();var sapGeo=new Geometry();var glyph=new Geometry();var relief=new Geometry();var random=new System.Random(27112026);
            foreach(var cell in FirstLamentLayout.Cells().Where(c=>c.y<=10))
            {
                report.cells++;float x=cell.x*4-2,z=cell.y*4-2;bed.Quad(new Vector3(x,-.025f,z),new Vector3(x,-.025f,z+4),new Vector3(x+4,-.025f,z+4),new Vector3(x+4,-.025f,z));
                CellFloor(cell,floorGeo);
                if(Mathf.Abs(cell.x)>=2&&random.NextDouble()<.6)mossGeo.Disc(new Vector3(x+2,.002f,z+2),.35f,.52f,report.cells);
            }
            foreach(var renderer in state.LegacyRenderers.Where(r=>r.name=="MossyRuinsWall"))
            {
                report.walls++;var p=renderer.transform.position;bool alongX=renderer.transform.localScale.x>renderer.transform.localScale.z;bed.Box(p+Vector3.up*1.37f,alongX?new Vector3(4,2.74f,.48f):new Vector3(.48f,2.74f,4));
                for(int row=0;row<6;row++)for(int col=0;col<5;col++)
                {float width=.8f-(float)random.NextDouble()*.035f;var centre=p+new Vector3(alongX?(col-2)*.8f:0,(row+.5f)*.455f,alongX?0:(col-2)*.8f);walls.Box(centre,alongX?new Vector3(width,.435f,.64f):new Vector3(.64f,.435f,width));}
                mossGeo.Box(p+Vector3.up*2.73f,alongX?new Vector3(4,.035f,.65f):new Vector3(.65f,.035f,4));
            }
            // Creeping roots hug closed side walls. Ground tips stay below the motor's step height.
            FillRoots(rootGeo);
            foreach(var p in new[]{new Vector3(7,.006f,11),new Vector3(-11,.006f,21),new Vector3(11,.006f,31),new Vector3(-11.5f,.006f,38)})sapGeo.Disc(p,1.05f,.6f,(int)(p.z*31));
            // Mural relief repeats the canonical I -> III -> II clue, with no new rule or interactable.
            relief.Box(new Vector3(-13.51f,1.4f,26),new Vector3(.2f,1.9f,5.0f));
            int[] order={1,3,2};for(int group=0;group<3;group++)
            {float z=26+(group-1)*1.45f;for(int stroke=0;stroke<order[group];stroke++)glyph.Box(new Vector3(-13.395f,1.45f,z+(stroke-(order[group]-1)*.5f)*.23f),new Vector3(.025f,.63f,.075f));glyph.Box(new Vector3(-13.395f,1.86f,z),new Vector3(.025f,.07f,.85f));glyph.Box(new Vector3(-13.395f,1.04f,z),new Vector3(.025f,.07f,.85f));}
            glyph.Tube(new[]{new Vector3(-13.38f,.85f,23.9f),new Vector3(-13.38f,.77f,25),new Vector3(-13.38f,.83f,26),new Vector3(-13.38f,.77f,27),new Vector3(-13.38f,.85f,28.1f)},.025f);
            report.authoredTriangles+=bed.Save("EarthBed",visuals,earth);for(int i=0;i<3;i++)report.authoredTriangles+=floorGeo[i].Save("Flagstones_"+i,visuals,floor[i]);report.authoredTriangles+=walls.Save("Masonry",visuals,wall);report.authoredTriangles+=mossGeo.Save("MossMargins",visuals,moss);report.authoredTriangles+=rootGeo.Save("CreepingRoots",visuals,bark);report.authoredTriangles+=sapGeo.Save("SapPools",visuals,sap);report.authoredTriangles+=relief.Save("MuralRelief",visuals,wall);report.authoredTriangles+=glyph.Save("MuralSequenceInlay",visuals,glow);
            var kit=All<FirstLamentMapIntegration>(scene).Single();foreach(int side in new[]{-1,1}){report.reusedTriangles+=CopyProp(kit,"FLP_13",visuals,new Vector3(side*7.5f,-.025f,13.8f),0,3.8f);report.reusedTriangles+=CopyProp(kit,"FLP_11",visuals,new Vector3(side*7.8f,-.025f,18.4f),0,2.9f);}report.reusedTriangles+=CopyProp(kit,"FLP_00",visuals,new Vector3(-8,2.8f,17.8f),90,3.8f);
            Light(visuals,"EntryWarmBrazier",new Vector3(-8,2.1f,7),new Color(1,.66f,.32f),4,7);Light(visuals,"EntryRoofFill",new Vector3(0,5.8f,5),new Color(.72f,.82f,.88f),9,13,true);Light(visuals,"MuralRoofFill",new Vector3(0,6,29),new Color(.75f,.85f,.80f),11,13,true);Light(visuals,"MuralReadingLight",new Vector3(-11,2.5f,26),new Color(.88f,.76f,.45f),5,7);Light(visuals,"SapThresholdLight",new Vector3(0,3.2f,40),new Color(.57f,.75f,.37f),5,7);
            state.AuthoredTriangles=report.authoredTriangles;state.ReusedTriangles=report.reusedTriangles;state.FloorCells=report.cells;state.WallSections=report.walls;LimitLights(state);state.SetPolished(true);Physics.SyncTransforms();report.collidersAfter=All<Collider>(scene).Count();if(before.Any(r=>r.Key==null||EditorJsonUtility.ToJson(r.Key)!=r.Value)||report.collidersAfter!=report.collidersBefore)throw new InvalidOperationException("Physics changed");if(All<Unity.AI.Navigation.NavMeshSurface>(scene).Single().navMeshData!=nav)throw new InvalidOperationException("Navigation changed");
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);Audit(scene,report.id+"-after");Verify(scene);
        }
        static void Verify(Scene scene)
        {
            var state=All<FirstLamentRoomArt>(scene).Single();if(state.VisualRoot.GetComponentsInChildren<Collider>(true).Length!=0)throw new InvalidOperationException("Presentation may not own physics");if(state.LegacyRenderers.Any(r=>r.enabled)||!state.Polished)throw new InvalidOperationException("Double geometry");if(state.AuthoredTriangles>60000||state.ReusedTriangles>180000)throw new InvalidOperationException("Visual budget exceeded");
            if(state.VisualRoot.GetComponentsInChildren<Light>(true).Count(l=>l.enabled)>3)throw new InvalidOperationException("Preserve four additional lights per object, including existing directional fill");
        }
        static void LimitLights(FirstLamentRoomArt state)
        {
            // PC URP cap=4. One existing additional directional fill + three local lights.
            // Keep the two draft fixtures disabled and recoverable, without changing pipeline settings.
            foreach(string name in new[]{"EntryRoofFill","SapThresholdLight"})state.VisualRoot.transform.Find(name).GetComponent<Light>().enabled=false;
        }
        static void CellFloor(Vector2Int cell,Geometry[] floor)
        {
            var random=new System.Random(1107+cell.x*10007+cell.y*197);float x=cell.x*4-2,z=cell.y*4-2;
            for(int row=0;row<5;row++){var weights=Enumerable.Range(0,4).Select(_=>.7f+(float)random.NextDouble()*.6f).ToArray();float total=weights.Sum(),offset=0;for(int col=0;col<4;col++){float width=weights[col]/total*4;floor[random.Next(3)].Paver(x+offset+.006f,z+row*.8f+.006f,width-.012f,.788f,-.004f+(float)random.NextDouble()*.004f,.018f+(float)random.NextDouble()*.03f);offset+=width;}}
        }
        static void FillRoots(Geometry root)
        {
            for(int side=-1;side<=1;side+=2)foreach(float z in new[]{0f,9f,22f,31f,39f}){float x=side*(z<14?9.6f:13.6f);root.Tube(new[]{new Vector3(x,.025f,z+1.8f),new Vector3(x-side*.5f,.06f,z+.7f),new Vector3(x,.45f,z),new Vector3(x,1.5f,z-.5f),new Vector3(x,2.6f,z-1.5f)},.19f,8);root.Tube(new[]{new Vector3(x,1.1f,z-.1f),new Vector3(x,1.75f,z+.8f),new Vector3(x,2.5f,z+1.5f)},.085f,8);}
        }
        static void RefineVisuals(Scene scene,Receipt report)
        {
            if(File.Exists(Doc+"/VisualRefinement.json"))throw new IOException("Visual refinement already applied; inspect instead of repeating");
            var before=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var state=All<FirstLamentRoomArt>(scene).Single();LimitLights(state);var floor=new[]{new Geometry(),new Geometry(),new Geometry()};foreach(var cell in FirstLamentLayout.Cells().Where(c=>c.y<=10))CellFloor(cell,floor);for(int i=0;i<3;i++)floor[i].Replace("Flagstones_"+i);var roots=new Geometry();FillRoots(roots);roots.Replace("CreepingRoots");
            void Color(string name,UnityEngine.Color color){var m=AssetDatabase.LoadAssetAtPath<Material>(Art+"/"+name+".mat");m.SetColor("_BaseColor",color);EditorUtility.SetDirty(m);}
            Color("Floor_A",new Color(.48f,.50f,.41f));Color("Floor_B",new Color(.44f,.46f,.37f));Color("Floor_C",new Color(.53f,.53f,.44f));Color("RuinsLimestone",new Color(.52f,.55f,.45f));Color("DampEarth",new Color(.26f,.28f,.20f));
            var sap=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Sap.mat");sap.SetColor("_BaseColor",new Color(.28f,.35f,.10f));sap.SetColor("_EmissionColor",new Color(.05f,.08f,.01f));sap.SetFloat("_Smoothness",.38f);sap.SetFloat("_EnvironmentReflections",0);sap.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");EditorUtility.SetDirty(sap);
            var bark=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Roots.mat");bark.SetTextureScale("_BaseMap",new Vector2(8,.7f));EditorUtility.SetDirty(bark);
            state.VisualRoot.transform.Find("Dressing_FLP_00").position=new Vector3(-8,2.8f,17.8f);
            state.AuthoredTriangles=state.VisualRoot.GetComponentsInChildren<MeshFilter>().Where(f=>AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(Art+"/")).Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);report.authoredTriangles=state.AuthoredTriangles;report.reusedTriangles=state.ReusedTriangles;report.collidersBefore=before.Count;report.collidersAfter=All<Collider>(scene).Count();if(before.Any(r=>r.Key==null||EditorJsonUtility.ToJson(r.Key)!=r.Value)||report.collidersBefore!=report.collidersAfter)throw new InvalidOperationException("Visual refinement may not change physics");AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/VisualRefinement.json",JsonUtility.ToJson(report,true));
        }
        static void AddReadingSpot(FirstLamentRoomArt state)
        {
            if(state.VisualRoot.transform.Find("MuralReadingSpot")!=null)throw new IOException("Reading spot already exists");
            var glyph=new Geometry();Vector3 center=VeldrathDungeonDefinition.Load(0).MuralPosition+Vector3.up*.007f;
            for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32,b=(i+1)*Mathf.PI*2/32;var p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var q=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));glyph.Quad(center+p*.49f,center+q*.49f,center+q*.55f,center+p*.55f);}
            state.AuthoredTriangles+=glyph.Save("MuralReadingSpot",state.VisualRoot.transform,AssetDatabase.LoadAssetAtPath<Material>(Art+"/MuralInlay.mat"));
        }
    }
}
