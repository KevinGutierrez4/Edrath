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
    public static partial class FirstLamentArchitectureAuthor
    {
        [Serializable]sealed class TargetMetrics{public string utc,pipeline;public Color ambient,fog;public LightDescription[] lights;public string[] visibleMeshes;public int visibleTargetTriangles,renderers;}
        static void InspectTargetMetrics(UnityEngine.SceneManagement.Scene scene,TargetReceipt receipt)
        {
            var group=All<FirstLamentArchitecture>(scene).Single().Presentation.transform.Find("ApprovedConceptPresentation");var renderers=group.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();receipt.triangles=renderers.Sum(r=>(int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);receipt.ambient=RenderSettings.ambientLight.grayscale;
            var data=new TargetMetrics{utc=DateTime.UtcNow.ToString("O"),pipeline=GraphicsSettings.currentRenderPipeline?.name,ambient=RenderSettings.ambientLight,fog=RenderSettings.fogColor,visibleTargetTriangles=receipt.triangles,renderers=renderers.Length,visibleMeshes=renderers.Select(r=>r.name+":"+AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh)).ToArray(),lights=All<Light>(scene).Select(l=>new LightDescription{name=l.name,mode=l.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),enabled=l.enabled,position=l.transform.position,color=l.color,intensity=l.intensity,range=l.range}).ToArray()};File.WriteAllText(TargetDoc+"/TargetMetrics.json",JsonUtility.ToJson(data,true));
        }
        static void FinalizeTargetDetails(TargetReceipt receipt)
        {
            var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);var shell=All<FirstLamentArchitecture>(scene).Single();
            // The old .38m base courses clash with the new .62m ashlar courses: preserve, disable visually.
            foreach(var r in shell.Presentation.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.EndsWith("BrokenMasonryBase")))r.enabled=false;
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Final trim changed physics/navigation");EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);InspectTargetMetrics(scene,receipt);
        }
        static Texture2D TargetNormal(string name,string source)
        {
            string path=TargetArt+"/"+name+".png";File.Copy(source,path,false);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.NormalMap;importer.convertToNormalmap=true;importer.heightmapScale=.035f;importer.mipmapEnabled=true;importer.sRGBTexture=false;importer.maxTextureSize=1024;importer.anisoLevel=4;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void TargetRoomChunks(Transform group,MeshFilter master,string prefix)
        {
            var source=master.sharedMesh;var vertices=source.vertices;var triangles=source.triangles;var uv=source.uv;var normals=source.normals;
            var vs=Enumerable.Range(0,4).Select(_=>new List<Vector3>()).ToArray();var ns=Enumerable.Range(0,4).Select(_=>new List<Vector3>()).ToArray();var us=Enumerable.Range(0,4).Select(_=>new List<Vector2>()).ToArray();
            for(int i=0;i<triangles.Length;i+=3){float z=(vertices[triangles[i]].z+vertices[triangles[i+1]].z+vertices[triangles[i+2]].z)/3;int bin=z<17.8f?0:z<49?1:z<80?2:3;for(int k=0;k<3;k++){int j=triangles[i+k];vs[bin].Add(vertices[j]);ns[bin].Add(normals[j]);us[bin].Add(uv[j]);}}
            for(int i=0;i<4;i++){var mesh=new Mesh{name=prefix+i,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(vs[i]);mesh.SetNormals(ns[i]);mesh.SetUVs(0,us[i]);mesh.SetTriangles(Enumerable.Range(0,vs[i].Count).ToArray(),0);mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TargetArt+"/"+mesh.name+".asset");var go=new GameObject(mesh.name);go.transform.SetParent(group,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=master.GetComponent<Renderer>().sharedMaterial;r.shadowCastingMode=ShadowCastingMode.TwoSided;}
            master.GetComponent<Renderer>().enabled=false;
        }
        static void FinishConceptTarget(TargetReceipt receipt)
        {
            var scene=Open();var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));var nav=File.ReadAllBytes(Navigation);var state=All<FirstLamentArchitecture>(scene).Single();var group=state.Presentation.transform.Find("ApprovedConceptPresentation");if(group.Find("StoneRoomChunk0")!=null)throw new IOException("Finish already applied");
            var stone=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WeatheredAshlar.mat");var floor=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/WornFlagstone.mat");var bark=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RidgedRootBark.mat");var mortar=AssetDatabase.LoadAssetAtPath<Material>(TargetArt+"/RecessedMortar.mat");var stoneNormal=TargetNormal("StoneNormal","ArtDirection/raw/FirstLamentConceptTarget_20261128_01/Stone.png");var barkNormal=TargetNormal("BarkNormal","ArtDirection/raw/FirstLamentConceptTarget_20261128_01/Bark.png");
            foreach(var material in new[]{stone,floor,bark}){material.SetTexture("_BumpMap",material==bark?barkNormal:stoneNormal);material.SetFloat("_BumpScale",material==bark?.4f:.32f);material.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(material);}
            foreach(var renderer in state.Presentation.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.EndsWith("_EarthBed")))renderer.sharedMaterial=mortar;
            var roots=group.Find("SculpturalRootMasses").GetComponent<MeshFilter>();var mesh=Object.Instantiate(roots.sharedMesh);mesh.name="SculpturalRootMasses_v003";var points=mesh.vertices;
            for(int i=0;i<points.Length;i++){var p=points[i];if(p.x>3&&p.x<9&&p.z>40&&p.z<43)p.z-=.38f;points[i]=p;}mesh.vertices=points;mesh.RecalculateNormals();SmoothTarget(mesh);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,TargetArt+"/"+mesh.name+".asset");roots.sharedMesh=mesh;
            var arch=new Geo();foreach(var door in new[]{new Vector3(0,0,13.6f),new Vector3(2,0,18.5f),new Vector3(0,0,41.6f),new Vector3(0,0,51.5f),new Vector3(0,0,69.4f),new Vector3(0,0,82f)})TargetArch(arch,door,Vector3.right,Vector3.back,3.1f,1.7f);var archMesh=arch.Mesh("CompleteArchedThresholds_v003");AssetDatabase.CreateAsset(archMesh,TargetArt+"/"+archMesh.name+".asset");group.Find("CompleteArchedThresholds").GetComponent<MeshFilter>().sharedMesh=archMesh;
            TargetRoomChunks(group,group.Find("BevelledMasonryCourses").GetComponent<MeshFilter>(),"StoneRoomChunk");TargetRoomChunks(group,roots,"RootRoomChunk");
            var atmosphere=All<FirstLamentAtmosphere>(scene).Single();atmosphere.LocalLights[1].intensity=7;atmosphere.LocalLights[1].range=13;atmosphere.LocalLights[1].transform.position=new Vector3(-6.6f,2.7f,38.5f);
            var right=group.Find("LocalizedLighting/MuralRight").GetComponent<Light>();right.intensity=7;right.range=13;right.transform.position=new Vector3(6.6f,2.7f,38.5f);
            var bounce=group.Find("LocalizedLighting/GalleryDepth").GetComponent<Light>();bounce.transform.position=new Vector3(0,4,30);bounce.range=13;bounce.intensity=5;bounce.color=new Color(.67f,.76f,.77f);
            for(int i=0;i<2;i++)group.Find("MuralBrazier"+i).position=new Vector3(i==0?-7.1f:7.1f,0,39);
            receipt.physicsPreserved=physics.Count==All<Collider>(scene).Count()&&physics.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);receipt.navigationPreserved=nav.SequenceEqual(File.ReadAllBytes(Navigation));if(!receipt.physicsPreserved||!receipt.navigationPreserved)throw new IOException("Finish changed collision/navigation");receipt.arches=targetArches;receipt.ambient=RenderSettings.ambientLight.grayscale;AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);VerifyConceptTarget(scene);
        }
    }
}
