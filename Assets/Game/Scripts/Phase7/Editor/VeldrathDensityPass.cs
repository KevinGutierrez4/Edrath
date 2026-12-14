using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Editor
{
    public static class VeldrathDensityPass
    {
        [Serializable]sealed class Receipt{public string utc;public int instances,batches;public float cullDistance;public string reason;}
        public static void Build()
        {
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=VeldrathLayout.ScenePath||scene.isDirty)throw new InvalidOperationException("Open saved Veldrath scene");if(scene.GetRootGameObjects().Any(g=>g.name=="VeldrathGrass"))throw new IOException("Density pass already exists");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");if(ground==null||library==null)throw new InvalidOperationException("Environment readiness");
            string folder=VeldrathTerrainBuilder.Folder+"/Grass";Directory.CreateDirectory(folder);AssetDatabase.Refresh();string[] ids={"DryGrass","DarkGrass","DarkGrassB","TallGrass"};var meshes=new Mesh[ids.Length];var materials=new Material[ids.Length];
            for(int i=0;i<ids.Length;i++)
            {
                var entry=library.Find(ids[i]);float width=entry.Sprite.rect.width/64,height=entry.Sprite.rect.height/64,bottom=-2/64f;
                var mesh=new Mesh{name=ids[i]+"Quad"};mesh.vertices=new[]{new Vector3(-width/2,bottom,0),new Vector3(width/2,bottom,0),new Vector3(-width/2,height+bottom,0),new Vector3(width/2,height+bottom,0)};mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};mesh.triangles=new[]{0,2,1,2,3,1};mesh.normals=new[]{Vector3.back,Vector3.back,Vector3.back,Vector3.back};mesh.colors=new[]{Color.white,Color.white,Color.white,Color.white};mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/"+ids[i]+".asset");meshes[i]=mesh;
                var mat=new Material(entry.Prefab.GetComponentInChildren<SpriteRenderer>().sharedMaterial){name=ids[i]+"Instanced",enableInstancing=true};mat.SetTexture("_MainTex",entry.Sprite.texture);mat.SetFloat("_GpuBillboard",1);AssetDatabase.CreateAsset(mat,folder+"/"+ids[i]+".mat");materials[i]=mat;
            }
            var random=new System.Random(1708);Func<float> unit=()=> (float)random.NextDouble();var positions=new List<Vector3>();
            void Add(Vector2 p)
            {
                if(p.x< -44||p.x>44||p.y< -8||p.y>95||VeldrathLayout.NearestRoute(p)<1.85f||Vector2.Distance(p,new Vector2(0,80))<4.8f)return;
                positions.Add(ground.At(p)+Vector3.up*.005f);
            }
            foreach(var route in VeldrathLayout.Routes)for(int k=1;k<route.Length;k++)
            {
                var v=route[k]-route[k-1];var n=new Vector2(-v.y,v.x).normalized;int steps=Mathf.CeilToInt(v.magnitude/1.8f);
                for(int j=0;j<=steps;j++)for(int side=-1;side<=1;side+=2)
                {
                    var center=Vector2.Lerp(route[k-1],route[k],j/(float)steps)+n*side*2.65f;
                    for(int b=0;b<10;b++){float angle=unit()*Mathf.PI*2,radius=Mathf.Sqrt(unit())*.9f;Add(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);}
                }
            }
            for(int p=0;p<140;p++)
            {
                var center=new Vector2(-40+unit()*80,-5+unit()*96);if(VeldrathLayout.NearestRoute(center)<4.2f)continue;
                for(int b=0;b<24;b++){float angle=unit()*Mathf.PI*2,radius=Mathf.Sqrt(unit())*2.1f;Add(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius);}
            }
            var groups=new Dictionary<string,List<Matrix4x4>>();var bounds=new Dictionary<string,Bounds>();
            for(int i=0;i<positions.Count;i++)
            {
                var p=positions[i];int family=i%ids.Length;string key=family+":"+Mathf.FloorToInt((p.x+48)/8)+":"+Mathf.FloorToInt((p.z+12)/8);float scale=.8f+unit()*.35f;
                if(!groups.ContainsKey(key)){groups[key]=new List<Matrix4x4>();bounds[key]=new Bounds(p+Vector3.up*.5f,new Vector3(2,2,2));}
                groups[key].Add(Matrix4x4.TRS(p,Quaternion.identity,Vector3.one*scale));var box=bounds[key];box.Encapsulate(p+new Vector3(1,2,1));box.Encapsulate(p-new Vector3(1,.08f,1));bounds[key]=box;
            }
            var batches=new List<VeldrathGrassBatch.Batch>();
            foreach(var group in groups){int family=int.Parse(group.Key.Split(':')[0]);for(int start=0;start<group.Value.Count;start+=400)batches.Add(new VeldrathGrassBatch.Batch{Mesh=meshes[family],Material=materials[family],Matrices=group.Value.Skip(start).Take(400).ToArray(),Bounds=bounds[group.Key]});}
            var renderer=new GameObject("VeldrathGrass").AddComponent<VeldrathGrassBatch>();renderer.Batches=batches.ToArray();renderer.RenderDistance=40;
            RenderSettings.ambientSkyColor=new Color(.34f,.40f,.41f);RenderSettings.ambientEquatorColor=new Color(.30f,.35f,.31f);RenderSettings.ambientGroundColor=new Color(.17f,.20f,.18f);
            var fill=new GameObject("VeldrathSoftFill").AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.64f,.72f,.68f);fill.intensity=.38f;fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(38,148,0);
            var sky=AssetDatabase.LoadAssetAtPath<Material>(VeldrathTerrainBuilder.Folder+"/VeldrathSky.mat");var shader=Shader.Find("Skybox/VeldrathOvercast");if(shader==null)throw new InvalidOperationException("Overcast shader missing");sky.shader=shader;sky.SetColor("_Horizon",RenderSettings.fogColor);sky.SetColor("_Zenith",new Color(.09f,.12f,.14f));EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText("Docs/Phase7/Evidence/20261116-01/DensityVisualPass.json",JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("O"),instances=positions.Count,batches=batches.Count,cullDistance=40,reason="Observed sparse understory and low shadow readability in real game-camera captures. Same new pixel textures; clustered ground layer, scene lighting only. Performance A/B still pending."},true));
        }
        public static void RepairBounds()
        {
            const string evidence="Docs/Phase7/Evidence/20261116-01/DensityBoundsRepair.json";
            var scene=EditorSceneManager.GetActiveScene();if(scene.path!=VeldrathLayout.ScenePath||scene.isDirty||File.Exists(evidence))throw new InvalidOperationException("Fresh bounds repair on saved reference scene only");
            var grass=Object.FindAnyObjectByType<VeldrathGrassBatch>();if(grass==null)throw new InvalidOperationException("No grass layer");foreach(var b in grass.Batches)b.Bounds.Expand(new Vector3(.08f,.18f,.08f));
            EditorUtility.SetDirty(grass);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(evidence,"{\"success\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"reason\":\"Include quad base and numerical margin in culling bounds, not only root points.\"}");
        }
    }
}
