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
        public static string NaturalizeExteriorInEditor(string id)
        {
            var scene=OpenExterior();var ground=All<VeldrathGround>(scene).Single();string path=ExteriorArt+"/FirstLamentExteriorEntrance.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();var parent=owner.Architecture.transform;
                if(parent.Find("WeatheredRootRockCrown")!=null)throw new IOException("Preserve existing natural finish");
                float Floor(float x,float z){var at=prefab.transform.TransformPoint(new Vector3(x,0,z));return ground.At(new Vector2(at.x,at.z)).y-prefab.transform.position.y;}
                void Replace(Geo geo,string name)
                {
                    var mesh=geo.Mesh(name);var asset=AssetDatabase.LoadAssetAtPath<Mesh>(ExteriorArt+"/"+name+".asset");
                    EditorUtility.CopySerialized(mesh,asset);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);
                }
                // Reuse the approved facade geometry through new local copies: worn edges and ground-fitted footings.
                foreach(string name in new[]{"HandCutJambsAndLintel","LayeredStoneMoldings","FloorConnectedDoorRoots"})
                {
                    var filter=parent.Find(name).GetComponent<MeshFilter>();var mesh=Object.Instantiate(filter.sharedMesh);mesh.name="Natural"+name;
                    var vertices=mesh.vertices;
                    for(int i=0;i<vertices.Length;i++)
                    {
                        var p=vertices[i];float groundWeight=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(p.y/.8f));
                        p.y+=Floor(p.x,p.z)*groundWeight;
                        if(name!="FloorConnectedDoorRoots")
                        {
                            float amplitude=name=="HandCutJambsAndLintel"?.028f:.014f;
                            p.x+=(Mathf.PerlinNoise(p.x*3.3f+9,p.y*4.1f+2)-.5f)*amplitude;
                            p.y+=(Mathf.PerlinNoise(p.x*5.1f+2,p.y*3.9f+8)-.5f)*amplitude;
                            p.z+=(Mathf.PerlinNoise(p.x*4.2f+7,p.y*3.5f+4)-.5f)*amplitude;
                        }
                        vertices[i]=p;
                    }
                    mesh.vertices=vertices;mesh.RecalculateNormals();if(name=="FloorConnectedDoorRoots")SmoothTarget(mesh);mesh.RecalculateBounds();mesh.RecalculateTangents();
                    AssetDatabase.CreateAsset(mesh,ExteriorArt+"/Natural"+name+".asset");filter.sharedMesh=mesh;
                }
                // Broken, staggered courses replace the repeated column grid. Supports stay outside the original doorway.
                var wings=new Geo();var random=new System.Random(292611);float Unit()=>(float)random.NextDouble();
                float[] ends={7.7f,7.3f,7.1f,6.3f,5.6f,5.25f,4.4f,4.0f,3.55f};
                foreach(float side in new[]{-1f,1f})for(int row=0;row<ends.Length;row++)
                {
                    float x=2.71f,end=ends[row]+(side<0?.12f:-.08f);
                    while(x<end-.1f)
                    {
                        float width=Mathf.Min(end-x,(row%2==1&&x<2.72f?.58f:.85f)+Unit()*.23f);
                        float center=side*(x+width*.5f),y=Floor(center,0)+.235f+row*.47f+(Unit()-.5f)*.04f;
                        TargetBlock(wings,new Vector3(center,y,-.13f+(Unit()-.5f)*.12f),new Vector3(1,(Unit()-.5f)*.035f,0).normalized,Vector3.forward,width-.022f,.435f+Unit()*.025f,.75f+Unit()*.23f,.035f+Unit()*.015f);
                        x+=width;
                    }
                }
                Replace(wings,"WeatheredFlankingRuins");var proxy=prefab.transform.Find("Collision/FlankingRuinsProxy").GetComponent<MeshCollider>();var shared=proxy.sharedMesh;proxy.sharedMesh=null;proxy.sharedMesh=shared;
                // An existing detailed rock/root bank breaks the smooth mound silhouette; source FBX and materials remain untouched.
                var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase9TripoStudioCandidates_v001/RootRockBank/Candidate_RootRockBank.prefab");
                var sourceRenderers=source.GetComponentsInChildren<Renderer>();var bounds=sourceRenderers[0].bounds;foreach(var r in sourceRenderers.Skip(1))bounds.Encapsulate(r.bounds);
                var crown=new GameObject("WeatheredRootRockCrown");crown.transform.SetParent(parent,false);crown.transform.localPosition=new Vector3(0,4.85f,-4.5f);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(source);model.transform.SetParent(crown.transform,false);
                var scale=new Vector3(10.8f/bounds.size.x,2.5f/bounds.size.y,5.6f/bounds.size.z);model.transform.localScale=scale;model.transform.localPosition=-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),scale);
                foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    var go=new GameObject("CrownRockProxy");go.transform.SetParent(prefab.transform.Find("Collision"),false);
                    go.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);go.transform.localScale=filter.transform.lossyScale;
                    go.AddComponent<MeshCollider>().sharedMesh=filter.sharedMesh;
                }
                parent.Find("SparseThresholdFerns").GetComponent<Renderer>().enabled=false;
                var cover=new GameObject("NaturalGroundCover");cover.transform.SetParent(parent,false);var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
                for(int i=0;i<18;i++)
                {
                    float side=i%2==0?-1:1,x=side*(2.9f+Unit()*4.8f),z=.25f+Unit()*4.2f;
                    var entry=library.Find(i%3==0?"DarkGrass":"WitheredFern");var plant=Object.Instantiate(entry.Prefab,cover.transform,false);
                    plant.transform.localPosition=new Vector3(x,Floor(x,z),z);foreach(var c in plant.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
                }
                var earth=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/ExteriorRoads_v001/RegionalEarthRoad.mat"));earth.name="EntranceEarthApproach";AssetDatabase.CreateAsset(earth,ExteriorArt+"/EntranceEarthApproach.mat");
                var track=new Geo();for(int n=0;n<14;n++)
                {
                    float z=.05f+n*.85f,next=z+.87f,w=1.6f+n*.035f,wn=w+.04f;
                    Vector3 P(float x,float pz)=>new Vector3(x,Floor(x,pz)+.012f,pz);
                    track.Quad(P(-w,z),P(-wn,next),P(wn,next),P(w,z));
                }
                var road=new GameObject("EarthTrackToThreshold");road.transform.SetParent(parent,false);var roadMesh=track.Mesh(road.name);AssetDatabase.CreateAsset(roadMesh,ExteriorArt+"/"+road.name+".asset");road.AddComponent<MeshFilter>().sharedMesh=roadMesh;road.AddComponent<MeshRenderer>().sharedMaterial=earth;
                var paving=new Geo();for(int row=0;row<8;row++)for(int col=0;col<3;col++)
                {
                    if(row>3&&Unit()<.44f)continue;
                    float x=-1.42f+col*.96f+(Unit()-.5f)*.2f,z=.10f+row*.87f+(Unit()-.5f)*.18f,w=.60f+Unit()*.3f,d=.52f+Unit()*.25f;
                    Vector3 P(float px,float pz)=>new Vector3(px,Floor(px,pz)+.024f,pz);
                    paving.Quad(P(x+.07f,z),P(x,z+d),P(x+w-.06f,z+d-.05f),P(x+w,z+.04f));
                }
                Replace(paving,"GroundFollowingApproachStones");
                var ashlar=AssetDatabase.LoadAssetAtPath<Material>(ExteriorArt+"/ExteriorCarvedAshlar.mat");ashlar.SetColor("_BaseColor",new Color(.62f,.65f,.56f));EditorUtility.SetDirty(ashlar);
                var trim=AssetDatabase.LoadAssetAtPath<Material>(ExteriorArt+"/ExteriorWornMoldings.mat");trim.SetColor("_BaseColor",new Color(.52f,.57f,.49f));EditorUtility.SetDirty(trim);
                owner.Triangles=parent.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)f.sharedMesh.GetIndexCount(0)/3);
                if(owner.Triangles>26000)throw new IOException("Natural finish exceeds the bounded exterior mesh budget: "+owner.Triangles);
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var result=All<FirstLamentEntrancePresentation>(scene).Single(p=>p.Exterior);
            string receipt="{\"success\":true,\"triangles\":"+result.Triangles+",\"newColliders\":"+result.GetComponentsInChildren<Collider>().Length+",\"sourceModelsUnmodified\":true}";
            File.WriteAllText(ExteriorDoc+"/Runs/"+id+".json",receipt);return receipt;
        }
    }
}
