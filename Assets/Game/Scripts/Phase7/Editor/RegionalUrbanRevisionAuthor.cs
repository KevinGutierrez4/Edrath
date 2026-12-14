using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    // A repeatable, versioned art integration. Vendor files, campaign IDs and old art remain intact.
    public static class RegionalUrbanRevisionAuthor
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002";
        const string Evidence="Docs/Phase9/Evidence/UrbanRevision_20261122_01";
        const string Kit="Assets/EmaceArt/Slavic World Free/Prefabs/";
        static readonly Vector2[] Centres={new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};
        static Scene scene;
        static VeldrathGround ground;
        static VeldrathRegionalRoadNetwork roads;
        static readonly Dictionary<Material,Material> Materials=new Dictionary<Material,Material>();
        static readonly List<VeldrathSettlementContent.Building> Buildings=new List<VeldrathSettlementContent.Building>();
        static readonly List<Vector2> Gates=new List<Vector2>();
        [Serializable] sealed class Receipt
        {
            public bool success;public int[] houses;public int walls,gates,props,grass,batches,relocatedTrees,relocatedPlants,waterArms;
            public string waterShader,error,sceneMode;public float bakeSeconds;public string[] materials;
        }
        static GameObject Go(string name,Transform parent=null)
        {
            var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);if(parent!=null)go.transform.SetParent(parent,false);return go;
        }
        static T One<T>()where T:Component=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
        static float RoadGap(Vector2 p)
        {
            float gap=float.MaxValue;foreach(var route in roads.Routes)for(int i=1;i<route.Points.Length;i++)
            {var a=XZ(route.Points[i-1]);var v=XZ(route.Points[i])-a;gap=Mathf.Min(gap,Vector2.Distance(p,a+v*Mathf.Clamp01(Vector2.Dot(p-a,v)/Mathf.Max(.001f,v.sqrMagnitude))));}return gap;
        }
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static bool RiverClear(Vector2 p,float margin)=>!ground.RegionalSurface.RiverTerrain.Nearest(p,out _,out float d)||d>margin;
        static Material Adapt(Material source)
        {
            if(source==null)throw new InvalidDataException("Missing source material.");if(Materials.TryGetValue(source,out var found))return found;
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Urban_"+source.name,enableInstancing=true};
            Texture texture=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):null;
            if(texture!=null)material.SetTexture("_BaseMap",texture);
            Color tint=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white;
            material.SetColor("_BaseColor",tint*new Color(.82f,.85f,.80f,1));material.SetFloat("_Smoothness",.08f);
            if(source.HasProperty("_BumpMap")&&source.GetTexture("_BumpMap")!=null){material.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));material.EnableKeyword("_NORMALMAP");}
            if(source.HasProperty("_Mode")&&source.GetFloat("_Mode")==1){material.SetFloat("_AlphaClip",1);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;}
            string path=Folder+"/Materials/"+Materials.Count+"_"+material.name+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing!=null){Object.DestroyImmediate(material);material=existing;}else AssetDatabase.CreateAsset(material,path);Materials.Add(source,material);return material;
        }
        static GameObject Model(Transform parent,string path,Vector3 position,float yaw,float width,string name,bool collision)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+path);if(prefab==null)throw new FileNotFoundException(path);
            var root=Go(name,parent);root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.identity;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);model.transform.SetParent(root.transform,false);
            // A wrapper owns scale and material overrides; the publisher prefab and its LOD structure are preserved.
            Bounds bounds=default;bool first=true;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);renderer.sharedMaterials=renderer.sharedMaterials.Select(Adapt).ToArray();}
            if(first)throw new InvalidDataException("No visible source mesh: "+path);
            float scale=width/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;
            model.transform.localPosition=new Vector3(-bounds.center.x*scale,-bounds.min.y*scale,-bounds.center.z*scale);root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,yaw,0);
            foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=0;t.gameObject.isStatic=true;}
            if(collision){var proxy=Go("Collision",root.transform).AddComponent<BoxCollider>();proxy.gameObject.layer=0;proxy.center=new Vector3(0,Mathf.Max(1,bounds.size.y*scale*.42f),0);proxy.size=new Vector3(bounds.size.x*scale*.87f,Mathf.Max(2,bounds.size.y*scale*.84f),bounds.size.z*scale*.87f);}
            return root;
        }
        public static void InspectContext()
        {
            var entries=new List<string>();for(int i=0;i<SceneManager.sceneCount;i++){var s=SceneManager.GetSceneAt(i);entries.Add(s.path+" dirty="+s.isDirty+" roots="+s.rootCount);}
            var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/IgniteCoders/Simple Water Shader/Resources/Water_mat_02.mat");
            entries.Add("Water shader="+water.shader.name+" supported="+water.shader.isSupported);
            var shader=water.shader;for(int i=0;i<shader.GetPropertyCount();i++)entries.Add(shader.GetPropertyName(i)+" : "+shader.GetPropertyDescription(i)+" : "+shader.GetPropertyType(i));
            File.WriteAllLines(Evidence+"/LiveContext.txt",entries);
        }
        public static void Capture()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=One<VeldrathGround>();
                var go=Go("Transient urban diagnostic camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.17f,.16f);camera.nearClipPlane=.1f;camera.farClipPlane=450;camera.fieldOfView=52;camera.aspect=16f/9;
                RenderSettings.fog=false; // Readability only in memory. No scene or production camera is saved.
                foreach(var grass in Object.FindObjectsByType<VeldrathGrassBatch>())grass.RenderDistance=160;
                for(int town=0;town<2;town++)
                {
                    var centre=ground.At(Centres[town]);camera.transform.position=centre+new Vector3(62,72,-78);camera.transform.LookAt(centre+Vector3.up*2);
                    VeldrathCapture.Render(camera,Evidence+"/City"+(town+1)+"-overview03.png",1600,900);
                    camera.transform.position=centre+new Vector3(3,4,-15);camera.transform.LookAt(centre+new Vector3(3,3,14));VeldrathCapture.Render(camera,Evidence+"/City"+(town+1)+"-street03.png",1600,900);
                }
                var net=ground.RegionalSurface.RiverTerrain;var bridge=net.Bridges[0];var target=(bridge.Left[bridge.Left.Length/2]+bridge.Right[bridge.Right.Length/2])*.5f;
                camera.transform.position=target+new Vector3(18,13,-22);camera.transform.LookAt(target);VeldrathCapture.Render(camera,Evidence+"/StoreWaterAndGrass03.png",1600,900);
                File.WriteAllText(Evidence+"/DiagnosticCaptureScope.txt","Authored scene, temporary camera only; fog disabled and foliage distance160 in memory for geometry inspection. Production camera, fog, shaders and project settings unchanged. These are diagnostic art views, not native gameplay screenshots.");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void Refine()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();Materials.Clear();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=One<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
                var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");var cities=GameObject.Find("VeldrathStoreCities");
                foreach(var spec in data.Buildings)
                {
                    int index=int.Parse(spec.Id.Substring(spec.Id.LastIndexOf("Building",StringComparison.Ordinal)+8))-1;if(index%5!=2&&index%5!=3)continue;
                    var root=GameObject.Find(spec.Id);foreach(Transform child in root.transform)child.gameObject.SetActive(false);
                    Model(root.transform,"Town/Building/EA03_Town_House_Comp_03c_PRE.prefab",spec.Position,spec.Yaw,8.8f,"GroundedStoreVariant",true);
                }
                foreach(var group in cities.GetComponentsInChildren<LODGroup>())
                {var lods=group.GetLODs();for(int i=0;i<lods.Length;i++)lods[i].screenRelativeTransitionHeight=i==lods.Length-1?.002f:Mathf.Lerp(.22f,.05f,i/(float)Mathf.Max(1,lods.Length-1));group.SetLODs(lods);group.RecalculateBounds();}
                var pavement=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="CityLanesStone"};pavement.SetColor("_BaseColor",new Color(.31f,.32f,.29f));pavement.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(pavement,Folder+"/CityLanesStone.mat");
                for(int town=0;town<2;town++)
                {
                    var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();var c=Centres[town];
                    for(int z=-50;z<50;z++)for(int x=-50;x<50;x++)
                    {
                        var p=c+new Vector2(x+.5f,z+.5f);float r=Vector2.Distance(p,c);bool lane=r<11||Mathf.Abs(r-44)<1.4f||Mathf.Abs(Mathf.Repeat(x+.5f,12)-6)<1.4f||Mathf.Abs(Mathf.Repeat(z+.5f,12)-6)<1.4f;
                        if(!lane||r>49||!RiverClear(p,12)||!ground.RegionalSurface.TrySample(p,out _)||data.Buildings.Any(b=>b.Settlement==town&&Vector2.Distance(XZ(b.Position),p)<5.5f)||RoadGap(p)<3)continue;
                        int n=vertices.Count;foreach(var d in new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}){var v=ground.At(c+new Vector2(x,z)+d)+Vector3.up*.025f;vertices.Add(v);uv.Add(XZ(v));}triangles.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                    }
                    var mesh=new Mesh{name="CityStreetNetwork"+town};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.triangles=triangles.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/CityStreetNetwork"+town+".asset");var streets=Go(mesh.name,cities.transform);streets.AddComponent<MeshFilter>().sharedMesh=mesh;streets.AddComponent<MeshRenderer>().sharedMaterial=pavement;
                    foreach(var b in data.Buildings.Where(b=>b.Settlement==town).Take(12))
                    {var p=XZ(b.Position)+new Vector2(5,0);if(RoadGap(p)>4&&RiverClear(p,12)){Model(cities.transform,"Prop/Container/EA03_Prop_Container_Barrel_01d_PRE.prefab",ground.At(p),0,.75f,"StoreCourtyardBarrel",true);}}
                    foreach(var offset in new[]{new Vector2(-8,-2),new Vector2(8,-2)})Model(cities.transform,"Prop/Furniture/EA03_Prop_Town_Bench_01a_PRE.prefab",ground.At(c+offset),90,1.8f,"StorePlazaBench",true);
                }
                var water=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/StoreVeldrathWater.mat");var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/StoreWaterNoDepth.shadergraph");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidDataException("Compatible water variant required.");water.shader=shader;EditorUtility.SetDirty(water);
                var nav=One<NavMeshSurface>();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/RefinedCityNavigation.asset");
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("City refinement save failed.");AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/Refinement01.json","{\"success\":true,\"scope\":\"Grounded house variants, local LOD thresholds, walkable lanes/plazas, store props, depth-independent derived water graph; original assets and camera unchanged\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void FinalizeWalls()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);int count=0;
                foreach(var wall in GameObject.Find("VeldrathStoreCities").GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("StoreCityWall_")))
                {
                    int town=int.Parse(wall.name.Split('_')[1]);var offset=XZ(wall.position)-Centres[town];wall.rotation=Quaternion.Euler(0,-Mathf.Atan2(offset.y,offset.x)*Mathf.Rad2Deg-90,0);count++;
                }
                var nav=One<NavMeshSurface>();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/CityNavigation_v003.asset");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Wall integration save failed.");AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/WallsFinalized.json","{\"success\":true,\"tangentWallSegments\":"+count+"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void IntegratePhysicalCity()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=One<VeldrathGround>();var nav=One<NavMeshSurface>();var cities=GameObject.Find("VeldrathStoreCities");
                cities.transform.SetParent(nav.transform,true); // This existing surface explicitly collects its CHILDREN, not all scene objects.
                foreach(var t in cities.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0; // Existing ground/navigation mask; no global layer change.
                var net=ground.RegionalSurface.RiverTerrain;
                foreach(var arm in net.Arms)
                {
                    var filter=GameObject.Find("River_"+arm.Id).GetComponent<MeshFilter>();var mesh=new Mesh{name="JoinedRiver_"+arm.Id};var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();float length=0;
                    for(int i=0;i<arm.Points.Length;i++)
                    {
                        var tangent=XZ(arm.Points[Mathf.Min(i+1,arm.Points.Length-1)]-arm.Points[Mathf.Max(0,i-1)]).normalized;var side=new Vector3(-tangent.y,0,tangent.x)*net.WaterHalfWidth;
                        if(i>0)length+=Vector3.Distance(arm.Points[i-1],arm.Points[i]);vertices.Add(arm.Points[i]+side);vertices.Add(arm.Points[i]-side);uv.Add(new Vector2(length*.15f,0));uv.Add(new Vector2(length*.15f,1));
                        if(i>0){int n=i*2;indices.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});}
                    }
                    mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.triangles=indices.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");filter.sharedMesh=mesh;
                }
                var water=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/StoreVeldrathWater.mat");water.SetFloat("Vector1_6269b1025b26473ca8bc61634f34b537",.38f);water.SetFloat("Vector1_687f54e8c371429f86b9eaab0e7dfe3e",.13f);EditorUtility.SetDirty(water);
                var paving=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/CityLanesStone.mat");var mud=AssetDatabase.LoadAssetAtPath<Material>("Assets/EmaceArt/Slavic World Free/Materials/Mud.mat");var texture=mud.GetTexture("_BaseMap");if(texture==null)texture=mud.GetTexture("_MainTex");
                if(texture==null)throw new InvalidDataException("Store town-ground texture required.");paving.SetTexture("_BaseMap",texture);paving.SetTextureScale("_BaseMap",Vector2.one*.32f);paving.SetColor("_BaseColor",new Color(.62f,.60f,.54f));EditorUtility.SetDirty(paving);
                nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/CityNavigation_v004.asset");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Physical city integration save failed.");AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/PhysicalCityIntegration.json","{\"success\":true,\"scope\":\"Store cities parented under existing Children navigation collector; default ground layer retained; new bake, continuous river ribbon meshes and Store mud texture on lanes. No motor, ground heights, bridge or camera changes\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void BakeServiceFootprints()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);var nav=One<NavMeshSurface>();var root=Go("UrbanServiceNavigationReservations",nav.transform);
                foreach(var service in Resources.Load<VeldrathSettlementContent>("F9Settlements").Services)
                {var go=Go("Nav_"+service.Id,root.transform);go.transform.position=service.Position;var volume=go.AddComponent<NavMeshModifierVolume>();volume.center=new Vector3(0,.8f,0);volume.size=new Vector3(1.9f,2,.85f);volume.area=1;}
                nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/CityNavigation_v005.asset");EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Service footprint bake failed.");AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/ServiceNavigationReservations.json","{\"success\":true,\"volumes\":6,\"scope\":\"Nonphysical baked exclusions for the six existing runtime counters; no duplicate service or collider\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void Build()
        {
            var receipt=new Receipt{houses=new int[2],sceneMode="Additive authored scene; empty unsaved session backed up before opening"};
            if(Directory.Exists(Folder))throw new IOException("Urban version already exists; inspect instead of overwriting.");
            Materials.Clear();Buildings.Clear();Gates.Clear();Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();
            var previous=SceneManager.GetActiveScene();
            if(string.IsNullOrEmpty(previous.path))
            {
                if(previous.isDirty||previous.rootCount!=2||!previous.GetRootGameObjects().All(r=>r.name=="Main Camera"||r.name=="Directional Light"))throw new InvalidOperationException("Preserve edited user scene before authoring.");
                const string session="Assets/Game/Diagnostics/EditorSessionBackups/Untitled_20261122_01.unity";
                if(File.Exists(session))throw new IOException("Preserve previous session backup.");Directory.CreateDirectory(Path.GetDirectoryName(session));AssetDatabase.Refresh();
                if(!EditorSceneManager.SaveScene(previous,session))throw new IOException("Cannot preserve empty editor session.");
                File.WriteAllText(Evidence+"/EditorSessionPreserved.txt",session+"\nOnly the unmodified default camera/light scene was saved. No open scene discarded, no foreground activation.");
            }
            scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);
            try
            {
                ground=One<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var data=Resources.Load<VeldrathSettlementContent>("F9Settlements");
                var old=scene.GetRootGameObjects().FirstOrDefault(r=>r.name=="VeldrathSettlements");if(old==null)throw new InvalidDataException("Original settlements required.");old.SetActive(false);old.name="VeldrathSettlements_PreStore_Preserved";
                var root=Go("VeldrathStoreCities");
                var housePaths=new[]{"Town/Building/EA03_Town_House_Comp_01a_PRE.prefab","Town/Building/EA03_Town_House_Comp_02a_PRE.prefab","Town/Building/EA03_Town_House_Comp_03a_PRE.prefab","Town/Building/EA03_Town_House_Comp_03b_PRE.prefab","Town/Building/EA03_Town_House_Comp_03c_PRE.prefab"};
                for(int town=0;town<2;town++)
                {
                    var centre=Centres[town];var district=Go("StoreCity_"+(town+1),root.transform);
                    var lots=new List<Vector2>();for(int x=-36;x<=36;x+=12)for(int z=-36;z<=36;z+=12)lots.Add(centre+new Vector2(x,z));
                    foreach(var p in lots.OrderBy(p=>Vector2.Distance(p,centre)))
                    {
                        if(Vector2.Distance(p,centre)<14||Vector2.Distance(p,centre)>49||RoadGap(p)<9||!RiverClear(p,14)||Vector2.Distance(p,new Vector2(244.6f,26.6f))<10)continue;
                        if(!ground.RegionalSurface.TrySample(p,out _)||Buildings.Any(b=>Vector2.Distance(XZ(b.Position),p)<11))continue;
                        float yaw=Mathf.Abs(p.x-centre.x)>Mathf.Abs(p.y-centre.y)?(p.x>centre.x?90:270):(p.y>centre.y?0:180);
                        int count=receipt.houses[town];var pos=ground.At(p);float width=8.4f+(count%3)*.45f;
                        var spec=new VeldrathSettlementContent.Building{Id="F9Town"+(town+1)+"Building"+(count+1),Settlement=town,Position=pos,Yaw=yaw,Size=new Vector2(width,width)};
                        Model(district.transform,housePaths[count%housePaths.Length],pos,yaw,width,spec.Id,true);Buildings.Add(spec);receipt.houses[town]++;
                        if(receipt.houses[town]>=20)break;
                    }
                    if(receipt.houses[town]<12)throw new InvalidDataException("City has insufficient safe lots: "+town+"/"+receipt.houses[town]);
                    // Stone boundaries leave generous openings wherever a regional road reaches the city.
                    const int segments=80;float radius=54;
                    for(int i=0;i<segments;i++)
                    {
                        float angle=(i+.5f)*Mathf.PI*2/segments;var p=centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                        if(!ground.RegionalSurface.TrySample(p,out _)||!RiverClear(p,14))continue;
                        if(RoadGap(p)<7){Gates.Add(p);receipt.gates++;continue;}
                        Model(district.transform,"Fence/Wall/EA03_Fence_Wall_01b_PRE.prefab",ground.At(p),-angle*Mathf.Rad2Deg,4.4f,"StoreCityWall_"+town+"_"+i,true);receipt.walls++;
                    }
                    foreach(var offset in new[]{new Vector2(-38,-38),new Vector2(38,38)})
                    {
                        var p=centre+offset;if(RoadGap(p)>8&&RiverClear(p,15)&&ground.RegionalSurface.TrySample(p,out _))
                        {Model(district.transform,"Village/Building/Other/EA03_Village_Tover_01a_PRE.prefab",ground.At(p),0,6,"StoreWatchtower",true);receipt.props++;}
                    }
                    // Existing service IDs and transactions remain; only their visual counter is adapted below.
                }
                data.Buildings=Buildings.ToArray();data.Validate();EditorUtility.SetDirty(data);
                MoveForest(receipt);MakeGrass(root.transform,receipt);ApplyWater(receipt);ApplyGround();
                var nav=One<NavMeshSurface>();float start=Time.realtimeSinceStartup;nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();
                if(nav.navMeshData==null)throw new InvalidDataException("City navigation bake failed.");AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/CityNavigation.asset");receipt.bakeSeconds=Time.realtimeSinceStartup-start;
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene,PhaseSevenScenes.Reference))throw new IOException("Unable to save isolated authored scene.");
                AssetDatabase.SaveAssets();receipt.materials=Materials.Values.Select(AssetDatabase.GetAssetPath).ToArray();receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();throw;}
            finally{File.WriteAllText(Evidence+"/UrbanAuthor02.json",JsonUtility.ToJson(receipt,true));if(scene.IsValid())EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }
        static void MoveForest(Receipt receipt)
        {
            var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");var random=new System.Random(92213);var moves=new Dictionary<Vector3,Vector3>();
            foreach(var placement in forest.Placements)
            {
                int town=Array.FindIndex(Centres,c=>Vector2.Distance(c,XZ(placement.Position))<58);if(town<0)continue;var old=placement.Position;bool placed=false;
                for(int trial=0;trial<6000;trial++)
                {
                    float a=(float)random.NextDouble()*Mathf.PI*2,r=65+(float)random.NextDouble()*60;var p=Centres[town]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    if(!ground.RegionalSurface.TrySample(p,out _)||VeldrathRegionalTerrainGrid.InLegacy(p)||RoadGap(p)<(placement.Solid?9:4.2f)||!RiverClear(p,16)||Centres.Any(c=>Vector2.Distance(c,p)<60))continue;
                    if(placement.Solid&&forest.Placements.Any(other=>other.Solid&&(XZ(other.Position)-p).sqrMagnitude<49))continue;
                    var target=ground.At(p);if(!ground.RegionalSurface.TrySample(p+Vector2.right,out float hx)||!ground.RegionalSurface.TrySample(p+Vector2.up,out float hz)||Mathf.Max(Mathf.Abs(hx-target.y),Mathf.Abs(hz-target.y))>.32f)continue;
                    placement.Position=target;moves.Add(old,target);placed=true;if(placement.Solid)receipt.relocatedTrees++;else receipt.relocatedPlants++;break;
                }
                if(!placed)throw new InvalidDataException("Unable to preserve a displaced forest placement.");
            }
            foreach(var batcher in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<VeldrathGrassBatch>(true)))
            {
                if(batcher.Batches==null)continue;
                // Rebucket the existing families after relocation; keep every mesh/material/instance.
                var groups=new Dictionary<string,List<Matrix4x4>>();var templates=new Dictionary<string,VeldrathGrassBatch.Batch>();
                foreach(var batch in batcher.Batches)foreach(var original in batch.Matrices)
                {
                    var matrix=original;var position=(Vector3)matrix.GetColumn(3);if(moves.TryGetValue(position,out var moved)){matrix.SetColumn(3,new Vector4(moved.x,moved.y,moved.z,1));position=moved;}
                    string key=AssetDatabase.GetAssetPath(batch.Mesh)+":"+AssetDatabase.GetAssetPath(batch.Material)+":"+Mathf.FloorToInt(position.x/24)+":"+Mathf.FloorToInt(position.z/24);
                    if(!groups.TryGetValue(key,out var list)){groups[key]=list=new List<Matrix4x4>();templates[key]=batch;}list.Add(matrix);
                }
                batcher.Batches=groups.Select(pair=>{var t=templates[pair.Key];var bounds=new Bounds((Vector3)pair.Value[0].GetColumn(3),Vector3.one*20);foreach(var m in pair.Value)bounds.Encapsulate((Vector3)m.GetColumn(3)+Vector3.up*10);bounds.Expand(16);return new VeldrathGrassBatch.Batch{Mesh=t.Mesh,Material=t.Material,Matrices=pair.Value.ToArray(),Bounds=bounds};}).ToArray();
            }
            foreach(var collider in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CapsuleCollider>(true)))if(moves.TryGetValue(collider.transform.position,out var target))collider.transform.position=target;
            forest.Validate();EditorUtility.SetDirty(forest);
        }
        static void MakeGrass(Transform root,Receipt receipt)
        {
            var mesh=new Mesh{name="StoreGrassCross"};var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int plane=0;plane<2;plane++)
            {var rotation=Quaternion.Euler(0,plane*90,0);int n=vertices.Count;foreach(var v in new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0)})vertices.Add(rotation*v);uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one});triangles.AddRange(new[]{n,n+2,n+1,n+2,n+3,n+1});}
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.triangles=triangles.ToArray();mesh.colors=Enumerable.Repeat(Color.white,8).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/StoreGrassCross.asset");
            var material=new Material(Shader.Find("Edrath/VeldrathFoliageCutout")){name="StoreGroundCover",enableInstancing=true};
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/grass01.tga");if(texture==null)throw new InvalidDataException("Real store grass texture required.");
            material.SetTexture("_MainTex",texture);material.SetColor("_Color",new Color(.62f,.68f,.50f));material.SetFloat("_Cutoff",.4f);material.SetFloat("_WindHeight",1);material.SetFloat("_WindStrength",.035f);AssetDatabase.CreateAsset(material,Folder+"/StoreGroundCover.mat");
            var cells=new Dictionary<Vector2Int,List<Matrix4x4>>();var grid=ground.RegionalSurface;var random=new System.Random(92214);
            for(float z=grid.Origin.y+2;z<grid.Origin.y+grid.CellsZ*grid.Step-2;z+=3.2f)for(float x=grid.Origin.x+2;x<grid.Origin.x+grid.CellsX*grid.Step-2;x+=3.2f)
            {
                var p=new Vector2(x+((float)random.NextDouble()-.5f)*2,z+((float)random.NextDouble()-.5f)*2);
                if(VeldrathRegionalTerrainGrid.InLegacy(p)||!grid.TrySample(p,out _)||!RiverClear(p,10)||RoadGap(p)<4.1f||Centres.Any(c=>Vector2.Distance(c,p)<58))continue;
                var position=ground.At(p);var cell=new Vector2Int(Mathf.FloorToInt(p.x/24),Mathf.FloorToInt(p.y/24));if(!cells.TryGetValue(cell,out var list))cells[cell]=list=new List<Matrix4x4>();
                float height=.32f+(float)random.NextDouble()*.36f;list.Add(Matrix4x4.TRS(position,Quaternion.Euler(0,(float)random.NextDouble()*360,0),new Vector3(.6f+(float)random.NextDouble()*.5f,height,1)));receipt.grass++;
            }
            var go=Go("StoreGroundCoverInstances",root);var grass=go.AddComponent<VeldrathGrassBatch>();grass.RenderDistance=42;
            grass.Batches=cells.Select(pair=>{var bounds=new Bounds((Vector3)pair.Value[0].GetColumn(3),Vector3.one*2);foreach(var m in pair.Value)bounds.Encapsulate((Vector3)m.GetColumn(3));bounds.Expand(2);return new VeldrathGrassBatch.Batch{Mesh=mesh,Material=material,Matrices=pair.Value.ToArray(),Bounds=bounds};}).ToArray();receipt.batches=grass.Batches.Length;
        }
        static void ApplyWater(Receipt receipt)
        {
            var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/IgniteCoders/Simple Water Shader/Resources/Water_mat_02.mat");if(source==null||!source.shader.isSupported||ShaderUtil.ShaderHasError(source.shader))throw new InvalidDataException("Downloaded water graph is not compatible.");
            var water=new Material(source){name="StoreVeldrathWater"};water.SetFloat("Boolean_d3c978b0d14a4f66be175a9b89855be0",0);water.SetFloat("Vector1_7273530c27a34c9f8ee5723b84f96baa",.035f);water.SetColor("Color_36218622185947c6a5ae36366d8e21d8",new Color(.08f,.21f,.23f,.92f));water.SetColor("Color_93e06cd551a5449091bcde90b46765a0",new Color(.32f,.45f,.41f,.2f));AssetDatabase.CreateAsset(water,Folder+"/StoreVeldrathWater.mat");
            foreach(var renderer in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)))if(renderer.name.StartsWith("River_")&&renderer.sharedMaterial!=null&&renderer.sharedMaterial.shader.name=="Edrath/VeldrathRiverWater"){renderer.sharedMaterial=water;receipt.waterArms++;}
            if(receipt.waterArms!=4)throw new InvalidDataException("Preserve the four existing water arms.");receipt.waterShader=source.shader.name;
        }
        static void ApplyGround()
        {
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ALP_Assets/GrassFlowersFREE/Textures/Ground/Grass01_BigUV.png");if(source==null)throw new FileNotFoundException("Downloaded grass ground texture required.");
            var floor=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="StoreForestFloor"};floor.SetTexture("_BaseMap",source);floor.SetTextureScale("_BaseMap",Vector2.one*.24f);floor.SetColor("_BaseColor",new Color(.52f,.56f,.46f));floor.SetFloat("_Smoothness",0);AssetDatabase.CreateAsset(floor,Folder+"/StoreForestFloor.mat");
            foreach(var renderer in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)))
            {var mats=renderer.sharedMaterials;bool changed=false;for(int i=0;i<mats.Length;i++)if(mats[i]!=null&&mats[i].name=="RegionalForestFloor"){mats[i]=floor;changed=true;}if(changed)renderer.sharedMaterials=mats;}
        }
    }
}
