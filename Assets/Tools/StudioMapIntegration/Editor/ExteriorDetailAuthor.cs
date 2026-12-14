using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Edrath.Core;
using Edrath.Veldrath;
namespace Edrath.StudioMap.Editor { public static class ExteriorDetailAuthor {
public const string Doc="Docs/Phase9/ExteriorDetail_20261206_01",Art="Assets/Game/Art/Phase9ExteriorDetail_v001";
[Serializable]sealed class Receipt{public string id,action,error;public bool success;}
public static void RunBatch(){var a=Environment.GetCommandLineArgs();string Arg(string k){int i=Array.IndexOf(a,k);return i>=0?a[i+1]:null;}var r=new Receipt{id=Arg("-living-id"),action=Arg("-living-action")};try{if(Application.unityVersion!="6000.5.5f1"||EditorUtility.scriptCompilationFailed)throw new IOException("Pinned Editor required");if(r.action=="apply")Apply();else if(r.action=="weather")WeatherBody();else if(r.action=="body")BodyMaterial();else if(r.action=="typography")Typography();else if(r.action=="finish")Finish();else if(r.action=="audit")Audit();else if(r.action=="build")ExteriorDetailBuild.Build(r.id);else throw new IOException("Unknown action");r.success=true;}catch(Exception e){r.error=e.ToString();Debug.LogError(r.error);}Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+r.id+".json",JsonUtility.ToJson(r,true));EditorApplication.Exit(r.success?0:1);}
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
        static void WeatherBody(){var source=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/RestWeatheredStone.mat");var target=AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/RestBodyStone.mat");target.shader=Shader.Find("Edrath/Veldrath/RestWeatheredSurface");target.CopyPropertiesFromMaterial(source);target.shader=Shader.Find("Edrath/Veldrath/RestWeatheredSurface");target.SetColor("_BaseColor",new Color(.60f,.66f,.50f));target.SetFloat("_Wind",0);target.SetFloat("_Visibility",1);target.renderQueue=2000;EditorUtility.SetDirty(target);AssetDatabase.SaveAssets();}
        static void BodyMaterial(){var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorDetailPresentation>()).Single();var old=p.Sites[0].RestMaterial;string asset=Art+"/Materials/RestBodyStone.mat";if(AssetDatabase.LoadAssetAtPath<Material>(asset)!=null)throw new IOException("Preserve previous body candidate");var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="RestBodyStone"};material.SetTexture("_BaseMap",old.GetTexture("_BaseMap"));material.SetColor("_BaseColor",new Color(.60f,.66f,.50f));material.SetFloat("_Smoothness",.16f);material.SetTextureScale("_BaseMap",new Vector2(1.3f,1.3f));AssetDatabase.CreateAsset(material,asset);foreach(var site in p.Sites)site.RestMaterial=material;var model=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name=="RestStone_0").GetComponentInChildren<MeshFilter>().sharedMesh;File.WriteAllText(Doc+"/RestBodyMeshAudit.txt",model.name+" | vertexColor="+model.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)+" | uv="+model.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)+" | Lit material does not multiply auxiliary vertex COLOR");EditorUtility.SetDirty(p);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));}finally{EditorSceneManager.CloseScene(scene,true);}}
        static void Typography(){var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorDetailPresentation>()).Single();string asset=Art+"/Materials/InscribedWorldText.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(asset);if(material==null){material=new Material(Shader.Find("Edrath/Veldrath/InscribedWorldText")){name="InscribedWorldText"};AssetDatabase.CreateAsset(material,asset);}p.TextMaterial=material;EditorUtility.SetDirty(p);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(p,true));}finally{EditorSceneManager.CloseScene(scene,true);}}
        static void Finish(){var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var p=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorDetailPresentation>()).Single();foreach(var s in p.Sites){s.AfterGround.renderQueue=3000;s.AfterGround.SetOverrideTag("RenderType","Transparent");s.AfterGround.SetFloat("_SrcBlend",5);s.AfterGround.SetFloat("_DstBlend",10);s.AfterGround.SetFloat("_ZWrite",0);EditorUtility.SetDirty(s.AfterGround);}AssetDatabase.SaveAssets();}finally{EditorSceneManager.CloseScene(scene,true);}}
        static void Audit(){var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);try{var marker=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ExteriorDetailPresentation>()).Single();if(marker.Sites.Length!=4||marker.Sites.Any(s=>s.Visual==null||s.AfterMesh==null||s.RestLamp==null))throw new IOException("Incomplete authored sites");File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(marker,true));}finally{EditorSceneManager.CloseScene(scene,true);}}
        static Material CopyMat(string source,string name,Color tint,float wind=0)
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(source);if(original==null)throw new IOException(source);var m=new Material(original){name=name};m.shader=Shader.Find("Edrath/Veldrath/ExteriorWeatheredSurface");m.SetColor("_BaseColor",tint);m.SetFloat("_Wind",wind);AssetDatabase.CreateAsset(m,Art+"/Materials/"+name+".mat");return m;
        }
        static void Apply()
        {
            if(Directory.Exists(Art))throw new IOException("Preserve earlier candidate");Directory.CreateDirectory(Art+"/Meshes");Directory.CreateDirectory(Art+"/Materials");AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                T[] All<T>()where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();var prior=All<ExteriorIntegrationPresentation>().Single();var ground=All<VeldrathGround>().Single();var root=new GameObject("ExteriorDetail_v001");var marker=root.AddComponent<ExteriorDetailPresentation>();var sites=new List<ExteriorDetailPresentation.Site>();
                var leaf=CopyMat("Assets/Game/Art/Phase9GroveFinish_v001/Materials/ClusteredLeafLitter.mat","GatheredLeaves",new Color(.42f,.37f,.17f));var fern=CopyMat("Assets/Game/Art/Phase9GroveFinish_v001/Materials/LivingFern.mat","ShadedFern",new Color(.27f,.37f,.16f),.014f);var stone=CopyMat("Assets/Game/Art/Phase9ExteriorIntegration_v001/Materials/WetMossStone.mat","RestWeatheredStone",new Color(.52f,.57f,.42f));var wood=CopyMat("Assets/Game/Art/Phase9ExteriorIntegration_v001/Materials/CarvedWood.mat","RestOldWood",new Color(.52f,.39f,.23f));var bark=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9ExteriorIntegration_v001/Materials/WeatheredRoots.mat");var bronze=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9ExteriorIntegration_v001/Materials/WornInlay.mat");
                var flame=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="RestLanternGlass"};flame.SetColor("_BaseColor",new Color(.73f,.31f,.06f));flame.EnableKeyword("_EMISSION");flame.SetColor("_EmissionColor",new Color(1,.42f,.06f)*1.5f);AssetDatabase.CreateAsset(flame,Art+"/Materials/RestLanternGlass.mat");
                foreach(var old in prior.Sites)
                {
                    int i=old.Index;var visual=new GameObject("D"+(i+1)+"_GroundAndRestDetail");visual.transform.SetParent(root.transform,false);visual.transform.SetPositionAndRotation(old.Portal,old.Root.rotation);var tr=visual.transform;
                    Vector3 Earth(Vector3 local,float h=0){var p=tr.TransformPoint(local);return tr.InverseTransformPoint(ground.At(new Vector2(p.x,p.z)))+Vector3.up*h;}
                    var mf=old.Visual.Find("D"+(i+1)+"_IrregularForecourt").GetComponent<MeshFilter>();var mesh=UnityEngine.Object.Instantiate(mf.sharedMesh);mesh.name="D"+(i+1)+"_BrokenSoilMix";var vertices=mesh.vertices;var colors=mesh.colors;
                    for(int n=0;n<colors.Length;n++){var v=vertices[n];float islands=(Mathf.Sin(v.x*.73f+v.z*.26f)*Mathf.Cos(v.z*.51f-v.x*.19f)+1)*.5f;float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.3f,2.9f,Mathf.Abs(v.x-Mathf.Sin(v.z*.28f)*.6f)));colors[n].a*=Mathf.Max(.18f+path*.50f,Mathf.SmoothStep(0,1,islands)*.65f);}mesh.colors=colors;AssetDatabase.CreateAsset(mesh,Art+"/Meshes/"+mesh.name+".asset");
                    var groundMat=CopyMat("Assets/Game/Art/Phase9ExteriorIntegration_v001/Materials/WornForecourt.mat","D"+(i+1)+"_SoilBlend",i==1?new Color(.72f,.86f,.57f):i==2?new Color(.82f,.82f,.64f):new Color(.85f,.85f,.65f));
                    var leaves=new Shape();var plants=new Shape();var rocks=new Shape();var roots=new Shape();var random=new System.Random(6170+i);
                    for(int c=0;c<14;c++)
                    {
                        float side=c%2==0?-1:1;var center=new Vector3(side*(4.8f+(c%3)*1.5f),0,-2+(c/2)*3.4f);
                        for(int n=0;n<34;n++){float angle=(float)random.NextDouble()*Mathf.PI*2,dist=Mathf.Sqrt((float)random.NextDouble())*1.6f;var p=Earth(center+new Vector3(Mathf.Cos(angle)*dist,0,Mathf.Sin(angle)*dist*.65f),.025f);var q=Quaternion.Euler(0,n*137+i*23,0);float length=.10f+(float)random.NextDouble()*.13f;Vector3 a=q*new Vector3(0,0,length),b=q*new Vector3(length*.32f,.018f,0);leaves.Tri(p-a,p+b,p+a);leaves.Tri(p-a,p+a,p-b);}
                        if(c%2==0){var p=Earth(center,.06f);rocks.Box(p,new Vector3(.28f,.13f,.24f),c*41);}
                        if(c%3==0)for(int f=0;f<6;f++)for(int n=1;n<7;n++){var q=Quaternion.Euler(0,f*60+i*13,0);float t=n/7f;var p=Earth(center+q*new Vector3(0,0,t*.65f),.10f+Mathf.Sin(t*Mathf.PI)*.29f);var a=q*new Vector3(.10f*(1-t),-.04f,.10f);plants.Tri(p,p+a,p+q*new Vector3(0,.025f,.15f));plants.Tri(p,p+q*new Vector3(0,.025f,.15f),p+q*new Vector3(-.10f*(1-t),-.04f,.10f));}
                    }
                    for(int n=0;n<6;n++){float side=n%2==0?-1:1;var a=new Vector3(side*(5.8f+n*.2f),0,2+n*1.6f);var b=a+new Vector3(side*2.6f,0,2);roots.Root(t=>Earth(Vector3.Lerp(a,b,t)+new Vector3(0,0,Mathf.Sin(t*5+n)*.22f),.01f+.12f*(1-t)),.095f);}
                    leaves.Save("D"+(i+1)+"_GatheredLitter",tr,leaf);plants.Save("D"+(i+1)+"_SupportFerns",tr,fern);rocks.Save("D"+(i+1)+"_SmallStoneClusters",tr,stone);roots.Save("D"+(i+1)+"_BuriedRootTips",tr,bark);
                    var xz=VeldrathRegionalLocations.ExteriorXZ(i)+new Vector2(-8.4f,-5);var rest=ground.At(xz);var localRest=tr.InverseTransformPoint(rest);var shrine=new Shape();var cage=new Shape();var glass=new Shape();var inlay=new Shape();
                    // Decorative base and thin lantern remain inside/beside the existing solid rest stone; no new collision.
                    shrine.Box(localRest+Vector3.up*.09f,new Vector3(1.55f,.20f,1.25f),8);shrine.Box(localRest+new Vector3(0,.40f,.42f),new Vector3(1.18f,.40f,.14f));
                    for(int n=0;n<7;n++){float a=n*Mathf.PI*2/7;shrine.Box(localRest+new Vector3(Mathf.Cos(a)*.66f,.06f,Mathf.Sin(a)*.55f),new Vector3(.34f,.15f,.28f),n*51);}
                    var lamp=localRest+new Vector3(-.64f,0,-.10f);cage.Box(lamp+Vector3.up*.70f,new Vector3(.065f,1.4f,.065f));cage.Box(lamp+new Vector3(.13f,1.40f,0),new Vector3(.32f,.06f,.06f));var bulb=lamp+new Vector3(.25f,1.11f,0);glass.Box(bulb,new Vector3(.18f,.25f,.16f));cage.Box(bulb+Vector3.up*.16f,new Vector3(.25f,.07f,.23f));cage.Box(bulb-Vector3.up*.16f,new Vector3(.24f,.06f,.22f));for(int k=-1;k<=1;k+=2)cage.Box(bulb+new Vector3(k*.1f,0,.085f),new Vector3(.025f,.30f,.025f));
                    inlay.Box(localRest+new Vector3(0,.80f,.40f),new Vector3(.24f,.035f,.035f),25);inlay.Box(localRest+new Vector3(0,.80f,.40f),new Vector3(.24f,.035f,.035f),-25);
                    shrine.Save("D"+(i+1)+"_RestCairnBase",tr,stone);cage.Save("D"+(i+1)+"_RestLanternFrame",tr,wood);glass.Save("D"+(i+1)+"_RestLanternGlass",tr,flame);inlay.Save("D"+(i+1)+"_RestInlay",tr,bronze);
                    var lampGo=new GameObject("D"+(i+1)+"_RestWarmLight");lampGo.transform.SetParent(tr,false);lampGo.transform.localPosition=bulb;var light=lampGo.AddComponent<Light>();light.type=LightType.Point;light.lightmapBakeType=LightmapBakeType.Realtime;light.color=new Color(1,.67f,.30f);light.intensity=1.25f;light.range=3.2f;light.shadows=LightShadows.None;light.enabled=false;
                    sites.Add(new ExteriorDetailPresentation.Site{Index=i,Visual=tr,Forecourt=mf,BeforeMesh=mf.sharedMesh,AfterMesh=mesh,BeforeGround=mf.GetComponent<Renderer>().sharedMaterial,AfterGround=groundMat,RestMaterial=stone,RestPosition=rest,LabelPosition=tr.TransformPoint(localRest+new Vector3(0,.40f,.505f)),LabelRotation=Quaternion.LookRotation(-old.Outward),Key=old.Lights[0],RestLamp=light,Triangles=leaves.Triangles+plants.Triangles+rocks.Triangles+roots.Triangles+shrine.Triangles+cage.Triangles+glass.Triangles+inlay.Triangles});visual.SetActive(false);
                }
                marker.Sites=sites.ToArray();File.WriteAllText(Doc+"/Composition.json",JsonUtility.ToJson(marker,true));File.WriteAllText(Doc+"/LightingAudit.json",JsonUtility.ToJson(new LightAudit{urp=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.name,existingLights=All<Light>().Length,additionalPerObject=4,localAddedPerSite=1,shadowsAdded=0},true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        [Serializable]sealed class LightAudit{public string urp;public int existingLights,additionalPerObject,localAddedPerSite,shadowsAdded;}
    }
}
