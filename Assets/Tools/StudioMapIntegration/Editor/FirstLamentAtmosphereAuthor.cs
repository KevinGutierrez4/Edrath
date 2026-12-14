using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor{public static void BuildAtmosphere(string id)=>BuildIntegratedCampaign(id,FirstLamentArchitectureAuthor.AtmosphereDoc);}
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string AtmosphereDoc="Docs/Phase9/FirstLamentAtmosphere_20261128_01",AtmosphereArt="Assets/Game/Art/Phase9FirstLamentAtmosphere_v001";
        [Serializable]sealed class AtmosphereReceipt{public string id,action,utc,error;public bool success,physicsPreserved,navigationPreserved;public int triangles,stoneBlocks;public LightDescription[] lights;}
        [Serializable]sealed class LightDescription{public string name,mode,shadows;public bool enabled;public Vector3 position;public Color color;public float intensity,range;}
        public static void AtmosphereRunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];Directory.CreateDirectory(AtmosphereDoc+"/Runs");var receipt=new AtmosphereReceipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};string output=AtmosphereDoc+"/Runs/"+id+".json";if(File.Exists(output))throw new IOException("Fresh receipt required");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Editor");if(action=="apply")ApplyAtmosphere(receipt);else if(action=="refine")RefineAtmosphere(receipt);else if(action=="audit")AuditAtmosphere(Open(),receipt);else if(action=="verify")VerifyAtmosphere(Open());else if(action=="build")StudioMapIntegrationAuthor.BuildAtmosphere(id);else throw new ArgumentException(action);receipt.success=true;}catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}File.WriteAllText(output,JsonUtility.ToJson(receipt,true));EditorApplication.Exit(receipt.success?0:2);
        }
        static void AuditAtmosphere(UnityEngine.SceneManagement.Scene scene,AtmosphereReceipt receipt)
        {receipt.lights=All<Light>(scene).Select(l=>new LightDescription{name=l.name,mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),enabled=l.enabled,position=l.transform.position,color=l.color,intensity=l.intensity,range=l.range}).ToArray();}
        static GameObject SaveAtmosphere(Geo geo,string name,Transform parent,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);var mesh=geo.Mesh(name);AssetDatabase.CreateAsset(mesh,AtmosphereArt+"/"+name+".asset");go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.On;return go;
        }
        static void StoneBox(Geo g,Vector3 center,Vector3 along,Vector3 outward,float width,float height,float depth)
        {
            var a=center-along*width*.5f-outward*depth*.5f;var b=center+along*width*.5f-outward*depth*.5f;var c=b+outward*depth;var d=a+outward*depth;
            g.Quad(a,b,b+Vector3.up*height,a+Vector3.up*height);g.Quad(c,d,d+Vector3.up*height,c+Vector3.up*height);g.Quad(d,a,a+Vector3.up*height,d+Vector3.up*height);g.Quad(b,c,c+Vector3.up*height,b+Vector3.up*height);g.Quad(a+Vector3.up*height,b+Vector3.up*height,c+Vector3.up*height,d+Vector3.up*height);
        }
        static void ApplyAtmosphere(AtmosphereReceipt receipt)
        {
            var scene=Open();if(Directory.Exists(AtmosphereArt)||All<FirstLamentAtmosphere>(scene).Any())throw new IOException("Pass exists; inspect instead of duplicate");AuditAtmosphere(scene,receipt);File.WriteAllText(AtmosphereDoc+"/LightingBefore.json",JsonUtility.ToJson(receipt,true));
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var surface=All<Unity.AI.Navigation.NavMeshSurface>(scene).Single();var navigation=AssetDatabase.GetAssetPath(surface.navMeshData);var navBytes=File.ReadAllBytes(navigation);Directory.CreateDirectory(AtmosphereArt);AssetDatabase.Refresh();
            var shell=All<FirstLamentArchitecture>(scene).Single();var state=new GameObject("FirstLamentAtmosphere").AddComponent<FirstLamentAtmosphere>();state.transform.SetParent(shell.Presentation.transform,false);var sourceStone=AssetDatabase.LoadAssetAtPath<Material>(OrganicArt+"/CurvedStone.mat");var rootMaterial=new Material(AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/Roots.mat")){name="AncientRootBark"};rootMaterial.SetColor("_BaseColor",new Color(.36f,.29f,.20f));rootMaterial.SetFloat("_BumpScale",.28f);AssetDatabase.CreateAsset(rootMaterial,AtmosphereArt+"/AncientRootBark.mat");
            var backMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="BuriedRockBackground"};backMaterial.SetColor("_BaseColor",new Color(.17f,.20f,.17f));backMaterial.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(FirstLamentRoomArtAuthor.Art+"/WeatheredStone.png"));backMaterial.SetTextureScale("_BaseMap",new Vector2(.14f,.14f));backMaterial.SetFloat("_Cull",0);AssetDatabase.CreateAsset(backMaterial,AtmosphereArt+"/BuriedRockBackground.mat");
            var backdrops=new List<Renderer>();
            foreach(var row in new[]{("West",new Vector3(-30,-4,-15),new Vector3(-30,-4,125)),("East",new Vector3(30,-4,125),new Vector3(30,-4,-15)),("South",new Vector3(30,-4,-15),new Vector3(-30,-4,-15)),("North",new Vector3(-30,-4,125),new Vector3(30,-4,125))})
            {var geo=new Geo();geo.Quad(row.Item2,row.Item3,row.Item3+Vector3.up*31,row.Item2+Vector3.up*31);var go=SaveAtmosphere(geo,"BuriedBackdrop"+row.Item1,state.transform,backMaterial);var r=go.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;backdrops.Add(r);state.AuthoredTriangles+=geo.t.Count/3;}
            state.Background=backdrops.ToArray();
            var areaNames=new[]{"Entry","Mural","Sap","Guardian"};var colors=new[]{new Color(.49f,.48f,.40f),new Color(.56f,.53f,.41f),new Color(.39f,.47f,.33f),new Color(.45f,.48f,.40f)};var roomRenderers=new List<Renderer>();var plans=OrganicPlan();
            for(int room=0;room<areaNames.Length;room++)
            {
                string name=areaNames[room];var area=plans.Single(a=>a.Name==name);var material=new Material(sourceStone){name=name+"WeatheredStone"};material.SetColor("_BaseColor",colors[room]);material.SetTextureScale("_BaseMap",new Vector2(.7f,.7f));AssetDatabase.CreateAsset(material,AtmosphereArt+"/"+name+"WeatheredStone.mat");var wall=shell.Presentation.transform.Find(name+"_Masonry").GetComponent<Renderer>();wall.sharedMaterial=material;roomRenderers.Add(wall);
                var band=new Geo();var roots=new Geo();var moss=new Geo();Vector2 center=new Vector2(area.Points.Average(p=>p.x),area.Points.Average(p=>p.y));float distance=0;
                for(int edge=0;edge<area.Points.Length;edge++)
                {
                    var p=area.Points[edge];var q=area.Points[(edge+1)%area.Points.Length];var d=(q-p).normalized;var out2=new Vector2(d.y,-d.x);var mid=(p+q)*.5f;float length=Vector2.Distance(p,q);distance+=length;
                    if(plans.Any(other=>other!=area&&Inside(mid+out2*.01f,other.Points)))continue;
                    // Trim stays inside the existing wall proxy: no new obstacles in dodge paths.
                    int courses=room==2?1:3;for(int course=0;course<courses;course++)
                    {if((edge+course*3)%7==0)continue;StoneBox(band,new Vector3(mid.x,course*.38f,mid.y),new Vector3(d.x,0,d.y),new Vector3(out2.x,0,out2.y),length+.008f,.35f,.10f);state.StoneBlocks++;}
                    if(edge%6==0){var a=new Vector3(p.x,.016f,p.y);var b=new Vector3(q.x,.016f,q.y);moss.Quad(a,b,b-new Vector3(out2.x,0,out2.y)*.09f,a-new Vector3(out2.x,0,out2.y)*.09f);}
                    if(edge%12==0)
                    {
                        Vector3 W(float along,float y)=>new Vector3(mid.x+d.x*along-out2.x*.03f,y,mid.y+d.y*along-out2.y*.03f);
                        Tube(roots,new List<Vector3>{W(0,1.6f),W(-.18f,2.5f),W(.12f,3.5f),W(.38f,4.3f),W(.05f,5.2f)},.10f);
                    }
                }
                SaveAtmosphere(band,name+"BrokenMasonryBase",state.transform,material);SaveAtmosphere(roots,name+"WallRootWeave",state.transform,rootMaterial);var mossMaterial=AssetDatabase.LoadAssetAtPath<Material>(FirstLamentRoomArtAuthor.Art+"/Moss.mat");SaveAtmosphere(moss,name+"MossJoints",state.transform,mossMaterial);state.AuthoredTriangles+=(band.t.Count+roots.t.Count+moss.t.Count)/3;
            }
            state.RoomStone=roomRenderers.ToArray();
            // A root crown at the rear wall, entirely above the player's head, gives the Vigia chamber a focal silhouette.
            var crown=new Geo();for(int i=-3;i<=3;i++)Tube(crown,new List<Vector3>{new Vector3(-3,3.0f,105.5f),new Vector3(-3+i*.55f,3.9f,105.4f),new Vector3(-3+i*1.35f,4.5f+Mathf.Abs(i)*.16f,105.0f),new Vector3(-3+i*1.85f,5.5f,104.4f)},.14f);SaveAtmosphere(crown,"VigiaRootCrown",state.transform,rootMaterial);state.AuthoredTriangles+=crown.t.Count/3;
            var polished=All<FirstLamentRoomArt>(scene).Single();var lights=polished.VisualRoot.GetComponentsInChildren<Light>(true).Where(l=>l.enabled).ToArray();if(lights.Length!=3)throw new IOException("Preserve three local lights");
            var positions=new[]{new Vector3(-5,4.2f,24),new Vector3(0,4.2f,59),new Vector3(1,5,94)};var lightColors=new[]{new Color(1,.79f,.53f),new Color(.65f,.82f,.59f),new Color(.86f,.85f,.68f)};var ranges=new[]{26f,19f,23f};
            for(int i=0;i<lights.Length;i++){lights[i].transform.position=positions[i];lights[i].color=lightColors[i];lights[i].intensity=i==1?5:5.5f;lights[i].range=ranges[i];lights[i].type=LightType.Point;lights[i].shadows=LightShadows.None;lights[i].lightmapBakeType=LightmapBakeType.Realtime;}state.LocalLights=lights;
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=navBytes.SequenceEqual(File.ReadAllBytes(navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Presentation must preserve physics/navigation");
            receipt.triangles=state.AuthoredTriangles;receipt.stoneBlocks=state.StoneBlocks;AuditAtmosphere(scene,receipt);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Save failed");VerifyAtmosphere(scene);
        }
        static void VerifyAtmosphere(UnityEngine.SceneManagement.Scene scene)
        {Verify(scene);var a=All<FirstLamentAtmosphere>(scene).Single();if(a.Background.Length!=4||a.RoomStone.Length!=4||a.LocalLights.Length!=3||a.LocalLights.Any(l=>!l.enabled||l.shadows!=LightShadows.None)||a.GetComponentsInChildren<Collider>().Length!=0)throw new InvalidDataException("Atmosphere inventory mismatch");}
    }
}
