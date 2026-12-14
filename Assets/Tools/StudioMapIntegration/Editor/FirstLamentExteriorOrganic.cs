using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        public static void FinishExteriorBatch()
        {
            try{var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-exterior-finish-id");if(index<0)throw new ArgumentException("Fresh finish id required");FinishExteriorOrganic(args[index+1]);EditorApplication.Exit(0);}
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(2);}
        }
        static void FinishExteriorOrganic(string id)
        {
            var scene=OpenExterior();var ground=All<VeldrathGround>(scene).Single();string prefabPath=ExteriorArt+"/FirstLamentExteriorEntrance.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();var parent=owner.Architecture.transform;
                if(parent.Find("RockAndRootBankLeft")!=null)throw new IOException("Preserve final organic finish");
                float Floor(float x,float z){var p=prefab.transform.TransformPoint(new Vector3(x,0,z));return ground.At(new Vector2(p.x,p.z)).y-prefab.transform.position.y;}
                void Replace(Geo geo,string name,bool smooth=false)
                {
                    var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);var asset=AssetDatabase.LoadAssetAtPath<Mesh>(ExteriorArt+"/"+name+".asset");
                    EditorUtility.CopySerialized(mesh,asset);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);
                    foreach(var c in prefab.GetComponentsInChildren<MeshCollider>())if(c.sharedMesh==asset){c.sharedMesh=null;c.sharedMesh=asset;}
                }
                var hill=new Geo();const int nx=24,nz=16;
                Vector3 Hill(int x,int z)
                {
                    float px=-9+x*18f/nx,pz=Mathf.Lerp(-.85f,-12,z/(float)nz);
                    float ellipse=Mathf.Max(0,1-px*px/81-(pz+4.6f)*(pz+4.6f)/54);
                    float noise=Mathf.PerlinNoise(px*.37f+19,pz*.31f+37)-.5f;
                    float h=5.45f*Mathf.Pow(ellipse,.82f)+noise*1.7f*ellipse;
                    if(z==nz)h=0;return new Vector3(px,Floor(px,pz)+h-.035f,pz);
                }
                for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)hill.Quad(Hill(x,z),Hill(x+1,z),Hill(x+1,z+1),Hill(x,z+1));
                for(int x=0;x<nx;x++)
                {
                    float mid=-9+(x+.5f)*18f/nx;if(Mathf.Abs(mid)<2.7f)continue;
                    var a=Hill(x,0);var b=Hill(x+1,0);hill.Quad(new Vector3(a.x,Floor(a.x,a.z)-.12f,a.z),new Vector3(b.x,Floor(b.x,b.z)-.12f,b.z),b,a);
                }
                Replace(hill,"GroundJoinedWoodedMound",true);
                var wings=new Geo();var random=new System.Random(301129);float Unit()=>(float)random.NextDouble();
                foreach(float side in new[]{-1f,1f})
                {
                    float[] ends=side<0?new[]{7.8f,7.2f,6.7f,5.6f,4.5f}:new[]{6.9f,6.5f,5.4f,5.6f,4.1f,4.2f};
                    for(int row=0;row<ends.Length;row++)
                    {
                        float x=2.71f;while(x<ends[row]-.12f)
                        {
                            float width=Mathf.Min(ends[row]-x,(row%2==1&&x<2.72f?.57f:.87f)+Unit()*.21f),cx=side*(x+width*.5f);
                            TargetBlock(wings,new Vector3(cx,Floor(cx,0)+.23f+row*.47f+(Unit()-.5f)*.055f,-.13f+(Unit()-.5f)*.13f),new Vector3(1,(Unit()-.5f)*.045f,0).normalized,Vector3.forward,width-.023f,.43f+Unit()*.026f,.83f,.045f);x+=width;
                        }
                    }
                }
                Replace(wings,"WeatheredFlankingRuins");
                // Place the existing rock bank at ground level, supporting and partly burying the left ruin.
                var bank=parent.Find("WeatheredRootRockCrown");bank.name="RockAndRootBankLeft";bank.localPosition=new Vector3(-4.95f,Floor(-4.95f,-3.4f)-.25f,-3.4f);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9TripoStudioCandidates_v001/RootRockBank/Candidate_RootRockBank.prefab");
                var renderers=source.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                var model=bank.GetChild(0);var scale=new Vector3(5.65f/bounds.size.x,5.0f/bounds.size.y,6.3f/bounds.size.z);model.localScale=scale;model.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),scale);
                var rockMaterial=new Material(model.GetComponentInChildren<Renderer>().sharedMaterial){name="DampRootRockBank"};rockMaterial.SetFloat("_Smoothness",.08f);rockMaterial.SetFloat("_Metallic",0);rockMaterial.SetColor("_BaseColor",new Color(.78f,.82f,.73f));AssetDatabase.CreateAsset(rockMaterial,ExteriorArt+"/DampRootRockBank.mat");
                foreach(var r in model.GetComponentsInChildren<Renderer>())r.sharedMaterial=rockMaterial;
                var filters=model.GetComponentsInChildren<MeshFilter>();var proxies=prefab.transform.Find("Collision").GetComponentsInChildren<MeshCollider>().Where(c=>c.name=="CrownRockProxy").ToArray();
                if(filters.Length!=proxies.Length)throw new IOException("Preserve known rock collision ownership");
                for(int i=0;i<filters.Length;i++){proxies[i].transform.SetPositionAndRotation(filters[i].transform.position,filters[i].transform.rotation);proxies[i].transform.localScale=filters[i].transform.lossyScale;}
                // Alpha-clipped, noisy soil edges avoid a rectangular patch; original road material/texture are untouched.
                var material=AssetDatabase.LoadAssetAtPath<Material>(ExteriorArt+"/EntranceEarthApproach.mat");var original=material.GetTexture("_BaseMap");
                var rt=RenderTexture.GetTemporary(256,512,0,RenderTextureFormat.ARGB32);var active=RenderTexture.active;
                Texture2D texture=null;
                try
                {
                    Graphics.Blit(original,rt);RenderTexture.active=rt;texture=new Texture2D(256,512,TextureFormat.RGBA32,true){name="RaggedEarthTrack",wrapMode=TextureWrapMode.Clamp};texture.ReadPixels(new Rect(0,0,256,512),0,0);texture.Apply();
                    var colors=texture.GetPixels();for(int y=0;y<512;y++)for(int x=0;x<256;x++)
                    {
                        float u=x/255f,v=y/511f,edge=Mathf.Abs(u-.5f)*2;
                        float feather=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,.98f,edge));feather*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.80f,1,v));
                        float grain=Mathf.PerlinNoise(x*.17f+13,y*.13f+7);
                        var c=colors[y*256+x];c.a=feather>grain*.88f?1:0;colors[y*256+x]=c;
                    }
                    texture.SetPixels(colors);texture.Apply(true,false);AssetDatabase.CreateAsset(texture,ExteriorArt+"/RaggedEarthTrack.asset");
                }
                finally{RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
                material.SetTexture("_BaseMap",texture);material.SetTextureScale("_BaseMap",Vector2.one);material.SetTextureOffset("_BaseMap",Vector2.zero);material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.4f);material.EnableKeyword("_ALPHATEST_ON");material.SetOverrideTag("RenderType","TransparentCutout");material.renderQueue=2450;EditorUtility.SetDirty(material);
                var track=new Geo();for(int row=0;row<14;row++)
                {
                    float z=.05f+row*.85f,next=z+.86f,w=1.57f+Mathf.Sin(z*.63f)*.12f,wn=1.57f+Mathf.Sin(next*.63f)*.12f,center=Mathf.Sin(z*.35f)*.16f,cn=Mathf.Sin(next*.35f)*.16f;
                    Vector3 P(float x,float pz)=>new Vector3(x,Floor(x,pz)+.012f,pz);
                    int n=track.uv.Count;track.Quad(P(center-w,z),P(cn-wn,next),P(cn+wn,next),P(center+w,z));
                    var uv=new[]{new Vector2(0,row/14f),new Vector2(0,(row+1)/14f),new Vector2(1,(row+1)/14f),new Vector2(0,row/14f),new Vector2(1,(row+1)/14f),new Vector2(1,row/14f)};for(int i=0;i<6;i++)track.uv[n+i]=uv[i];
                }
                Replace(track,"EarthTrackToThreshold");
                var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");var trees=parent.Find("ThresholdWoodland");var collision=prefab.transform.Find("Collision");
                var places=new[]{new Vector2(-14,-3),new Vector2(-11,-12),new Vector2(12,-10),new Vector2(11,6)};
                for(int i=0;i<places.Length;i++)
                {
                    var entry=library.Find(i%2==0?"TwistedTree":"TwistedTreeB");var tree=Object.Instantiate(entry.Prefab,trees,false);tree.name="GreenForestCluster"+i;tree.transform.localPosition=new Vector3(places[i].x,Floor(places[i].x,places[i].y),places[i].y);
                    var old=tree.GetComponentInChildren<CapsuleCollider>();var go=new GameObject("GreenTreeProxy"+i);go.transform.SetParent(collision,false);go.transform.position=tree.transform.position;
                    var capsule=go.AddComponent<CapsuleCollider>();EditorUtility.CopySerialized(old,capsule);Object.DestroyImmediate(old);
                    var obstacle=go.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Capsule;obstacle.center=capsule.center;obstacle.radius=capsule.radius;obstacle.height=capsule.height;obstacle.carving=true;
                }
                var greenery=parent.Find("NaturalGroundCover");for(int i=0;i<greenery.childCount;i++)
                {
                    var child=greenery.GetChild(i);var renderer=child.GetComponentInChildren<SpriteRenderer>();var family=library.Find(i%4==0?"SmallFlowers":i%4==1?"DarkShrub":"Broadleaf");
                    if(renderer!=null){var sourceRenderer=family.Prefab.GetComponentInChildren<SpriteRenderer>();renderer.sprite=sourceRenderer.sprite;renderer.sharedMaterial=sourceRenderer.sharedMaterial;}
                }
                owner.Triangles=parent.GetComponentsInChildren<MeshFilter>().Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3));
                if(owner.Triangles>26000)throw new IOException("Organic finish exceeds original geometry budget");
                PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var current=All<FirstLamentEntrancePresentation>(scene).Single(p=>p.Exterior);
            File.WriteAllText(ExteriorDoc+"/Runs/"+id+".json","{\"success\":true,\"triangles\":"+current.Triangles+",\"colliders\":"+current.GetComponentsInChildren<Collider>().Length+",\"trees\":12}");
        }
    }
}
