using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class VeldrathEnvironmentBuilder
    {
        [Serializable]sealed class Placement{public string id;public Vector3 position;public float scale;}
        [Serializable]sealed class Report{public string utc;public int seed=1707,trees,medium,small,details,rocks;public Placement[] placements;}
        public static void Build()
        {
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=VeldrathLayout.ScenePath)throw new InvalidOperationException("Open VeldrathReference before environment authoring");
            if(scene.isDirty)throw new InvalidOperationException("Preserve unsaved changes first");
            if(scene.GetRootGameObjects().Any(g=>g.name=="VeldrathVegetation"))throw new IOException("Environment already exists; do not duplicate");
            var terrain=Object.FindAnyObjectByType<VeldrathGround>();
            if(terrain==null)
            {
                var owner=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathReference");
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(owner);
                terrain=owner.AddComponent<VeldrathGround>();terrain.Ground=Object.FindAnyObjectByType<Terrain>();
            }
            if(terrain.Ground==null)throw new InvalidOperationException("Terrain stage missing");
            var library=VeldrathVegetationBuilder.ImportAll();var parent=new GameObject("VeldrathVegetation");var geometry=scene.GetRootGameObjects().Single(g=>g.name=="VeldrathGeometry");
            var random=new System.Random(1707);var report=new Report{utc=DateTime.UtcNow.ToString("O")};var placements=new List<Placement>();var trunks=new List<Vector2>();
            Func<float> unit=()=> (float)random.NextDouble();
            Action<string,Vector2,float> place=(id,p,scale)=>
            {
                var entry=library.Find(id);if(entry==null)throw new InvalidDataException(id);var root=(GameObject)PrefabUtility.InstantiatePrefab(entry.Prefab);root.name=id+"_"+placements.Count;root.transform.SetParent(parent.transform,false);root.transform.position=terrain.At(p)+Vector3.up*(entry.Ground?.018f:-.008f);root.transform.localScale=Vector3.one*scale;
                if(entry.Ground){var n=terrain.Ground.terrainData.GetInterpolatedNormal((p.x+48)/96,(p.y+12)/112);root.transform.rotation=Quaternion.FromToRotation(Vector3.up,n)*Quaternion.Euler(0,unit()*360,0);}
                else root.transform.rotation=Quaternion.Euler(0,180,0);
                if(root.GetComponent<Collider>()!=null)root.transform.SetParent(geometry.transform,true);
                placements.Add(new Placement{id=id,position=root.transform.position,scale=scale});
            };
            bool Clear(Vector2 p,float width)=>VeldrathLayout.NearestRoute(p)>width&&Vector2.Distance(p,new Vector2(0,80))>9&&Vector2.Distance(p,new Vector2(0,-6))>5;
            string[] trees={"DryTree","TwistedTree","WitheredTree","DryTreeB","TwistedTreeB"};
            for(int tries=0;report.trees<110&&tries<12000;tries++)
            {
                var p=new Vector2(-44+unit()*88,-8+unit()*103);if(!Clear(p,5.2f)||trunks.Any(q=>Vector2.Distance(q,p)<4.1f))continue;
                float density=Mathf.PerlinNoise(p.x*.07f+13,p.y*.055f+17);if(unit()>density+.2f)continue;
                place(trees[report.trees%trees.Length],p,.88f+unit()*.24f);trunks.Add(p);report.trees++;
            }
            string[] medium={"DarkShrub","WitheredFern","Broadleaf","VioletBuds","ForestThicket","DarkShrubB"};
            for(int tries=0;report.medium<155&&tries<10000;tries++)
            {
                var p=new Vector2(-42+unit()*84,-7+unit()*101);if(!Clear(p,2.7f))continue;
                if(unit()>Mathf.PerlinNoise(p.x*.09f+3,p.y*.09f+11)+.15f)continue;
                place(medium[report.medium%medium.Length],p,.85f+unit()*.3f);report.medium++;
            }
            string[] small={"DryGrass","DarkGrass","TallGrass","SmallFlowers","Mushrooms","HarvestPlant","DarkGrassB"};
            for(int tries=0;report.small<420&&tries<12000;tries++)
            {
                var p=new Vector2(-42+unit()*84,-7+unit()*101);float d=VeldrathLayout.NearestRoute(p);if(d<2.05f||Vector2.Distance(p,new Vector2(0,80))<3)continue;
                // Different clusters, with a stronger population along readable path verges.
                float density=d<6?.9f:Mathf.PerlinNoise(p.x*.14f+8,p.y*.14f+22);if(unit()>density)continue;
                place(small[report.small%small.Length],p,.85f+unit()*.3f);report.small++;
            }
            string[] details={"ExposedRoots","SmallRoots","DryLeaves","CorruptedPlant","FlowerGroup"};
            for(int i=0;i<75;i++)
            {
                var p=new Vector2(-36+unit()*72,-4+unit()*94);if(VeldrathLayout.NearestRoute(p)<2.5f){i--;continue;}place(details[i%details.Length],p,.85f+unit()*.3f);report.details++;
            }
            place("FallenLog",new Vector2(-12,22),1);place("FallenLog",new Vector2(19,71),.9f);place("ExposedRoots",new Vector2(-11,46),1.4f);
            for(int i=0;i<Mathf.Min(14,trunks.Count);i++)
            {
                var p=trunks[i];place("Vines",p,.9f);var root=parent.transform.GetChild(parent.transform.childCount-1);root.position+=Vector3.up*2.2f;placements[placements.Count-1].position=root.position;report.details++;
            }
            var rockMat=new Material(Shader.Find("Edrath/VeldrathFoliageCutout")){name="VeldrathMossRock"};rockMat.SetFloat("_WindStrength",0);AssetDatabase.CreateAsset(rockMat,VeldrathTerrainBuilder.Folder+"/MossRock.mat");
            var meshes=Enumerable.Range(0,4).Select(i=>RockMesh(i)).ToArray();
            for(int i=0;i<28;i++)
            {
                var p=new Vector2(-39+unit()*78,3+unit()*88);if(!Clear(p,4.6f)){i--;continue;}
                var rock=new GameObject("MossRock_"+i);rock.transform.SetParent(geometry.transform,false);rock.transform.position=terrain.At(p)-Vector3.up*.12f;rock.transform.rotation=Quaternion.Euler(0,unit()*360,0);float scale=.9f+unit()*1.4f;rock.transform.localScale=Vector3.one*scale;
                rock.AddComponent<MeshFilter>().sharedMesh=meshes[i%meshes.Length];rock.AddComponent<MeshRenderer>().sharedMaterial=rockMat;var collision=rock.AddComponent<BoxCollider>();collision.center=Vector3.up*.46f;collision.size=new Vector3(1.15f,.92f,1.1f);report.rocks++;
            }
            // Preserve the stage-2 navigation asset identity while rebaking around new proxies.
            var surface=geometry.GetComponent<NavMeshSurface>();var previous=surface.navMeshData;surface.BuildNavMesh();var baked=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(baked,previous);surface.navMeshData=previous;surface.AddData();Object.DestroyImmediate(baked);EditorUtility.SetDirty(previous);
            var sun=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Light>()).Single(l=>l.type==LightType.Directional);sun.transform.rotation=Quaternion.Euler(48,-32,0);sun.color=new Color(.78f,.83f,.76f);sun.intensity=.88f;sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.25f,.31f,.32f);RenderSettings.ambientEquatorColor=new Color(.22f,.27f,.24f);RenderSettings.ambientGroundColor=new Color(.12f,.14f,.13f);RenderSettings.reflectionIntensity=.35f;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.017f;RenderSettings.fogColor=new Color(.20f,.26f,.27f);
            var skyShader=Shader.Find("Skybox/Procedural");if(skyShader!=null){var sky=new Material(skyShader);sky.SetFloat("_SunDisk",0);sky.SetColor("_SkyTint",new Color(.25f,.31f,.34f));sky.SetColor("_GroundColor",RenderSettings.fogColor);sky.SetFloat("_Exposure",.55f);sky.SetFloat("_AtmosphereThickness",1.2f);AssetDatabase.CreateAsset(sky,VeldrathTerrainBuilder.Folder+"/VeldrathSky.mat");RenderSettings.skybox=sky;}
            // Scene-specific background only; lens, Cinemachine and follow/input remain untouched.
            var binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();binding.CameraRig.Output.clearFlags=CameraClearFlags.Skybox;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();report.placements=placements.ToArray();File.WriteAllText("Docs/Phase7/Evidence/20261116-01/EnvironmentPlacement.json",JsonUtility.ToJson(report,true));
        }
        static Mesh RockMesh(int seed)
        {
            var random=new System.Random(seed+901);var rings=new Vector3[4,8];float[] radii={.5f,.75f,.62f,.25f},height={0,.22f,.7f,1.03f};
            for(int y=0;y<4;y++)for(int x=0;x<8;x++){float angle=x*Mathf.PI/4+.1f*y;float r=radii[y]*(.8f+(float)random.NextDouble()*.4f);rings[y,x]=new Vector3(Mathf.Cos(angle)*r,height[y]+(y==0?0:(float)random.NextDouble()*.1f),Mathf.Sin(angle)*r);}
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            void Tri(Vector3 a,Vector3 b,Vector3 c,bool moss){int start=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);var color=(moss?new Color(.25f,.36f,.26f):new Color(.38f,.43f,.43f)).linear;colors.Add(color);colors.Add(color);colors.Add(color);triangles.Add(start);triangles.Add(start+1);triangles.Add(start+2);}
            for(int y=0;y<3;y++)for(int x=0;x<8;x++){int n=(x+1)%8;bool moss=y==2&&x%3==seed%3;Tri(rings[y,x],rings[y+1,x],rings[y+1,n],moss);Tri(rings[y,x],rings[y+1,n],rings[y,n],moss);}
            for(int x=0;x<8;x++)Tri(rings[3,x],new Vector3(0,1.1f,0),rings[3,(x+1)%8],x%2==0);
            var mesh=new Mesh{name="MossRock"+seed};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);mesh.uv=new Vector2[vertices.Count];mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,VeldrathTerrainBuilder.Folder+"/MossRock"+seed+".asset");return mesh;
        }
    }
}
