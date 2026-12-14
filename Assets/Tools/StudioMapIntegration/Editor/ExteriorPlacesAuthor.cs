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
    public static class ExteriorPlacesAuthor
    {
        public const string Doc="Docs/Phase9/ExteriorPlaces_20261206_01",Art="Assets/Game/Art/Phase9ExteriorPlaces_v001";
        [Serializable]sealed class Receipt{public string id,action,error;public bool success;}
        public static void RunBatch()
        {
            string Arg(string k){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,k);return i>=0&&i+1<a.Length?a[i+1]:null;}
            var r=new Receipt{id=Arg("-living-id"),action=Arg("-living-action")};
            try{if(Application.unityVersion!="6000.5.5f1"||EditorUtility.scriptCompilationFailed)throw new IOException("Pinned compiled Editor required");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve dirty scenes");if(r.action=="apply")Apply();else if(r.action=="stairs")ExteriorPlacesStairs.Apply();else if(r.action=="weave")Weave();else if(r.action=="supports")Supports();else if(r.action=="refine")Refine();else if(r.action=="audit")Audit(r.id);else if(r.action=="build")ExteriorPlacesBuild.Build(r.id);else throw new IOException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);
        }
        static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
        static void Weave()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=All<DungeonExteriorPlacePresentation>(scene).Single();var bark=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/RootVault.mat");
                foreach(var s in p.Sites)
                {
                    if(s.Root.Find("D"+(s.Index+1)+"_RoofWeave")!=null)throw new IOException("Preserve woven pass");
                    foreach(var t in s.Root.GetComponentsInChildren<Transform>().Where(t=>t.name=="RoofRootIntegration").ToArray()){s.Triangles-=t.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(k=>(int)f.sharedMesh.GetIndexCount(k)/3));t.gameObject.SetActive(false);s.Props--;}
                    float r=s.Index==1?4.9f:s.Index==3?4.4f:4, spring=s.Index==3?4.4f:s.Index==1?2:2.8f;var weave=new Shape();
                    for(int n=0;n<5;n++)
                    {
                        int index=n;weave.Root(t=>{float a=t*Mathf.PI;float x=Mathf.Cos(a)*(r+.5f),y=spring+Mathf.Sin(a)*(r+.5f);float z=-1.1f-index*1.9f+Mathf.Sin(t*5+index)*.27f;return new Vector3(x,y,z);},.14f+index*.026f);
                    }
                    weave.Save("D"+(s.Index+1)+"_RoofWeave",s.Root,bark);s.Triangles+=weave.Triangles;
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Supports()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var p=All<DungeonExteriorPlacePresentation>(scene).Single();if(p.SupportsGrounded)throw new IOException("Preserve grounded pass");var ground=All<VeldrathGround>(scene).Single();
                foreach(var s in p.Sites)
                {
                    var fill=new Shape();foreach(var c in p.Collision.GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="D"+(s.Index+1)+"_Wall"||c.name=="D"+(s.Index+1)+"_RearWall"))
                    {
                        float bottom=c.transform.position.y-c.size.y*.5f;float min=bottom;
                        foreach(float x in new[]{-.5f,0,.5f})foreach(float z in new[]{-.5f,0,.5f}){var at=c.transform.TransformPoint(new Vector3(c.size.x*x,-c.size.y*.5f,c.size.z*z));min=Mathf.Min(min,ground.At(new Vector2(at.x,at.z)).y-.12f);}
                        float depth=bottom-min;if(depth<.04f)continue;var local=s.Root.InverseTransformPoint(new Vector3(c.transform.position.x,bottom-depth*.5f,c.transform.position.z));
                        int rows=Mathf.Max(1,Mathf.CeilToInt(depth/.45f));for(int row=0;row<rows;row++)fill.Box(local+Vector3.up*((row+.5f)*depth/rows-depth*.5f),new Vector3(c.size.x+.015f,depth/rows+.015f,c.size.z+.015f));
                        c.center=Vector3.down*depth*.5f;var size=c.size;size.y+=depth;c.size=size;var obstacle=c.GetComponent<NavMeshObstacle>();obstacle.center=c.center;obstacle.size=size;
                    }
                    var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/"+(s.Index==1?"RootVault":"MossyMasonry")+".mat");fill.Save("D"+(s.Index+1)+"_GroundFollowingFoundations",s.Root,mat);s.Triangles+=fill.Triangles;
                }
                p.SupportsGrounded=true;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        static void Refine()
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                var marker=All<DungeonExteriorPlacePresentation>(scene).Single();var stone=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/MossyMasonry.mat");var bark=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/RootVault.mat");
                foreach(var s in marker.Sites)
                {
                    if(s.Root.Find("D"+(s.Index+1)+"_Tympanum")!=null)throw new IOException("Preserve refined geometry");
                    int i=s.Index;float radius=i==1?4.9f:i==3?4.4f:4, spring=i==3?4.4f:i==1?2:2.8f,length=i==3?14:11;
                    float Top(float x)=>spring+Mathf.Sqrt(Mathf.Max(0,radius*radius-x*x));
                    var cap=new Shape();float start=i==0?4.6f:i==1?5.4f:i==2?4.7f:7.2f;
                    for(float x=-radius+.27f;x<radius;x+=.55f)for(float y=start+.22f;y<Top(x);y+=.45f)cap.Box(new Vector3(x,y,-.52f),new Vector3(.53f,Mathf.Max(.08f,Mathf.Min(.43f,Top(x)-y)),.38f));
                    cap.Save("D"+(i+1)+"_Tympanum",s.Root,i==1?bark:stone);s.Triangles+=cap.Triangles;
                    var back=new Shape();for(float x=-radius+.3f;x<radius;x+=.6f)for(float y=.25f;y<Top(x);y+=.5f)back.Box(new Vector3(x,y,-length),new Vector3(.58f,.49f,.9f));
                    var previous=s.BackWall;s.BackWall=back.Save("D"+(i+1)+"_ArchedRearEnd",s.Root,previous.sharedMaterial);previous.gameObject.SetActive(false);s.Triangles+=back.Triangles-previous.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3;
                    // Reused low roots sit partly inside the roof, breaking the smooth barrel silhouette.
                    foreach(float side in new[]{-1f,1})for(int n=0;n<3;n++)
                    {
                        var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_06_RootLow.prefab"),scene);g.name="RoofRootIntegration";g.transform.SetParent(s.Root,false);g.transform.localRotation=Quaternion.Euler(0,side*28+n*47,0);foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);g.transform.localScale*=4.6f/Mathf.Max(b.size.x,b.size.z);b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);var p=s.Root.TransformPoint(new Vector3(side*2.1f,Top(2.1f)-.4f,-1.5f-n*3.2f));g.transform.position+=new Vector3(p.x-b.center.x,p.y-b.min.y,p.z-b.center.z);var lod=g.GetComponent<LODGroup>();if(lod!=null)lod.RecalculateBounds();s.Props++;s.Triangles+=g.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(k=>(int)f.sharedMesh.GetIndexCount(k)/3));
                    }
                }
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(marker,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        sealed class Shape
        {
            public readonly List<Vector3> V=new List<Vector3>();readonly List<int>T=new List<int>();public int Triangles=>T.Count/3;
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int n=V.Count;V.AddRange(new[]{a,b,c,d});T.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
            public void Root(Func<float,Vector3> curve,float radius)
            {
                const int steps=40,sides=9;int start=V.Count;
                for(int k=0;k<steps;k++){float t=k/(float)(steps-1);var axis=(curve(Mathf.Min(1,t+.01f))-curve(Mathf.Max(0,t-.01f))).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;var w=Vector3.Cross(axis,u);for(int n=0;n<sides;n++){float a=n*Mathf.PI*2/sides;V.Add(curve(t)+(u*Mathf.Cos(a)+w*Mathf.Sin(a))*radius*(.8f+.15f*Mathf.Sin(t*17)));}}
                for(int k=0;k<steps-1;k++)for(int n=0;n<sides;n++){int a=start+k*sides+n,b=start+k*sides+(n+1)%sides,c=b+sides,d=a+sides;T.AddRange(new[]{a,b,c,a,c,d});}
            }
            public void Box(Vector3 p,Vector3 size,float yaw=0)
            {
                var h=size*.5f;var q=Quaternion.Euler(0,yaw,0);Vector3 A(float x,float y,float z)=>p+q*new Vector3(x*h.x,y*h.y,z*h.z);
                Quad(A(-1,-1,1),A(1,-1,1),A(1,1,1),A(-1,1,1));Quad(A(1,-1,-1),A(-1,-1,-1),A(-1,1,-1),A(1,1,-1));Quad(A(1,-1,1),A(1,-1,-1),A(1,1,-1),A(1,1,1));Quad(A(-1,-1,-1),A(-1,-1,1),A(-1,1,1),A(-1,1,-1));Quad(A(-1,1,1),A(1,1,1),A(1,1,-1),A(-1,1,-1));Quad(A(-1,-1,-1),A(1,-1,-1),A(1,-1,1),A(-1,-1,1));
            }
            public void Vault(float radius,float spring,float length,float front)
            {
                Vector3 P(float a,float r,float z)=>new Vector3(Mathf.Cos(a)*r,spring+Mathf.Sin(a)*r,z);
                const int slices=32,rings=6;for(int k=0;k<rings;k++)for(int n=0;n<slices;n++)
                {float a=n*Mathf.PI/slices,b=(n+1)*Mathf.PI/slices,z=front-k*length/rings,zz=front-(k+1)*length/rings;float r=radius+.45f;Quad(P(a,r,z),P(a,r,zz),P(b,r,zz),P(b,r,z));Quad(P(b,radius,z),P(b,radius,zz),P(a,radius,zz),P(a,radius,z));if(k==0)Quad(P(a,radius,z),P(a,r,z),P(b,r,z),P(b,radius,z));if(k==rings-1)Quad(P(b,radius,zz),P(b,r,zz),P(a,r,zz),P(a,radius,zz));}
            }
            public MeshRenderer Save(string name,Transform parent,Material material)
            {
                var mesh=new Mesh{name=name};if(V.Count>65000)mesh.indexFormat=IndexFormat.UInt32;mesh.SetVertices(V);mesh.SetTriangles(T,0);mesh.SetUVs(0,V.Select(p=>new Vector2(p.x*.3f,(p.y+p.z)*.3f)).ToList());mesh.SetColors(Enumerable.Repeat(Color.white,V.Count).ToList());mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+name+".asset");var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;return renderer;
            }
        }
        static Material Material(string source,string name,Color tint)
        {
            var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9DungeonComposition_v001/Materials/"+source+".mat")){name=name};m.SetColor("_BaseColor",tint);m.SetFloat("_Wind",0);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;
        }
        static void Apply()
        {
            if(Directory.Exists(Art))throw new IOException("Preserve previous exterior candidate");Directory.CreateDirectory(Art+"/Meshes");Directory.CreateDirectory(Art+"/Materials");AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var threshold=All<DungeonThresholdPresentation>(scene).Single();var sectors=All<DungeonExteriorSector>(scene).OrderBy(s=>s.DungeonIndex).ToArray();var ground=All<VeldrathGround>(scene).Single();var root=new GameObject("DungeonExteriorPlaces_v001");var marker=root.AddComponent<DungeonExteriorPlacePresentation>();var collision=new GameObject("PlaceCollision");collision.transform.SetParent(root.transform,false);marker.Collision=collision.transform;
                var stone=Material("C2_ForgottenStone","MossyMasonry",new Color(.72f,.78f,.64f));var bark=Material("C2_RootBark","RootVault",new Color(.65f,.74f,.53f));var darkStone=Material("C2_ForgottenStone","DepthMasonry",new Color(.39f,.46f,.34f));var earth=Material("C2_MoistLoam","RaisedBedSoil",new Color(.52f,.59f,.42f));
                int layer=sectors[0].GetComponentsInChildren<Collider>().First().gameObject.layer;var rows=new List<DungeonExteriorPlacePresentation.Site>();
                for(int i=0;i<4;i++)
                {
                    var entry=threshold.Entries[i];var siteRoot=new GameObject("D"+(i+1)+"_"+new[]{"RootedRuin","ForestThreshold","RuinedNursery","CeremonialPrecinct"}[i]);siteRoot.transform.SetParent(root.transform,false);siteRoot.transform.SetPositionAndRotation(entry.Portal,entry.Root.rotation);var tr=siteRoot.transform;var site=new DungeonExteriorPlacePresentation.Site{Index=i,Root=tr,Portal=entry.Portal,Outward=entry.Outward};rows.Add(site);var reserved=new List<Vector3>(entry.Approach);var xz=VeldrathRegionalLocations.ExteriorXZ(i);reserved.Add(ground.At(xz+new Vector2(-6,-5)));reserved.Add(ground.At(xz+new Vector2(-8.4f,-5)));if(i<3)reserved.Add(ground.At(xz+new Vector2(8,-10)));reserved.Add(entry.Portal+entry.Outward*1.4f);
                    bool Clear(Vector3 local,Vector3 size)
                    {
                        // Match each visual segment and its proxy; breaches preserve existing rest/pickup access.
                        foreach(var p in reserved){var l=tr.InverseTransformPoint(p);float dx=Mathf.Max(0,Mathf.Abs(l.x-local.x)-size.x*.5f),dz=Mathf.Max(0,Mathf.Abs(l.z-local.z)-size.z*.5f);if(Mathf.Sqrt(dx*dx+dz*dz)<1.3f)return false;}return true;
                    }
                    void Proxy(string name,Vector3 local,Vector3 size)
                    {var g=new GameObject("D"+(i+1)+"_"+name);g.transform.SetParent(collision.transform,false);g.transform.SetPositionAndRotation(tr.TransformPoint(local),tr.rotation);g.layer=layer;g.AddComponent<BoxCollider>().size=size;var nav=g.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;nav.size=size;nav.carving=true;}
                    var walls=new Shape();void Wall(Vector3 center,Vector3 size,bool broken=true)
                    {
                        if(!Clear(center,size))return;int nx=Mathf.Max(1,Mathf.CeilToInt(size.x/.85f)),ny=Mathf.Max(1,Mathf.CeilToInt(size.y/.52f)),nz=Mathf.Max(1,Mathf.CeilToInt(size.z/.85f));bool alongX=size.x>size.z;int n=alongX?nx:nz;for(int y=0;y<ny;y++)for(int x=0;x<n;x++)
                        {float q=(x+.5f)/n-.5f;float h=size.y/ny;float top=broken&&y==ny-1?(.65f+.35f*Mathf.Sin(x*2.1f+i)*Mathf.Sin(x*2.1f+i)):1;var p=center+new Vector3(alongX?q*size.x:0,(y+.5f)*h-size.y*.5f,alongX?0:q*size.z);walls.Box(p,new Vector3(alongX?size.x/n-.035f:size.x,h*top-.025f,alongX?size.z:size.z/n-.035f),y%2==0?0:1.2f);}
                        Proxy("Wall",center,size);
                    }
                    float radius=i==1?4.9f:i==3?4.4f:4.0f,spring=i==3?4.4f:i==1?2.0f:2.8f,length=i==3?14:11;
                    // Enclosed volume joins the existing gate. No solid box spans the opening.
                    foreach(float side in new[]{-1f,1})for(int k=0;k<5;k++)Wall(new Vector3(side*(radius+.3f),spring*.5f,-1.2f-k*2),new Vector3(.8f,spring,2));
                    var vault=new Shape();vault.Vault(radius,spring,length,-.35f);site.Roof=vault.Save("D"+(i+1)+"_CoveredVolume",tr,i==1?bark:stone);site.Triangles+=vault.Triangles;
                    // A textured deep rear wall closes the vista, rather than leaving sky behind a doorway.
                    var back=new Shape();for(int y=0;y<10;y++)for(int x=0;x<12;x++)back.Box(new Vector3((x-5.5f)*(radius*2/12),y*(spring+radius)/10+.25f,-length),new Vector3(radius*2/12-.02f,(spring+radius)/10+.02f,.9f));site.BackWall=back.Save("D"+(i+1)+"_DeepRearWall",tr,darkStone);site.Triangles+=back.Triangles;
                    for(int x=0;x<5;x++){var p=new Vector3((x-2)*radius*.4f,(spring+radius)*.5f,-length);var size=new Vector3(radius*.4f,spring+radius,.9f);if(Clear(p,size))Proxy("RearWall",p,size);else throw new IOException("Rear wall would block existing use point");}
                    // Architectural wings are walls and rooms, not scattered standalone doors.
                    foreach(float side in new[]{-1f,1})
                    {
                        for(int k=0;k<4;k++)Wall(new Vector3(side*(radius+4.8f),1.1f,-2-k*2.5f),new Vector3(.9f,2.2f,2.5f));
                        for(int k=0;k<3;k++)Wall(new Vector3(side*(radius+1.7f+k*2.3f),1.5f,-10.5f),new Vector3(2.3f,3,.85f));
                        if(i!=1)for(int k=0;k<2;k++)Wall(new Vector3(side*(radius+1.6f+k*2.4f),.9f,1.1f),new Vector3(2.4f,1.8f,.85f));
                    }
                    var wallRenderer=walls.Save("D"+(i+1)+"_ConnectedRuins",tr,i==1?bark:stone);site.Triangles+=walls.Triangles;
                    GameObject Prop(string path,string name,Vector3 local,float width,float yaw=0,bool solid=true)
                    {
                        if(solid&&!Clear(local,new Vector3(width,3,width)))return null;var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null)throw new IOException("Missing reused asset "+path);var g=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);g.name=name;g.transform.SetParent(tr,false);g.transform.localRotation=Quaternion.Euler(0,yaw,0);foreach(var c in g.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);var rs=g.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);g.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);var world=tr.TransformPoint(local);float support=ground.At(new Vector2(world.x,world.z)).y;g.transform.position+=new Vector3(world.x-b.center.x,support+local.y-b.min.y-.12f,world.z-b.center.z);var lod=g.GetComponent<LODGroup>();if(lod!=null)lod.RecalculateBounds();site.Props++;site.Triangles+=g.GetComponentsInChildren<MeshFilter>(true).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));
                        if(solid)Proxy(name,local+Vector3.up*1.2f,new Vector3(width*.72f,2.4f,width*.6f));return g;
                    }
                    string fl="Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/",live="Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/";
                    foreach(float side in new[]{-1f,1})
                    {
                        // Large grounded masses connect the structure to landscape; never cross the approach.
                        Prop(fl+"FLP_29_Boulder.prefab","GroundedRockShoulder",new Vector3(side*(radius+5),-.25f,-5),6.5f,side*27);
                        Prop(fl+"FLP_27_StoneRubble.prefab","WallFootRubble",new Vector3(side*(radius+2),0,2.8f),3.1f,side*48);
                        if(i==1)
                        {for(int k=0;k<3;k++)Prop(live+"01_RootBankStraight.prefab","EntwinedForestBank",new Vector3(side*(radius+1),0,-1-k*4),5.4f,side*90);Prop(live+"06_RootStump.prefab","RootButtress",new Vector3(side*(radius+3),0,2),4.3f,side*18);}
                        else
                        {Prop(fl+"FLP_07_RuinWindow.prefab","RuinWingWindow",new Vector3(side*(radius+3),0,-3),4.5f,side*30);Prop(i==2?live+"07_BurialNiches.prefab":fl+"FLP_08_RuinedPillars.prefab","WingHistory",new Vector3(side*(radius+3),0,-8),4.3f,side*70);}
                    }
                    if(i==1)
                    {
                        foreach(float z in new[]{-2f,-7f})Prop(live+"03_RootCanopyArch.prefab","CoveredRootGallery",new Vector3(0,0,z),radius*2+2,0,false);
                        for(int k=0;k<5;k++)Prop(live+"18_CeilingRoots.prefab","LivingOverheadMass",new Vector3(Mathf.Sin(k*2)*2,5.8f,-1-k*2),4.7f,k*43,false);
                    }
                    if(i==2)
                    {
                        var beds=new Shape();foreach(float side in new[]{-1f,1})for(int k=0;k<2;k++)
                        {var p=new Vector3(side*(radius+7),.35f,5+k*4);if(!Clear(p,new Vector3(3,1,2.5f)))continue;beds.Box(p,new Vector3(3,.6f,2.5f));Proxy("OldGrowingBed",p,new Vector3(3,.6f,2.5f));Prop(fl+"FLP_25_VioletGrowth.prefab","NurseryRegrowth",p+Vector3.up*.4f,2.3f,k*45,false);}
                        beds.Save("D3_NurseryGrowingBeds",tr,earth);site.Triangles+=beds.Triangles;
                    }
                    if(i==3)
                    {
                        foreach(float side in new[]{-1f,1})for(int k=0;k<3;k++)Prop(live+"16_RootColumn.prefab","CeremonialColonnade",new Vector3(side*(radius+3),0,5+k*4.6f),2.0f,k*35+side*15);
                        Prop(live+"15_RootAltar.prefab","SideCeremonialRemains",new Vector3(-12,0,9),4.0f,27);
                    }
                    // Dense foliage clusters around foundations, rather than repeated evenly spaced props.
                    var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");string[] kinds=i==2?new[]{"Mushrooms","WitheredFern","VioletBuds"}:new[]{"WitheredFern","DarkShrub","SmallRoots"};
                    for(int n=0;n<42;n++){float side=n%2==0?-1:1;var p=new Vector3(side*(radius+1.3f+(n%5)*1.1f),0,-10+(n%11)*1.8f);if(!Clear(p,new Vector3(1,1,1)))continue;var item=library.Find(kinds[n%3]);if(item?.Prefab==null)continue;var g=(GameObject)PrefabUtility.InstantiatePrefab(item.Prefab,scene);g.transform.SetParent(tr,false);var world=tr.TransformPoint(p);g.transform.position=ground.At(new Vector2(world.x,world.z));g.transform.localScale*=.8f+(n%4)*.17f;foreach(var c in g.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);}
                    var lamp=new GameObject("D"+(i+1)+"_DepthLight");lamp.transform.SetParent(tr,false);lamp.transform.localPosition=new Vector3(0,2.6f,-3.5f);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=7;light.intensity=i==1?.9f:1.3f;light.shadows=LightShadows.None;light.color=i==1?new Color(.46f,.63f,.43f):new Color(.84f,.72f,.48f);
                    site.StructureBounds=new Bounds(tr.TransformPoint(new Vector3(0,(spring+radius)*.5f,-length*.5f)),new Vector3((radius+8)*2,spring+radius,length+3));
                }
                marker.Sites=rows.ToArray();Physics.SyncTransforms();foreach(var e in threshold.Entries)foreach(var c in marker.Collision.GetComponentsInChildren<Collider>())foreach(var p in e.Approach.Concat(new[]{e.Portal+e.Outward*1.4f}))
                {var q=c.ClosestPoint(new Vector3(p.x,c.bounds.center.y,p.z));if(Vector2.Distance(new Vector2(p.x,p.z),new Vector2(q.x,q.z))<.9f)throw new IOException("Approach blocked "+c.name);}
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(marker,true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        [Serializable]sealed class AuditData{public int sites,solids,triangles,props;public bool shaders;}
        static void Audit(string id)
        {var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var p=All<DungeonExteriorPlacePresentation>(scene).Single();File.WriteAllText(Doc+"/"+id+"-Audit.json",JsonUtility.ToJson(new AuditData{sites=p.Sites.Length,solids=p.Collision.GetComponentsInChildren<Collider>().Length,triangles=p.Sites.Sum(s=>s.Triangles),props=p.Sites.Sum(s=>s.Props),shaders=p.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m!=null&&m.shader.isSupported))},true));}finally{EditorSceneManager.CloseScene(scene,true);}}
    }
}
