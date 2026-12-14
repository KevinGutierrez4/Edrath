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
    public static partial class StudioMapIntegrationAuthor {public static void BuildConceptTarget(string id)=>BuildIntegratedCampaign(id,File.Exists(FirstLamentArchitectureAuthor.TargetDoc+"/RootContactFinal/BuildGate.json")?FirstLamentArchitectureAuthor.TargetDoc+"/RootContactFinal":FirstLamentArchitectureAuthor.TargetDoc);}
    public static partial class FirstLamentArchitectureAuthor
    {
        public const string TargetDoc="Docs/Phase9/FirstLamentConceptTarget_20261128_01",TargetArt="Assets/Game/Art/Phase9FirstLamentConceptTarget_v001";
        [Serializable]sealed class TargetReceipt{public string id,action,utc,error;public bool success,physicsPreserved,navigationPreserved;public int triangles,blocks,roots,arches;public float ambient;}
        static int targetTriangles,targetBlocks,targetRoots,targetArches;
        public static void TargetRunBatch()
        {
            var args=Environment.GetCommandLineArgs();string action=args[Array.IndexOf(args,"-first-lament-action")+1],id=args[Array.IndexOf(args,"-first-lament-id")+1];Directory.CreateDirectory(TargetDoc+"/Runs");var r=new TargetReceipt{id=id,action=action,utc=DateTime.UtcNow.ToString("O")};string file=TargetDoc+"/Runs/"+id+".json";if(File.Exists(file))throw new IOException("Fresh receipt required");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Preserve Editor version");if(action=="apply")ApplyConceptTarget(r);else if(action=="refine")RefineConceptTarget(r);else if(action=="finish")FinishConceptTarget(r);else if(action=="signal")FinalizeTargetDetails(r);else if(action=="kit")ElevateConceptVolume(r);else if(action=="solids")CorrectRootContact(r);else if(action=="repair"){foreach(string name in new[]{"WeatheredAshlar","WornFlagstone","RidgedRootBark"}){var m=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/"+name+".mat");m.SetTextureScale("_BumpMap",m.GetTextureScale("_BaseMap"));m.SetTextureOffset("_BumpMap",m.GetTextureOffset("_BaseMap"));EditorUtility.SetDirty(m);}AssetDatabase.SaveAssets();}else if(action=="audit")InspectTargetMetrics(Open(),r);else if(action=="verify")VerifyConceptTarget(Open());else if(action=="build")StudioMapIntegrationAuthor.BuildConceptTarget(id);else throw new ArgumentException(action);r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogException(e);}File.WriteAllText(file,JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:2);
        }
        static GameObject TargetSave(Geo geo,string name,Transform parent,Material material,bool smooth=false)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);AssetDatabase.CreateAsset(mesh,TargetArt+"/"+name+".asset");go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.TwoSided;targetTriangles+=geo.t.Count/3;return go;
        }
        static void SmoothTarget(Mesh m)
        {
            var v=m.vertices;var n=m.normals;var sums=new Dictionary<Vector3,Vector3>();for(int i=0;i<v.Length;i++){if(!sums.ContainsKey(v[i]))sums[v[i]]=Vector3.zero;sums[v[i]]+=n[i];}for(int i=0;i<n.Length;i++)n[i]=sums[v[i]].normalized;m.normals=n;m.RecalculateTangents();
        }
        // Chamfered front face with full thickness; visual meshes never own physics.
        static void TargetBlock(Geo g,Vector3 c,Vector3 right,Vector3 front,float w,float h,float depth,float bevel=.045f)
        {
            var up=Vector3.up;var a=c-right*w/2-up*h/2;var b=c+right*w/2-up*h/2;var d=c-right*w/2+up*h/2;var e=c+right*w/2+up*h/2;
            var ai=a+right*bevel+up*bevel+front*bevel;var bi=b-right*bevel+up*bevel+front*bevel;var di=d+right*bevel-up*bevel+front*bevel;var ei=e-right*bevel-up*bevel+front*bevel;
            g.Quad(ai,bi,ei,di);g.Quad(a,b,bi,ai);g.Quad(b,e,ei,bi);g.Quad(e,d,di,ei);g.Quad(d,a,ai,di);g.Quad(a-front*depth,b-front*depth,b,a);g.Quad(b-front*depth,e-front*depth,e,b);g.Quad(e-front*depth,d-front*depth,d,e);g.Quad(d-front*depth,a-front*depth,a,d);targetBlocks++;
        }
        static void TargetRoot(Geo g,Vector3[] controls,float radius,float seed)
        {
            int count=(controls.Length-1)*9;var p=new List<Vector3>();for(int j=0;j<=count;j++){float t=j/(float)count*(controls.Length-1);int k=Mathf.Min(controls.Length-2,Mathf.FloorToInt(t));float u=t-k;var a=controls[Mathf.Max(0,k-1)];var b=controls[k];var c=controls[k+1];var d=controls[Mathf.Min(controls.Length-1,k+2)];p.Add(.5f*((2*b)+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u));}
            const int sides=14;var rings=new Vector3[count+1,sides+1];var distances=new float[count+1];var lastU=Vector3.zero;
            for(int j=0;j<=count;j++)
            {
                Vector3 tangent=(p[Math.Min(j+1,count)]-p[Math.Max(0,j-1)]).normalized;var u=lastU==Vector3.zero?Vector3.Cross(tangent,Vector3.forward).normalized:Vector3.ProjectOnPlane(lastU,tangent).normalized;if(u.sqrMagnitude<.1f)u=Vector3.Cross(tangent,Vector3.right).normalized;var v=Vector3.Cross(tangent,u).normalized;lastU=u;float radiusHere=radius*Mathf.Pow(1-j/(float)count,.7f)+.018f;
                if(j>0)distances[j]=distances[j-1]+Vector3.Distance(p[j-1],p[j]);
                for(int s=0;s<=sides;s++){float angle=(s%sides)*Mathf.PI*2/sides;float ridge=1+.10f*Mathf.Sin(angle*5+seed)+.06f*Mathf.Cos(angle*3+j*.13f+seed);rings[j,s]=p[j]+radiusHere*ridge*(u*Mathf.Cos(angle)+v*Mathf.Sin(angle));}
            }
            for(int j=0;j<count;j++)for(int s=0;s<sides;s++){int n=g.uv.Count;g.Quad(rings[j,s],rings[j,s+1],rings[j+1,s+1],rings[j+1,s]);var uv=new[]{new Vector2(s/(float)sides,distances[j]*.4f),new Vector2((s+1f)/sides,distances[j]*.4f),new Vector2((s+1f)/sides,distances[j+1]*.4f),new Vector2(s/(float)sides,distances[j]*.4f),new Vector2((s+1f)/sides,distances[j+1]*.4f),new Vector2(s/(float)sides,distances[j+1]*.4f)};for(int k=0;k<6;k++)g.uv[n+k]=uv[k];}
            for(int s=0;s<sides;s++){g.Tri(p[0],rings[0,s+1],rings[0,s]);g.Tri(p[count],rings[count,s],rings[count,s+1]);}targetRoots++;
        }
        static void TargetArch(Geo g,Vector3 center,Vector3 right,Vector3 normal,float radius=2.55f,float spring=2.2f,float depth=1.4f)
        {
            var up=Vector3.up;const float thickness=.5f;int blocks=17;
            Vector3 P(float angle,float r,float z)=>center+right*(Mathf.Cos(angle)*r)+up*(spring+Mathf.Sin(angle)*r)+normal*z;
            for(int i=0;i<blocks;i++)
            {
                float a=i*Mathf.PI/blocks+.006f,b=(i+1)*Mathf.PI/blocks-.006f;var a0=P(a,radius,depth/2);var b0=P(b,radius,depth/2);var a1=P(a,radius+thickness,depth/2);var b1=P(b,radius+thickness,depth/2);var za=normal*-depth;
                g.Quad(a0,b0,b1,a1);g.Quad(b0+za,a0+za,a1+za,b1+za);g.Quad(a0,a0+za,b0+za,b0);g.Quad(b1,a1,a1+za,b1+za);g.Quad(a1,a0,a0+za,a1+za);g.Quad(b0,b1,b1+za,b0+za);
            }
            foreach(float sign in new[]{-1f,1f})
            {
                float x=sign*(radius+thickness/2);for(float y=.3f;y<spring;y+=.55f)TargetBlock(g,center+right*x+up*y+normal*(depth/2),right,normal,.58f,.52f,depth);
                TargetBlock(g,center+right*x+up*.13f+normal*(depth/2+.04f),right,normal,.88f,.26f,depth+.12f);
                TargetBlock(g,center+right*x+up*(spring-.08f)+normal*(depth/2+.07f),right,normal,.85f,.28f,depth+.18f);
            }
            // Curved spandrel panels meet the same opening silhouette; no rectangular lintel behind.
            for(int i=0;i<44;i++)
            {float x0=-radius-thickness+i*(radius+thickness)*2/44f,x1=-radius-thickness+(i+1)*(radius+thickness)*2/44f;float Y(float x)=>spring+Mathf.Sqrt(Mathf.Max(0,(radius+thickness)*(radius+thickness)-x*x));var a=center+right*x0+up*Y(x0);var b=center+right*x1+up*Y(x1);var c=center+right*x1+up*9.0f;var d=center+right*x0+up*9;g.Quad(a,b,c,d);g.Quad(b-normal*.65f,a-normal*.65f,d-normal*.65f,c-normal*.65f);}
            targetArches++;
        }
        static Material TargetMaterial(string name,Texture2D texture,Color color,float scale,float smooth=.15f)
        {var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.SetTexture("_BaseMap",texture);m.SetTextureScale("_BaseMap",Vector2.one*scale);m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);AssetDatabase.CreateAsset(m,TargetArt+"/"+name+".mat");return m;}
        static void ApplyConceptTarget(TargetReceipt receipt)
        {
            var scene=Open();if(All<Transform>(scene).Any(t=>t.name=="ApprovedConceptPresentation"))throw new IOException("Target already exists");Directory.CreateDirectory(TargetArt);AssetDatabase.Refresh();
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);var state=All<FirstLamentArchitecture>(scene).Single();var presentation=state.Presentation.transform;var group=new GameObject("ApprovedConceptPresentation");group.transform.SetParent(presentation,false);
            var stoneTexture=ImportMap("ArtDirection/raw/FirstLamentConceptTarget_20261128_01/Stone.png",TargetArt+"/Stone.png");var barkTexture=ImportMap("ArtDirection/raw/FirstLamentConceptTarget_20261128_01/Bark.png",TargetArt+"/Bark.png");
            var stone=TargetMaterial("WeatheredAshlar",stoneTexture,new Color(.69f,.71f,.65f),.8f);var floor=TargetMaterial("WornFlagstone",stoneTexture,new Color(.73f,.75f,.69f),.65f,.22f);var bark=TargetMaterial("RidgedRootBark",barkTexture,new Color(.72f,.69f,.58f),1,.10f);var mortar=TargetMaterial("RecessedMortar",stoneTexture,new Color(.22f,.25f,.22f),.5f);
            // Existing backing walls/proxies remain; visible block relief replaces smooth paint.
            foreach(var r in presentation.GetComponentsInChildren<Renderer>(true))
            {
                if(r.name.EndsWith("WallRootWeave")||r.name=="RootButtresses"||r.name=="VigiaRootCrown")r.enabled=false;
                if(r.name.EndsWith("_Masonry"))r.sharedMaterial=mortar;
                if(r.name.StartsWith("IrregularFlagstones"))r.sharedMaterial=floor;
                if(r.name=="UnionRoofSpandrels")r.enabled=false;
            }
            // Superseded decorative arches are kept intact, disabled only visually.
            var details=presentation.Find("CollectionDetails");foreach(Transform t in details)if(t.name=="CAP_00"||t.name=="CAP_04")foreach(var r in t.GetComponentsInChildren<Renderer>())r.enabled=false;
            var plans=OrganicPlan();var masonry=new Geo();var roots=new Geo();
            foreach(var area in plans)
            {
                var lengths=area.Points.Select((p,i)=>Vector2.Distance(p,area.Points[(i+1)%area.Points.Length])).ToArray();float total=lengths.Sum();
                Vector2 At(float distance){distance=Mathf.Repeat(distance,total);for(int k=0;k<lengths.Length;k++){if(distance<=lengths[k])return Vector2.Lerp(area.Points[k],area.Points[(k+1)%lengths.Length],distance/lengths[k]);distance-=lengths[k];}return area.Points[0];}
                for(int row=0;row<9;row++)for(float s=(row%2)*.64f;s<total;s+=1.27f)
                {
                    var a=At(s);var b=At(s+1.24f);var mid=(a+b)*.5f;var d=(b-a).normalized;var outside=new Vector2(d.y,-d.x);if(plans.Any(other=>other!=area&&Inside(mid+outside*.02f,other.Points)))continue;
                    float y=.32f+row*.62f;var front=new Vector3(-outside.x,0,-outside.y);TargetBlock(masonry,new Vector3(mid.x,y,mid.y)+front*.035f,new Vector3(d.x,0,d.y),front,Vector2.Distance(a,b)-.02f,.59f,.17f,.028f);
                }
                // Four sculptural root masses per room, rooted within the wall's collision envelope.
                if(!new[]{"Entry","Mural","Sap","Guardian"}.Contains(area.Name))continue;
                for(int mass=0;mass<4;mass++)
                {
                    float s=total*(.09f+mass*.245f);var p=At(s);var d=(At(s+.3f)-At(s-.3f)).normalized;var front=new Vector3(-d.y,0,d.x);var right=new Vector3(d.x,0,d.y);var origin=new Vector3(p.x,0,p.y)-front*.38f;
                    Vector3 W(float x,float y,float inset)=>origin+right*x+Vector3.up*y+front*inset;
                    TargetRoot(roots,new[]{W(-.9f,-.18f,0),W(-.3f,.8f,.14f),W(.35f,2,.04f),W(-.25f,3.4f,-.03f),W(.7f,4.8f,.02f),W(1.9f,5.7f,-.1f)},.67f,mass);
                    TargetRoot(roots,new[]{W(0,1.7f,.08f),W(-.7f,.65f,.12f),W(-1.6f,.14f,.22f),W(-2.7f,.03f,.02f)},.30f,mass+1);
                    TargetRoot(roots,new[]{W(.1f,2.8f,.12f),W(.9f,3.7f,.1f),W(1.3f,4.7f,.08f),W(2.5f,5.2f,.04f)},.24f,mass+3);
                }
            }
            TargetSave(masonry,"BevelledMasonryCourses",group.transform,stone);TargetSave(roots,"SculpturalRootMasses",group.transform,bark,true);
            var arches=new Geo();foreach(var door in new[]{new Vector3(0,0,13.6f),new Vector3(2,0,18.5f),new Vector3(0,0,41.6f),new Vector3(0,0,51.5f),new Vector3(0,0,69.4f),new Vector3(0,0,82f)})TargetArch(arches,door,Vector3.right,Vector3.back);TargetSave(arches,"CompleteArchedThresholds",group.transform,stone);
            // Curved transverse ribs across each main room connect the columns to the existing vault.
            var ribs=new Geo();foreach(var row in new[]{(0f,6f,6.5f),(0f,25f,9f),(0f,35f,10f),(0f,60f,7f),(0f,90f,10f),(0f,100f,10f)})
            {
                for(int k=0;k<30;k++){float a=k*Mathf.PI/30,b=(k+1)*Mathf.PI/30;Vector3 P(float t,float offset,float z)=>new Vector3(row.Item1+Mathf.Cos(t)*(row.Item3+offset),5.45f+Mathf.Sin(t)*(2.1f+offset),row.Item2+z);ribs.Quad(P(a,0,-.16f),P(b,0,-.16f),P(b,0,.16f),P(a,0,.16f));ribs.Quad(P(a,.22f,.16f),P(b,.22f,.16f),P(b,.22f,-.16f),P(a,.22f,-.16f));ribs.Quad(P(a,0,.16f),P(b,0,.16f),P(b,.22f,.16f),P(a,.22f,.16f));ribs.Quad(P(b,0,-.16f),P(a,0,-.16f),P(a,.22f,-.16f),P(b,.22f,-.16f));}
            }TargetSave(ribs,"VaultStructuralRibs",group.transform,stone);
            // Scene-specific lighting; exterior scene is never touched. No camera or palette edits.
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.105f,.12f,.115f);RenderSettings.reflectionIntensity=.25f;RenderSettings.fogColor=new Color(.045f,.061f,.059f);RenderSettings.fogDensity=.009f;
            var main=All<Light>(scene).Single(l=>l.name=="Directional Light");main.intensity=.22f;main.color=new Color(.65f,.72f,.74f);RenderSettings.sun=main;
            var fill=All<Light>(scene).Single(l=>l.name=="VeldrathSoftFill");fill.enabled=false;
            var locals=All<FirstLamentAtmosphere>(scene).Single().LocalLights;var positions=new[]{new Vector3(-6.8f,2.2f,23),new Vector3(7.8f,2.2f,36),new Vector3(0,4,95)};
            for(int i=0;i<locals.Length;i++){locals[i].transform.position=positions[i];locals[i].color=i<2?new Color(1,.65f,.32f):new Color(.48f,.66f,.59f);locals[i].range=i<2?14:20;locals[i].intensity=i<2?6.0f:4.5f;}
            // Visible existing kit braziers justify local warm light; no new colliders or scripts.
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_28_Brazier.prefab");
            for(int i=0;i<2;i++){var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);go.name="MuralBrazier"+i;go.transform.SetParent(group.transform,false);go.transform.position=new Vector3(positions[i].x,0,positions[i].z);go.transform.localScale=Vector3.one*.7f;}
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Presentation changed collision/navigation");
            receipt.triangles=targetTriangles;receipt.blocks=targetBlocks;receipt.roots=targetRoots;receipt.arches=targetArches;receipt.ambient=RenderSettings.ambientLight.grayscale;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyConceptTarget(scene);CaptureConceptTarget("candidate01");
        }
        static void VerifyConceptTarget(UnityEngine.SceneManagement.Scene scene)
        {
            Verify(scene);var group=All<Transform>(scene).Single(t=>t.name=="ApprovedConceptPresentation");if(group.GetComponentsInChildren<Collider>(true).Length!=0)throw new IOException("Visual group must not introduce colliders");if(All<Light>(scene).Single(l=>l.name=="VeldrathSoftFill").enabled)throw new IOException("Interior exterior-style fill still enabled");if(RenderSettings.ambientLight.grayscale>.26f)throw new IOException("Uniform ambient too bright");
        }
        static void RefineConceptTarget(TargetReceipt receipt)
        {
            var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);var state=All<FirstLamentArchitecture>(scene).Single();var group=state.Presentation.transform.Find("ApprovedConceptPresentation");var plans=OrganicPlan();var roots=new Geo();
            var doors=new[]{new Vector2(0,14),new Vector2(2,18),new Vector2(0,42),new Vector2(0,52),new Vector2(0,70),new Vector2(0,82),new Vector2(-14,26),new Vector2(-13,38)};
            foreach(var area in plans.Where(a=>new[]{"Entry","Mural","Sap","Guardian"}.Contains(a.Name)))
            {
                var lengths=area.Points.Select((p,i)=>Vector2.Distance(p,area.Points[(i+1)%area.Points.Length])).ToArray();float total=lengths.Sum();
                Vector2 At(float distance){distance=Mathf.Repeat(distance,total);for(int k=0;k<lengths.Length;k++){if(distance<=lengths[k])return Vector2.Lerp(area.Points[k],area.Points[(k+1)%lengths.Length],distance/lengths[k]);distance-=lengths[k];}return area.Points[0];}
                for(int mass=0;mass<4;mass++)
                {
                    float s=total*(.09f+mass*.245f);bool safe=false;for(int attempt=0;attempt<40;attempt++){var point=At(s);var delta=(At(s+.2f)-At(s-.2f)).normalized;var outside=new Vector2(delta.y,-delta.x);safe=doors.All(d=>Vector2.Distance(point,d)>4.9f)&&!plans.Any(other=>other!=area&&Inside(point+outside*.12f,other.Points));if(safe)break;s+=1.4f;}if(!safe)continue;
                    Vector3 W(float along,float y,float inset){var p=At(s+along);var d=(At(s+along+.1f)-At(s+along-.1f)).normalized;var inward=new Vector3(-d.y,0,d.x);return new Vector3(p.x,y,p.y)+inward*(inset-.35f);}
                    TargetRoot(roots,new[]{W(-.9f,-.16f,0),W(-.3f,.8f,.1f),W(.35f,2,.04f),W(-.25f,3.4f,-.03f),W(.7f,4.8f,.02f),W(1.9f,5.7f,-.1f)},.57f,mass);
                    TargetRoot(roots,new[]{W(0,1.7f,.05f),W(-.7f,.65f,.10f),W(-1.6f,.14f,.18f),W(-2.7f,.03f,.02f)},.27f,mass+1);
                    TargetRoot(roots,new[]{W(.1f,2.8f,.10f),W(.9f,3.7f,.08f),W(1.3f,4.7f,.06f),W(2.5f,5.2f,.04f)},.23f,mass+3);
                }
            }
            // Major masses beside the reference arch, outside its clear passage.
            foreach(float sign in new[]{-1f,1f})
            {
                Vector3 W(float x,float y,float z)=>new Vector3(sign*(4.6f+x),y,41.6f+z);
                TargetRoot(roots,new[]{W(1,-.15f,0),W(.5f,.7f,-.1f),W(-.15f,1.9f,.03f),W(.5f,3.2f,0),W(.1f,4.6f,0),W(1.6f,5.8f,-.1f)},.64f,sign+5);
                TargetRoot(roots,new[]{W(0,1.8f,0),W(.9f,.7f,-.12f),W(2,.1f,-.1f),W(3,.015f,.1f)},.3f,sign+7);
                TargetRoot(roots,new[]{W(.4f,3.5f,0),W(1.6f,4.3f,.1f),W(2.5f,5.4f,.1f),W(3.5f,5.8f,0)},.24f,sign+9);
            }
            var source=AssetDatabase.LoadAssetAtPath<Mesh>(TargetArt+"/SculpturalRootMasses.asset");var replacement=roots.Mesh(source.name);SmoothTarget(replacement);EditorUtility.CopySerialized(replacement,source);EditorUtility.SetDirty(source);Object.DestroyImmediate(replacement);
            var stone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat");stone.SetColor("_BaseColor",new Color(.88f,.90f,.83f));EditorUtility.SetDirty(stone);
            foreach(var renderer in state.Presentation.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.EndsWith("_Vault")))renderer.sharedMaterial=stone;
            RenderSettings.ambientLight=new Color(.215f,.24f,.23f);RenderSettings.fogDensity=.007f;
            var locals=All<FirstLamentAtmosphere>(scene).Single().LocalLights;var positions=new[]{new Vector3(0,3.8f,7),new Vector3(-5.7f,3.2f,38),new Vector3(0,4,95)};
            for(int i=0;i<locals.Length;i++){locals[i].transform.position=positions[i];locals[i].color=i==1?new Color(1,.68f,.38f):new Color(.57f,.69f,.67f);locals[i].range=i==1?15:22;locals[i].intensity=i==1?9:6;}
            var lights=group.Find("LocalizedLighting");if(lights!=null)throw new IOException("Lighting refinement already installed");lights=new GameObject("LocalizedLighting").transform;lights.SetParent(group,false);
            foreach(var row in new[]{("MuralRight",new Vector3(5.7f,3.2f,38),new Color(1,.66f,.34f),9f,15f),("SapDepth",new Vector3(0,3.8f,60),new Color(.5f,.68f,.57f),6f,19f),("GalleryDepth",new Vector3(1,3.8f,46),new Color(.6f,.74f,.75f),5f,11f)})
            {var light=new GameObject(row.Item1).AddComponent<Light>();light.transform.SetParent(lights,false);light.transform.position=row.Item2;light.type=LightType.Point;light.range=row.Item5;light.intensity=row.Item4;light.color=row.Item3;light.shadows=LightShadows.None;light.lightmapBakeType=LightmapBakeType.Realtime;}
            for(int i=0;i<2;i++)group.Find("MuralBrazier"+i).position=new Vector3(i==0?-5.7f:5.7f,0,38);
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Refinement changed physics/navigation");receipt.roots=targetRoots;receipt.triangles=roots.t.Count/3;receipt.ambient=RenderSettings.ambientLight.grayscale;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyConceptTarget(scene);CaptureConceptTarget("candidate02");
        }
        static void CaptureConceptTarget(string id)
        {
            string folder=TargetDoc+"/Captures/"+id;Directory.CreateDirectory(folder);var go=new GameObject("Transient concept-target inspection camera");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=52;camera.nearClipPlane=.1f;camera.farClipPlane=140;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.024f,.031f,.043f);
            try{foreach(var row in new[]{("Mural",new Vector3(0,2.6f,28),new Vector3(0,3.2f,42)),("Door",new Vector3(0,2.1f,37),new Vector3(0,2.9f,42)),("Entry",new Vector3(0,2.2f,5),new Vector3(0,3,14)),("Guardian",new Vector3(0,2.3f,92),new Vector3(0,3,105))}){camera.transform.position=row.Item2;camera.transform.LookAt(row.Item3);var rt=RenderTexture.GetTemporary(1600,900,24);var previous=RenderTexture.active;var image=new Texture2D(1600,900,TextureFormat.RGB24,false);try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(folder+"/"+row.Item1+".png",image.EncodeToPNG());}finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);}}}finally{Object.DestroyImmediate(go);}
        }
    }
}
