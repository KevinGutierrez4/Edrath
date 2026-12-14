using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Veldrath;
using Edrath.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {public static void BuildPurposefulEncounters(string id)=>BuildIntegratedCampaign(id,PurposefulEncountersAuthor.Doc,BuildOptions.CompressWithLz4HC);}
    public static class PurposefulEncountersAuthor
    {
        public const string Doc="Docs/Phase9/PurposefulEncounters_20261201_01",Art="Assets/Game/Art/Phase9PurposefulEncounters_v001";
        static VeldrathGround ground;
        [Serializable]sealed class Receipt{public bool success,preservedCollisionAndNavigation;public int sites,covers,blockedSupportBefore,blockedSupportAfter,trianglesPerCover;public string beforeContent,afterContent,visualSource,error;}
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static Vector3 Forward(Vector3 centre,VeldrathRegionalRoadNetwork.Route route)
        {
            float closest=float.MaxValue;Vector3 direction=Vector3.zero;
            for(int i=1;i<route.Points.Length;i++)
            {var a=XZ(route.Points[i-1]);var d=XZ(route.Points[i])-a;float t=Mathf.Clamp01(Vector2.Dot(XZ(centre)-a,d)/d.sqrMagnitude);float gap=Vector2.Distance(XZ(centre),a+d*t);if(gap<closest){closest=gap;direction=Vector3.ProjectOnPlane(route.Points[i]-route.Points[i-1],Vector3.up).normalized;}}
            if(direction.sqrMagnitude<.5f)throw new IOException("Invalid road direction");return direction;
        }
        static bool Occupied(Vector3 p,float radius=.5f)=>Physics.OverlapCapsule(p+Vector3.up*.55f,p+Vector3.up*1.5f,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c is BoxCollider||c is CapsuleCollider);
        static Vector3 Walkable(Vector3 requested,Vector3 from)
        {
            for(int n=0;n<12;n++)
            {
                var point=Vector3.Lerp(requested,from,n*.035f);
                if(!NavMesh.SamplePosition(point,out var hit,.65f,NavMesh.AllAreas))continue;
                var p=ground.At(XZ(hit.position));if(Mathf.Abs(hit.position.y-p.y)>.3f||Occupied(p))continue;
                var path=new NavMeshPath();if(NavMesh.CalculatePath(from,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return p;
            }
            throw new IOException("No clear supported navigation point: "+requested);
        }
        static Vector3 Flank(Vector3 centre,Vector3 forward,Vector3 signedSide,float distance,float lateral,BoxCollider cover)
        {
            foreach(float along in new[]{0f,2f,-2f,4f,-4f})foreach(float across in new[]{0f,.8f,-.8f,1.6f,-1.6f})
            {
                var requested=ground.At(XZ(centre+forward*(distance+along)+signedSide*(lateral+across)));
                if(!NavMesh.SamplePosition(requested,out var sample,.9f,NavMesh.AllAreas))continue;
                var p=ground.At(XZ(sample.position));if(Mathf.Abs(sample.position.y-p.y)>.3f||Occupied(p))continue;
                if(cover!=null&&lateral>0&&Vector3.Dot(p-cover.transform.position,signedSide)<2.0f)continue;
                var path=new NavMeshPath();if(NavMesh.CalculatePath(centre,sample.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)return p;
            }
            throw new IOException("No genuine supported flank near "+centre+" lateral "+lateral);
        }
        static GameObject MakeCover()
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Phase9NaturalFinish_v002/SharedChippedStone.asset");
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9NaturalFinish_v002/MossedSmallStone.mat");
            if(mesh==null||mat==null)throw new IOException("Existing stone art required");
            var root=new GameObject("WeatheredEncounterCover");
            var model=new GameObject("Model");model.transform.SetParent(root.transform,false);
            var scale=new Vector3(3.2f/mesh.bounds.size.x,1.9f/mesh.bounds.size.y,1.8f/mesh.bounds.size.z);
            model.transform.localScale=scale;model.transform.localPosition=-Vector3.Scale(mesh.bounds.center,scale)+Vector3.up*.83f;
            model.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=model.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
            var collider=root.AddComponent<BoxCollider>();collider.center=new Vector3(0,.85f,0);collider.size=new Vector3(2.9f,1.8f,1.5f);
            var obstacle=root.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=collider.center;obstacle.size=collider.size;obstacle.carving=true;obstacle.carveOnlyStationary=true;obstacle.carvingTimeToStationary=.1f;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,Art+"/WeatheredEncounterCover.prefab");Object.DestroyImmediate(root);return prefab;
        }
        static BoxCollider PlaceCover(Transform root,GameObject prefab,Vector3 centre,Vector3 forward,out float sign,out float distance)
        {
            var side=Vector3.Cross(Vector3.up,forward);
            foreach(float d in new[]{10f,12f,8f,14f})foreach(float s in new[]{3.8f,-3.8f,4.6f,-4.6f,5.4f,-5.4f})
            {
                var p=ground.At(XZ(centre+forward*d+side*s));
                if(ground.RegionalSurface.RiverTerrain.Nearest(XZ(p),out _,out float gap)&&gap<12)continue;
                if(!NavMesh.SamplePosition(p,out var hit,.7f,NavMesh.AllAreas)||Mathf.Abs(hit.position.y-p.y)>.3f)continue;
                var rotation=Quaternion.LookRotation(forward);
                if(Physics.OverlapBox(p+Vector3.up*.85f,new Vector3(1.8f,1.0f,1.0f),rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c is BoxCollider||c is CapsuleCollider))continue;
                var samples=new[]{p,p+side*1.6f,p-side*1.6f,p+forward*.9f,p-forward*.9f}.Select(v=>ground.At(XZ(v)).y).ToArray();
                if(samples.Max()-samples.Min()>.55f)continue;p.y=samples.Min()+.02f;
                var cover=(GameObject)PrefabUtility.InstantiatePrefab(prefab);cover.transform.SetParent(root,false);cover.transform.SetPositionAndRotation(p,rotation);Physics.SyncTransforms();sign=Mathf.Sign(s);distance=d;return cover.GetComponent<BoxCollider>();
            }
            throw new IOException("No safe off-road cover near "+centre);
        }
        static Vector2[] Formation(int zone)
        {
            switch(zone)
            {
                case 2:return new[]{new Vector2(-4.2f,7),new Vector2(4.2f,10)};
                case 3:return new[]{new Vector2(-2,6),new Vector2(0,12)};
                case 4:return new[]{new Vector2(0,8),new Vector2(4,15)};
                case 5:return new[]{new Vector2(-4,7),new Vector2(0,12),new Vector2(1.5f,7)};
                case 6:return new[]{new Vector2(0,8)};
                case 7:return new[]{new Vector2(-4.2f,8),new Vector2(0,13),new Vector2(1.5f,7)};
                default:throw new ArgumentOutOfRangeException(nameof(zone));
            }
        }
        static int BlockedSupport(VeldrathExteriorContent data)
        {
            int count=0;foreach(int index in new[]{3,5,7}){var zone=data.Zones[index];var healer=zone.Enemies.Single(e=>e.Role==Edrath.Enemies.EnemyRole.Support);var rule=data.Profiles.Single(p=>p.Id==healer.DefinitionId);foreach(var ally in zone.Enemies.Where(e=>e!=healer))if(!WeaponCollisionQueries.ClearOfSolids(healer.Position+Vector3.up*rule.Height*.7f,ally.Position+Vector3.up,null,Physics.DefaultRaycastLayers))count++;}return count;
        }
        static void RefineSupport(string id)
        {
            EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);ground=Object.FindAnyObjectByType<VeldrathGround>();var staging=Object.FindAnyObjectByType<PurposefulEncounters>();var data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");if(staging==null||data==null)throw new IOException("Integrated layouts required");
            string before=JsonUtility.ToJson(data);int blockedBefore=BlockedSupport(data);
            foreach(int index in new[]{3,5,7})
            {
                var zone=data.Zones[index];var site=staging.Sites.Single(s=>s.ZoneIndex==index);var side=Vector3.Cross(Vector3.up,site.Forward);float sign=Mathf.Sign(Vector3.Dot(site.Cover.transform.position-zone.Centre,side));var formation=Formation(index);
                for(int e=0;e<formation.Length;e++){var offset=formation[e];zone.Enemies[e].Position=Walkable(zone.Centre+site.Forward*offset.y+side*(offset.x*sign),zone.Centre);}
                var healer=zone.Enemies.Single(e=>e.Role==Edrath.Enemies.EnemyRole.Support);var rule=data.Profiles.Single(p=>p.Id==healer.DefinitionId);float range=rule.Attacks.Single(a=>a.Delivery==Edrath.Enemies.EnemyDelivery.HealAllies).Range;
                if(zone.Enemies.Any(e=>e!=healer&&Vector3.ProjectOnPlane(e.Position-healer.Position,Vector3.up).magnitude>range))throw new IOException("Support range lost in "+index);
            }
            int blockedAfter=BlockedSupport(data);if(blockedAfter!=0)throw new IOException("Support lanes still blocked: "+blockedAfter);data.Validate();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,sites=8,covers=7,beforeContent=before,afterContent=JsonUtility.ToJson(data),blockedSupportBefore=blockedBefore,blockedSupportAfter=blockedAfter},true));
        }
        static void RefineVisual(string id)
        {
            const string source="Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs/FLP_27_StoneRubble.prefab";string target=Art+"/WeatheredEncounterCover.prefab";var sourcePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(sourcePrefab==null)throw new IOException("Existing textured stone rubble required");
            var root=PrefabUtility.LoadPrefabContents(target);
            try
            {
                var proxy=root.GetComponent<BoxCollider>();var obstacle=root.GetComponent<NavMeshObstacle>();var centre=proxy.center;var size=proxy.size;var obstacleCentre=obstacle.center;var obstacleSize=obstacle.size;
                var previous=root.transform.Find("Model");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab,root.scene);model.name="Model";model.transform.SetParent(root.transform,false);
                foreach(var c in model.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);foreach(var n in model.GetComponentsInChildren<NavMeshObstacle>())Object.DestroyImmediate(n);
                var filters=model.GetComponentsInChildren<MeshFilter>();int triangles=filters.Sum(f=>f.sharedMesh.triangles.Length/3);if(triangles<=0||triangles>8000)throw new IOException("Cover geometry exceeds its small-prop budget: "+triangles);
                var renderers=model.GetComponentsInChildren<Renderer>();if(renderers.Length==0||renderers.Any(r=>r.sharedMaterials.Any(m=>m==null||!m.shader.isSupported)))throw new IOException("Cover materials unavailable");
                var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);var factor=new Vector3(3.2f/bounds.size.x,1.9f/bounds.size.y,1.8f/bounds.size.z);model.transform.localScale=Vector3.Scale(model.transform.localScale,factor);model.transform.localPosition=-Vector3.Scale(bounds.center,factor)+Vector3.up*.83f;foreach(var renderer in renderers)renderer.shadowCastingMode=ShadowCastingMode.Off;
                if(proxy.center!=centre||proxy.size!=size||obstacle.center!=obstacleCentre||obstacle.size!=obstacleSize)throw new IOException("Visual refinement must preserve collision and navigation");
                PrefabUtility.SaveAsPrefabAsset(root,target);AssetDatabase.SaveAssets();File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,sites=8,covers=7,trianglesPerCover=triangles,visualSource=source,preservedCollisionAndNavigation=true},true));
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static void Apply(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            if(Object.FindAnyObjectByType<PurposefulEncounters>()!=null)throw new IOException("Preserve previous integrated revision");
            ground=Object.FindAnyObjectByType<VeldrathGround>();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var data=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");if(ground==null||roads==null||data==null)throw new IOException("Current world data required");
            string before=JsonUtility.ToJson(data);Directory.CreateDirectory(Art);AssetDatabase.Refresh();var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"/WeatheredEncounterCover.prefab");if(prefab==null)prefab=MakeCover();var root=new GameObject("PurposefulEncounters_v001");var staging=root.AddComponent<PurposefulEncounters>();staging.Sites=new PurposefulEncounters.Site[8];
            string[] labels={"","","Susurros · aproximación dividida","Susurros · espora y apoyo","Polen Negro · guardián y espora","Polen Negro · grupo con apoyo","Santuario · bestia de savia","Santuario · guardia mixta"};
            for(int i=0;i<8;i++)
            {
                var zone=data.Zones[i];var route=roads.Routes.Single(r=>r.Destination=="veldrath.dungeon."+(i/2+1));var f=Forward(zone.Centre,route);var side=Vector3.Cross(Vector3.up,f);float sign=1,d=8;
                var site=new PurposefulEncounters.Site{ZoneIndex=i,Purpose=(PurposefulEncounters.Pattern)i,Forward=f};
                if(i>0){site.Cover=PlaceCover(root.transform,prefab,zone.Centre,f,out sign,out d);site.Cover.name="Encounter"+(i+1)+"_"+site.Purpose;}
                if(i>=2)
                {
                    var formation=Formation(i);if(formation.Length!=zone.Enemies.Length)throw new IOException("Canonical count changed");
                    for(int e=0;e<formation.Length;e++){var offset=formation[e];zone.Enemies[e].Position=Walkable(zone.Centre+f*offset.y+side*(offset.x*sign),zone.Centre);zone.Enemies[e].Yaw=Quaternion.LookRotation(-f).eulerAngles.y;}
                    zone.Label=labels[i];
                }
                float lateral=site.Cover!=null?Mathf.Abs(Vector3.Dot(site.Cover.transform.position-zone.Centre,side))+3f:4f;
                site.Approach=Walkable(zone.Centre-f*3,zone.Centre);site.LeftFlank=Flank(zone.Centre,f,side*sign,d,-4,site.Cover);site.RightFlank=Flank(zone.Centre,f,side*sign,d,lateral,site.Cover);staging.Sites[i]=site;
            }
            data.Validate();EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Directory.CreateDirectory(Doc+"/Runs");File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,sites=8,covers=7,beforeContent=before,afterContent=JsonUtility.ToJson(data)},true));
        }
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string key){int i=Array.IndexOf(args,key);if(i<0||i+1>=args.Length)throw new ArgumentException(key);return args[i+1];}string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Unity required");string action=Read("-sector-action");if(action=="apply")Apply(id);else if(action=="refine")RefineSupport(id);else if(action=="bind-regional")RefineVisual(id);else if(action=="build")StudioMapIntegrationAuthor.BuildPurposefulEncounters(id);else throw new ArgumentException(action);EditorApplication.Exit(0);}
            catch(Exception ex){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Receipt{error=ex.ToString()},true));Debug.LogException(ex);EditorApplication.Exit(2);}
        }
    }
}
