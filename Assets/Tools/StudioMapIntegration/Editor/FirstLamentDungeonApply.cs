using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentMapAuthor
    {
        public const string DungeonNavigation=Kit+"/FirstLamentInteriorNavigation.asset";
        [Serializable] sealed class DungeonContext { public string utc; public string[] objects; public Vector3[] mechanisms; public string navigation; }
        static void InspectDungeon(string id)
        {
            var scene=Open();var definition=VeldrathDungeonDefinition.Load(0);
            File.WriteAllText(Doc+"/"+id+"-dungeon.json",JsonUtility.ToJson(new DungeonContext{utc=DateTime.UtcNow.ToString("O"),mechanisms=definition.MechanismPositions,navigation=AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData),objects=All<Transform>(scene).Where(t=>t.parent==null||t.name.Contains("Rest")).Select(t=>t.name+" "+t.position).ToArray()},true));
        }
        struct InteriorSpot { public int part; public float x,z,yaw; public InteriorSpot(int p,float a,float b,float angle=0){part=p;x=a;z=b;yaw=angle;} }
        static InteriorSpot[] InteriorPlan()=>new[]{
            new InteriorSpot(0,-13.6f,38),new InteriorSpot(1,13.5f,26,180),
            new InteriorSpot(2,-10.8f,5),new InteriorSpot(3,-22.5f,38),new InteriorSpot(4,10.8f,58),new InteriorSpot(5,15.7f,103),
            new InteriorSpot(6,-9.6f,64),new InteriorSpot(7,12.4f,38,180),new InteriorSpot(8,-8.8f,52),
            new InteriorSpot(9,-8.8f,0),new InteriorSpot(10,12.5f,88,180),new InteriorSpot(11,12.5f,21),
            new InteriorSpot(12,-14.5f,91),new InteriorSpot(13,-8.6f,11),new InteriorSpot(14,8.8f,9,180),
            new InteriorSpot(15,8.8f,69,180),new InteriorSpot(16,-12.5f,23),new InteriorSpot(17,7.5f,105,90),
            new InteriorSpot(18,13.9f,54,180),new InteriorSpot(19,-10.5f,104,90),new InteriorSpot(20,-10.5f,69),
            new InteriorSpot(21,8.5f,52),new InteriorSpot(22,-8.8f,57),new InteriorSpot(23,12.5f,99),
            new InteriorSpot(24,-12.4f,85),new InteriorSpot(25,8.8f,65),new InteriorSpot(26,8.7f,-3),
            new InteriorSpot(27,-8.8f,-3),new InteriorSpot(28,-8.5f,8),new InteriorSpot(29,-12.5f,32),
            new InteriorSpot(30,8.8f,4,180),new InteriorSpot(31,7,-3),new InteriorSpot(32,-12.5f,99)
        };
        static void ApplyDungeon(string id)
        {
            var scene=Open();if(All<FirstLamentMapIntegration>(scene).Any())throw new IOException("Interior already integrated; inspect instead of duplicating");
            if(File.Exists(DungeonNavigation))throw new IOException("Preserve existing interior navigation");
            var before=OriginalStates(scene);var geometry=scene.GetRootGameObjects().Single(g=>g.name=="FirstLamentRootboundRuins");var surface=geometry.GetComponent<NavMeshSurface>();
            var catalogue=JsonUtility.FromJson<Catalogue>(File.ReadAllText(Doc+"/SelectedParts.json"));
            var group=new GameObject("FirstLamentCollectionInterior");group.transform.SetParent(geometry.transform,false);var state=group.AddComponent<FirstLamentMapIntegration>();
            state.Presentation=new GameObject("Presentation");state.Presentation.transform.SetParent(group.transform,false);
            var proxies=new GameObject("CollisionProxies");proxies.transform.SetParent(group.transform,false);
            var placements=new List<FirstLamentMapIntegration.Placement>();var report=new Applied{utc=DateTime.UtcNow.ToString("O")};
            foreach(var spot in InteriorPlan())
            {
                var p=catalogue.parts.Single(r=>r.id=="FLP_"+spot.part.ToString("00"));string prefab=Kit+"/Prefabs/"+p.id+"_"+p.kind+".prefab";
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefab),scene);instance.transform.SetParent(state.Presentation.transform,false);instance.transform.SetPositionAndRotation(new Vector3(spot.x,-.06f,spot.z),Quaternion.Euler(0,spot.yaw,0));
                var b=BoundsOf(instance);var physical=new GameObject(p.id+"_Solid");physical.transform.SetParent(proxies.transform,false);physical.layer=geometry.GetComponentsInChildren<Collider>().First().gameObject.layer;
                // Bounds proxy is confined to a closed wall niche. No new platform, gate or interactable.
                var collider=physical.AddComponent<BoxCollider>();collider.center=b.center;collider.size=b.size;physical.isStatic=true;
                placements.Add(new FirstLamentMapIntegration.Placement{PartId=p.id,Kind=p.kind,Root=instance,Triangles=p.triangles,TargetHeight=p.targetHeight});
                report.placements.Add(new AppliedRow{id=p.id,kind=p.kind,zone="FirstLamentInterior",prefab=prefab,position=instance.transform.position,size=b.size,yaw=spot.yaw,triangles=p.triangles,colliders=1});
            }
            state.Placements=placements.ToArray();Physics.SyncTransforms();var after=OriginalStates(scene);report.priorObjectsUnchanged=before.All(r=>after.TryGetValue(r.Key,out var value)&&value==r.Value);if(!report.priorObjectsUnchanged)throw new InvalidOperationException("Original objects changed");
            surface.RemoveData();surface.navMeshData=null;surface.BuildNavMesh();if(surface.navMeshData==null)throw new InvalidDataException("Interior navigation missing");AssetDatabase.CreateAsset(surface.navMeshData,DungeonNavigation);
            File.WriteAllText(Doc+"/InteriorPlacementResult.json",JsonUtility.ToJson(report,true));AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Interior save failed");VerifyDungeon(id);
        }
        static void VerifyDungeon(string id)
        {
            var scene=Open();var state=All<FirstLamentMapIntegration>(scene).Single();
            if(state.Placements.Length!=33||state.Placements.Select(p=>p.PartId).Distinct().Count()!=33||state.Placements.Sum(p=>p.Triangles)!=884932)throw new InvalidDataException("Wrong collection membership");
            if(AssetDatabase.GetAssetPath(All<NavMeshSurface>(scene).Single().navMeshData)!=DungeonNavigation)throw new InvalidDataException("Interior navigation not assigned");
            foreach(var p in state.Placements)if(p.Root==null||!p.Root.activeInHierarchy||p.Root.transform.localScale!=Vector3.one)throw new InvalidDataException("Invalid part "+p.PartId);
            if(state.Presentation.GetComponentsInChildren<Collider>().Length!=0)throw new InvalidDataException("Presentation must not own physics");
        }
    }
}
