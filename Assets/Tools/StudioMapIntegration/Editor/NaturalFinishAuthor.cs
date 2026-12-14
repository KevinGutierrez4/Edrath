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
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildNaturalFinish(string id)=>BuildIntegratedCampaign(id,NaturalFinishAuthor.Doc);}
    public static partial class NaturalFinishAuthor
    {
        public const string Doc="Docs/Phase9/NaturalFinish_20261130_01",Art="Assets/Game/Art/Phase9NaturalFinish_v002";
        static VeldrathGround ground;static VeldrathRiverNetwork river;static VeldrathRegionalRoadNetwork roads;static Transform root;static NaturalEnvironmentFinish state;
        static readonly List<(string family,Vector3 p,float size)> plants=new List<(string,Vector3,float)>();
        static readonly List<Matrix4x4> rocks=new List<Matrix4x4>();
        [Serializable]sealed class Receipt{public bool success,physicsPreserved;public int settled,rubble,plants,waterMeshes;public string[] originalWaterMaterials;}
        [Serializable]sealed class Error{public string message;}
        public static void Batch()
        {
            var a=Environment.GetCommandLineArgs();string Read(string k){int i=Array.IndexOf(a,k);if(i<0||i+1>=a.Length)throw new ArgumentException(k);return a[i+1];}string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve pinned Unity");if(Read("-sector-action")=="apply")Apply(id);else if(Read("-sector-action")=="build")StudioMapIntegrationAuthor.BuildNaturalFinish(id);else throw new ArgumentException("Scoped action");EditorApplication.Exit(0);}
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Error{message=e.ToString()},true));Debug.LogException(e);EditorApplication.Exit(2);}
        }
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static float Gap(Vector3 p,Vector3 a,Vector3 b){var d=XZ(b-a);return Vector2.Distance(XZ(p),XZ(a)+d*Mathf.Clamp01(Vector2.Dot(XZ(p-a),d)/Mathf.Max(.001f,d.sqrMagnitude)));}
        static float Hash(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1442695041);h=(h^(h>>13))*1274126177;return (h^(h>>16))/(float)uint.MaxValue;}}
        static bool Reserved(Vector3 p,float radius=4)
        {
            if(VeldrathRegionalTerrainGrid.InLegacy(XZ(p)))return true;
            foreach(var r in roads.Routes)for(int i=1;i<r.Points.Length;i++)if(Gap(p,r.Points[i-1],r.Points[i])<r.Width*.5f+radius)return true;
            foreach(var s in Object.FindObjectsByType<DungeonExteriorSector>()){if(Vector2.Distance(XZ(p),XZ(s.transform.position))<18)return true;for(int i=1;i<s.WalkPoints.Length;i++)if(Gap(p,s.WalkPoints[i-1],s.WalkPoints[i])<radius)return true;}
            var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();foreach(var l in finish.Loops)for(int i=1;i<l.Points.Length;i++)if(Gap(p,l.Points[i-1],l.Points[i])<radius)return true;
            return river.Bridges.Any(b=>Vector2.Distance(XZ(p),b.CentreXZ)<b.Length*.5f+9);
        }
        static float Shore(Vector3 p,Vector3 side)
        {
            float previous=river.WaterHalfWidth;for(float d=previous+.12f;d<=9;d+=.12f){var q=p+side*d;if(!ground.RegionalSurface.TrySample(XZ(q),out float y))break;if(y>=p.y+.015f)return Mathf.Max(river.WaterHalfWidth,d-.08f);previous=d;}return river.WaterHalfWidth;
        }
        static void RefineFloors()
        {
            var surfaces=GameObject.Find(SectorGroundAuthor.RootName).GetComponentsInChildren<MeshRenderer>().OrderBy(r=>r.name).ToArray();state.GroundSurfaces=surfaces;
            Color[] tint={new Color(.72f,.78f,.66f),new Color(.90f,.86f,.81f),new Color(.60f,.56f,.50f),new Color(.60f,.68f,.70f)};
            for(int i=0;i<surfaces.Length;i++)
            {
                var old=surfaces[i].sharedMaterial;var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(old.GetTexture("_BaseMap"))));var px=texture.GetPixels32();
                for(int y=0;y<texture.height;y++)for(int x=0;x<texture.width;x++){int k=y*texture.width+x;Color c=px[k];float alpha=c.a;var n=Mathf.PerlinNoise(x*.033f+i*11,y*.033f+17);c*=tint[i];c*=.88f+Hash(x,y,3)*.20f;float erosion=Mathf.Clamp01((n-.48f)*1.1f);c=Color.Lerp(c,new Color(.15f,.19f,.105f),erosion);if(Hash(x/4,y/4,41)<.06f)c*=.76f;c.a=alpha;px[k]=c;}
                texture.SetPixels32(px);texture.Apply();string file=Art+"/"+surfaces[i].name+"_Weathered.png";File.WriteAllBytes(file,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);var imp=(TextureImporter)AssetImporter.GetAtPath(file);imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;imp.anisoLevel=4;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();
                var mat=new Material(old){name=surfaces[i].name+"_Weathered"};mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(file));AssetDatabase.CreateAsset(mat,Art+"/"+mat.name+".mat");surfaces[i].sharedMaterial=mat;
            }
        }
        static void Rivers()
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Art/Phase9NaturalFinish_v001/NaturalRiverFlow.shader");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new IOException("Own URP river shader must compile");var mat=new Material(shader){name="MutedForestRiver"};AssetDatabase.CreateAsset(mat,Art+"/MutedForestRiver.mat");
            var renderers=new List<MeshRenderer>();int sample=0;
            foreach(var arm in river.Arms)
            {
                var go=GameObject.Find("River_"+arm.Id);if(go==null)throw new IOException("Existing river renderer required");var vs=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();float length=0;
                for(int i=0;i<arm.Points.Length;i++)
                {
                    var p=arm.Points[i];var d=arm.Points[Mathf.Min(i+1,arm.Points.Length-1)]-arm.Points[Mathf.Max(0,i-1)];d.y=0;var side=Vector3.Cross(Vector3.up,d.normalized);if(i>0)length+=Vector3.Distance(arm.Points[i-1],p);
                    foreach(int sign in new[]{-1,1}){float width=Shore(p,side*sign);vs.Add(p+side*sign*width);uv.Add(new Vector2(length,sign<0?0:1));
                        if(i%5!=0)continue;var bank=p+side*sign*(width+.5f+Hash(i,sign,6));if(Reserved(bank,3.2f)||!ground.RegionalSurface.TrySample(XZ(bank),out float bankY))continue;bank.y=bankY;if(bank.y<p.y-.02f)continue;
                        plants.Add((new[]{"Broadleaf","WitheredFern","DarkGrass","Vines"}[sample++%4],bank,.7f+Hash(i,sign,23)*.45f));
                        if(i%10==0){var rock=p+side*sign*(width-.25f);if(ground.RegionalSurface.TrySample(XZ(rock),out float rockY)){rock.y=rockY-.06f;rocks.Add(Matrix4x4.TRS(rock,Quaternion.Euler(0,Hash(i,sign,33)*360,0),new Vector3(.4f,.35f,.55f)));}}
                    }
                    if(i>0){int a=(i-1)*2,b=i*2;triangles.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
                }
                var mesh=new Mesh{name="ShoreFitted_"+arm.Id,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vs);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/"+mesh.name+".asset");go.GetComponent<MeshFilter>().sharedMesh=mesh;var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;renderers.Add(r);
            }
            state.Water=renderers.ToArray();var d2=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==1);river.Nearest(XZ(d2.transform.position),out var near,out _);var closest=river.Arms.SelectMany(a=>a.Points).OrderBy(p=>Vector2.Distance(XZ(p),XZ(near))).First();var dry=(d2.transform.position-closest);dry.y=0;dry.Normalize();state.RiverViewTarget=closest;state.RiverViewPosition=ground.At(XZ(closest+dry*14));
        }
        static void Structures()
        {
            var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var candidates=Object.FindObjectsByType<DungeonExteriorSector>().SelectMany(s=>s.transform.Find("Visuals").Cast<Transform>()).Where(t=>t.name.Contains("_NewTripo_")&&!t.name.EndsWith("_2_0")).Concat(finish.transform.Cast<Transform>().Where(t=>t.name.StartsWith("ConnectedKit_"))).ToArray();
            int serial=0;foreach(var prop in candidates)
            {
                var rs=prop.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);float support=new[]{new Vector2(b.min.x,b.min.z),new Vector2(b.min.x,b.max.z),new Vector2(b.max.x,b.min.z),new Vector2(b.max.x,b.max.z)}.Min(p=>ground.At(p).y);float delta=Mathf.Clamp(support-.14f-b.min.y,-.22f,0);
                if(delta<-.01f){prop.position+=Vector3.up*delta;var proxy=prop.parent.parent?.Find("Collision/"+prop.name+"_Proxy");if(proxy==null)proxy=finish.transform.Find("Collision/"+prop.name+"_Proxy");if(proxy!=null)proxy.position+=Vector3.up*delta;state.SettledProps++;}
                for(int j=0;j<6;j++){float a=(j/6f+Hash(serial,j,9)*.12f)*Mathf.PI*2;var p=b.center+new Vector3(Mathf.Cos(a)*Mathf.Min(b.extents.x+ .3f,4),0,Mathf.Sin(a)*Mathf.Min(b.extents.z+.3f,3));if(Reserved(p,3.3f))continue;p=ground.At(XZ(p));if(river.Nearest(XZ(p),out var water,out float gap)&&gap<river.WaterHalfWidth+1)continue;float s=.16f+Hash(serial,j,4)*.25f;rocks.Add(Matrix4x4.TRS(p-Vector3.up*.04f,Quaternion.Euler(0,a*Mathf.Rad2Deg,0),new Vector3(s*1.6f,s*.65f,s)));}serial++;
            }
        }
        static void Apply(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);if(Object.FindAnyObjectByType<NaturalEnvironmentFinish>()!=null)throw new IOException("Preserve existing natural finish");ground=Object.FindAnyObjectByType<VeldrathGround>();river=ground.RegionalSurface.RiverTerrain;roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
            var physics=Object.FindObjectsByType<Collider>().ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var originalWater=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name.StartsWith("River_")).Select(r=>AssetDatabase.GetAssetPath(r.sharedMaterial)).Distinct().ToArray();
            if(Directory.Exists(Art))throw new IOException("Preserve previous authored revision");Directory.CreateDirectory(Art);AssetDatabase.Refresh();root=new GameObject("VeldrathNaturalFinish_v001").transform;state=root.gameObject.AddComponent<NaturalEnvironmentFinish>();RefineFloors();Rivers();Structures();BakeInstances();
            bool preserved=physics.Count==Object.FindObjectsByType<Collider>().Length&&physics.All(v=>v.Key!=null&&EditorJsonUtility.ToJson(v.Key)==v.Value);if(!preserved)throw new IOException("Presentation must not alter collider configuration");AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,physicsPreserved=preserved,settled=state.SettledProps,rubble=state.RubbleInstances,plants=state.BankPlantInstances,waterMeshes=4,originalWaterMaterials=originalWater},true));
        }
    }
}
