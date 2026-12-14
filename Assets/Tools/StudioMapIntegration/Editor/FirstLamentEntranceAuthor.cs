using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildFirstLamentEntrance(string id)=>BuildIntegratedCampaign(id,FirstLamentArchitectureAuthor.EntranceDoc);}
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string EntranceDoc="Docs/Phase9/FirstLamentEntranceImplementation_20261129_02",EntranceArt="Assets/Game/Art/Phase9FirstLamentEntrance_v002";
        [Serializable]sealed class EntranceReceipt{public string id,action,utc,error;public bool success,physicsPreserved,navigationPreserved;public int triangles,renderers;}
        public static string AttachEntranceInEditor(string id)
        {
            var scene=Open();if(All<FirstLamentEntrancePresentation>(scene).Any())throw new IOException("Entrance already attached");
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(EntranceArt+"/FirstLamentReturnEntrance.prefab");if(prefab==null)throw new IOException("Versioned entrance prefab missing");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);var entry=instance.GetComponent<FirstLamentEntrancePresentation>();
            var r=new EntranceReceipt{id=id,action="attach",utc=DateTime.UtcNow.ToString("O"),triangles=entry.Triangles,renderers=instance.GetComponentsInChildren<Renderer>().Length};
            r.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Value==EditorJsonUtility.ToJson(p.Key));r.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));
            if(!r.physicsPreserved||!r.navigationPreserved)throw new IOException("Original physics/navigation changed");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);r.success=true;Directory.CreateDirectory(EntranceDoc+"/Runs");var json=JsonUtility.ToJson(r,true);File.WriteAllText(EntranceDoc+"/Runs/"+id+".json",json);return json;
        }
        [Serializable]sealed class EntranceRayHit{public string name,asset;public float distance;public Vector3 point;}
        public static string FinishEntranceVistaInEditor(string id)
        {
            var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            string texturePath=EntranceArt+"/DistantForest.png";AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.alphaSource=TextureImporterAlphaSource.None;importer.maxTextureSize=1024;importer.mipmapEnabled=true;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);var material=AssetDatabase.LoadAssetAtPath<Material>(EntranceArt+"/DistantMutedForest.mat");material.SetTexture("_BaseMap",texture);material.SetTexture("_EmissionMap",texture);material.SetTextureScale("_BaseMap",Vector2.one);material.SetTextureScale("_EmissionMap",Vector2.one);material.SetTextureOffset("_BaseMap",Vector2.zero);material.SetColor("_BaseColor",new Color(.20f,.25f,.22f));material.SetColor("_EmissionColor",new Color(.55f,.63f,.58f));material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;material.EnableKeyword("_EMISSION");EditorUtility.SetDirty(material);
            var g=new Geo();g.Quad(new Vector3(-1.65f,0,-3.549f),new Vector3(1.65f,0,-3.549f),new Vector3(1.65f,3.7f,-3.549f),new Vector3(-1.65f,3.7f,-3.549f));var mesh=g.Mesh("QuietTransitionBackdrop");mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.zero,Vector2.one,Vector2.up};var asset=AssetDatabase.LoadAssetAtPath<Mesh>(EntranceArt+"/QuietTransitionBackdrop.asset");EditorUtility.CopySerialized(mesh,asset);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);
            var prefabPath=EntranceArt+"/FirstLamentReturnEntrance.prefab";var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();var parent=owner.Architecture.transform;
                parent.Find("ReturnVistaBranches").GetComponent<Renderer>().enabled=false;
                parent.Find("DampEntranceFlagstones").GetComponent<Renderer>().enabled=false;
                var backdrop=parent.Find("QuietTransitionBackdrop").GetComponent<Renderer>();backdrop.shadowCastingMode=ShadowCastingMode.Off;backdrop.receiveShadows=false;
                owner.Triangles=parent.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if(physics.Count!=All<Collider>(scene).Count()||physics.Any(p=>p.Value!=EditorJsonUtility.ToJson(p.Key))||!nav.SequenceEqual(File.ReadAllBytes(Navigation)))throw new IOException("Original physics/navigation changed");
            var r=new EntranceReceipt{id=id,action="vista",utc=DateTime.UtcNow.ToString("O"),success=true,physicsPreserved=true,navigationPreserved=true,triangles=All<FirstLamentEntrancePresentation>(scene).Single().Triangles,renderers=All<FirstLamentEntrancePresentation>(scene).Single().GetComponentsInChildren<Renderer>().Length};var text=JsonUtility.ToJson(r,true);Directory.CreateDirectory(EntranceDoc+"/Runs");File.WriteAllText(EntranceDoc+"/Runs/"+id+".json",text);return text;
        }
        public static string RefineEntranceInEditor(string id)
        {
            var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            var grain=new Texture2D(256,256,TextureFormat.RGBA32,true){name="ExitStoneGrain",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color[256*256];for(int y=0;y<256;y++)for(int x=0;x<256;x++){float a=Mathf.PerlinNoise(x*.035f+31,y*.035f+17),b=Mathf.PerlinNoise(x*.16f+71,y*.16f+29),c=Mathf.PerlinNoise(x*.67f+11,y*.67f+42);float value=.62f+a*.21f+b*.11f+c*.06f;pixels[y*256+x]=new Color(value*.79f,value*.81f,value*.71f);}
            grain.SetPixels(pixels);grain.Apply(true,false);AssetDatabase.CreateAsset(grain,EntranceArt+"/ExitStoneGrain.asset");
            Material M(string n)=>AssetDatabase.LoadAssetAtPath<Material>(EntranceArt+"/"+n+".mat");
            foreach(var name in new[]{"CarvedLimestone","WornEdgeStone","RecessedPassageStone"})
            {var mat=M(name);mat.SetTexture("_BaseMap",grain);mat.SetTextureScale("_BaseMap",Vector2.one*.7f);mat.SetTexture("_BumpMap",null);mat.DisableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",0);mat.SetColor("_BaseColor",name=="RecessedPassageStone"?new Color(.55f,.62f,.55f):new Color(.94f,.96f,.87f));EditorUtility.SetDirty(mat);}
            var bark=M("ConnectedRootBark");bark.SetColor("_BaseColor",new Color(.64f,.67f,.56f));EditorUtility.SetDirty(bark);
            foreach(var name in new[]{"DistantMutedForest","WarmSconceEmbers"})
            {var mat=M(name);mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;mat.EnableKeyword("_EMISSION");if(name=="DistantMutedForest"){mat.SetTexture("_BaseMap",null);mat.SetTexture("_BumpMap",null);mat.DisableKeyword("_NORMALMAP");mat.SetColor("_BaseColor",new Color(.19f,.28f,.25f));mat.SetColor("_EmissionColor",new Color(.18f,.29f,.25f));}EditorUtility.SetDirty(mat);}
            var roots=new Geo();foreach(float side in new[]{-1f,1f})
            {
                TargetRoot(roots,new[]{new Vector3(side*3.65f,.02f,.10f),new Vector3(side*2.90f,.50f,.14f),new Vector3(side*2.91f,2.7f,.16f),new Vector3(side*2.76f,4.25f,-.14f),new Vector3(side*3.05f,5.65f,-.38f)},.44f,side+5);
                TargetRoot(roots,new[]{new Vector3(side*3.9f,.04f,-.20f),new Vector3(side*3.05f,.12f,.10f),new Vector3(side*2.85f,.65f,.16f),new Vector3(side*3.08f,1.8f,-.23f)},.18f,side+9);
                TargetRoot(roots,new[]{new Vector3(side*2.85f,4.25f,-.10f),new Vector3(side*2.1f,5.12f,-.27f),new Vector3(side*.90f,5.20f,-.32f),new Vector3(side*.30f,5.43f,-.40f)},.22f,side+15);
            }
            var rootMesh=roots.Mesh("FloorConnectedDoorRoots");SmoothTarget(rootMesh);var rootAsset=AssetDatabase.LoadAssetAtPath<Mesh>(EntranceArt+"/FloorConnectedDoorRoots.asset");EditorUtility.CopySerialized(rootMesh,rootAsset);UnityEngine.Object.DestroyImmediate(rootMesh);EditorUtility.SetDirty(rootAsset);
            var prefabPath=EntranceArt+"/FirstLamentReturnEntrance.prefab";var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();var parent=owner.Architecture.transform;
                if(parent.Find("ExitCoolPassage")!=null)throw new IOException("Preserve prior refinement");
                var light=new GameObject("ExitCoolPassage");light.transform.SetParent(parent,false);light.transform.localPosition=new Vector3(0,2.2f,-1.6f);var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(.54f,.72f,.66f);lamp.intensity=2.2f;lamp.range=3.5f;lamp.shadows=LightShadows.None;
                var relief=parent.Find("ShallowLeafReliefs").GetComponent<Renderer>();var reliefMat=EntranceMaterial("ReadableLeafRelief",M("WornEdgeStone"),new Color(.68f,.75f,.59f));relief.sharedMaterial=reliefMat;
                var wet=EntranceMaterial("DampThresholdStone",M("WornEdgeStone"),new Color(.65f,.72f,.65f),.36f);var patches=new Geo();
                for(int row=0;row<3;row++)for(int col=0;col<4;col++){float x=-2.2f+col*1.10f,z=.3f+row*.72f;patches.Quad(new Vector3(x+.02f,.019f,z+.02f),new Vector3(x+.05f,.019f,z+.68f),new Vector3(x+1.07f,.019f,z+.65f),new Vector3(x+1.04f,.019f,z+.03f));}
                EntranceSave(patches,"DampEntranceFlagstones",parent,wet);
                var bowls=new Geo();foreach(float side in new[]{-1f,1f})for(int i=0;i<8;i++){float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;Vector3 P(float angle,float radius,float y)=>new Vector3(side*2.16f+Mathf.Cos(angle)*radius,y,.27f+Mathf.Sin(angle)*radius);bowls.Quad(P(a,.12f,1.29f),P(b,.12f,1.29f),P(b,.23f,1.46f),P(a,.23f,1.46f));}
                EntranceSave(bowls,"TwoRecessedBrazierBowls",parent,EntranceMaterial("AgedBrazierIron",M("WornEdgeStone"),new Color(.11f,.13f,.10f),.25f));
                var flame=new Geo();var tip=new Vector3(0,1,0);var a0=new Vector3(-.38f,0,-.3f);var a1=new Vector3(.38f,0,-.3f);var a2=new Vector3(0,0,.4f);flame.Tri(a0,tip,a1);flame.Tri(a1,tip,a2);flame.Tri(a2,tip,a0);flame.Tri(a0,a1,a2);var flameMesh=flame.Mesh("SmallBrazierFlame");AssetDatabase.CreateAsset(flameMesh,EntranceArt+"/SmallBrazierFlame.asset");
                foreach(float side in new[]{-1f,1f})
                {
                    var go=new GameObject(side<0?"EntranceBrazierFlameLeft":"EntranceBrazierFlameRight");go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(side*2.16f,1.43f,.27f);
                    var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.duration=1;main.loop=true;main.playOnAwake=true;main.useUnscaledTime=false;main.maxParticles=12;main.startLifetime=new ParticleSystem.MinMaxCurve(.3f,.55f);main.startSpeed=new ParticleSystem.MinMaxCurve(.18f,.38f);main.startSize=new ParticleSystem.MinMaxCurve(.15f,.30f);main.simulationSpace=ParticleSystemSimulationSpace.Local;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.gravityModifier=-.04f;var emission=ps.emission;emission.rateOverTime=16;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.045f;shape.angle=7;
                    var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(.3f,1),new Keyframe(1,0)));var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=flameMesh;renderer.sharedMaterial=M("WarmSconceEmbers");renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                }
                owner.Triangles=parent.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);if(owner.Triangles>12000)throw new IOException("Preserve bounded entrance geometry");PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            if(physics.Count!=All<Collider>(scene).Count()||physics.Any(p=>p.Value!=EditorJsonUtility.ToJson(p.Key))||!nav.SequenceEqual(File.ReadAllBytes(Navigation)))throw new IOException("Original physics/navigation changed");
            var r=new EntranceReceipt{id=id,action="refine",utc=DateTime.UtcNow.ToString("O"),success=true,physicsPreserved=true,navigationPreserved=true,triangles=All<FirstLamentEntrancePresentation>(scene).Single().Triangles,renderers=All<FirstLamentEntrancePresentation>(scene).Single().GetComponentsInChildren<Renderer>().Length};var text=JsonUtility.ToJson(r,true);Directory.CreateDirectory(EntranceDoc+"/Runs");File.WriteAllText(EntranceDoc+"/Runs/"+id+".json",text);return text;
        }
        public static string InspectEntranceInEditor(string id)
        {
            var scene=Open();var ray=new Ray(new Vector3(0,2.0f,8),Vector3.back);var hits=new System.Collections.Generic.List<EntranceRayHit>();
            foreach(var f in All<MeshFilter>(scene))
            {
                var renderer=f.GetComponent<Renderer>();if(renderer==null||!renderer.enabled||!f.gameObject.activeInHierarchy||f.sharedMesh==null||!renderer.bounds.IntersectRay(ray))continue;
                var copy=f.sharedMesh.isReadable?null:StudioMapIntegrationAuthor.CopyReadable(f.sharedMesh);var mesh=copy!=null?copy:f.sharedMesh;var vertices=mesh.vertices;var tri=mesh.triangles;float nearest=float.MaxValue;
                var origin=f.transform.InverseTransformPoint(ray.origin);var direction=f.transform.InverseTransformVector(ray.direction);
                for(int j=0;j<tri.Length;j+=3){var a=vertices[tri[j]];var e1=vertices[tri[j+1]]-a;var e2=vertices[tri[j+2]]-a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<.000001f)continue;var s=origin-a;float u=Vector3.Dot(s,h)/det;if(u<0||u>1)continue;var q=Vector3.Cross(s,e1);float v=Vector3.Dot(direction,q)/det;if(v<0||u+v>1)continue;float t=Vector3.Dot(e2,q)/det;if(t>=0)nearest=Mathf.Min(nearest,Vector3.Distance(ray.origin,f.transform.TransformPoint(origin+direction*t)));}
                if(nearest<float.MaxValue)hits.Add(new EntranceRayHit{name=f.name,asset=AssetDatabase.GetAssetPath(f.sharedMesh),distance=nearest,point=ray.GetPoint(nearest)});
                if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);
            }
            Directory.CreateDirectory(EntranceDoc+"/Runs");var text="["+string.Join(",",hits.OrderBy(h=>h.distance).Take(12).Select(h=>JsonUtility.ToJson(h)))+"]";File.WriteAllText(EntranceDoc+"/Runs/"+id+"-rays.json",text);return text;
        }
        public static void EntranceRunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];
            Directory.CreateDirectory(EntranceDoc+"/Runs");string file=EntranceDoc+"/Runs/"+id+".json";if(File.Exists(file))throw new IOException("Fresh id required");
            var r=new EntranceReceipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Editor");if(action=="apply")ApplyEntrance(r);else if(action=="build")StudioMapIntegrationAuthor.BuildFirstLamentEntrance(id);else throw new ArgumentException(action);r.success=true;}
            catch(Exception e){r.error=e.ToString();Debug.LogException(e);}File.WriteAllText(file,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        static Material EntranceMaterial(string name,Material source,Color tint,float smooth=.13f)
        {var mat=new Material(source){name=name};mat.SetColor("_BaseColor",tint);mat.SetFloat("_Smoothness",smooth);AssetDatabase.CreateAsset(mat,EntranceArt+"/"+name+".mat");return mat;}
        static GameObject EntranceSave(Geo geo,string name,Transform parent,Material material,bool smooth=false)
        {
            var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);AssetDatabase.CreateAsset(mesh,EntranceArt+"/"+name+".asset");
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.isStatic=true;go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;return go;
        }
        static void EntranceBlock(Geo g,Vector3 center,float width,float height,float depth,float bevel=.035f)
        {TargetBlock(g,center,Vector3.right,Vector3.forward,width,height,depth,bevel);}
        static void EntranceLeaf(Geo g,Vector3 p,float scale)
        {
            for(int i=0;i<4;i++)foreach(float side in new[]{-1f,1f})
            {var a=p+Vector3.up*(i*.15f*scale);var tip=a+new Vector3(side*.19f*scale,.25f*scale,.012f);var b=a+Vector3.up*.21f*scale;g.Tri(a,tip,b);g.Tri(a,b,tip);}
        }
        static void ApplyEntrance(EntranceReceipt receipt)
        {
            var scene=Open();if(Directory.Exists(EntranceArt)||All<FirstLamentEntrancePresentation>(scene).Any())throw new IOException("Preserve installed entrance");
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);
            Directory.CreateDirectory(EntranceArt);AssetDatabase.Refresh();
            var root=new GameObject("FirstLamentReturnEntrance");root.transform.position=new Vector3(0,0,1);
            var owner=root.AddComponent<FirstLamentEntrancePresentation>();var group=new GameObject("ApprovedStoneAndRootEntrance");group.transform.SetParent(root.transform,false);owner.Architecture=group;
            var sourceStone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat");
            var stone=EntranceMaterial("CarvedLimestone",sourceStone,new Color(.79f,.77f,.65f));
            var trim=EntranceMaterial("WornEdgeStone",sourceStone,new Color(.70f,.73f,.64f));
            var dark=EntranceMaterial("RecessedPassageStone",sourceStone,new Color(.39f,.45f,.40f));
            var bark=EntranceMaterial("ConnectedRootBark",AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RidgedRootBark.mat"),new Color(.84f,.77f,.64f),.10f);
            var moss=EntranceMaterial("CreviceMoss",sourceStone,new Color(.31f,.39f,.21f),.08f);
            var coal=EntranceMaterial("WarmSconceEmbers",sourceStone,new Color(.54f,.24f,.05f));coal.EnableKeyword("_EMISSION");coal.SetColor("_EmissionColor",new Color(2.5f,.78f,.12f));
            var masonry=new Geo();var moldings=new Geo();var carvings=new Geo();var tunnels=new Geo();var roots=new Geo();var mossGeo=new Geo();var embers=new Geo();
            foreach(float side in new[]{-1f,1f})
            {
                float x=side*2.16f;
                // Thick jambs and stepped bases sit entirely outside the original usable opening.
                EntranceBlock(moldings,new Vector3(x,.13f,.03f),1.04f,.25f,1.02f);
                EntranceBlock(moldings,new Vector3(x,.36f,0),.96f,.20f,.96f);
                for(int row=0;row<6;row++)EntranceBlock(masonry,new Vector3(x,.73f+row*.49f,-.10f),.96f,.47f,.80f);
                EntranceBlock(moldings,new Vector3(x,3.50f,.01f),1.12f,.24f,1.02f);
                EntranceBlock(moldings,new Vector3(x,3.73f,.01f),1.25f,.22f,1.10f);
                EntranceBlock(moldings,new Vector3(x,2.45f,.04f),.62f,1.10f,.12f,.018f);
                EntranceLeaf(carvings,new Vector3(x,2.0f,.09f),1.05f);
                // A recess and a small solid ember cup, not a new particle system.
                EntranceBlock(tunnels,new Vector3(x,1.52f,.01f),.42f,.62f,.10f,.02f);
                EntranceBlock(moldings,new Vector3(x,1.22f,.24f),.50f,.13f,.50f);
                EntranceBlock(embers,new Vector3(x,1.31f,.12f),.28f,.06f,.20f,.01f);
                for(int course=0;course<7;course++)for(int length=0;length<4;length++)
                    TargetBlock(tunnels,new Vector3(side*1.70f,.27f+course*.49f,-.70f-length*.85f),Vector3.forward,Vector3.right*-side,.82f,.46f,.21f,.025f);
                // Roots have a continuous floor/wall connection and never traverse the opening.
                TargetRoot(roots,new[]{new Vector3(side*3.65f,.02f,.10f),new Vector3(side*2.90f,.50f,.14f),new Vector3(side*2.91f,2.7f,.16f),new Vector3(side*2.76f,4.25f,-.14f),new Vector3(side*3.05f,5.65f,-.38f)},.30f,side+5);
                TargetRoot(roots,new[]{new Vector3(side*3.9f,.04f,-.20f),new Vector3(side*3.05f,.12f,.10f),new Vector3(side*2.85f,.65f,.16f),new Vector3(side*3.08f,1.8f,-.23f)},.14f,side+9);
                TargetRoot(roots,new[]{new Vector3(side*2.85f,4.25f,-.10f),new Vector3(side*2.1f,5.12f,-.27f),new Vector3(side*.90f,5.20f,-.32f),new Vector3(side*.30f,5.43f,-.40f)},.16f,side+15);
                for(int i=0;i<10;i++)EntranceLeaf(mossGeo,new Vector3(side*(2.90f+.10f*Mathf.Sin(i)),.5f+i*.39f,.20f),.26f);
                var light=new GameObject(side<0?"ExitAmberLeft":"ExitAmberRight");light.transform.SetParent(group.transform,false);light.transform.localPosition=new Vector3(x,1.55f,.50f);
                var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1,.57f,.25f);lamp.intensity=2.1f;lamp.range=5;lamp.shadows=LightShadows.None;
            }
            // Shallow pointed opening, layered lintel, and full-thickness cut stone.
            for(int i=0;i<8;i++)
            {float x=-2.7f+(i+.5f)*.675f;EntranceBlock(masonry,new Vector3(x,4.62f,-.05f),.66f,.48f,.92f);EntranceBlock(moldings,new Vector3(x,4.96f,.03f),.66f,.18f,1.05f);}
            for(int i=0;i<12;i++)
            {
                float x=-1.62f+(i+.5f)*3.24f/12;float y=3.60f+(1-Mathf.Abs(x)/1.62f)*.70f;
                TargetBlock(moldings,new Vector3(x,y,-.02f),new Vector3(1,x<0?.43f:-.43f,0).normalized,Vector3.forward,.30f,.32f,.85f,.025f);
                float a=-1.62f+i*3.24f/12,b=-1.62f+(i+1)*3.24f/12;
                float ya=3.76f+(1-Mathf.Abs(a)/1.62f)*.70f,yb=3.76f+(1-Mathf.Abs(b)/1.62f)*.70f;
                masonry.Quad(new Vector3(a,ya,-.04f),new Vector3(b,yb,-.04f),new Vector3(b,4.42f,-.04f),new Vector3(a,4.42f,-.04f));
                masonry.Quad(new Vector3(b,yb,-.83f),new Vector3(a,ya,-.83f),new Vector3(a,4.42f,-.83f),new Vector3(b,4.42f,-.83f));
            }
            EntranceBlock(moldings,new Vector3(0,4.35f,.09f),.40f,.55f,1.02f);
            EntranceLeaf(carvings,new Vector3(0,4.12f,.14f),.52f);
            EntranceBlock(tunnels,new Vector3(0,4.28f,-1.8f),3.28f,.20f,3.4f);
            EntranceSave(masonry,"HandCutJambsAndLintel",group.transform,stone);
            EntranceSave(moldings,"LayeredStoneMoldings",group.transform,trim);
            EntranceSave(carvings,"ShallowLeafReliefs",group.transform,trim);
            EntranceSave(tunnels,"RecessedReturnPassage",group.transform,dark);
            EntranceSave(roots,"FloorConnectedDoorRoots",group.transform,bark,true);
            EntranceSave(mossGeo,"RestrainedCreviceLeaves",group.transform,moss);
            EntranceSave(embers,"TwoWarmEmberCups",group.transform,coal);
            // A bounded physical diorama behind the threshold suggests the return destination.
            // It is local presentation, not a second region or a replacement travel system.
            var vista=new Geo();var vistaRoots=new Geo();
            for(int i=0;i<4;i++){float side=i%2==0?-1:1;float x=side*(.95f+.18f*(i/2)),z=-2.30f-i*.25f;
                TargetRoot(vistaRoots,new[]{new Vector3(x,0,z),new Vector3(x+.12f,1.1f,z-.08f),new Vector3(x-.12f,2.7f,z-.04f),new Vector3(x+side*.45f,4,z-.1f)},.11f+i*.018f,i+44);}
            EntranceBlock(vista,new Vector3(0,1.85f,-3.55f),3.30f,3.7f,.08f,.001f);
            var haze=EntranceMaterial("DistantMutedForest",sourceStone,new Color(.18f,.24f,.22f),0);haze.EnableKeyword("_EMISSION");haze.SetColor("_EmissionColor",new Color(.09f,.14f,.13f));
            EntranceSave(vista,"QuietTransitionBackdrop",group.transform,haze);EntranceSave(vistaRoots,"ReturnVistaBranches",group.transform,bark,true);
            receipt.triangles=owner.Triangles=group.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);receipt.renderers=group.GetComponentsInChildren<Renderer>().Length;
            if(receipt.triangles>12000)throw new IOException("Entrance exceeds its own 12k triangle budget");
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));
            if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Presentation changed original physics/navigation");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root,EntranceArt+"/FirstLamentReturnEntrance.prefab",InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
