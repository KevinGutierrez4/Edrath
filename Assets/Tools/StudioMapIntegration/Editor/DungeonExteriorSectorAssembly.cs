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
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonExteriorSectorAuthor
    {
        [Serializable]sealed class AssemblyReceipt{public bool success;public string id;public SectorReceipt[] sectors;}
        [Serializable]sealed class SectorReceipt{public int dungeon,models,triangles,trees,plants;public float length,width;public Vector3[] walk;}
        static readonly float[] Lengths={65,80,70,105},Widths={60,70,65,90};
        static Vector3 AlongBack(VeldrathRegionalRoadNetwork.Route route,float distance)
        {
            for(int i=route.Points.Length-1;i>0;i--){float d=Vector3.Distance(route.Points[i],route.Points[i-1]);if(distance<=d)return Vector3.Lerp(route.Points[i],route.Points[i-1],distance/d);distance-=d;}
            return route.Points[0];
        }
        static void Assemble(string id)
        {
            if(Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))throw new IOException("Preserve unsaved scenes");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            if(scene.GetRootGameObjects().Any(g=>g.name=="DungeonExteriorSectors_v001"))throw new IOException("Sectors already integrated");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
            if(ground==null||roads==null||library==null)throw new IOException("Existing regional owners required");
            var root=new GameObject("DungeonExteriorSectors_v001");var receipts=new List<SectorReceipt>();
            for(int index=0;index<4;index++)
            {
                string code="D"+(index+1);var route=roads.Routes.Single(r=>r.Destination=="veldrath.dungeon."+(index+1));
                var portal=ground.At(VeldrathRegionalLocations.ExteriorXZ(index));var sector=new GameObject(code+"_"+new[]{"RootedRuins","WhisperingWood","ForgottenNursery","SacredRootPrecinct"}[index]);sector.transform.SetParent(root.transform);sector.transform.position=portal;
                var owner=sector.AddComponent<DungeonExteriorSector>();owner.DungeonIndex=index;owner.ApproachLength=Lengths[index];owner.Width=Widths[index];
                var visual=new GameObject("Visuals");visual.transform.SetParent(sector.transform,false);var collision=new GameObject("Collision");collision.transform.SetParent(sector.transform,false);
                // Finish within the canonical 3m E range, before its retained side-post colliders.
                var walk=new List<Vector3>();for(float d=Lengths[index];d>2.5f;d-=4){var p=AlongBack(route,d);walk.Add(ground.At(new Vector2(p.x,p.z)));}var last=AlongBack(route,2.5f);walk.Add(ground.At(new Vector2(last.x,last.z)));owner.WalkPoints=walk.ToArray();
                var random=new System.Random(9461+index*193);int models=0,triangles=0,plants=0,trees=0;
                Vector3 Point(float d,float side)
                {
                    var p=AlongBack(route,Mathf.Clamp(d,0,Lengths[index]));var tangent=AlongBack(route,Mathf.Clamp(d+1,0,Lengths[index]))-AlongBack(route,Mathf.Max(0,d-1));tangent.y=0;tangent.Normalize();var offset=Vector3.Cross(Vector3.up,tangent)*side;p+=offset;return ground.At(new Vector2(p.x,p.z));
                }
                bool Reserved(Vector3 p)
                {
                    var v=new Vector2(p.x,p.z);if(Vector2.Distance(v,new Vector2(portal.x-6,portal.z-5))<5||Vector2.Distance(v,new Vector2(portal.x+8,portal.z-10))<4)return true;
                    // Keep the complete existing road and its shoulders open, including bends.
                    for(int j=1;j<route.Points.Length;j++){var a=new Vector2(route.Points[j-1].x,route.Points[j-1].z);var b=new Vector2(route.Points[j].x,route.Points[j].z);var delta=b-a;float t=Mathf.Clamp01(Vector2.Dot(v-a,delta)/delta.sqrMagnitude);if(Vector2.Distance(v,a+delta*t)<6)return true;}return false;
                }
                GameObject Prop(int part,Vector3 p,float width,float yaw,bool physical=true)
                {
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/"+code+"/Part"+part+".prefab");if(source==null)throw new IOException("Missing new Tripo part "+code+part);
                    var instance=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);instance.transform.SetParent(visual.transform,false);instance.name=code+"_NewTripo_"+part+"_"+models;
                    var rs=instance.GetComponentsInChildren<Renderer>();Bounds b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                    instance.transform.localScale=Vector3.one*(width/b.size.x);instance.transform.SetPositionAndRotation(p-Vector3.up*.04f,Quaternion.Euler(0,yaw,0));
                    foreach(var mf in instance.GetComponentsInChildren<MeshFilter>())triangles+=Enumerable.Range(0,mf.sharedMesh.subMeshCount).Sum(s=>(int)mf.sharedMesh.GetIndexCount(s)/3);models++;
                    if(physical)
                    {
                        rs=instance.GetComponentsInChildren<Renderer>();b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                        // Props are outside the walk corridor. Use a compact proxy, not a triangle collider.
                        var proxy=new GameObject(instance.name+"_Proxy");proxy.transform.SetParent(collision.transform);proxy.transform.position=new Vector3(p.x,p.y,p.z);var body=proxy.AddComponent<BoxCollider>();body.center=Vector3.up*Mathf.Min(b.size.y,4)*.5f;body.size=new Vector3(Mathf.Min(width*.65f,4),Mathf.Min(b.size.y,4),Mathf.Min(b.size.z*.65f,4));
                        var obstacle=proxy.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=body.center;obstacle.size=body.size;obstacle.carving=true;
                    }
                    return instance;
                }
                // The large landmark sits beyond the canonical E target. Never put a solid proxy over its opening.
                var outward=AlongBack(route,6)-portal;outward.y=0;outward.Normalize();float facing=Mathf.Atan2(outward.x,outward.z)*Mathf.Rad2Deg;
                // Geometry contacts confirm that Tripo reconstructed sheet columns in reverse order:
                // part2 is the gate/crypt, not part0 (stump/trellis/pillar). Do not infer roles from image cells.
                if(index>0){var p=portal-outward*5;Prop(2,ground.At(new Vector2(p.x,p.z)),index==3?12:10,facing,false);}
                // Three asymmetric ruin/garden clearings give depth along the actual road, not a flat object grid.
                for(int cluster=0;cluster<3;cluster++)
                {
                    float d=Lengths[index]*(.19f+cluster*.30f);float side=cluster%2==0?1:-1;
                    for(int j=0;j<4;j++)
                    {
                        int part=(cluster*4+j+1)%6;float across=side*(12+j%2*6+(float)random.NextDouble()*2);var p=Point(d+(j/2)*7-3,across);if(Reserved(p))continue;
                        float[][] sizes={new[]{3f,6f,7f,4.5f,3.2f,6f},new[]{5.4f,2.8f,7f,5.2f,3.2f,5.2f},new[]{5f,5.5f,6f,6f,3.2f,3f},new[]{2.4f,7f,8f,7f,5.2f,7f}};
                        float width=sizes[index][part];
                        Prop(part,p,width,facing+(side>0?-30:25)+(float)random.NextDouble()*40);
                    }
                }
                // Existing sprite/billboard trees only. No 3D tree model is generated or instantiated.
                string[] treeKinds=index==1?new[]{"TwistedTree","TwistedTreeB","WitheredTree"}:new[]{"DryTree","WitheredTree","DryTreeB"};
                for(int n=0;n<32;n++)
                {
                    float d=3+(float)random.NextDouble()*(Lengths[index]-4),side=(n%2==0?1:-1)*(14+(float)random.NextDouble()*(Widths[index]*.5f-14));var p=Point(d,side);if(Reserved(p))continue;
                    var e=library.Find(treeKinds[n%3]);if(e?.Prefab==null)throw new IOException("2D tree library missing");var tree=(GameObject)PrefabUtility.InstantiatePrefab(e.Prefab,scene);tree.name="BillboardTree_"+trees;tree.transform.SetParent(visual.transform,false);tree.transform.position=p;tree.transform.localScale=Vector3.one*(.8f+(float)random.NextDouble()*.45f);
                    foreach(var c in tree.GetComponentsInChildren<Collider>()){var proxy=new GameObject("BillboardTrunk_"+trees);proxy.transform.SetParent(collision.transform);proxy.transform.position=p;var capsule=proxy.AddComponent<CapsuleCollider>();capsule.radius=.45f;capsule.height=2.8f;capsule.center=Vector3.up*1.4f;Object.DestroyImmediate(c);var obstacle=proxy.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Capsule;obstacle.center=capsule.center;obstacle.radius=capsule.radius;obstacle.height=capsule.height;obstacle.carving=true;}trees++;
                }
                string[] cover=index==2?new[]{"Mushrooms","WitheredFern","DarkGrass","Broadleaf","VioletBuds"}:index==3?new[]{"Vines","DarkShrub","DarkGrass","WitheredFern","SmallFlowers"}:new[]{"DarkGrass","WitheredFern","DryLeaves","DarkShrub","SmallRoots"};
                for(int n=0;n<180;n++)
                {
                    var p=Point((float)random.NextDouble()*Lengths[index],(n%2==0?1:-1)*(6.5f+(float)random.NextDouble()*(Widths[index]*.5f-7)));if(Reserved(p))continue;
                    var e=library.Find(cover[n%cover.Length]);if(e?.Prefab==null)throw new IOException("Existing groundcover missing");var plant=(GameObject)PrefabUtility.InstantiatePrefab(e.Prefab,scene);plant.transform.SetParent(visual.transform,false);plant.transform.position=p;plant.transform.localScale=Vector3.one*(.8f+(float)random.NextDouble()*.6f);plants++;
                }
                owner.SourceTriangles=triangles;owner.NewModelInstances=models;owner.BillboardTrees=trees;
                receipts.Add(new SectorReceipt{dungeon=index+1,models=models,triangles=triangles,trees=trees,plants=plants,length=Lengths[index],width=Widths[index],walk=owner.WalkPoints});
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new AssemblyReceipt{success=true,id=id,sectors=receipts.ToArray()},true));
        }
    }
}
