using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Phase6;
using Edrath.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class CanonicalSanctuaryBuilder
    {
        const string Folder="Assets/Game/Data/Phase7Canonical";
        public static void Build()
        {
            if(File.Exists(PhaseSevenScenes.Sanctuary)||File.Exists("Assets/Game/Resources/F7CanonicalContent.asset"))throw new IOException("Preserve existing canonical scene/configuration.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved Editor scenes.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var content=ScriptableObject.CreateInstance<CanonicalVeldrathContent>();
            content.Explorer=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(CanonicalContentAuthor.Art+"/explorador.asset");
            content.Stone=CreateMaterial("SanctuaryStone",new Color32(72,83,76,255));content.Bark=CreateMaterial("SanctuaryRoot",new Color32(69,59,39,255));content.Sap=CreateMaterial("SanctuarySap",new Color32(139,168,100,255));
            content.Wolf=Profile("lobo-corrupto","Lobo Corrupto",EnemyRole.Normal,"lobo",55,.38f,1.1f,new[]{Attack("Mordida",9,1.8f,80,.6f,.24f,.8f)});
            content.BarkGuardian=Profile("guardian-corteza","Guardián de Corteza",EnemyRole.Elite,"corteza",140,.6f,2.4f,new[]{Attack("Barrido de corteza",15,2.9f,120,.85f,.32f,1.05f),Attack("Golpe de raíces",18,3.5f,360,1.25f,.35f,1.25f)});content.BarkGuardian.MaximumDefense=25;EditorUtility.SetDirty(content.BarkGuardian);
            var cornada=Attack("Cornada de las Mil Raíces",19,3.5f,85,.9f,.3f,1.2f);
            var roots=Attack("Círculo de raíces",15,5.2f,360,1.3f,.35f,1.4f);roots.MinimumRange=1.8f;
            var sap=Attack("Savia despierta",12,11,360,1.5f,.35f,1.6f);sap.MinimumPhase=2;sap.MinimumRange=3;sap.Delivery=EnemyDelivery.Radial;sap.ProjectileCount=8;sap.ProjectileRange=11;sap.ProjectileSpeed=4;sap.ProjectileRadius=.14f;sap.RadialOriginHeight=.65f;sap.Kind=DamageKind.Magic;
            content.Deer=Profile("ciervo-mil-raices","Ciervo de las Mil Raíces",EnemyRole.Boss,"ciervo",340,.85f,2.6f,new[]{cornada,roots,sap});content.Deer.LeashRadius=12;content.Deer.ChaseSpeed=2.1f;content.Deer.PhaseChangeSeconds=1.5f;content.Deer.Coins=0;content.Deer.BasicMaterials=0;content.Deer.BossMaterials=0;EditorUtility.SetDirty(content.Deer);
            content.Validate();
            var oldActive=SceneManager.GetActiveScene();var preview=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Reference);Scene scene=default;
            try
            {
                // Clone a group once so Unity remaps all inter-root camera/player/input references together.
                var selected=new HashSet<string>{"CameraTarget","Main Camera","Directional Light","InputRoot","EventSystem","ThirdPersonCameraRig","Protagonist_Provisional","ProtagonistSceneBinding","VeldrathEncounterDirector","VeldrathSoftFill"};
                var group=new GameObject("CanonicalSceneServices");SceneManager.MoveGameObjectToScene(group,preview);
                foreach(var root in preview.GetRootGameObjects())if(selected.Contains(root.name))root.transform.SetParent(group.transform,true);
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
                var copy=Object.Instantiate(group);copy.name="SanctuaryServices";SceneManager.MoveGameObjectToScene(copy,scene);
                var binding=copy.GetComponentInChildren<ProtagonistSceneBinding>();binding.Player.transform.SetPositionAndRotation(new Vector3(0,.035f,1),Quaternion.identity);
                var arena=copy.GetComponentInChildren<ArenaDirector>();arena.ConfigureScene(binding,new[]{content.Wolf,content.BarkGuardian,content.Deer},new[]{new ArenaWave{Label="Santuario",Enemies=new[]{new EnemySpawn{Role=EnemyRole.Normal,Position=new Vector3(0,0,10)}}}});arena.AutoStartAtDemoThreshold=false;
                var geometry=new GameObject("Santuario de las Raíces");var floorMesh=StoneMesh();AssetDatabase.CreateAsset(floorMesh,Folder+"/SanctuaryStone.asset");
                for(int z=-2;z<80;z+=2)for(int x=-10;x<=10;x+=2)
                {
                    var stone=MeshPart(geometry.transform,"Flagstone",floorMesh,content.Stone);stone.transform.localPosition=new Vector3(x,-.23f,z);stone.transform.localScale=new Vector3(1.98f,.23f,1.98f);
                }
                var floor=geometry.AddComponent<BoxCollider>();floor.center=new Vector3(0,-.2f,39);floor.size=new Vector3(23,.4f,84);
                for(int z=-2;z<80;z+=2)for(int side=-1;side<=1;side+=2)
                {
                    var stone=MeshPart(geometry.transform,"RootboundWall",floorMesh,content.Stone);stone.transform.localPosition=new Vector3(side*11.8f,-.05f,z);stone.transform.localScale=new Vector3(1.2f,2.5f+(z%4)*.25f,1.98f);
                    if(z%8==0){var root=CanonicalSanctuaryGeometry.RootBarrier("AncientWallRoots",new Vector3(side*11.2f,0,z),1.2f,null);root.transform.SetParent(geometry.transform,true);foreach(var collider in root.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);PersistMeshes(root,"WallRoots"+side+"_"+z);}
                }
                for(int side=-1;side<=1;side+=2){var wall=new GameObject("WallCollision");wall.transform.SetParent(geometry.transform,false);wall.transform.position=new Vector3(side*11.8f,1.5f,39);wall.AddComponent<BoxCollider>().size=new Vector3(1.4f,4,84);}
                for(int end=0;end<2;end++){var wall=new GameObject("EndBoundary");wall.transform.SetParent(geometry.transform,false);wall.transform.position=new Vector3(0,1.5f,end==0?-3:81);wall.AddComponent<BoxCollider>().size=new Vector3(25,4,1);}
                foreach(float z in new[]{24f,48f,77f})
                {
                    var arch=CanonicalSanctuaryGeometry.Portal("RootVault",new Vector3(0,0,z),null," ");arch.transform.localScale=new Vector3(2.5f,1.5f,1);arch.transform.SetParent(geometry.transform,true);PersistMeshes(arch,"Arch"+z);
                }
                for(int i=0;i<6;i++)
                {
                    var totem=CanonicalSanctuaryGeometry.Totem("AncientSapPillar",new Vector3(i%2==0?-9:9,0,8+i*12),null);totem.transform.SetParent(geometry.transform,true);MakePillarDecorative(totem,content);PersistMeshes(totem,"Pillar"+i);
                }
                var surface=geometry.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.BuildNavMesh();var baked=surface.navMeshData;if(baked==null)throw new InvalidOperationException("Sanctuary NavMesh missing");surface.RemoveData();AssetDatabase.CreateAsset(baked,Folder+"/SanctuaryNavigation.asset");surface.navMeshData=baked;surface.AddData();
                var host=new GameObject("SanctuaryInventoryHost").AddComponent<InventoryDemoHost>();var scenario=ScriptableObject.CreateInstance<InventoryScenario>();scenario.Id=PhaseSevenScenes.SanctuaryId;scenario.PersistenceFolder="CanonicalSanctuary";scenario.IntroMessage="Santuario de las Raíces";scenario.ShowTrialControls=false;scenario.Starter=Array.Empty<ItemStack>();scenario.Sources=Array.Empty<InventoryScenario.Source>();AssetDatabase.CreateAsset(scenario,Folder+"/SanctuaryInventory.asset");host.Scenario=scenario;
                var points=new List<RestPoint>();for(int i=0;i<2;i++){var rest=new GameObject("SanctuaryRest"+i);rest.transform.position=new Vector3(i==0?0:0,0,i==0?3:51);var p=rest.AddComponent<RestPoint>();var serialized=new SerializedObject(p);serialized.FindProperty("restPointId").stringValue=i==0?"sanctuary-entry":"sanctuary-threshold";serialized.ApplyModifiedPropertiesWithoutUndo();points.Add(p);}
                var world=new GameObject("SanctuaryWorldDirector").AddComponent<VeldrathWorldDirector>();world.Host=host;world.RestPoints=points.ToArray();world.EncounterTriggers=Array.Empty<Vector3>();world.AutomaticEncounters=false;
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.36f,.41f,.36f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.11f,.17f,.15f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.018f;
                EditorSceneManager.SaveScene(scene,PhaseSevenScenes.Sanctuary);var scenes=EditorBuildSettings.scenes.ToList();scenes.Add(new EditorBuildSettingsScene(PhaseSevenScenes.Sanctuary,true));EditorBuildSettings.scenes=scenes.ToArray();
                // Resource activation is last: an incomplete authoring run cannot replace the campaign.
                AssetDatabase.CreateAsset(content,"Assets/Game/Resources/F7CanonicalContent.asset");AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);if(scene.IsValid())EditorSceneManager.CloseScene(scene,true);if(oldActive.IsValid())SceneManager.SetActiveScene(oldActive);
            }
        }
        public static void Normalize()
        {
            var previous=SceneManager.GetActiveScene();for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Sanctuary,OpenSceneMode.Additive);
            try
            {
                foreach(var text in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TextMesh>(true)))
                {
                    foreach(var old in text.GetComponents<CanonicalWorldLabel>())Object.DestroyImmediate(old);GameObjectUtility.RemoveMonoBehavioursWithMissingScript(text.gameObject);text.gameObject.AddComponent<CanonicalWorldLabel>();
                }
                foreach(var root in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="RootVault"))
                {
                    int side=-1;foreach(var pillar in root.GetComponentsInChildren<MeshFilter>())if(pillar.name=="RootArchPillar")
                    {var collider=pillar.GetComponent<CapsuleCollider>();if(collider==null)collider=pillar.gameObject.AddComponent<CapsuleCollider>();collider.radius=.33f;collider.height=2.6f;collider.center=new Vector3(side*1.7f,1.3f,0);side=1;}
                }
                var surface=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NavMeshSurface>()).Single();var original=surface.navMeshData;surface.BuildNavMesh();var fresh=surface.navMeshData;surface.RemoveData();EditorUtility.CopySerialized(fresh,original);surface.navMeshData=original;surface.AddData();Object.DestroyImmediate(fresh);EditorUtility.SetDirty(original);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }
        static void MakePillarDecorative(GameObject pillar,CanonicalVeldrathContent content)
        {
            foreach(var renderer in pillar.GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.name.StartsWith("SapSeal"))renderer.enabled=false;
                else if(renderer.name=="CarvedRootPillar")renderer.sharedMaterial=content.Stone;
        }
        public static void ClarifySeals()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Sanctuary,OpenSceneMode.Additive);
            try
            {
                var pillars=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="AncientSapPillar").ToArray();
                if(pillars.Length!=6)throw new InvalidDataException("Expected exactly six decorative pillars.");
                var content=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");foreach(var pillar in pillars)MakePillarDecorative(pillar.gameObject,content);
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }
        public static void RestAlcoves()
        {
            var previous=SceneManager.GetActiveScene();for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Sanctuary,OpenSceneMode.Additive);
            try
            {
                if(scene.GetRootGameObjects().Any(r=>r.name=="SanctuaryRestAlcoves"))throw new IOException("Rest alcoves already authored.");
                var group=new GameObject("SanctuaryRestAlcoves");SceneManager.MoveGameObjectToScene(group,scene);var content=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");var rock=AssetDatabase.LoadAssetAtPath<Mesh>(VeldrathTerrainBuilder.Folder+"/MossRock0.asset");
                var points=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RestPoint>(true)).ToArray();
                foreach(var point in points)
                {
                    point.transform.position=point.Id=="sanctuary-entry"?new Vector3(4,0,3):new Vector3(-4,0,51);
                    var stone=MeshPart(group.transform,"RestingStone",rock,content.Stone);stone.transform.position=point.transform.position+Vector3.right*1.1f;stone.transform.localScale=new Vector3(.8f,.8f,.8f);
                    var name=new GameObject("RestLabel");name.transform.SetParent(group.transform,false);name.transform.position=point.transform.position+Vector3.up*1.6f;var text=name.AddComponent<TextMesh>();text.text="Descanso";text.fontSize=40;text.characterSize=.07f;text.anchor=TextAnchor.MiddleCenter;text.color=new Color32(185,206,165,255);name.AddComponent<CanonicalWorldLabel>();
                }
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }
        public static void Dress()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Sanctuary,OpenSceneMode.Additive);
            try
            {
                if(scene.GetRootGameObjects().Any(g=>g.name=="SanctuaryForestDressing"))throw new IOException("Dressing already exists; inspect instead of duplicating.");
                var content=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");var camera=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Camera>(true)).Single();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(25,39,35,255);
                foreach(var renderer in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)))
                {
                    var material=renderer.sharedMaterial;if(material==null||material.name.Contains("Canonical"))renderer.sharedMaterial=renderer.name.StartsWith("SapSeal")?content.Sap:renderer.name.Contains("Root")?content.Bark:content.Stone;
                }
                var moss=CreateMaterial("SanctuaryMossStone",new Color32(69,88,61,255));var dark=CreateMaterial("SanctuaryDeepStone",new Color32(55,64,58,255));
                foreach(var r in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.name=="Flagstone"))
                {int index=Mathf.RoundToInt(r.transform.position.x*7+r.transform.position.z*13);r.sharedMaterial=index%7==0?moss:index%3==0?dark:content.Stone;}
                var dressing=new GameObject("SanctuaryForestDressing");SceneManager.MoveGameObjectToScene(dressing,scene);var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");int count=0;
                void Plant(string family,float x,float z,float scale)
                {
                    var entry=library.Find(family);if(entry?.Prefab==null)throw new InvalidDataException("Authored foliage missing "+family);
                    var go=(GameObject)PrefabUtility.InstantiatePrefab(entry.Prefab,dressing.transform);go.name=family+"_Sanctuary_"+count++;go.transform.position=new Vector3(x,.025f,z);go.transform.localScale*=scale;
                    // This dressing sits outside the authored play-space; collision remains in the existing proxies.
                    foreach(var collider in go.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);
                }
                for(int z=0;z<84;z+=8)for(int side=-1;side<=1;side+=2){Plant(z%16==0?"TwistedTree":"WitheredTree",side*(13+(z%3)),z,.85f);Plant("DarkShrub",side*10,z+2,.7f);Plant("VioletBuds",side*9.8f,z+4,.6f);Plant("ExposedRoots",side*9.9f,z+1,.8f);}
                for(int z=6;z<80;z+=6){Plant("DryLeaves",(z%2==0?-1:1)*4,z,.8f);Plant("SmallRoots",z%4==0?-6:6,z+1,.6f);}
                foreach(var point in new[]{new Vector3(-6,0,58),new Vector3(6,0,70),new Vector3(-7,0,74)})Plant("FlowerGroup",point.x,point.z,.7f);
                RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.36f,.41f,.36f);RenderSettings.fog=true;RenderSettings.fogColor=camera.backgroundColor;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.018f;
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(CanonicalContentAuthor.Evidence+"/sanctuary-dressing.json","{\"reusedFoliageInstances\":"+count+",\"newGameplayColliders\":0,\"originalFoliageChanged\":false}");
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }
        static Material CreateMaterial(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};m.color=color;m.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(m,Folder+"/"+name+".mat");return m;}
        static EnemyDefinition Profile(string id,string label,EnemyRole role,string art,float health,float radius,float height,EnemyAttackDefinition[] attacks)
        {
            var p=ScriptableObject.CreateInstance<EnemyDefinition>();p.Id="veldrath:"+id;p.DisplayName=label;p.Role=role;p.PrototypeOnly=false;p.CanonicalDesignReference="GDD v3 §8.1, §8.5; F7 scope A 2026-11-17";
            p.DirectionalArt=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(CanonicalContentAuthor.Art+"/"+art+".asset");p.Views=Enumerable.Range(0,8).Select(n=>p.DirectionalArt.Frame(0,n)).ToArray();p.Radius=radius;p.Height=height;p.Attacks=attacks;p.SightRange=9;p.KeepSightRange=12;p.SightAngle=220;p.KeepSightAngle=260;p.Coins=role==EnemyRole.Elite?14:5;p.BasicMaterials=1;p.EliteMaterials=role==EnemyRole.Elite?1:0;
            var vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();vitals.MaximumHealth=health;vitals.DamageProtection=.05f;p.Vitals=vitals;AssetDatabase.CreateAsset(vitals,Folder+"/"+id+"-vitals.asset");AssetDatabase.CreateAsset(p,Folder+"/"+id+".asset");p.Validate();return p;
        }
        static EnemyAttackDefinition Attack(string label,float damage,float range,float arc,float windup,float active,float recovery)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=range,ArcDegrees=arc,Windup=windup,ActiveSeconds=active,Recovery=recovery,Cooldown=.55f};
        static GameObject MeshPart(Transform parent,string name,Mesh mesh,Material material){var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;}
        static void PersistMeshes(GameObject root,string prefix){int i=0;foreach(var f in root.GetComponentsInChildren<MeshFilter>())if(!AssetDatabase.Contains(f.sharedMesh))AssetDatabase.CreateAsset(f.sharedMesh,Folder+"/"+prefix+"_"+(i++)+".asset");}
        static Mesh StoneMesh()
        {
            // An eight-sided bevelled stone with a raised inner top face; all faces are authored triangles.
            Vector2[] ring={new Vector2(.08f,0),new Vector2(.92f,0),new Vector2(1,.08f),new Vector2(1,.92f),new Vector2(.92f,1),new Vector2(.08f,1),new Vector2(0,.92f),new Vector2(0,.08f)};
            var v=new List<Vector3>();var t=new List<int>();foreach(float y in new[]{0f,.87f,1f})foreach(var p in ring){var q=y==1?(p-Vector2.one*.5f)*.94f+Vector2.one*.5f:p;v.Add(new Vector3(q.x-.5f,y,q.y-.5f));}
            for(int r=0;r<2;r++)for(int i=0;i<8;i++){int a=r*8+i,b=r*8+(i+1)%8;t.AddRange(new[]{a,b,a+8,b,b+8,a+8});}for(int i=1;i<7;i++)t.AddRange(new[]{16,16+i+1,16+i});var mesh=new Mesh{name="RootboundBevelStone"};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();return mesh;
        }
    }
}
