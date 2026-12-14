using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        [Serializable]sealed class ExteriorApplied{public string id,utc;public bool success,originalPhysicsPreserved;public Vector3 entrance;public int triangles,newColliders;}
        public static string CreateExteriorInEditor(string id)
        {
            var scene=OpenExterior();if(Directory.Exists(ExteriorArt)||All<FirstLamentEntrancePresentation>(scene).Any(p=>p.Exterior))throw new IOException("Preserve existing exterior entrance");
            var before=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c)+EditorJsonUtility.ToJson(c.transform));
            var ground=All<VeldrathGround>(scene).Single();var at=ground.At(VeldrathRegionalLocations.ExteriorXZ(0));
            Directory.CreateDirectory(ExteriorArt);AssetDatabase.Refresh();
            var root=new GameObject("FirstLamentExteriorEntrance");root.transform.SetPositionAndRotation(at,Quaternion.Euler(0,180,0));
            var presentation=root.AddComponent<FirstLamentEntrancePresentation>();presentation.Exterior=true;
            var architecture=new GameObject("StoneRootAndHillside");architecture.transform.SetParent(root.transform,false);presentation.Architecture=architecture;
            var collision=new GameObject("Collision");collision.transform.SetParent(root.transform,false);
            Material Source(string name)=>AssetDatabase.LoadAssetAtPath<Material>(EntranceArt+"/"+name+".mat");
            Material Own(string name,Material source,Color tint)
            {var mat=new Material(source){name=name};mat.SetColor("_BaseColor",tint);AssetDatabase.CreateAsset(mat,ExteriorArt+"/"+name+".mat");return mat;}
            var stone=Own("ExteriorCarvedAshlar",Source("CarvedLimestone"),new Color(.72f,.75f,.65f));
            var trim=Own("ExteriorWornMoldings",Source("WornEdgeStone"),new Color(.65f,.70f,.61f));
            var tunnel=Own("DarkRecessedPassage",Source("RecessedPassageStone"),new Color(.18f,.23f,.21f));
            var soil=Own("RootedForestEarth",AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/ExteriorSurface_v002/RegionalForestFloor.mat"),new Color(.60f,.59f,.44f));
            var bark=Source("ConnectedRootBark");var moss=Source("CreviceMoss");
            var original=AssetDatabase.LoadAssetAtPath<GameObject>(EntranceArt+"/FirstLamentReturnEntrance.prefab").GetComponent<FirstLamentEntrancePresentation>().Architecture.transform;
            var mapping=new Dictionary<string,Material>{{"HandCutJambsAndLintel",stone},{"LayeredStoneMoldings",trim},{"ShallowLeafReliefs",Source("ReadableLeafRelief")},{"RecessedReturnPassage",tunnel},{"FloorConnectedDoorRoots",bark},{"RestrainedCreviceLeaves",moss},{"TwoWarmEmberCups",Source("WarmSconceEmbers")},{"TwoRecessedBrazierBowls",Source("AgedBrazierIron")}};
            foreach(var pair in mapping)
            {
                var source=original.Find(pair.Key);var go=new GameObject(pair.Key);go.transform.SetParent(architecture.transform,false);go.isStatic=true;
                go.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Value;
            }
            foreach(float side in new[]{-1f,1f})
            {
                var source=original.Find(side<0?"EntranceBrazierFlameLeft":"EntranceBrazierFlameRight");
                var flame=Object.Instantiate(source.gameObject,architecture.transform,false);flame.name=side<0?"ExteriorBrazierLeft":"ExteriorBrazierRight";
                var lamp=new GameObject(side<0?"ExteriorAmberLeft":"ExteriorAmberRight");lamp.transform.SetParent(architecture.transform,false);lamp.transform.localPosition=new Vector3(side*2.16f,1.6f,.5f);
                var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=4.5f;light.intensity=2.4f;light.color=new Color(1,.58f,.28f);light.shadows=LightShadows.None;
            }
            float Floor(float x,float z){var world=root.transform.TransformPoint(new Vector3(x,0,z));return ground.At(new Vector2(world.x,world.z)).y-at.y;}
            GameObject Save(Geo geo,string name,Material mat,bool smooth=false)
            {
                var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);AssetDatabase.CreateAsset(mesh,ExteriorArt+"/"+name+".asset");
                var go=new GameObject(name);go.transform.SetParent(architecture.transform,false);go.isStatic=true;go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;return go;
            }
            void MeshCollision(string name,Mesh mesh)
            {var go=new GameObject(name);go.transform.SetParent(collision.transform,false);go.isStatic=true;go.AddComponent<MeshCollider>().sharedMesh=mesh;}
            void Box(string name,Vector3 center,Vector3 size)
            {var go=new GameObject(name);go.transform.SetParent(collision.transform,false);go.transform.localPosition=center;go.isStatic=true;go.AddComponent<BoxCollider>().size=size;}
            void Obstacle(string name,Vector3 center,Vector3 size)
            {var go=new GameObject(name);go.transform.SetParent(collision.transform,false);go.transform.localPosition=center;var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=size;obstacle.carving=true;obstacle.carveOnlyStationary=true;}
            // Thick lateral ruins end below the wooded mound, with individual worn courses.
            var wings=new Geo();
            foreach(float side in new[]{-1f,1f})for(int col=0;col<5;col++)
            {
                float x=side*(3.22f+col*1.02f),height=4.6f*Mathf.Max(.12f,1-x*x/65);
                int rows=Mathf.CeilToInt(height/.49f);
                for(int row=0;row<rows;row++)TargetBlock(wings,new Vector3(x,Floor(x,0)+.23f+row*.49f,-.14f),Vector3.right,Vector3.forward,1.0f,.47f,.92f,.03f);
            }
            var wing=Save(wings,"WeatheredFlankingRuins",stone);MeshCollision("FlankingRuinsProxy",wing.GetComponent<MeshFilter>().sharedMesh);
            // Sample the actual ground along every edge. The mound is authored geometry, not a terrain/global setting change.
            var hill=new Geo();const int nx=24,nz=16;const float front=-.85f,rear=-12;
            Vector3 Hill(int x,int z)
            {
                float px=-9+x*18f/nx,pz=Mathf.Lerp(front,rear,z/(float)nz);
                float ellipse=Mathf.Max(0,1-px*px/81-(pz+4.6f)*(pz+4.6f)/54);
                float h=5.9f*Mathf.Sqrt(ellipse);if(z==nz)h=0;
                return new Vector3(px,Floor(px,pz)+h-.035f,pz);
            }
            for(int z=0;z<nz;z++)for(int x=0;x<nx;x++)hill.Quad(Hill(x,z),Hill(x+1,z),Hill(x+1,z+1),Hill(x,z+1));
            for(int x=0;x<nx;x++)
            {
                float mid=-9+(x+.5f)*18f/nx;if(Mathf.Abs(mid)<2.7f)continue;
                var a=Hill(x,0);var b=Hill(x+1,0);hill.Quad(new Vector3(a.x,Floor(a.x,a.z)-.12f,a.z),new Vector3(b.x,Floor(b.x,b.z)-.12f,b.z),b,a);
            }
            var mound=Save(hill,"GroundJoinedWoodedMound",soil,true);MeshCollision("MoundSurfaceProxy",mound.GetComponent<MeshFilter>().sharedMesh);
            Obstacle("HillLeftNavigation",new Vector3(-5.1f,2,-4.9f),new Vector3(4.4f,4,8));
            Obstacle("HillRightNavigation",new Vector3(5.1f,2,-4.9f),new Vector3(4.4f,4,8));
            Obstacle("HillRearNavigation",new Vector3(0,2,-7.4f),new Vector3(5.8f,4,4.8f));
            var back=new Geo();EntranceRearBox(back,new Vector3(0,2.0f,-3.6f),new Vector3(3.38f,4.3f,.20f));Save(back,"DeepPassageEnd",tunnel);
            Box("PassageEndProxy",new Vector3(0,2,-3.6f),new Vector3(3.38f,4.3f,.20f));
            // Roots visibly continue over the hill and into its earth, never across the doorway.
            var roots=new Geo();foreach(float side in new[]{-1f,1f})
            {
                TargetRoot(roots,new[]{new Vector3(side*7.5f,Floor(side*7.5f,.1f),.1f),new Vector3(side*5.1f,1.1f,-.35f),new Vector3(side*3.2f,4.3f,-.65f),new Vector3(side*2.5f,5.3f,-1.7f),new Vector3(side*.8f,5.7f,-3.4f)},.27f,side+20);
                TargetRoot(roots,new[]{new Vector3(side*5.9f,Floor(side*5.9f,1.2f),1.2f),new Vector3(side*4.8f,.6f,.15f),new Vector3(side*4.4f,2.7f,-.55f),new Vector3(side*3.9f,4.6f,-1.0f)},.14f,side+41);
            }
            Save(roots,"RootsBridgingFacadeAndEarth",bark,true);
            var path=new Geo();var random=new System.Random(291129);
            for(int row=0;row<9;row++)for(int col=0;col<3;col++)
            {
                if(row>4&&random.NextDouble()<.42)continue;
                float x=-1.5f+col*1.0f,z=.1f+row*.83f;float inset=.06f+(float)random.NextDouble()*.05f;
                Vector3 P(float px,float pz)=>new Vector3(px,Floor(px,pz)+.024f,pz);
                path.Quad(P(x+inset,z+inset),P(x+inset,z+.77f),P(x+.93f,z+.73f),P(x+.91f,z+inset));
            }
            Save(path,"GroundFollowingApproachStones",trim);
            var threshold=new Geo();for(int step=0;step<3;step++)
            {
                float z=1.25f-step*.57f,y=Floor(0,z),height=.05f+step*.04f;
                EntranceRearBox(threshold,new Vector3(0,y+height*.5f,z),new Vector3(2.95f,height,.55f));
                Box("ThresholdStep"+step,new Vector3(0,y+height*.5f,z),new Vector3(2.95f,height,.55f));
            }
            Save(threshold,"ThreeWornThresholdCourses",trim);
            var plants=new Geo();for(int clump=0;clump<22;clump++)
            {
                float side=clump%2==0?-1:1,x=side*(3.0f+(float)random.NextDouble()*4.1f),z=.1f+(float)random.NextDouble()*4;
                var p=new Vector3(x,Floor(x,z)+.035f,z);
                for(int leaf=0;leaf<5;leaf++){float angle=leaf*Mathf.PI*.4f;var d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var across=Vector3.Cross(Vector3.up,d)*.085f;var end=p+d*.55f+Vector3.up*.15f;var middle=p+d*.25f+Vector3.up*.42f;plants.Quad(p,middle-across,end,middle+across);plants.Quad(middle+across,end,middle-across,p);}
            }
            Save(plants,"SparseThresholdFerns",moss);
            presentation.Triangles=architecture.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
            if(presentation.Triangles>26000)throw new IOException("Exterior static geometry budget exceeded");
            bool preserved=before.All(p=>p.Key!=null&&p.Value==EditorJsonUtility.ToJson(p.Key)+EditorJsonUtility.ToJson(p.Key.transform));
            if(!preserved)throw new IOException("Original physics changed");
            PrefabUtility.SaveAsPrefabAssetAndConnect(root,ExteriorArt+"/FirstLamentExteriorEntrance.prefab",InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var receipt=new ExteriorApplied{id=id,utc=DateTime.UtcNow.ToString("O"),success=true,originalPhysicsPreserved=preserved,entrance=at,triangles=presentation.Triangles,newColliders=collision.GetComponentsInChildren<Collider>().Length};
            string json=JsonUtility.ToJson(receipt,true);Directory.CreateDirectory(ExteriorDoc+"/Runs");File.WriteAllText(ExteriorDoc+"/Runs/"+id+".json",json);return json;
        }
    }
}
