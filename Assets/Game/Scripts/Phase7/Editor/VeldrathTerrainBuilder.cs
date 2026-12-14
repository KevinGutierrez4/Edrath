using System;
using System.IO;
using System.Linq;
using Edrath.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    [InitializeOnLoad]
    public static class VeldrathTerrainBuilder
    {
        public const string Folder="Assets/Game/Data/Phase7Veldrath";
        const string Evidence="Docs/Phase7/Evidence/20261116-01";
        static VeldrathTerrainBuilder(){if(!AssetDatabase.IsAssetImportWorkerProcess())EditorApplication.update+=Poll;}
        [Serializable]sealed class Request{public string id,action;}
        [Serializable]sealed class Receipt{public string utc,action,error,scene;public bool success;public int heightmap,layers,routeSamples;public float maxRouteSlope,minHeight,maxHeight;}
        static void Poll()
        {
            const string path="Temp/Phase7AuthorRequest.json";
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(path))return;
            var request=JsonUtility.FromJson<Request>(File.ReadAllText(path));
            if(request==null||string.IsNullOrEmpty(request.id)||request.id.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'))return;
            Directory.CreateDirectory(Evidence);string output=Evidence+"/"+request.id+".json";
            if(File.Exists(output))return;
            File.Move(path,path+"."+request.id+".consumed");
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O"),action=request.action};
            try{if(request.action=="terrain")Build(receipt);else if(request.action=="vegetation"){VeldrathEnvironmentBuilder.Build();receipt.scene=VeldrathLayout.ScenePath;}else if(request.action=="density"){VeldrathDensityPass.Build();receipt.scene=VeldrathLayout.ScenePath;}else if(request.action=="density-bounds"){VeldrathDensityPass.RepairBounds();receipt.scene=VeldrathLayout.ScenePath;}else if(request.action=="gameplay"){VeldrathGameplayBuilder.Build();receipt.scene=VeldrathLayout.ScenePath;}else if(request.action=="cleanup-ground"){CleanupGround();receipt.scene=VeldrathLayout.ScenePath;}else if(request.action=="rock-colors"){VeldrathRockColorCorrection.Apply();receipt.scene=VeldrathLayout.ScenePath;}else throw new ArgumentException("Unknown author action");receipt.success=true;}
            catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(output,JsonUtility.ToJson(receipt,true));
        }
        public static void BuildBatch(){var r=new Receipt{utc=DateTime.UtcNow.ToString("O"),action="terrain"};Build(r);r.success=true;Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/terrain-batch.json",JsonUtility.ToJson(r,true));}
        static void CleanupGround()
        {
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=VeldrathLayout.ScenePath)throw new InvalidOperationException("Reference scene required");var ground=Object.FindAnyObjectByType<VeldrathGround>();if(ground==null||ground.Ground==null||ground.name!="VeldrathReference"||ground.transform.childCount!=0||ground.transform.parent!=null)throw new InvalidOperationException("Expected standalone metadata anchor only");var components=ground.GetComponents<Component>();if(components.Count(c=>c==null)!=1||components.Any(c=>c!=null&&!(c is Transform)&&!(c is VeldrathGround)))throw new InvalidOperationException("Unexpected anchor contents");
            const string copy=".phase-backups/Phase7MissingGroundBefore_20261116_01/BeforeAnchorRecreation.unity";if(File.Exists(copy)||!EditorSceneManager.SaveScene(scene,copy,true))throw new IOException("Preserve current Editor state before anchor repair");
            // This newly-authored metadata-only anchor has no children or gameplay owners.
            // Unity's missing-script removal API ignores its embedded, typeless MonoScript.
            var replacement=new GameObject(ground.name);replacement.transform.SetPositionAndRotation(ground.transform.position,ground.transform.rotation);replacement.transform.localScale=ground.transform.localScale;replacement.AddComponent<VeldrathGround>().Ground=ground.Ground;Object.DestroyImmediate(ground.gameObject);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);scene=EditorSceneManager.OpenScene(VeldrathLayout.ScenePath,OpenSceneMode.Single);if(Object.FindAnyObjectByType<VeldrathGround>().GetComponents<Component>().Any(c=>c==null))throw new InvalidOperationException("Anchor still has orphan after reload");Debug.Log("[PHASE7] Recreated metadata-only ground anchor; terrain, scene systems and stable script retained.");
        }
        static void Build(Receipt report)
        {
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation failed");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene before authoring");
            if(File.Exists(VeldrathLayout.ScenePath)||Directory.Exists(Folder))throw new IOException("Reference already exists; inspect instead of rebuilding");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            if(!AssetDatabase.CopyAsset("Assets/Scenes/Phase4CombatDemo.unity",VeldrathLayout.ScenePath))throw new IOException("Scene copy failed");
            var scene=EditorSceneManager.OpenScene(VeldrathLayout.ScenePath,OpenSceneMode.Single);
            foreach(var root in scene.GetRootGameObjects())
                if(root.name=="CombatArenaGeometry"||root.name=="CombatDemoDirector")Object.DestroyImmediate(root);
            var binding=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ProtagonistSceneBinding>(true)).Single();
            var world=new GameObject("VeldrathGeometry");
            var data=new TerrainData{heightmapResolution=257,alphamapResolution=256,baseMapResolution=512};
            data.size=VeldrathLayout.Size;var heights=new float[257,257];report.minHeight=float.PositiveInfinity;
            for(int z=0;z<257;z++)for(int x=0;x<257;x++)
            {float h=VeldrathLayout.Height(-48+x/256f*96,-12+z/256f*112);heights[z,x]=h/12;report.minHeight=Mathf.Min(report.minHeight,h);report.maxHeight=Mathf.Max(report.maxHeight,h);}
            data.SetHeights(0,0,heights);AssetDatabase.CreateAsset(data,Folder+"/VeldrathTerrain.asset");
            // Native procedural ground samples are the construction pass. No placeholder plants.
            data.terrainLayers=new[]{Layer("ForestFloor","303940","284235",2.4f),Layer("EarthPath","45352D","674B38",2.8f),Layer("Moss","284235","3F5B42",2.1f),Layer("Stone","4B555B","66716F",3.6f)};
            var alpha=new float[256,256,4];
            for(int z=0;z<256;z++)for(int x=0;x<256;x++)
            {
                float u=x/255f,v=z/255f,wx=-48+u*96,wz=-12+v*112;var p=new Vector2(wx,wz);
                float main=VeldrathLayout.RouteDistance(p,VeldrathLayout.Main),side=Mathf.Min(VeldrathLayout.RouteDistance(p,VeldrathLayout.West),VeldrathLayout.RouteDistance(p,VeldrathLayout.East));
                float path=1-Mathf.SmoothStep(0,1,Mathf.Min(Mathf.InverseLerp(1.6f,3,main),Mathf.InverseLerp(1.2f,2.5f,side)));
                float rock=Mathf.Clamp01((data.GetSteepness(u,v)-15)/22)*(1-path);
                float moss=(.2f+.5f*Mathf.PerlinNoise(wx*.12f+19,wz*.1f+31))*(1-path)*(1-rock);
                alpha[z,x,0]=Mathf.Max(0,1-path-rock-moss);alpha[z,x,1]=path;alpha[z,x,2]=moss;alpha[z,x,3]=rock;
                float sum=0;for(int l=0;l<4;l++)sum+=alpha[z,x,l];for(int l=0;l<4;l++)alpha[z,x,l]/=sum;
            }
            data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
            var ground=Terrain.CreateTerrainGameObject(data);ground.name="VeldrathTerrain";ground.transform.SetParent(world.transform,false);ground.transform.position=VeldrathLayout.Origin;
            // Default is the existing world-collision layer. No global layer/mask mutation.
            ground.layer=0;var terrain=ground.GetComponent<Terrain>();terrain.drawInstanced=true;terrain.heightmapPixelError=5;terrain.basemapDistance=150;terrain.detailObjectDistance=45;
            var shader=Shader.Find("Universal Render Pipeline/Terrain/Lit");if(shader==null)throw new InvalidOperationException("URP Terrain shader absent");
            var mat=new Material(shader);mat.name="VeldrathTerrainLit";AssetDatabase.CreateAsset(mat,Folder+"/VeldrathTerrainLit.mat");terrain.materialTemplate=mat;
            var level=new GameObject("VeldrathReference").AddComponent<VeldrathGround>();level.Ground=terrain;
            var surface=world.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.layerMask=1;
            surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidOperationException("No navigation data");AssetDatabase.CreateAsset(surface.navMeshData,Folder+"/VeldrathNavigation.asset");
            foreach(var route in VeldrathLayout.Routes)for(int i=1;i<route.Length;i++)
            {
                int steps=Mathf.CeilToInt(Vector2.Distance(route[i-1],route[i])/.5f);
                for(int j=0;j<=steps;j++)
                {var p=Vector2.Lerp(route[i-1],route[i],j/(float)steps);float slope=data.GetSteepness((p.x+48)/96,(p.y+12)/112);report.maxRouteSlope=Mathf.Max(report.maxRouteSlope,slope);report.routeSamples++;if(slope>25)throw new InvalidOperationException("Route slope "+slope);if(!NavMesh.SamplePosition(level.At(p),out var hit,.6f,NavMesh.AllAreas))throw new InvalidOperationException("Route outside navigation "+p);}
            }
            binding.Player.transform.SetPositionAndRotation(level.At(VeldrathLayout.Main[0])+Vector3.up*.035f,Quaternion.identity);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            report.scene=scene.path;report.heightmap=data.heightmapResolution;report.layers=data.terrainLayers.Length;
            Debug.Log("[PHASE7] Terrain saved; existing actor/camera retained. Physical journey pending.");
        }
        static TerrainLayer Layer(string name,string a,string b,float tile)
        {
            ColorUtility.TryParseHtmlString("#"+a,out var ca);ColorUtility.TryParseHtmlString("#"+b,out var cb);var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);var pixels=new Color[4096];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float n=Mathf.PerlinNoise(x*.19f+name.Length*13,y*.19f+7);pixels[y*64+x]=Color.Lerp(ca,cb,Mathf.Round(n*4)/4);}
            tex.SetPixels(pixels);tex.Apply();string path=Folder+"/"+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Default;imp.filterMode=FilterMode.Point;imp.wrapMode=TextureWrapMode.Repeat;imp.mipmapEnabled=true;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
            var layer=new TerrainLayer{diffuseTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path),tileSize=Vector2.one*tile,smoothness=0,metallic=0};AssetDatabase.CreateAsset(layer,Folder+"/"+name+".terrainlayer");return layer;
        }
    }
}
