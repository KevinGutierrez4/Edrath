using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static partial class RegionalVisualCorrectionAuthor
    {
        public static void BridgeContacts(bool amended=false)
        {
            Saved();string folder=Folder+(amended?"/BridgeContact_v002":"/BridgeContact");if(Directory.Exists(folder))throw new IOException("Preserve bridge contact revision.");var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();Directory.CreateDirectory(folder);AssetDatabase.Refresh();
                var grid=Object.Instantiate(ground.RegionalSurface);grid.name="RegionalContactTerrainGrid";var net=Object.Instantiate(grid.RiverTerrain);net.name="BridgeContactRiverNetwork";grid.RiverTerrain=net;net.Invalidate();
                var timber=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/OldTimber.mat");var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Data/Phase9Veldrath/Settlements_v001/ColdStone.mat");
                var changes=new List<string>();
                for(int b=0;b<net.Bridges.Length;b++)
                {
                    var bridge=net.Bridges[b];var root=GameObject.Find("VeldrathBridge_"+(b+1));
                    for(int i=0;i<bridge.Left.Length;i++)
                    {
                        bool end=i==0||i==bridge.Left.Length-1;
                        Vector3 Contact(Vector3 v){if(!grid.TrySample(Xz(v),out float bank))throw new InvalidDataException("Bridge support outside land");float h=end?bank+.055f:Mathf.Max(v.y,bank+.055f);if(h-v.y>.001f)changes.Add(bridge.Id+"/"+i+" "+(h-v.y));return new Vector3(v.x,h,v.z);}
                        bridge.Left[i]=Contact(bridge.Left[i]);bridge.Right[i]=Contact(bridge.Right[i]);
                        float lift=0;
                        for(int cross=0;cross<=6;cross++){var p=Vector3.Lerp(bridge.Left[i],bridge.Right[i],cross/6f);if(grid.TrySample(Xz(p),out float bank))lift=Mathf.Max(lift,bank+.055f-p.y);}
                        if(lift>.0001f){bridge.Left[i]+=Vector3.up*lift;bridge.Right[i]+=Vector3.up*lift;changes.Add(bridge.Id+"/"+i+" cross-section lift "+lift);}
                    }
                    var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
                    for(int i=1;i<bridge.Left.Length;i++)
                    {int n=vertices.Count;var a=bridge.Left[i-1];var c=bridge.Right[i];vertices.AddRange(new[]{a,bridge.Left[i],c,bridge.Right[i-1]});uv.AddRange(vertices.Skip(n).Select(p=>Xz(p)/2.4f));indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
                    var mesh=new Mesh{name=root.name+"_GroundContact"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");root.GetComponent<MeshFilter>().sharedMesh=mesh;root.GetComponent<MeshCollider>().sharedMesh=mesh;
                    // Retain old details and their assets, replacing only this bridge's raised deck furniture.
                    foreach(Transform child in root.transform)child.gameObject.SetActive(false);
                    var details=new GameObject("GroundedBridgeDetails");details.transform.SetParent(root.transform,false);
                    void Beam(string name,Vector3 a,Vector3 c,float width,Material material,bool collision=false)
                    {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(details.transform,false);go.transform.position=(a+c)*.5f;go.transform.rotation=Quaternion.FromToRotation(Vector3.up,c-a);go.transform.localScale=new Vector3(width,Vector3.Distance(a,c),width);go.GetComponent<Renderer>().sharedMaterial=material;if(!collision)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;}
                    for(int i=0;i<bridge.Left.Length;i+=4)
                    {
                        foreach(var p in new[]{bridge.Left[i],bridge.Right[i]})
                        {Beam("ContactRailPost",p,p+Vector3.up*.95f,.14f,timber);grid.TrySample(Xz(p),out float bed);if(p.y-bed>.3f)Beam("ContactStoneSupport",new Vector3(p.x,bed-.12f,p.z),p-Vector3.up*.1f,.36f,stone);}
                        Beam("ContactCrossTie",bridge.Left[i]-Vector3.up*.12f,bridge.Right[i]-Vector3.up*.12f,.15f,timber);
                        int j=Mathf.Min(i+4,bridge.Left.Length-1);if(j>i)foreach(var pair in new[]{(bridge.Left[i],bridge.Left[j]),(bridge.Right[i],bridge.Right[j])})Beam("ContactTimberRail",pair.Item1+Vector3.up*.8f,pair.Item2+Vector3.up*.8f,.13f,timber,true);
                    }
                    foreach(var material in new[]{timber,stone})
                    {
                        var filters=details.GetComponentsInChildren<MeshFilter>().Where(f=>f.GetComponent<MeshRenderer>().sharedMaterial==material).ToArray();if(filters.Length==0)continue;
                        var combined=new Mesh{name=root.name+"_ContactDetails_"+material.name};combined.CombineMeshes(filters.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=details.transform.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());combined.RecalculateBounds();AssetDatabase.CreateAsset(combined,folder+"/"+combined.name+".asset");
                        var go=new GameObject("CombinedContact_"+material.name);go.transform.SetParent(details.transform,false);go.AddComponent<MeshFilter>().sharedMesh=combined;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.isStatic=true;
                        foreach(var f in filters){var part=f.gameObject;Object.DestroyImmediate(f.GetComponent<MeshRenderer>());Object.DestroyImmediate(f);if(part.GetComponent<Collider>()==null)Object.DestroyImmediate(part);}
                    }
                }
                AssetDatabase.CreateAsset(net,folder+"/RiverNetwork.asset");AssetDatabase.CreateAsset(grid,folder+"/RegionalTerrainGrid.asset");ground.RegionalSurface=grid;EditorUtility.SetDirty(ground);net.Validate();
                Physics.SyncTransforms();var nav=All<NavMeshSurface>(scene).Single();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,folder+"/Navigation.asset");
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines(Evidence+(amended?"/BridgeContactChanges02.txt":"/BridgeContactChanges.txt"),changes);File.WriteAllText(Evidence+(amended?"/BridgeContact02.json":"/BridgeContact.json"),"{\"success\":true,\"bridges\":6,\"scope\":\"Independent edge and cross-section support against existing bank; old source assets retained. New physical deck/details and shared navigation. Validation pending.\"}");
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
