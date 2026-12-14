using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static class ExteriorIntegrationAuthor
    {
        public const string Doc="Docs/Phase9/ExteriorIntegration_20261206_01",Art="Assets/Game/Art/Phase9ExteriorIntegration_v001";
        [Serializable]sealed class Receipt{public string id,action,error;public bool success;}
        public static void RunBatch()
        {
            string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
            var r=new Receipt{id=Arg("-living-id"),action=Arg("-living-action")};
            try{if(Application.unityVersion!="6000.5.5f1"||EditorUtility.scriptCompilationFailed)throw new IOException("Pinned compiled Editor required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scenes");if(r.action=="apply")Apply();else if(r.action=="refine")Refine();else if(r.action=="polish")Polish();else if(r.action=="blend")BlendGround();else if(r.action=="finish")Finish();else if(r.action=="build")ExteriorIntegrationBuild.Build(r.id);else throw new IOException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
        }
        sealed class Shape
        {
            public readonly List<Vector3> V=new List<Vector3>();readonly List<int>T=new List<int>();public int Triangles=>T.Count/3;
            public void Tri(Vector3 a,Vector3 b,Vector3 c){int n=V.Count;V.AddRange(new[]{a,b,c});T.AddRange(new[]{n,n+1,n+2});}
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){Tri(a,b,c);Tri(a,c,d);}
            public void Box(Vector3 p,Vector3 size,float yaw=0)
            {
                var h=size*.5f;var q=Quaternion.Euler(0,yaw,0);Vector3 A(float x,float y,float z)=>p+q*new Vector3(x*h.x,y*h.y,z*h.z);
                Quad(A(-1,-1,1),A(1,-1,1),A(1,1,1),A(-1,1,1));Quad(A(1,-1,-1),A(-1,-1,-1),A(-1,1,-1),A(1,1,-1));Quad(A(1,-1,1),A(1,-1,-1),A(1,1,-1),A(1,1,1));Quad(A(-1,-1,-1),A(-1,-1,1),A(-1,1,1),A(-1,1,-1));Quad(A(-1,1,1),A(1,1,1),A(1,1,-1),A(-1,1,-1));Quad(A(-1,-1,-1),A(1,-1,-1),A(1,-1,1),A(-1,-1,1));
            }
            public void Root(Func<float,Vector3> curve,float radius)
            {
                const int steps=26,sides=7;for(int k=0;k<steps-1;k++)for(int n=0;n<sides;n++)
                {Vector3 P(int j,int side){float t=j/(float)(steps-1);var axis=(curve(Mathf.Min(1,t+.01f))-curve(Mathf.Max(0,t-.01f))).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;if(u.sqrMagnitude<.1f)u=Vector3.right;var w=Vector3.Cross(axis,u);float a=side*Mathf.PI*2/sides;return curve(t)+(u*Mathf.Cos(a)+w*Mathf.Sin(a))*radius*(1-.65f*t);}Quad(P(k,n),P(k,(n+1)%sides),P(k+1,(n+1)%sides),P(k+1,n));}
            }
            public MeshRenderer Save(string name,Transform parent,Material material,bool smooth=false)
            {
                var mesh=new Mesh{name=name};if(V.Count>65000)mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(V);mesh.SetTriangles(T,0);mesh.SetUVs(0,V.Select(p=>new Vector2(p.x*.3f,(p.y+p.z)*.3f)).ToList());mesh.SetColors(Enumerable.Repeat(Color.white,V.Count).ToList());mesh.RecalculateNormals();if(smooth){var sums=new Dictionary<Vector3,Vector3>();var normals=mesh.normals;for(int n=0;n<V.Count;n++){if(!sums.ContainsKey(V[n]))sums[V[n]]=Vector3.zero;sums[V[n]]+=normals[n];}for(int n=0;n<V.Count;n++)normals[n]=sums[V[n]].normalized;mesh.normals=normals;}mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;return renderer;
            }
        }
        static Material Mat(string source,string name,Color tint,float moss=.4f,float wind=0,float wet=0)
        {
            var prior=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9DungeonComposition_v001/Materials/"+source+".mat");if(prior==null)throw new IOException("Missing local material "+source);var m=new Material(prior){name=name};m.shader=Shader.Find("Edrath/Veldrath/ExteriorWeatheredSurface");if(m.shader==null)throw new IOException("Missing shader");m.SetColor("_BaseColor",tint);m.SetFloat("_Wind",wind);m.SetFloat("_Moss",moss);m.SetFloat("_Wet",wet);m.SetFloat("_WorldScale",.54f);m.SetFloat("_GroveGround",0);m.SetFloat("_Cull",0);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;
        }
        static void Apply()
        {
            if(Directory.Exists(Art))throw new IOException("Preserve previous candidate");Directory.CreateDirectory(Art+"/Meshes");Directory.CreateDirectory(Art+"/Materials");AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                T[] All<T>()where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
                var places=All<DungeonExteriorPlacePresentation>().Single();var threshold=All<DungeonThresholdPresentation>().Single();var sectors=All<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();var ground=All<VeldrathGround>().Single();var root=new GameObject("ExteriorIntegrationFinish_v001");var marker=root.AddComponent<ExteriorIntegrationPresentation>();var col=new GameObject("IntegrationCollision");col.transform.SetParent(root.transform,false);marker.Collision=col.transform;int layer=places.Collision.GetComponentInChildren<Collider>().gameObject.layer;
                var soil=Mat("C2_MoistLoam","ErodedSoil",new Color(.85f,.90f,.71f),.18f);var stone=Mat("C2_ForgottenStone","WetMossStone",new Color(.81f,.84f,.7f),.65f);var bark=Mat("C2_RootBark","WeatheredRoots",new Color(.79f,.76f,.6f),.55f,.025f);var path=Mat("C2_ForestLoam","WornForecourt",new Color(.98f,.91f,.74f),.12f);var wet=Mat("C2_MoistLoam","LocalizedDamp",new Color(.46f,.60f,.45f),.2f,0,1);var wood=Mat("C2_RootBark","CarvedWood",new Color(.78f,.62f,.39f),.23f);var brass=Mat("C4_OldBronzeInlay","WornInlay",new Color(.74f,.69f,.39f),.2f);
                var globalReserved=new List<Vector3>();var ext=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");globalReserved.AddRange(ext.Zones.SelectMany(z=>z.Enemies.Select(e=>e.Position)));globalReserved.AddRange(ext.Resources.Select(r=>r.Position));globalReserved.AddRange(Resources.Load<VeldrathSettlementContent>("F9Settlements").Services.Select(s=>s.Position));var rows=new List<ExteriorIntegrationPresentation.Site>();
                foreach(var prior in places.Sites)
                {
                    int i=prior.Index;var entry=threshold.Entries[i];var go=new GameObject("D"+(i+1)+"_IntegratedFinish");go.transform.SetParent(root.transform,false);go.transform.SetPositionAndRotation(prior.Portal,prior.Root.rotation);var tr=go.transform;var visual=new GameObject("VisualAndAmbient");visual.transform.SetParent(tr,false);var s=new ExteriorIntegrationPresentation.Site{Index=i,Root=tr,Visual=visual.transform,Portal=prior.Portal,Outward=prior.Outward};rows.Add(s);var replaced=new List<Renderer>();var winds=new List<Renderer>();var banks=new List<MeshCollider>();var tops=new List<Vector3>();var surfaces=new List<ExteriorIntegrationPresentation.SurfaceChange>();
                    var reserved=new List<Vector3>(sectors[i].WalkPoints);reserved.AddRange(globalReserved);reserved.Add(prior.Portal+prior.Outward*1.4f);var siteXZ=VeldrathRegionalLocations.ExteriorXZ(i);foreach(var off in new[]{new Vector2(-6,-5),new Vector2(-8.4f,-5)})reserved.Add(ground.At(siteXZ+off));if(i<3)reserved.Add(ground.At(VeldrathRegionalLocations.ApothecaryIngredientXZ(i)));
                    float DistanceToSegment(Vector3 p,Vector3 a,Vector3 b){var d=new Vector2(b.x-a.x,b.z-a.z);float t=Mathf.Clamp01(Vector2.Dot(new Vector2(p.x-a.x,p.z-a.z),d)/Mathf.Max(.001f,d.sqrMagnitude));return Vector2.Distance(new Vector2(p.x,p.z),new Vector2(a.x,a.z)+d*t);}
                    bool Clear(Vector3 local,float radius)
                    {var p=tr.TransformPoint(local);if(reserved.Any(r=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(r.x,r.z))<radius+1.8f))return false;for(int n=1;n<sectors[i].WalkPoints.Length;n++)if(DistanceToSegment(p,sectors[i].WalkPoints[n-1],sectors[i].WalkPoints[n])<radius+2)return false;return true;}
                    Vector3 Earth(Vector3 local,float height=0){var p=tr.TransformPoint(local);p=ground.At(new Vector2(p.x,p.z));return tr.InverseTransformPoint(p)+Vector3.up*height;}
                    void Radial(Shape shape,Vector3 center,float rx,float rz,float height,float lift)
                    {
                        Vector3 P(float f,int n){float a=n*Mathf.PI*2/32;float edge=1+.1f*Mathf.Sin(a*3+i)+.06f*Mathf.Sin(a*7);var p=center+new Vector3(Mathf.Cos(a)*rx*f*edge,0,Mathf.Sin(a)*rz*f*edge);return Earth(p,lift+height*Mathf.Pow(1-f*f,2));}
                        for(int ring=0;ring<6;ring++)for(int n=0;n<32;n++){var a=P(ring/6f,n);var b=P(ring/6f,n+1);var c=P((ring+1)/6f,n+1);var d=P((ring+1)/6f,n);shape.Tri(a,b,c);shape.Tri(a,c,d);}
                    }
                    foreach(float side in new[]{-1f,1})for(int n=0;n<3;n++)
                    {
                        var center=new Vector3(side*(9.5f+n*.9f),0,2-n*5.5f);float radius=3.1f+(n%2)*.3f;if(!Clear(center,radius*1.12f))continue;var mound=new Shape();float height=.65f+n*.19f;Radial(mound,center,radius,radius*.74f,height,-.02f);var renderer=mound.Save("D"+(i+1)+"_EarthBank_"+banks.Count,visual.transform,soil,true);var body=new GameObject(renderer.name+"_Support");body.transform.SetParent(col.transform,false);body.transform.SetPositionAndRotation(tr.position,tr.rotation);body.layer=layer;var collider=body.AddComponent<MeshCollider>();collider.sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;banks.Add(collider);tops.Add(tr.TransformPoint(Earth(center,height-.02f)));s.Triangles+=mound.Triangles;
                    }
                    var approach=new Shape();foreach(float side in new[]{-1f,1})Radial(approach,new Vector3(side*3.8f,0,12+i),4.3f,5.5f,0,.067f);Radial(approach,new Vector3(0,0,21),3.8f,4.9f,0,.067f);approach.Save("D"+(i+1)+"_IrregularForecourt",visual.transform,path);s.Triangles+=approach.Triangles;
                    var damp=new Shape();for(int n=0;n<4;n++)Radial(damp,new Vector3((n%2==0?-1:1)*(6.2f+n*.4f),0,4-n*3.4f),.9f+n*.18f,.6f,0,.075f);damp.Save("D"+(i+1)+"_FoundationDamp",visual.transform,wet);s.Triangles+=damp.Triangles;
                    // Break only roof sections from the preceding exterior pass. Openings/physics are retained.
                    if(i!=1)
                    {
                        var source=prior.Roof.GetComponent<MeshFilter>().sharedMesh;var verts=source.vertices;var indices=source.triangles;var broken=new Shape();
                        for(int n=0;n<indices.Length;n+=3){var p=(verts[indices[n]]+verts[indices[n+1]]+verts[indices[n+2]])/3;bool missing=(p.z< -2.1f&&p.z> -6.3f&&p.x>1.2f&&p.y>5.1f)||(p.z< -7&&p.x< -1.4f&&p.y>5.4f);if(!missing)broken.Tri(verts[indices[n]],verts[indices[n+1]],verts[indices[n+2]]);}
                        broken.Save("D"+(i+1)+"_BrokenVault",visual.transform,stone);s.Triangles+=broken.Triangles;replaced.Add(prior.Roof);
                    }
                    var detail=new Shape();var roots=new Shape();for(int n=0;n<22;n++)
                    {
                        float side=n%2==0?-1:1;var p=new Vector3(side*(4.7f+(n%4)*.65f),0,4+(n/4)*1.6f);p=Earth(p,.13f);detail.Box(p,new Vector3(.7f,.18f+(n%3)*.08f,.42f),n*37);
                    }
                    for(int n=0;n<10;n++){float side=n%2==0?-1:1;var a=new Vector3(side*7,0,-1-(n/2)*2);var b=a+new Vector3(side*4.2f,0,1.5f);roots.Root(t=>Earth(Vector3.Lerp(a,b,t)+new Vector3(0,0,Mathf.Sin(t*5+n)*.45f),.06f+.3f*(1-t)),.22f);}
                    detail.Save("D"+(i+1)+"_ApproachRemains",visual.transform,stone);winds.Add(roots.Save("D"+(i+1)+"_GroundRoots",visual.transform,bark));s.Triangles+=detail.Triangles+roots.Triangles;
                    // Apply material variants only to locally authored surfaces, preserving imported UV materials.
                    foreach(var renderer in prior.Root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var before=renderer.sharedMaterials;if(!before.Any(m=>m!=null&&m.shader.name=="Edrath/Veldrath/DungeonWorldSurface"))continue;var after=before.Select(m=>m!=null&&m.shader.name=="Edrath/Veldrath/DungeonWorldSurface"?(m.name.Contains("Root")?bark:stone):m).ToArray();surfaces.Add(new ExteriorIntegrationPresentation.SurfaceChange{Target=renderer,Before=before,After=after});
                    }
                    // A low carved marker replaces the floating black placard, with a unique inlay per region site.
                    var sign=new Shape();float sx=5.7f,sz=3.5f;var signBase=Earth(new Vector3(sx,0,sz));if(!Clear(new Vector3(sx,0,sz),1.0f))signBase=Earth(new Vector3(6.8f,0,4.2f));
                    sign.Box(signBase+Vector3.up*.7f,new Vector3(2.65f,1.4f,.46f),-5);sign.Box(signBase+Vector3.up*.14f,new Vector3(3.05f,.35f,.8f),7);sign.Save("D"+(i+1)+"_CarvedWaymarker",visual.transform,i==1?wood:stone);s.Triangles+=sign.Triangles;
                    var glyph=new Shape();for(int n=0;n<i+2;n++)glyph.Box(signBase+new Vector3(-.55f+n*.32f,1.31f,.31f),new Vector3(.10f,.11f+(n%2)*.08f,.045f),25);glyph.Save("D"+(i+1)+"_WaymarkerInlay",visual.transform,brass);s.Triangles+=glyph.Triangles;
                    s.LabelPosition=tr.TransformPoint(signBase+new Vector3(0,.73f,.31f));s.LabelRotation=Quaternion.LookRotation(-entry.Outward);s.LabelSize=.145f;s.OldSigns=new[]{entry.Root.Find("D"+(i+1)+"_NameStone").gameObject,entry.Root.Find("D"+(i+1)+"_NameBrass").gameObject};s.OldSignProxy=threshold.CollisionRoot.Find("D"+(i+1)+"_SignProxy").GetComponent<Collider>();
                    var signCollider=new GameObject("D"+(i+1)+"_WaymarkerProxy");signCollider.transform.SetParent(col.transform,false);signCollider.transform.SetPositionAndRotation(tr.TransformPoint(signBase+Vector3.up*.7f),tr.rotation);signCollider.layer=layer;signCollider.AddComponent<BoxCollider>().size=new Vector3(2.7f,1.4f,.7f);var nav=signCollider.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;nav.size=new Vector3(2.7f,1.4f,.7f);nav.carving=true;
                    var fx=new List<ParticleSystem>();for(int n=0;n<2;n++)
                    {
                        var emitter=new GameObject(i==1?"WindborneLeaves":i==2?"PollenAirCurrent":"SparseDewAndDust");emitter.transform.SetParent(visual.transform,false);emitter.transform.localPosition=new Vector3(n==0?-4:4,3.5f,-1+n*6);var ps=emitter.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.useAutoRandomSeed=false;ps.randomSeed=(uint)(600+i*3+n);var main=ps.main;main.startLifetime=i==2?6:7;main.startSize=i==1?.09f:.035f;main.startSpeed=0;main.startColor=i==2?new Color(.48f,.53f,.23f,.4f):new Color(.52f,.59f,.30f,.5f);main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.World;main.playOnAwake=false;var emission=ps.emission;emission.rateOverTime=i==2?2.5f:1;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(6,.3f,5);var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=.24f;velocity.y=i==2?.035f:-.34f;velocity.z=.09f;var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LivingDungeons_v001/Materials/SoftDust.mat");renderer.shadowCastingMode=ShadowCastingMode.Off;fx.Add(ps);
                    }
                    var sounds=new List<AudioSource>();foreach(var clipName in i==1?new[]{"RootCreak","AirBed"}:i==2?new[]{"AirBed","StoneDrips"}:new[]{"StoneDrips","RootCreak"})
                    {var audio=new GameObject("Localized"+clipName);audio.transform.SetParent(visual.transform,false);audio.transform.localPosition=new Vector3(sounds.Count==0?-4:4,1,-2);var source=audio.AddComponent<AudioSource>();source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Art/Phase9FirstLamentFinish_v001/"+clipName+".wav");if(source.clip==null||source.clip.channels!=1)throw new IOException("Existing mono source required");source.volume=clipName=="AirBed"?.045f:.025f;source.loop=true;source.playOnAwake=false;source.spatialBlend=1;source.minDistance=2;source.maxDistance=16;source.dopplerLevel=0;source.priority=200;sounds.Add(source);}
                    var lightGo=new GameObject("LocalPathGuidance");lightGo.transform.SetParent(visual.transform,false);lightGo.transform.localPosition=new Vector3(0,4,5);var light=lightGo.AddComponent<Light>();light.type=LightType.Point;light.shadows=LightShadows.None;light.range=9;light.intensity=i==3?1.5f:.8f;light.color=i==2?new Color(.62f,.67f,.45f):new Color(.81f,.78f,.59f);
                    s.Banks=banks.ToArray();s.BankTops=tops.ToArray();s.Replaced=replaced.ToArray();s.Surfaces=surfaces.ToArray();s.Wind=winds.ToArray();s.Effects=fx.ToArray();s.Audio=sounds.ToArray();s.Lights=new[]{light};visual.SetActive(false);
                }
                marker.Sites=rows.ToArray();Physics.SyncTransforms();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(marker,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void BlendGround()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorIntegrationPresentation>()).Single();
                foreach(var s in p.Sites)foreach(string suffix in new[]{"_IrregularForecourt","_FoundationDamp"})
                {
                    var r=s.Visual.Find("D"+(s.Index+1)+suffix).GetComponent<MeshRenderer>();var m=r.sharedMaterial;m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.SetOverrideTag("RenderType","Transparent");m.renderQueue=(int)RenderQueue.Transparent;r.shadowCastingMode=ShadowCastingMode.Off;EditorUtility.SetDirty(m);
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Polish()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorIntegrationPresentation>()).Single();Physics.SyncTransforms();
                foreach(var s in p.Sites)
                {
                    var rest=s.Portal+new Vector3(-6,0,-8);var arrival=s.Portal+s.Outward*12;var keep=new List<MeshCollider>();var tops=new List<Vector3>();
                    for(int n=0;n<s.Banks.Length;n++)
                    {
                        var bank=s.Banks[n];var local=bank.sharedMesh.bounds;var bounds=new Bounds(bank.transform.TransformPoint(local.center),Vector3.zero);
                        for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2)for(int c=-1;c<=1;c+=2)bounds.Encapsulate(bank.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3(a,b,c))));
                        bool blocks=Vector3.Dot(Vector3.ProjectOnPlane(s.BankTops[n]-s.Portal,Vector3.up),Vector3.ProjectOnPlane(rest-s.Portal,Vector3.up))>0;
                        for(int k=0;k<=48;k++){var v=Vector3.Lerp(arrival,rest,k/48f);v.y=bounds.center.y;var near=bounds.ClosestPoint(v);if(Vector3.Distance(near,v)<2){blocks=true;break;}}
                        if(blocks){bank.gameObject.SetActive(false);s.Visual.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh==bank.sharedMesh).gameObject.SetActive(false);}else{keep.Add(bank);tops.Add(s.BankTops[n]);}
                    }
                    if(keep.Count==0)throw new IOException("At least one physical bank retained per site");s.Banks=keep.ToArray();s.BankTops=tops.ToArray();
                    var renderer=s.Visual.Find("D"+(s.Index+1)+"_IrregularForecourt").GetComponent<MeshRenderer>();var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var colors=mesh.colors;
                    for(int n=0;n<colors.Length;n++){var v=mesh.vertices[n];float d=new Vector2(v.x/3.8f,(v.z-21)/4.9f).magnitude;foreach(float side in new[]{-1f,1})d=Mathf.Min(d,new Vector2((v.x-side*3.8f)/4.3f,(v.z-12-s.Index)/5.5f).magnitude);colors[n].a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1.10f,d));}mesh.colors=colors;renderer.shadowCastingMode=ShadowCastingMode.Off;EditorUtility.SetDirty(mesh);
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Refine()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorIntegrationPresentation>()).Single();var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();var prior=UnityEngine.Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();
                foreach(var s in p.Sites)
                {
                    var xz=VeldrathRegionalLocations.ExteriorXZ(s.Index);var restApproach=ground.At(xz+new Vector2(-6,-8));var keep=new List<MeshCollider>();var tops=new List<Vector3>();
                    for(int n=0;n<s.Banks.Length;n++)
                    {
                        var bank=s.Banks[n];var q=bank.bounds.ClosestPoint(new Vector3(restApproach.x,bank.bounds.center.y,restApproach.z));float d=Vector2.Distance(new Vector2(q.x,q.z),new Vector2(restApproach.x,restApproach.z));
                        if(d<1.6f){bank.gameObject.SetActive(false);var r=s.Visual.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh==bank.sharedMesh);r.gameObject.SetActive(false);}else{keep.Add(bank);tops.Add(s.BankTops[n]);}
                    }
                    s.Banks=keep.ToArray();s.BankTops=tops.ToArray();if(!keep.Any())throw new IOException("Preserve at least one physical bank per site");
                    foreach(string suffix in new[]{"_IrregularForecourt","_FoundationDamp"})
                    {
                        var renderer=s.Visual.Find("D"+(s.Index+1)+suffix).GetComponent<MeshRenderer>();renderer.sharedMaterial.SetFloat("_EdgeFade",1);var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;var colors=new Color[vertices.Length];
                        for(int n=0;n<vertices.Length;n++)
                        {
                            float dist=10;var v=vertices[n];
                            if(suffix=="_IrregularForecourt"){foreach(float side in new[]{-1f,1})dist=Mathf.Min(dist,new Vector2((v.x-side*3.8f)/4.3f,(v.z-12-s.Index)/5.5f).magnitude);dist=Mathf.Min(dist,new Vector2(v.x/3.8f,(v.z-21)/4.9f).magnitude);}
                            else for(int k=0;k<4;k++)dist=Mathf.Min(dist,new Vector2((v.x-(k%2==0?-1:1)*(6.2f+k*.4f))/(.9f+k*.18f),(v.z-4+k*3.4f)/.6f).magnitude);
                            float alpha=(suffix=="_IrregularForecourt"?.62f:.55f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,1.08f,dist)));colors[n]=new Color(1,1,1,alpha);
                        }
                        mesh.colors=colors;EditorUtility.SetDirty(mesh);EditorUtility.SetDirty(renderer.sharedMaterial);
                    }
                    s.LabelPosition+=s.Outward*.075f;
                    if(s.Index!=1)
                    {
                        var old=prior.Sites[s.Index].Root.Find("D"+(s.Index+1)+"_Tympanum");if(old!=null&&!s.Replaced.Contains(old.GetComponent<Renderer>()))
                        {
                            s.Replaced=s.Replaced.Concat(new[]{old.GetComponent<Renderer>()}).ToArray();var cap=new Shape();float start=s.Index==3?7.2f:s.Index==2?4.7f:4.6f;
                            for(int x=0;x<13;x++){float xx=(x-6)*.52f;float height=.5f+.5f*(1+Mathf.Sin(x*1.67f+s.Index));for(int y=0;y<Mathf.CeilToInt(height/.32f);y++)cap.Box(new Vector3(xx,start+.16f+y*.32f,-.48f),new Vector3(.49f,.30f,.45f),x%3-1);}
                            cap.Save("D"+(s.Index+1)+"_BrokenParapet",s.Visual,AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/WetMossStone.mat"));s.Triangles+=cap.Triangles;
                        }
                    }
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Finish()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorIntegrationPresentation>()).Single();
                foreach(var s in p.Sites)
                {
                    foreach(var bank in s.Banks)
                    {if(bank.GetComponent<NavMeshObstacle>()!=null)throw new IOException("Preserve finished candidate");var b=bank.sharedMesh.bounds;var nav=bank.gameObject.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;nav.center=b.center;nav.size=b.size;nav.carving=true;}
                    if(s.Index==1)foreach(var fx in s.Effects){var renderer=fx.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9GroveFinish_v001/Meshes/FallingLeaf.asset");if(renderer.mesh==null)throw new IOException("Existing falling leaf mesh required");renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/WeatheredRoots.mat");var main=fx.main;main.startSize=.18f;var rotation=fx.rotationOverLifetime;rotation.enabled=true;rotation.z=.5f;}
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
