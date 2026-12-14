using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public static partial class RegionalVeldrathAuthor
    {
        static int ImportViuda()
        {
            const string source="ArtDirection/candidates/Phase9Veldrath/viuda-spider-image-v002/source.png";
            const string texturePath=Art+"/viuda.png",bankPath=Art+"/Viuda.asset";
            if(File.Exists(texturePath)||File.Exists(bankPath))throw new IOException("Viuda candidate already imported; preserve and inspect.");
            File.Copy(source,texturePath);AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.isReadable=true;
            importer.alphaIsTransparency=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);var pixels=texture.GetPixels32();
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="phase9/canonical/viuda-spider-image-v002";AssetDatabase.CreateAsset(bank,bankPath);
            for(int pose=0;pose<8;pose++)for(int dir=0;dir<8;dir++)
            {
                int x=Mathf.RoundToInt(dir*texture.width/8f),y=Mathf.RoundToInt((7-pose)*texture.height/8f);
                int width=Mathf.RoundToInt((dir+1)*texture.width/8f)-x,height=Mathf.RoundToInt((8-pose)*texture.height/8f)-y;
                int lowest=height,count=0,minx=width,maxx=0,maxy=0;
                for(int py=0;py<height;py++)for(int px=0;px<width;px++)if(pixels[(y+py)*texture.width+x+px].a>=128)
                {lowest=Math.Min(lowest,py);maxy=Math.Max(maxy,py);minx=Math.Min(minx,px);maxx=Math.Max(maxx,px);count++;}
                if(count<400||Math.Min(Math.Min(lowest,height-1-maxy),Math.Min(minx,width-1-maxx))<3)throw new InvalidDataException("Empty/clipped Viuda cell "+pose+":"+dir);
                var sprite=Sprite.Create(texture,new Rect(x,y,width,height),new Vector2(.5f,lowest/(float)height),38,0,SpriteMeshType.FullRect);
                sprite.name="Viuda_pose"+pose+"_dir"+dir;AssetDatabase.AddObjectToAsset(sprite,bank);bank.Frames[pose*8+dir]=sprite;
            }
            EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();if(!bank.Complete)throw new InvalidDataException("Incomplete Viuda bank.");return 64;
        }

        static void BuildWhisperGrove(Receipt result)
        {
            if(File.Exists(PhaseSevenScenes.WhisperGrove)||File.Exists("Assets/Game/Resources/F9Dungeon2.asset"))throw new IOException("Grove scene exists; preserve and inspect.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved Editor scenes.");
            var art=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/Viuda.asset");if(art==null||!art.Complete)throw new InvalidDataException("Viuda bank required.");
            Resources.Load<GroveWhisperLibrary>("F9GroveWhispers").Validate();
            var content=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");content.Validate();
            var stone=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase7Canonical/SanctuaryStone.asset");
            var viuda=ScriptableObject.CreateInstance<EnemyDefinition>();viuda.Id="veldrath:viuda-musgosa";viuda.DisplayName="Viuda Musgosa";viuda.Role=EnemyRole.Boss;
            viuda.PrototypeOnly=false;viuda.CanonicalDesignReference="GDD v3 §8.1; D2 araña A; candidate art and configurable P0";
            viuda.DirectionalArt=art;viuda.Views=Enumerable.Range(0,8).Select(i=>art.Frame(0,i)).ToArray();viuda.Radius=.85f;viuda.Height=1.7f;viuda.ChaseSpeed=2.5f;viuda.MaximumDefense=20;
            viuda.SightRange=13;viuda.KeepSightRange=16;viuda.SightAngle=240;viuda.KeepSightAngle=280;viuda.LeashRadius=13;
            viuda.Coins=50;viuda.BasicMaterials=3;viuda.EliteMaterials=1;viuda.BossMaterials=1;
            viuda.Attacks=new[]{Attack("Colmillos de la Viuda",14,3,120,.85f,.25f,1),Attack(ViudaIllusionPattern.AttackLabel,8,5.5f,360,1.5f,.3f,1.5f)};
            var vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();vitals.MaximumHealth=280;vitals.DamageProtection=.05f;viuda.Vitals=vitals;
            AssetDatabase.CreateAsset(vitals,Folder+"/ViudaVitalsP0.asset");AssetDatabase.CreateAsset(viuda,Folder+"/ViudaP0.asset");viuda.Validate();
            var definition=ScriptableObject.CreateInstance<VeldrathDungeonDefinition>();definition.Index=1;definition.DisplayName="La Arboleda de los Susurros";
            definition.MechanismClue="Las voces verdaderas coinciden con tres marcas en las raíces. Los ecos falsos acompañan una sola marca.\n\nPuedes escuchar y leer cada pista antes de elegir seguirla. No es necesario esperar a que termine la voz. Una pista falsa permite reintentar.";
            definition.Profiles=new[]{content.Wolf,content.BarkGuardian,viuda};
            EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=new Vector3(x,0,z),Yaw=180};
            definition.Encounters=new[]{new ArenaWave{Label="Claro de los susurros",Enemies=new[]{Spawn(EnemyRole.Normal,-5,27),Spawn(EnemyRole.Normal,5,30)}},new ArenaWave{Label="Raíces que responden",Enemies=new[]{Spawn(EnemyRole.Elite,24,61)}},new ArenaWave{Label="Viuda Musgosa",Enemies=new[]{Spawn(EnemyRole.Boss,16,130)}}};
            definition.EncounterTriggers=new[]{new Vector3(0,0,19),new Vector3(24,0,54),new Vector3(16,0,117)};
            definition.MechanismPositions=WhisperGroveLayout.Hints;definition.RequiredMechanismForEncounter=new[]{0,1,3};
            definition.MuralPosition=new Vector3(-9,0,24);definition.SecretPosition=new Vector3(-8,0,92);definition.GatePosition=WhisperGroveLayout.Gates[0];definition.GateWidth=20;
            definition.SecretReward=new[]{new ItemStack("material.coins",65),new ItemStack("material.biome",2)};definition.Validate();
            BuildRegionalScene(result,definition,WhisperGroveLayout.Cells(),PhaseSevenScenes.WhisperGrove,"WhisperGrove",WhisperGroveLayout.ThresholdRest,content,stone);
        }
        static void BuildRegionalScene(Receipt result,VeldrathDungeonDefinition definition,HashSet<Vector2Int> cells,string scenePath,string prefix,Vector3 thresholdRest,CanonicalVeldrathContent content,Mesh stone)
        {
            var previous=SceneManager.GetActiveScene();var preview=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Reference);Scene scene=default;
            try
            {
                var names=new HashSet<string>{"CameraTarget","Main Camera","Directional Light","InputRoot","EventSystem","ThirdPersonCameraRig","Protagonist_Provisional","ProtagonistSceneBinding","VeldrathEncounterDirector","VeldrathSoftFill"};
                var group=new GameObject("SharedCampaignServices");SceneManager.MoveGameObjectToScene(group,preview);
                foreach(var root in preview.GetRootGameObjects())if(names.Contains(root.name))root.transform.SetParent(group.transform,true);
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
                var services=Object.Instantiate(group);services.name=prefix+"CampaignServices";SceneManager.MoveGameObjectToScene(services,scene);
                var binding=services.GetComponentInChildren<ProtagonistSceneBinding>();binding.Player.transform.SetPositionAndRotation(new Vector3(0,.035f,1),Quaternion.identity);
                var arena=services.GetComponentInChildren<ArenaDirector>();arena.ConfigureScene(binding,definition.Profiles,definition.Encounters);arena.AutoStartAtDemoThreshold=false;
                var geometry=new GameObject(prefix+"Metrics");result.floorCells=cells.Count;
                foreach(var cell in cells)
                {
                    var centre=new Vector3(cell.x*4,0,cell.y*4);var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="GroveGround";floor.transform.SetParent(geometry.transform,false);
                    floor.transform.position=centre+Vector3.down*.2f;floor.transform.localScale=new Vector3(4,.4f,4);floor.GetComponent<MeshRenderer>().sharedMaterial=content.Stone;
                    int crossing=definition.Index==1?WhisperGroveLayout.HiddenCrossing(cell):-1;if(crossing>=0)floor.AddComponent<GroveHiddenPath>().Crossing=crossing;
                    foreach(var side in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})if(!cells.Contains(cell+side))
                    {
                        var p=centre+new Vector3(side.x*2,0,side.y*2);var scale=side.x==0?new Vector3(4.5f,2.8f,.65f):new Vector3(.65f,2.8f,4.5f);
                        Part(geometry.transform,"GroveBoundary",stone,content.Bark,p,scale);Collider(geometry.transform,"BoundaryCollision",p+Vector3.up*1.4f,scale);result.walls++;
                    }
                }
                var surface=geometry.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();var nav=surface.navMeshData;if(nav==null)throw new InvalidOperationException("Grove navigation bake failed.");
                surface.RemoveData();AssetDatabase.CreateAsset(nav,Folder+"/"+prefix+"Navigation.asset");surface.navMeshData=nav;surface.AddData();
                var scenario=ScriptableObject.CreateInstance<InventoryScenario>();scenario.Id=definition.SceneId;scenario.PersistenceFolder="Canonical"+prefix;scenario.IntroMessage=definition.DisplayName;
                scenario.ShowTrialControls=false;scenario.Starter=Array.Empty<ItemStack>();scenario.Sources=Array.Empty<InventoryScenario.Source>();AssetDatabase.CreateAsset(scenario,Folder+"/"+prefix+"Inventory.asset");
                var host=new GameObject(prefix+"InventoryHost").AddComponent<InventoryDemoHost>();host.Scenario=scenario;
                var rests=new List<RestPoint>();
                for(int i=0;i<2;i++)
                {
                    var go=new GameObject(prefix+(i==0?"EntryRest":"ThresholdRest"));go.transform.position=i==0?new Vector3(0,0,4):thresholdRest;
                    var point=go.AddComponent<RestPoint>();var serialized=new SerializedObject(point);serialized.FindProperty("restPointId").stringValue=PhaseSevenScenes.LocalRestId(definition.Index,i==1);serialized.ApplyModifiedPropertiesWithoutUndo();rests.Add(point);
                }
                var world=new GameObject(prefix+"WorldDirector").AddComponent<VeldrathWorldDirector>();world.Host=host;world.RestPoints=rests.ToArray();world.EncounterTriggers=definition.EncounterTriggers;world.AutomaticEncounters=false;
                RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.32f,.39f,.34f);
                RenderSettings.fog=true;RenderSettings.fogColor=new Color(.10f,.17f,.15f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.01f;
                EditorSceneManager.SaveScene(scene,scenePath);
                var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==scenePath))scenes.Add(new EditorBuildSettingsScene(scenePath,true));EditorBuildSettings.scenes=scenes.ToArray();
                AssetDatabase.CreateAsset(definition,"Assets/Game/Resources/F9Dungeon"+(definition.Index+1)+".asset");AssetDatabase.SaveAssets();
            }
            finally{if(scene.IsValid()&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);EditorSceneManager.ClosePreviewScene(preview);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        static void MoveGroveThresholdRest()
        {
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scenes.");
            if(SceneManager.GetSceneByPath(PhaseSevenScenes.WhisperGrove).isLoaded)throw new InvalidOperationException("Close Grove before this fixed author update.");
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);
            try
            {
                var point=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<RestPoint>(true)).Single(p=>p.Id==PhaseSevenScenes.LocalRestId(1,true));
                var before=point.transform.position;var trigger=VeldrathDungeonDefinition.Load(1).EncounterTriggers[2];
                if(Vector3.Distance(before,new Vector3(16,0,114))>.01f)throw new InvalidDataException("Unexpected old rest position; inspect before adjusting.");
                point.transform.position=WhisperGroveLayout.ThresholdRest;EditorUtility.SetDirty(point.transform);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                File.WriteAllText(Evidence+"/GroveRestClearance.txt","before="+before+" distance="+Vector3.Distance(before,trigger)+"\nafter="+point.transform.position+" distance="+Vector3.Distance(point.transform.position,trigger)+"\nencounterActivationRadius=5; source scene backed up");
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
    }
}
