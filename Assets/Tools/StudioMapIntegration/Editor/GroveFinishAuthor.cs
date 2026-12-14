using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static partial class GroveFinishAuthor
    {
        public const string Art="Assets/Game/Art/Phase9GroveFinish_v001";
        public const string Doc="Docs/Phase9/GroveFinish_20261205_01";
        const string Prior="Assets/Game/Art/Phase9DungeonComposition_v001/Materials/";
        static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
        [Serializable]class Receipt{public bool success;public string action,id,utc,error;}
        [Serializable]class Inventory
        {
            public string unity,pipeline,navigation;public int colliders,activeColliders,renderers,triangles,lights;
            public Color ambient,fog;public float fogDensity;public LightRow[] lightRows;
        }
        [Serializable]class LightRow{public string name,type,mode,shadows;public float intensity,range;public Color color;}
        public static void RunBatch()
        {
            string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
            var r=new Receipt{action=Arg("-living-action"),id=Arg("-living-id"),utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Editor required");
                for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scene");
                if(r.action=="apply")Apply();else if(r.action=="refine")Refine();else if(r.action=="audit")Audit(r.id);else if(r.action=="textured")Textured();else if(r.action=="organic")Organic();else if(r.action=="build")GroveFinishBuild.Build(r.id);else throw new IOException("Unknown action");r.success=true;
            }
            catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
        }
        static Inventory Inspect(Scene scene)
        {
            var lights=All<Light>(scene);var nav=All<NavMeshSurface>(scene).Single();
            return new Inventory{unity=Application.unityVersion,pipeline=GraphicsSettings.currentRenderPipeline?.name,navigation=AssetDatabase.GetAssetPath(nav.navMeshData),colliders=All<Collider>(scene).Length,activeColliders=All<Collider>(scene).Count(c=>c.enabled&&c.gameObject.activeInHierarchy),renderers=All<Renderer>(scene).Count(r=>r.enabled&&r.gameObject.activeInHierarchy),triangles=All<MeshFilter>(scene).Where(f=>f.sharedMesh!=null).Sum(f=>f.sharedMesh.triangles.Length/3),lights=lights.Length,ambient=RenderSettings.ambientLight,fog=RenderSettings.fogColor,fogDensity=RenderSettings.fogDensity,lightRows=lights.Select(l=>new LightRow{name=l.name,type=l.type.ToString(),mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),intensity=l.intensity,range=l.range,color=l.color}).ToArray()};
        }
        static float N(float x,float z)=>Mathf.Repeat(Mathf.Sin(x*12.91f+z*78.23f)*43758.54f,1);
        static float Earth(Vector3 p)=>GroveGroundLayout.Earth(p.x,p.z)+.004f;
        static Material Mat(string source,string name,Color tint,float wind=0)
        {
            var m=new Material(AssetDatabase.LoadAssetAtPath<Material>(Prior+source+".mat")){name=name};m.SetColor("_BaseColor",tint);m.SetFloat("_Wind",wind);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;
        }
        sealed partial class Shape
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<int> t=new List<int>();readonly List<Color> colors=new List<Color>();
            public int Triangles=>t.Count/3;
            int V(Vector3 p,Color c){int n=v.Count;v.Add(p);colors.Add(c);return n;}
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint){int n=V(a,tint);V(b,tint);V(c,tint);t.AddRange(new[]{n,n+1,n+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint){Tri(a,b,c,tint);Tri(a,c,d,tint);}
            public void Leaf(Vector3 p,Vector3 direction,float length,float width,Color tint)
            {
                var side=Vector3.Cross(direction,Vector3.up).normalized*width;var tip=p+direction.normalized*length;
                var mid=Vector3.Lerp(p,tip,.46f);mid.y+=length*.12f;
                Tri(p,mid+side,mid,tint);Tri(p,mid,mid-side,tint*.92f);Tri(mid+side,tip,mid,tint);Tri(mid,tip,mid-side,tint*.92f);
            }
            public void Rock(Vector3 p,Vector3 size,float phase)
            {
                const int sides=9;var top=p+Vector3.up*size.y;
                for(int n=0;n<sides;n++)
                {
                    float a=(n+phase)*Mathf.PI*2/sides,b=(n+1+phase)*Mathf.PI*2/sides;
                    Vector3 At(float ang,float y){float w=.8f+.2f*Mathf.Sin(ang*3+phase);return p+new Vector3(Mathf.Cos(ang)*size.x*w,y,Mathf.Sin(ang)*size.z*w);}
                    Vector3 aa=At(a,-.15f),bb=At(b,-.15f),cc=At(b,size.y*.6f),dd=At(a,size.y*.6f);var col=Color.Lerp(new Color(.64f,.7f,.58f),Color.white,N(n,phase));Quad(aa,dd,cc,bb,col);Tri(dd,top,cc,col*.92f);
                }
            }
            public void Branch(Vector3 a,Vector3 b,float radius)
            {
                const int rings=8,sides=7;int start=v.Count;
                for(int j=0;j<rings;j++)
                {
                    float q=j/(float)(rings-1);var p=Vector3.Lerp(a,b,q)+Vector3.up*Mathf.Sin(q*Mathf.PI)*.7f;
                    var axis=(b-a).normalized;var u=Vector3.Cross(axis,Vector3.up).normalized;var w=Vector3.Cross(axis,u).normalized;
                    for(int k=0;k<sides;k++){float ang=k*Mathf.PI*2/sides;V(p+(u*Mathf.Cos(ang)+w*Mathf.Sin(ang))*Mathf.Lerp(radius,.035f,q),Color.white);}
                }
                for(int j=0;j<rings-1;j++)for(int k=0;k<sides;k++){int aa=start+j*sides+k,bb=start+j*sides+(k+1)%sides,cc=bb+sides,dd=aa+sides;t.AddRange(new[]{aa,bb,cc,aa,cc,dd});}
            }
            public MeshRenderer Save(string name,Transform parent,Material material)
            {
                if(v.Count==0||v.Count>150000)throw new IOException("Mesh budget "+name+":"+v.Count);
                var mesh=new Mesh{name=name,indexFormat=v.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetColors(colors);mesh.SetUVs(0,v.Select(p=>new Vector2(p.x,p.z)).ToList());mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");
                var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;return r;
            }
        }
        static void Apply()
        {
            if(File.Exists(Art+"/Materials/ForestFloor.mat"))throw new IOException("Already authored; preserve candidate");
            foreach(string p in new[]{Art,Art+"/Materials",Art+"/Meshes"})Directory.CreateDirectory(p);AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                File.WriteAllText(Doc+"/Before.json",JsonUtility.ToJson(Inspect(scene),true));
                if(All<GroveFinishPresentation>(scene).Any())throw new IOException("Duplicate finish root");
                var go=new GameObject("GroveFinish_v001");var marker=go.AddComponent<GroveFinishPresentation>();var composition=All<DungeonCompositionPresentation>(scene).Single();var cut=composition.Cutaway.ToList();
                var leaf=Mat("C2_LeafMass","DampLeaves",new Color(.64f,.56f,.31f),.018f);
                var fern=Mat("C2_LeafMass","LivingFern",new Color(.35f,.47f,.22f),.028f);
                var bark=Mat("C2_RootBark","CanopyBark",new Color(.72f,.73f,.58f));
                var rock=Mat("C2_Limestone","MossyBoulders",new Color(.58f,.65f,.57f));
                var stone=Mat("C2_ForgottenStone","RootRuins",new Color(.61f,.63f,.53f));
                var forest=Mat("C2_ForestLoam","ForestFloor",Color.white);forest.shader=Shader.Find("Edrath/Veldrath/GroveFinishSurface");if(forest.shader==null)throw new IOException("Forest shader missing");forest.SetTexture("_LitterMap",AssetDatabase.LoadAssetAtPath<Material>(Prior+"C2_RootBark.mat").GetTexture("_BaseMap"));forest.SetFloat("_GroveGround",1);forest.SetFloat("_WorldScale",.35f);marker.GroundMaterial=forest;
                All<GroveGroundPresentation>(scene).Single().transform.Find("SculptedGroundAndRoots/ContinuousSculptedForestSoil").GetComponent<Renderer>().sharedMaterial=forest;
                var water=new Material(forest){name="ShallowRainPools"};water.SetFloat("_GroveGround",0);water.SetFloat("_Wet",1);water.SetColor("_BaseColor",new Color(.18f,.29f,.26f));AssetDatabase.CreateAsset(water,Art+"/Materials/ShallowRainPools.mat");
                var zones=new List<Transform>();var lights=new List<Light>();var effects=new List<ParticleSystem>();var sound=new List<AudioSource>();
                for(int zone=0;zone<4;zone++)
                {
                    var zgo=new GameObject(new[]{"01_LeaflitThreshold","02_RainHollow","03_RootboundRemains","04_WidowBower"}[zone]);zgo.transform.SetParent(go.transform,false);zones.Add(zgo.transform);var center=GroveGroundLayout.Rooms[zone];
                    var litter=new Shape();var ferns=new Shape();var pebbles=new Shape();
                    for(int n=0;n<360;n++)
                    {
                        float a=n*2.39996f+zone,r=4.6f+N(n,zone)*7;var p=center+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                        if(!GroveGroundLayout.Land(p.x,p.z))continue;p.y=Earth(p)+.012f;
                        float len=.12f+N(n+33,zone)*.25f;var dir=new Vector3(Mathf.Cos(a+1.5f),.03f,Mathf.Sin(a+1.5f));
                        litter.Leaf(p,dir,len,len*.22f,Color.Lerp(new Color(.67f,.73f,.48f),Color.white,N(n+7,zone)));marker.Leaves++;
                    }
                    for(int cluster=0;cluster<12;cluster++)
                    {
                        float a=cluster*2.39996f+zone;var p=center+new Vector3(Mathf.Cos(a)*(7.1f+N(cluster,zone)*2),0,Mathf.Sin(a)*6.6f);
                        if(!GroveGroundLayout.Land(p.x,p.z))continue;p.y=Earth(p)-.015f;
                        for(int frond=0;frond<7;frond++)
                        {
                            float ang=frond*Mathf.PI*2/7+cluster;var dir=new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang));float len=.65f+N(frond,cluster)*.45f;
                            for(int k=1;k<6;k++){float q=k/6f;var stem=p+dir*(q*len)+Vector3.up*Mathf.Sin(q*Mathf.PI*.78f)*len*.55f;var side=Vector3.Cross(dir,Vector3.up);float width=len*(1-q)*.29f;ferns.Leaf(stem,side+dir*.35f,width,width*.18f,Color.white);ferns.Leaf(stem,-side+dir*.35f,width,width*.18f,Color.white);}
                        }marker.Ferns++;
                        for(int k=0;k<4;k++){var q=p+new Vector3(N(k,cluster)-.5f,0,N(k+8,cluster)-.5f);q.y=Earth(q)-.045f;pebbles.Rock(q,new Vector3(.13f,.10f,.16f)*(1+N(k+12,cluster)),k);}
                    }
                    marker.AddedTriangles+=litter.Triangles+ferns.Triangles+pebbles.Triangles;
                    litter.Save("LeafDrifts"+zone,zgo.transform,leaf);ferns.Save("FernIslands"+zone,zgo.transform,fern);pebbles.Save("EmbeddedStones"+zone,zgo.transform,rock);
                    
                    for(int n=0;n<4;n++)
                    {
                        var bough=new Shape();var crowns=new Shape();float side=n%2==0?-1:1;
                        var target=center+new Vector3(side*13,0,(n/2==0?-1:1)*7);
                        var tree=All<Transform>(scene).Where(t=>t.name=="Env_05_TwistedDeadTree"&&t.gameObject.activeInHierarchy).OrderBy(t=>(t.position-target).sqrMagnitude).First();
                        var a=tree.position+Vector3.up*(4.2f+(n%2)*.6f);var b=Vector3.Lerp(a,center+Vector3.up*4.8f,.43f)+Vector3.up*.6f;
                        bough.Branch(a,b,.24f);bough.Branch(Vector3.Lerp(a,b,.6f),b+new Vector3(side*.5f,.65f,-1.8f),.13f);marker.CanopyBoughs+=2;
                        for(int k=0;k<75;k++){var p=Vector3.Lerp(a,b,.35f+N(k,n)*.65f)+new Vector3((N(k+4,n)-.5f)*2.8f,(N(k+6,n)-.5f)*.9f,(N(k+8,n)-.5f)*2.4f);float ang=k*2.4f;crowns.Leaf(p,new Vector3(Mathf.Cos(ang),-.2f,Mathf.Sin(ang)),.32f+N(k,n)*.4f,.16f,Color.Lerp(new Color(.59f,.66f,.4f),Color.white,N(k+12,n)));}
                        marker.AddedTriangles+=bough.Triangles+crowns.Triangles;cut.Add(bough.Save("InterlacedBoughs"+zone+"_"+n,zgo.transform,bark));cut.Add(crowns.Save("CanopyLeaves"+zone+"_"+n,zgo.transform,fern));
                    }
                    var pool=new Shape();int pools=zone==1?6:zone==3?3:2;
                    for(int n=0;n<pools;n++)
                    {
                        float a=n*2.4f+zone;var p=center+new Vector3(Mathf.Cos(a)*(5.5f+n*.22f),0,Mathf.Sin(a)*(5.7f+n*.2f));float radius=.65f+N(n,zone)*.9f;
                        for(int k=0;k<24;k++)
                        {
                            Vector3 At(float ang){var q=p+new Vector3(Mathf.Cos(ang)*radius,0,Mathf.Sin(ang)*radius*.53f);q.y=Earth(q)+.018f;return q;}
                            if(!GroveGroundLayout.Land(p.x,p.z))continue;var q=p;q.y=Earth(q)+.018f;pool.Tri(q,At((k+1)*Mathf.PI/12),At(k*Mathf.PI/12),Color.white);
                        }
                    }
                    marker.AddedTriangles+=pool.Triangles;pool.Save("RainPools"+zone,zgo.transform,water);
                    if(zone==2)
                    {
                        var ruins=new Shape();for(int n=0;n<12;n++){var p=center+new Vector3(n%2==0?-9:9,0,-5+n*.85f);p.y=Earth(p)-.09f;ruins.Rock(p,new Vector3(.7f,.25f+(n%3)*.12f,.5f),n);}marker.AddedTriangles+=ruins.Triangles;ruins.Save("RootboundMasonry",zgo.transform,stone);
                    }
                    var lamp=new GameObject("CanopyOpeningLight");lamp.transform.SetParent(zgo.transform,false);lamp.transform.position=center+new Vector3(zone%2==0?-3:4,8,-4);lamp.transform.rotation=Quaternion.Euler(67,zone*31+20,0);var l=lamp.AddComponent<Light>();l.type=LightType.Spot;l.lightmapBakeType=LightmapBakeType.Realtime;l.shadows=LightShadows.None;l.range=17;l.spotAngle=74;l.innerSpotAngle=44;l.intensity=zone==3?2:3.1f;l.color=zone==1?new Color(.63f,.83f,.78f):new Color(.94f,.82f,.57f);lights.Add(l);
                    effects.Add(Particles(zgo.transform,"CanopyLeafFall",center+new Vector3(-3,4,2),leaf,false,zone));effects.Add(Particles(zgo.transform,"SparseRainDrips",center+new Vector3(4,3,-3),null,true,zone));
                    if(zone==1||zone==3)
                    {
                        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Art/Phase9FirstLamentFinish_v001/StoneDrips.wav");if(clip==null||clip.channels!=1)throw new IOException("Existing mono drips required");var g=new GameObject("GroveLocalizedRain");g.transform.SetParent(zgo.transform,false);g.transform.position=center+new Vector3(zone==1?6:-7,1,4);var a=g.AddComponent<AudioSource>();a.clip=clip;a.loop=true;a.playOnAwake=false;a.spatialBlend=1;a.minDistance=1.8f;a.maxDistance=11;a.dopplerLevel=0;a.volume=.035f;a.priority=190;sound.Add(a);
                    }
                }
                var hidden=new List<Renderer>();int index=0;
                foreach(var bank in All<Transform>(scene).Where(t=>t.name=="Env_01_RootBankStraight"&&t.gameObject.activeInHierarchy).ToArray())
                {
                    if(index++%3!=1)continue;
                    var p=bank.position;int zone=Enumerable.Range(0,4).OrderBy(i=>Mathf.Abs(GroveGroundLayout.Rooms[i].z-p.z)).First();var center=GroveGroundLayout.Rooms[zone];var outward=p-center;outward.y=0;outward.Normalize();p+=outward*.5f;p.y=-.14f;
                    foreach(var r in bank.GetComponentsInChildren<Renderer>()){hidden.Add(r);r.enabled=false;}
                    var group=new Shape();for(int n=0;n<4;n++)group.Rock(p+new Vector3((N(n,p.z)-.5f)*1.5f,-.15f,(N(n+4,p.x)-.5f)*1.5f),new Vector3(1.4f+(n%2)*.35f,1.35f+N(n,p.z)*1.35f,1.2f),n+p.x);
                    marker.AddedTriangles+=group.Triangles;cut.Add(group.Save("NaturalRockBoundary"+marker.RockGroups,zones[zone],rock));marker.RockGroups++;
                }
                if(marker.AddedTriangles>100000)throw new IOException("Scenic geometry budget exceeded: "+marker.AddedTriangles);
                foreach(var l in All<Light>(scene).Where(l=>l.type==LightType.Directional))
                {
                    if(l.name=="VeldrathSoftFill"){l.intensity=.28f;l.color=new Color(.66f,.77f,.72f);}
                    else if(l.name=="Directional Light"){l.intensity=.78f;l.color=new Color(.87f,.88f,.72f);RenderSettings.sun=l;}
                }
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.175f,.205f,.17f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.095f,.145f,.12f);RenderSettings.fogDensity=.022f;
                composition.Cutaway=cut.ToArray();marker.HiddenBanks=hidden.ToArray();marker.ZoneRoots=zones.ToArray();marker.CanopyLights=lights.ToArray();marker.Effects=effects.ToArray();marker.LocalAudio=sound.ToArray();
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/After.json",JsonUtility.ToJson(Inspect(scene),true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static ParticleSystem Particles(Transform parent,string name,Vector3 position,Material leaves,bool drops,int zone)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=drops?2.2f:8;main.startSpeed=0;main.startSize=drops?.035f:.09f;main.startColor=drops?new Color(.55f,.73f,.68f,.22f):new Color(.53f,.55f,.25f,.75f);main.maxParticles=drops?14:12;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;main.prewarm=true;
            var emission=ps.emission;emission.rateOverTime=drops?3:.7f;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(8,.2f,8);var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=drops?.01f:.12f;velocity.y=drops?-1.5f:-.33f;velocity.z=.045f;
            var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LivingDungeons_v001/Materials/SoftDust.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;if(drops){renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=2.5f;renderer.velocityScale=.03f;}else
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Art+"/Meshes/FallingLeaf.asset");if(mesh==null){mesh=new Mesh{name="FallingLeaf"};mesh.vertices=new[]{new Vector3(0,-.5f,0),new Vector3(.23f,0,0),new Vector3(0,.5f,0),new Vector3(-.23f,0,0)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.colors=Enumerable.Repeat(Color.white,4).ToArray();mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/FallingLeaf.asset");}
                renderer.sharedMaterial=leaves;renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=mesh;var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=.8f;
            }
            ps.Play();return ps;
        }
        static void Audit(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try{File.WriteAllText(Doc+"/"+id+"-Audit.json",JsonUtility.ToJson(Inspect(scene),true));}
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Refine()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var finish=All<GroveFinishPresentation>(scene).Single();var shader=Shader.Find("Edrath/Veldrath/GroveFinishSurface");if(shader==null)throw new IOException("Finish shader missing");
                foreach(var r in finish.GetComponentsInChildren<MeshRenderer>())
                {
                    if(!r.name.StartsWith("NaturalRockBoundary")&&!r.name.StartsWith("InterlacedBoughs"))continue;
                    r.sharedMaterial.shader=shader;EditorUtility.SetDirty(r.sharedMaterial);r.shadowCastingMode=ShadowCastingMode.On;
                }
                All<GroveGroundPresentation>(scene).Single().transform.Find("SculptedGroundAndRoots/ContinuousSculptedForestSoil").GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Refined.json",JsonUtility.ToJson(Inspect(scene),true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
