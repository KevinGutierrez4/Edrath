using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class CitySliceAuthor
    {
        public const string Folder="Assets/Game/Data/Phase9Veldrath/CitySlice_v001";
        public const string Evidence="Docs/Phase9/Evidence/CitySlice_20261122_01";
        const string Kit="Assets/EmaceArt/Slavic World Free/Prefabs/";
        static readonly Vector2 Centre=new Vector2(249.6f,21.6f);
        static Scene scene;static VeldrathGround ground;static Material palette,stone,edge,wood,iron,glow;
        static GameObject Go(string name,Transform parent=null)
        {var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);if(parent!=null)go.transform.SetParent(parent,false);return go;}
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static Vector3 At(Vector2 offset)=>ground.At(Centre+offset);
        static Material Mat(string name,Color colour,Texture texture=null)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetColor("_BaseColor",colour);m.SetFloat("_Smoothness",.08f);
            if(texture!=null)m.SetTexture("_BaseMap",texture);AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;
        }
        static GameObject Box(Transform parent,string name,Vector3 local,Vector3 size,Material material,bool solid=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(go,scene);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=local;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
        }
        static GameObject Store(Transform parent,string path,Vector3 position,float width,float yaw,string name,bool solid)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Kit+path);if(prefab==null)throw new FileNotFoundException(path);
            var root=Go(name,parent);root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.identity;
            var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);model.transform.SetParent(root.transform,false);
            var renderers=model.GetComponentsInChildren<MeshRenderer>();if(renderers.Length==0)throw new InvalidDataException(path);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            float scale=width/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;model.transform.localPosition=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z)*scale;
            root.transform.position=position;root.transform.rotation=Quaternion.Euler(0,yaw,0);
            foreach(var r in renderers)r.sharedMaterials=r.sharedMaterials.Select(_=>palette).ToArray();foreach(var c in model.GetComponentsInChildren<Collider>())c.enabled=false;
            foreach(var group in model.GetComponentsInChildren<LODGroup>()){var lods=group.GetLODs();for(int i=0;i<lods.Length;i++)lods[i].screenRelativeTransitionHeight=i==lods.Length-1?.002f:.18f/(i+1);group.SetLODs(lods);group.RecalculateBounds();}
            if(solid){var c=root.AddComponent<BoxCollider>();c.center=Vector3.up*bounds.size.y*scale*.42f;c.size=new Vector3(bounds.size.x*.86f,bounds.size.y*.84f,bounds.size.z*.86f)*scale;}
            foreach(var t in root.GetComponentsInChildren<Transform>()){t.gameObject.layer=0;t.gameObject.isStatic=true;}return root;
        }
        static Vector3[] Curve(params Vector2[] controls)
        {
            var points=new List<Vector3>();
            for(int i=0;i<controls.Length-1;i++)for(int step=0;step<12;step++)
            {float t=step/12f;var a=controls[Mathf.Max(0,i-1)];var b=controls[i];var c=controls[i+1];var d=controls[Mathf.Min(controls.Length-1,i+2)];var p=.5f*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);points.Add(At(p));}
            points.Add(At(controls.Last()));return points.ToArray();
        }
        static float Distance(Vector2 p,Vector3[] points)
        {float result=float.MaxValue;for(int i=1;i<points.Length;i++){var a=XZ(points[i-1]);var v=XZ(points[i])-a;result=Mathf.Min(result,Vector2.Distance(p,a+v*Mathf.Clamp01(Vector2.Dot(p-a,v)/Mathf.Max(.001f,v.sqrMagnitude))));}return result;}
        static GameObject Surface(Transform root,string name,List<Vector3> vertices,List<int> indices,Material material)
        {
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetUVs(0,vertices.Select(p=>XZ(p)*.7f).ToList());mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+name+".asset");
            var go=Go(name,root);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;return go;
        }
        static void Plaza(Transform root)
        {
            void Disc(string name,float extra,Material material,float lift)
            {
                const int segments=64,rings=8;var v=new List<Vector3>();var tr=new List<int>();
                for(int ring=0;ring<=rings;ring++)for(int i=0;i<=segments;i++)
                {float angle=i*Mathf.PI*2/segments;float radius=(10.8f+.8f*Mathf.Sin(angle*3)+.45f*Mathf.Cos(angle*5)+extra)*ring/rings;v.Add(At(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius)+Vector3.up*lift);}
                for(int r=0;r<rings;r++)for(int i=0;i<segments;i++){int n=r*(segments+1)+i;tr.AddRange(new[]{n,n+segments+2,n+segments+1,n,n+1,n+segments+2});}
                Surface(root,name,v,tr,material);
            }
            Disc("PlazaMossMortarBorder",.7f,edge,.034f);Disc("PlazaIrregularStone",0,stone,.044f);
        }
        static void Street(Transform root,UrbanLifeDefinition.Street street)
        {
            void Ribbon(string name,float width,Material material,float lift)
            {
                var v=new List<Vector3>();var tr=new List<int>();var points=street.Points;
                for(int i=0;i<points.Length;i++)
                {var tangent=XZ(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;var side=new Vector2(-tangent.y,tangent.x)*width*.5f;foreach(float sign in new[]{1f,-1f})v.Add(ground.At(XZ(points[i])+side*sign)+Vector3.up*lift);if(i>0){int n=i*2;tr.AddRange(new[]{n-2,n,n+1,n-2,n+1,n-1});}}
                Surface(root,name,v,tr,material);
            }
            Ribbon(street.Label+"_SoftShoulder",street.Width+.8f,edge,.034f);Ribbon(street.Label+"_Stone",street.Width,stone,.044f);
        }
        static void PreserveGridOutsideSlice(UrbanLifeDefinition data)
        {
            var filter=GameObject.Find("CityStreetNetwork0").GetComponent<MeshFilter>();var old=filter.sharedMesh;var vertices=old.vertices;var triangles=old.triangles;var keep=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {var p=filter.transform.TransformPoint((vertices[triangles[i]]+vertices[triangles[i+1]]+vertices[triangles[i+2]])/3);bool focal=Vector2.Distance(XZ(p),Centre)<13||data.Streets.Any(s=>Distance(XZ(p),s.Points)<s.Width*.5f+1.3f);if(!focal)keep.AddRange(new[]{triangles[i],triangles[i+1],triangles[i+2]});}
            var mesh=Object.Instantiate(old);mesh.name="PriorGridOutsideQualityReference";mesh.triangles=keep.ToArray();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/PriorGridOutsideSlice.asset");filter.sharedMesh=mesh;
        }
        static void Lantern(Transform parent,Vector2 offset,string name)
        {
            var root=Go(name,parent);root.transform.position=At(offset);
            Box(root.transform,"WoodenPost",new Vector3(0,1.25f,0),new Vector3(.13f,2.5f,.13f),wood,true);
            Box(root.transform,"Bracket",new Vector3(.18f,2.25f,0),new Vector3(.5f,.09f,.09f),iron);
            Box(root.transform,"LanternWarmGlass",new Vector3(.36f,1.99f,0),new Vector3(.2f,.32f,.2f),glow);
            foreach(float y in new[]{1.8f,2.18f})Box(root.transform,"LanternCap",new Vector3(.36f,y,0),new Vector3(.3f,.055f,.3f),iron);
            foreach(float x in new[]{-.12f,.12f})foreach(float z in new[]{-.12f,.12f})Box(root.transform,"LanternCage",new Vector3(.36f+x,1.99f,z),new Vector3(.026f,.38f,.026f),iron);
            var light=Go("LocalWarmLight",root.transform).AddComponent<Light>();light.transform.localPosition=new Vector3(.36f,1.99f,0);light.type=LightType.Point;light.lightmapBakeType=LightmapBakeType.Realtime;light.color=new Color(1,.67f,.36f);light.intensity=4.5f;light.range=9;light.shadows=LightShadows.None;
        }
        static void Sign(Transform root,string label)
        {
            foreach(float x in new[]{-1.15f,1.15f})Box(root,"GroundedSignPost",new Vector3(x,1.21f,.65f),new Vector3(.09f,2.42f,.09f),wood);
            Box(root,"GroundedSignCrossbeam",new Vector3(0,2.43f,.65f),new Vector3(2.6f,.09f,.12f),wood);
            Box(root,"ShopSignWood",new Vector3(0,2.18f,.65f),new Vector3(2.4f,.46f,.12f),wood);
            var go=Go("LegibleServiceLabel",root);go.transform.localPosition=new Vector3(0,2.18f,.573f);var text=go.AddComponent<TextMesh>();text.text=label;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=48;text.characterSize=.04f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color(.9f,.83f,.63f);go.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
        }
        static void ServiceVisuals(Transform root,VeldrathSettlementContent settlements)
        {
            var offsets=new[]{new Vector2(-6.5f,-5),new Vector2(6,7),new Vector2(8,-3)};
            for(int i=0;i<3;i++)
            {
                var s=settlements.Services.Single(v=>v.Id=="campaign:f9:town0:service"+i);s.Position=At(offsets[i]);var service=Go("ServiceArt_"+i);
                if(i==0)
                {
                    Store(service.transform,"Prop/Furniture/EA03_Prop_Tabble_01a_PRE.prefab",Vector3.zero,2.4f,90,"StoreMarketTable",true);
                    Store(service.transform,"Prop/Container/EA03_Prop_Vegetable_Basket_01a_PRE.prefab",new Vector3(-.6f,.77f,0),.45f,0,"ProduceBasket",false);
                    Store(service.transform,"Prop/Container/EA03_Prop_Container_Bag_02a_PRE.prefab",new Vector3(.65f,.77f,0),.42f,20,"SupplyBag",false);
                }
                else
                {
                    var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Resources/InventoryProps/"+(i==1?"Workbench":"Blacksmith")+".prefab");var model=(GameObject)PrefabUtility.InstantiatePrefab(original,scene);model.transform.SetParent(service.transform,false);
                }
                Sign(service.transform,i==0?"SUMINISTROS":i==1?"ARTESAN?A":"HERRER?A");s.Visual=PrefabUtility.SaveAsPrefabAsset(service,Folder+"/Service"+i+".prefab");Object.DestroyImmediate(service);
                var reservation=GameObject.Find("Nav_"+s.Id).GetComponent<NavMeshModifierVolume>();reservation.transform.position=s.Position;reservation.size=new Vector3(i==0?2.5f:2.2f,2.6f,1.15f);
            }
            EditorUtility.SetDirty(settlements);
            Store(root,"Prop/Container/EA03_Prop_Container_Crate_01a_PRE.prefab",At(new Vector2(-8.4f,-5.5f)),.95f,15,"MarketStockCrate",true);
            Store(root,"Prop/Container/EA03_Prop_Container_Barrel_01d_PRE.prefab",At(new Vector2(-8.9f,-7)),.8f,0,"MarketSupplyBarrel",true);
            Store(root,"Prop/Container/EA03_Prop_Container_Crate_02a_PRE.prefab",At(new Vector2(10.4f,-4)),.85f,-15,"WorkshopStock",true);
            Store(root,"Prop/Furniture/EA03_Prop_Stool_01a_PRE.prefab",At(new Vector2(9.8f,-1)),.55f,0,"WorkshopStool",true);
        }
        static void Garden(Transform root)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002/StoreGrassCross.asset");var batcher=Go("CitySliceGardenInstances",root).AddComponent<VeldrathGrassBatch>();var batches=new List<VeldrathGrassBatch.Batch>();var random=new System.Random(22451);
            var centres=new[]{new Vector2(-10,-9),new Vector2(-8,-16),new Vector2(10,9),new Vector2(17,9),new Vector2(29,12),new Vector2(8,-27)};
            for(int patch=0;patch<centres.Length;patch++)
            {
                var material=new Material(Shader.Find("Edrath/VeldrathFoliageCutout")){name="GardenGrass"+patch,enableInstancing=true};material.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ALP_Assets/GrassFlowersFREE/Textures/GrassFlowers/"+(patch%2==0?"grass02":"grassFlower03")+".tga"));material.SetColor("_Color",new Color(.85f,.9f,.72f));material.SetFloat("_Cutoff",.4f);material.SetFloat("_WindHeight",1);material.SetFloat("_WindStrength",.025f);AssetDatabase.CreateAsset(material,Folder+"/"+material.name+".mat");
                var matrices=new List<Matrix4x4>();var bounds=new Bounds(At(centres[patch]),Vector3.one*7);
                for(int i=0;i<24;i++){float a=(float)random.NextDouble()*Mathf.PI*2,r=Mathf.Sqrt((float)random.NextDouble())*1.4f;var p=At(centres[patch]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r);matrices.Add(Matrix4x4.TRS(p,Quaternion.Euler(0,(float)random.NextDouble()*360,0),new Vector3(.6f,.3f+(float)random.NextDouble()*.18f,1)));}
                batches.Add(new VeldrathGrassBatch.Batch{Mesh=mesh,Material=material,Matrices=matrices.ToArray(),Bounds=bounds});
            }
            batcher.Batches=batches.ToArray();batcher.RenderDistance=42;
        }
        static ActorDirectionalArt Bank(string name,CharacterIdentity appearance,PixelGait gait)
        {
            var motions=AssetDatabase.LoadAssetAtPath<PixelMotionSet>("Assets/Game/Art/Phase2PixelMotion/PixelMotion.asset");var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="edrath:city-slice:"+name;AssetDatabase.CreateAsset(bank,Folder+"/"+name+".asset");
            using(var cache=new CosmeticSpriteCache())
            {
                cache.SetIdentity(appearance);int poses=gait==PixelGait.Idle?2:8;
                for(int pose=0;pose<poses;pose++)for(int dir=0;dir<8;dir++)
                {
                    var source=cache.Resolve(motions.Frame(gait,dir,gait==PixelGait.Idle?pose*4:pose),dir);var texture=Object.Instantiate(source.texture);texture.name=name+"_"+pose+"_"+dir;texture.hideFlags=HideFlags.None;texture.filterMode=FilterMode.Point;var sprite=Sprite.Create(texture,source.rect,source.pivot/new Vector2(source.rect.width,source.rect.height),source.pixelsPerUnit,0,SpriteMeshType.FullRect);sprite.name=texture.name;sprite.hideFlags=HideFlags.None;AssetDatabase.AddObjectToAsset(texture,bank);AssetDatabase.AddObjectToAsset(sprite,bank);
                    if(gait==PixelGait.Idle){for(int p=pose;p<8;p+=2)bank.Frames[p*8+dir]=sprite;}else bank.Frames[pose*8+dir]=sprite;
                }
            }
            EditorUtility.SetDirty(bank);return bank;
        }
        static void Residents(UrbanLifeDefinition data)
        {
            var identities=new[]{
                new CharacterIdentity{Name="Habitante del mercado",Skin=2,Face=0,HairStyle=2,HairColor=4,Upper=2,Lower=2,Footwear=1,Belt=2},
                new CharacterIdentity{Name="Vecina del barrio",Skin=1,Face=1,HairStyle=8,HairColor=1,Upper=5,Lower=4,Footwear=1,Cape=1,Scarf=2},
                new CharacterIdentity{Name="Vecino del patio",Skin=0,Face=2,HairStyle=4,HairColor=5,Upper=3,Lower=1,Footwear=2,Belt=1},
                new CharacterIdentity{Name="Habitante del patio",Skin=2,Face=1,HairStyle=6,HairColor=0,Upper=1,Lower=3,Footwear=1,Scarf=1,HeadShape=1}
            };
            var routes=new[]{new[]{new Vector2(-2,-8),new Vector2(4,-8),new Vector2(6,-20),new Vector2(6,-30),new Vector2(6,-17),new Vector2(2,-8)},new[]{new Vector2(2,2),new Vector2(14,5),new Vector2(24,7),new Vector2(30,10),new Vector2(16,8)},new[]{new Vector2(-10,-14)},new[]{new Vector2(-11.3f,-12.7f)}};
            data.Residents=new UrbanLifeDefinition.Resident[4];
            for(int i=0;i<4;i++)
            {
                identities[i].Validate();var idle=Bank("Resident"+i+"Idle",identities[i],PixelGait.Idle);var walk=Bank("Resident"+i+"Walk",identities[i],PixelGait.Walk);var sprite=idle.Frame(0,0);var pixels=sprite.texture.GetPixels32();int low=sprite.texture.height,high=0;
                for(int y=0;y<sprite.texture.height;y++)for(int x=0;x<sprite.texture.width;x++)if(pixels[y*sprite.texture.width+x].a>0){low=Mathf.Min(low,y);high=Mathf.Max(high,y);}
                var positions=new List<Vector3>();foreach(var offset in routes[i]){var p=At(offset);if(!NavMesh.SamplePosition(p,out var hit,.8f,NavMesh.AllAreas))throw new InvalidDataException("Resident route outside baked city: "+offset);positions.Add(hit.position);}
                data.Residents[i]=new UrbanLifeDefinition.Resident{Id="city-slice:resident:"+i,Label=identities[i].Name,Idle=idle,Walk=walk,Scale=(i%2==0?1.72f:1.62f)/((high-low+1)/sprite.pixelsPerUnit),Route=positions.ToArray(),Conversing=i>=2,Speed=i==0?1.12f:.97f,WaitSeconds=3.5f,ConversationFocus=At(routes[i==2?3:2][0])};
            }
        }
        static void LightingReadOnly()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;var settings=pipeline!=null?new SerializedObject(pipeline):null;var mode=settings?.FindProperty("m_AdditionalLightsRenderingMode");var limit=settings?.FindProperty("m_AdditionalLightsPerObjectLimit");
            File.WriteAllText(Evidence+"/LightingBefore.txt","ActivePipeline="+pipeline?.name+"\nAdditionalMode="+mode?.intValue+"\nPerObjectLimit="+limit?.intValue+"\nAmbient="+RenderSettings.ambientLight+"\nFog="+RenderSettings.fog+" density="+RenderSettings.fogDensity+"\nExistingLights="+string.Join(";",Object.FindObjectsByType<Light>().Select(l=>l.name+":"+l.lightmapBakeType+":"+l.intensity))+"\nNo global rendering/fog/camera changes; three bounded local realtime lights with no shadows.");
        }
        public static void Capture()
        {
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=Object.FindAnyObjectByType<VeldrathGround>();var go=Go("Transient slice inspection camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;camera.fieldOfView=52;camera.aspect=16f/9;camera.nearClipPlane=.1f;camera.farClipPlane=200;
                int attempt=Directory.GetFiles(Evidence,"Slice-overview*.png").Length+1;
                camera.transform.position=At(Vector2.zero)+new Vector3(23,22,-29);camera.transform.LookAt(At(Vector2.zero)+Vector3.up);VeldrathCapture.Render(camera,Evidence+"/Slice-overview"+attempt.ToString("00")+".png",1600,900);
                camera.transform.position=At(new Vector2(2,-5))+new Vector3(0,2.8f,-6);camera.transform.LookAt(At(new Vector2(2,1))+Vector3.up);VeldrathCapture.Render(camera,Evidence+"/Slice-plaza"+attempt.ToString("00")+".png",1600,900);
                File.WriteAllText(Evidence+"/DiagnosticCaptureScope.txt","Temporary diagnostic camera, existing scene fog and lighting. Author geometry inspection only: ambient residents and service visuals spawn through the actual campaign and are verified separately in Play/native. No production camera change or saved diagnostic object.");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static void GroundSignage()
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/AgedSignWood.mat");
            for(int i=0;i<3;i++)
            {
                string path=Folder+"/Service"+i+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if(root.transform.Find("GroundedSignCrossbeam")!=null)throw new InvalidOperationException("Sign support already authored.");
                    void Part(string name,Vector3 p,Vector3 size)
                    {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);SceneManager.MoveGameObjectToScene(go,root.scene);go.name=name;go.transform.SetParent(root.transform,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(go.GetComponent<Collider>());}
                    foreach(float x in new[]{-1.15f,1.15f})Part("GroundedSignPost",new Vector3(x,1.21f,.65f),new Vector3(.09f,2.42f,.09f));Part("GroundedSignCrossbeam",new Vector3(0,2.43f,.65f),new Vector3(2.6f,.09f,.12f));
                    root.GetComponentInChildren<TextMesh>().text=i==0?"SUMINISTROS":i==1?"ARTESANÍA":"HERRERÍA";PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/SignageGrounded.json","{\"success\":true,\"signs\":3,\"scope\":\"Two thin grounded timber uprights and crossbeam per sign; original vendor files unchanged. Spanish accents restored\"}");
        }
        public static void Build()
        {
            if(Directory.Exists(Folder))throw new IOException("Preserve existing city reference version.");for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve edited scene before authoring.");var setup=EditorSceneManager.GetSceneManagerSetup();
            Directory.CreateDirectory(Folder);Directory.CreateDirectory(Evidence);AssetDatabase.Refresh();
            try
            {
                scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=Object.FindAnyObjectByType<VeldrathGround>();LightingReadOnly();var nav=Object.FindAnyObjectByType<NavMeshSurface>();var root=Go("F9CityQualitySlice",nav.transform);
                var originalPalette=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002/Materials/0_Urban_EA03_LPNP-Slavika_Colorsheet_v1.mat");palette=new Material(originalPalette){name="LocalShopPalette"};palette.SetColor("_BaseColor",new Color(.96f,.96f,.88f));AssetDatabase.CreateAsset(palette,Folder+"/LocalShopPalette.mat");
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/ColdStoneGrain.asset");stone=Mat("WornPlazaStone",new Color(.96f,.97f,.9f),texture);edge=Mat("MossMortarShoulder",new Color(.52f,.55f,.43f),texture);wood=Mat("AgedSignWood",new Color(.22f,.17f,.11f));iron=Mat("LanternIron",new Color(.08f,.085f,.08f));glow=Mat("WarmLanternGlass",new Color(.8f,.53f,.25f));glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.48f,.12f)*2.5f);EditorUtility.SetDirty(glow);
                var data=ScriptableObject.CreateInstance<UrbanLifeDefinition>();data.Plaza=At(Vector2.zero);data.Streets=new[]{new UrbanLifeDefinition.Street{Label="MarketLane",Width=3.1f,Points=Curve(new Vector2(8,1),new Vector2(16,5),new Vector2(24,7),new Vector2(31,10))},new UrbanLifeDefinition.Street{Label="WorkshopLane",Width=2.6f,Points=Curve(new Vector2(0,-9),new Vector2(5.6f,-15),new Vector2(6.1f,-20),new Vector2(6,-27),new Vector2(5.7f,-34))}};
                PreserveGridOutsideSlice(data);Plaza(root.transform);foreach(var street in data.Streets)Street(root.transform,street);
                var services=Resources.Load<VeldrathSettlementContent>("F9Settlements");ServiceVisuals(root.transform,services);Garden(root.transform);Lantern(root.transform,new Vector2(-10,-4),"MarketLantern");Lantern(root.transform,new Vector2(9,5),"WorkshopLantern");Lantern(root.transform,new Vector2(4.2f,-20),"LaneLantern");
                foreach(var bench in Object.FindObjectsByType<Transform>().Where(t=>t.name=="StorePlazaBench"&&Vector2.Distance(XZ(t.position),Centre)<20).ToArray()){var offset=bench.position.x<Centre.x?new Vector2(-8,1):new Vector2(8,5);bench.position=At(offset);bench.SetParent(root.transform,true);}
                nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();if(nav.navMeshData==null)throw new InvalidDataException("City reference navigation bake failed.");AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/CitySliceNavigation.asset");
                Residents(data);data.Validate();AssetDatabase.CreateAsset(data,"Assets/Game/Resources/F9CitySliceLife.asset");services.Validate();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("City reference save failed.");AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/Author01.json",JsonUtility.ToJson(data,true));File.WriteAllText(Evidence+"/AuthorScope.txt","One irregular stone plaza, two curved secondary lanes, three reused service IDs with distinct existing/store prop art, local lantern lights, six garden patches and four ambient residents. Prior grid removed only inside slice footprint into a new mesh; original retained. No original vendor or protagonist asset edited, no global lighting/fog/URP/camera change. Existing nav collector and inventory transactions remain owners. Human art acceptance pending.");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
