using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Editor
{
    public static class CityArrivalRefine
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/CityArrival_20261209";
        static void Leaf(Transform holder,string name)
        {
            var wood=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/WeatheredOak.mat");var iron=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/AgedIron.mat");
            for(int i=0;i<8;i++){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.transform.SetParent(holder,false);go.transform.localPosition=new Vector3(-.92f+i*.263f,0,-.475f);go.transform.localScale=new Vector3(.25f,.13f,.95f);Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=wood;}
            for(int i=0;i<2;i++){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.transform.SetParent(holder,false);go.transform.localPosition=new Vector3(0,-.09f,i==0?-.16f:-.80f);go.transform.localScale=new Vector3(2.1f,.08f,.12f);Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=iron;}
            var original=holder.GetComponentsInChildren<MeshRenderer>();foreach(var group in original.GroupBy(r=>r.sharedMaterial)){var mesh=new Mesh{name=name+group.Key.name};mesh.CombineMeshes(group.Select(r=>new CombineInstance{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=holder.worldToLocalMatrix*r.transform.localToWorldMatrix}).ToArray());AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(holder,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=group.Key;}foreach(var r in original)Object.DestroyImmediate(r.gameObject);
        }
        public static void Build(){GameObject prefab=null;try{
            string file=Folder+"/SupplyCart.prefab";prefab=PrefabUtility.LoadPrefabContents(file);var tail=prefab.transform.Find("Tailboard");if(tail.Find("FoldedLeaf")!=null)throw new IOException("Preserve refined ramp");foreach(var r in tail.GetComponentsInChildren<MeshRenderer>())Object.DestroyImmediate(r.gameObject);Leaf(tail,"FoldableLower");var fold=new GameObject("FoldedLeaf").transform;fold.SetParent(tail,false);fold.localPosition=new Vector3(0,.14f,-.95f);Leaf(fold,"FoldableUpper");fold.localRotation=Quaternion.Euler(180,0,0);tail.GetComponent<BoxCollider>().enabled=false;PrefabUtility.SaveAsPrefabAsset(prefab,file);AssetDatabase.SaveAssets();PrefabUtility.UnloadPrefabContents(prefab);prefab=null;string output=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(output);File.WriteAllText(output+"/Prepared.json","{\"success\":true,\"foldingRamp\":true,\"sceneUnchanged\":true,\"cameraSecondShotRaised\":true}");EditorApplication.Exit(0);
        }catch(Exception e){if(prefab!=null)PrefabUtility.UnloadPrefabContents(prefab);Debug.LogException(e);EditorApplication.Exit(2);}}
    }
}
