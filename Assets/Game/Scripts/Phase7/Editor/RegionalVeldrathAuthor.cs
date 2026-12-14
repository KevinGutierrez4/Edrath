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
    [InitializeOnLoad] public static partial class RegionalVeldrathAuthor
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath";
        const string Art="Assets/Game/Art/Phase9Veldrath_v001";
        const string Evidence="Docs/Phase9/Evidence";
        [Serializable]sealed class Request{public string id,action;}
        [Serializable]sealed class Receipt{public bool success;public string action,utc,error;public int frames,floorCells,walls;}
        static RegionalVeldrathAuthor(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string inbox="Temp/Phase9RegionalAuthor.json";
            if(AssetDatabase.IsAssetImportWorkerProcess()||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(inbox))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(inbox));
            if(r==null||string.IsNullOrEmpty(r.id)||!System.Text.RegularExpressions.Regex.IsMatch(r.id,"^[a-zA-Z0-9_-]+$"))return;
            File.Move(inbox,"Temp/Phase9RegionalAuthor_"+r.id+".json");Directory.CreateDirectory(Evidence);
            var result=new Receipt{action=r.action,utc=DateTime.UtcNow.ToString("O")};
            try
            {
                if(r.action=="capture-visual-correction-before")RegionalVisualCorrectionAuthor.Capture("Before");
                else if(r.action=="correct-visual-infrastructure")RegionalVisualCorrectionAuthor.Infrastructure();
                else if(r.action=="amend-visual-infrastructure")RegionalVisualCorrectionAuthor.Infrastructure(true);
                else if(r.action=="capture-visual-infrastructure")RegionalVisualCorrectionAuthor.Capture("InfrastructureReview");
                else if(r.action=="correct-bridge-contact")RegionalVisualCorrectionAuthor.BridgeContacts();
                else if(r.action=="amend-bridge-contact")RegionalVisualCorrectionAuthor.BridgeContacts(true);
                else if(r.action=="capture-bridge-contact-amended")RegionalVisualCorrectionAuthor.Capture("BridgeContactReview02");
                else if(r.action=="correct-town-composition")RegionalVisualCorrectionAuthor.TownComposition();
                else if(r.action=="capture-town-composition")RegionalVisualCorrectionAuthor.Capture("TownCompositionReview");
                else if(r.action=="inspect-water-faces")RegionalVisualCorrectionAuthor.InspectWaterFaces();
                else if(r.action=="inspect-water-faces-without-shadows")RegionalVisualCorrectionAuthor.InspectWaterFaces(true);
                else if(r.action=="inspect-water-final")RegionalVisualCorrectionAuthor.InspectWaterFaces(false,"Final");
                else if(r.action=="inspect-house-accesses")RegionalVisualCorrectionAuthor.InspectHouseAccesses();
                else if(r.action=="inspect-access-collision")RegionalVisualCorrectionAuthor.InspectAccessCollision();
                else if(r.action=="inspect-road-contact")RegionalVisualCorrectionAuthor.InspectRoadContact();
                else if(r.action=="correct-town-details")RegionalVisualCorrectionAuthor.TownDetails();
                else if(r.action=="capture-town-details")RegionalVisualCorrectionAuthor.Capture("TownDetailReview");
                else if(r.action=="correct-water-contact")RegionalVisualCorrectionAuthor.WaterContact();
                else if(r.action=="capture-water-contact")RegionalVisualCorrectionAuthor.Capture("WaterContactReview");
                else if(r.action=="correct-house-access")RegionalVisualCorrectionAuthor.HouseAccess();
                else if(r.action=="amend-house-access")RegionalVisualCorrectionAuthor.HouseAccess(true);
                else if(r.action=="correct-visible-house-access")RegionalVisualCorrectionAuthor.HouseAccess(true,true);
                else if(r.action=="correct-oriented-house-access")RegionalVisualCorrectionAuthor.HouseAccess(true,true,true);
                else if(r.action=="correct-stair-envelopes")RegionalVisualCorrectionAuthor.StairEnvelopes();
                else if(r.action=="capture-nature-before")RegionalVisualCorrectionAuthor.NatureReview("NatureBefore");
                else if(r.action=="capture-nature-after")RegionalVisualCorrectionAuthor.NatureReview("NatureAfter");
                else if(r.action=="capture-nature-final")RegionalVisualCorrectionAuthor.NatureReview("NatureFinal");
                else if(r.action=="capture-root-controls")RegionalVisualCorrectionAuthor.RootControls();
                else if(r.action=="amend-root-contact")RegionalVisualCorrectionAuthor.AmendRootContact();
                else if(r.action=="smooth-root-contact")RegionalVisualCorrectionAuthor.AmendRootContact(true);
                else if(r.action=="capture-root-controls-smoothed")RegionalVisualCorrectionAuthor.RootControls(true,true);
                else if(r.action=="capture-root-controls-amended")RegionalVisualCorrectionAuthor.RootControls(true);
                else if(r.action=="correct-natural-forest")RegionalVisualCorrectionAuthor.NaturalForest();
                else if(r.action=="correct-natural-relief")RegionalVisualCorrectionAuthor.NaturalRelief();
                else if(r.action=="capture-house-access")RegionalVisualCorrectionAuthor.Capture("HouseAccessReview");
                else if(r.action=="capture-bridge-contact")RegionalVisualCorrectionAuthor.Capture("BridgeContactReview");
                else if(r.action=="capture-visual-correction-after")RegionalVisualCorrectionAuthor.Capture("After");
                else if(r.action=="capture-town-panoramas")RegionalVisualCorrectionAuthor.TownPanoramas();
                else if(r.action=="import-vigia")result.frames=ImportVigia();
                else if(r.action=="build-first-lament")BuildFirstLament(result);
                else if(r.action=="import-grove-voices")ArboledaVoiceAuthor.Import();
                else if(r.action=="import-viuda")result.frames=ImportViuda();
                else if(r.action=="build-whisper-grove")BuildWhisperGrove(result);
                else if(r.action=="move-grove-threshold-rest")MoveGroveThresholdRest();
                else if(r.action=="import-sepulturero")result.frames=ImportSepulturero();
                else if(r.action=="build-black-pollen")BuildBlackPollen(result);
                else if(r.action=="import-family-banks")result.frames=ImportFamilyBanks();
                else if(r.action=="build-family-profiles")BuildFamilyProfiles();
                else if(r.action=="import-druid-death")result.frames=ImportDruidDeath();
                else if(r.action=="integrate-dungeon-families")IntegrateDungeonFamilies();
                else if(r.action=="build-regional-surface")BuildRegionalSurface(result);
                else if(r.action=="build-regional-roads")BuildRegionalRoads();
                else if(r.action=="build-regional-forest")BuildRegionalForest();
                else if(r.action=="repair-regional-road-joins")RepairRegionalRoadJoins();
                else if(r.action=="import-apothecary")result.frames=ImportApothecary();
                else if(r.action=="extend-urban-paving")UrbanPavingAuthor.Build();
                else if(r.action=="capture-urban-paving")UrbanPavingAuthor.Capture();
                else if(r.action=="build-urban-paving-review")VeldrathWindowsBuilder.BuildUrbanPaving();
                else if(r.action=="build-visual-corrections-review")VeldrathWindowsBuilder.BuildVisualCorrections();
                else if(r.action=="ground-city-slice-signage")CitySliceAuthor.GroundSignage();
                else if(r.action=="capture-city-quality-slice")CitySliceAuthor.Capture();
                else if(r.action=="build-city-slice-review")VeldrathWindowsBuilder.BuildCityQualitySlice();
                else if(r.action=="build-city-quality-slice")CitySliceAuthor.Build();
                else if(r.action=="build-urban-npcs"){RegionalUrbanNpcAuthor.Build();result.frames=64;}
                else if(r.action=="preview-urban-npcs")RegionalUrbanNpcAuthor.PreviewExisting();
                else if(r.action=="import-urban-store-assets")RegionalUrbanStoreImporter.Import();
                else if(r.action=="inspect-urban-context")RegionalUrbanRevisionAuthor.InspectContext();
                else if(r.action=="bake-service-footprints")RegionalUrbanRevisionAuthor.BakeServiceFootprints();
                else if(r.action=="integrate-physical-city")RegionalUrbanRevisionAuthor.IntegratePhysicalCity();
                else if(r.action=="finalize-store-walls")RegionalUrbanRevisionAuthor.FinalizeWalls();
                else if(r.action=="build-urban-review")VeldrathWindowsBuilder.BuildUrbanRevision();
                else if(r.action=="refine-store-cities")RegionalUrbanRevisionAuthor.Refine();
                else if(r.action=="capture-store-cities")RegionalUrbanRevisionAuthor.Capture();
                else if(r.action=="build-store-cities")RegionalUrbanRevisionAuthor.Build();
                else if(r.action=="commit-urban-store-payload")RegionalUrbanStoreImporter.CommitVerifiedPayload();
                else throw new ArgumentException("Unknown fixed F9 author action.");
                result.success=true;
            }
            catch(Exception e){result.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Evidence+"/"+r.id+".json",JsonUtility.ToJson(result,true));
        }

        static int ImportVigia()
        {
            string source="ArtDirection/candidates/Phase9Veldrath/vigia-image-v002/source.png",target=Art+"/vigia.png",bankPath=Art+"/Vigia.asset";
            if(!File.Exists(source))throw new FileNotFoundException("Reviewed Vigia candidate missing.");
            if(File.Exists(target)||File.Exists(bankPath))throw new IOException("Preserve existing Vigia import; inspect it instead of duplicating.");
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();File.Copy(source,target);AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(target);importer.textureType=TextureImporterType.Default;
            importer.alphaIsTransparency=true;importer.isReadable=true;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(target);var pixels=texture.GetPixels32();
            var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="phase9/canonical/vigia-image-v002";
            AssetDatabase.CreateAsset(bank,bankPath);
            for(int pose=0;pose<8;pose++)for(int dir=0;dir<8;dir++)
            {
                int x=Mathf.RoundToInt(dir*texture.width/8f),y=Mathf.RoundToInt((7-pose)*texture.height/8f);
                int width=Mathf.RoundToInt((dir+1)*texture.width/8f)-x,height=Mathf.RoundToInt((8-pose)*texture.height/8f)-y;
                int lowest=height,count=0;
                for(int py=0;py<height;py++)for(int px=0;px<width;px++)if(pixels[(y+py)*texture.width+x+px].a>=128){lowest=Math.Min(lowest,py);count++;}
                if(count<400||lowest<3)throw new InvalidDataException("Empty/clipped Vigia candidate cell.");
                // Constant cell-centre X; raising a hand must not pull the torso sideways.
                var sprite=Sprite.Create(texture,new Rect(x,y,width,height),new Vector2(.5f,lowest/(float)height),40,0,SpriteMeshType.FullRect);
                sprite.name="Vigia_pose"+pose+"_dir"+dir;AssetDatabase.AddObjectToAsset(sprite,bank);bank.Frames[pose*8+dir]=sprite;
            }
            EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();if(!bank.Complete)throw new InvalidDataException("Incomplete Vigia bank.");return 64;
        }

        static void BuildFirstLament(Receipt result)
        {
            if(File.Exists(PhaseSevenScenes.FirstLament)||File.Exists("Assets/Game/Resources/F9Dungeon1.asset"))throw new IOException("First Lament already exists; preserve and inspect.");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved Editor scenes.");
            var art=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(Art+"/Vigia.asset");if(art==null||!art.Complete)throw new InvalidDataException("Vigia art import required first.");
            var existing=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");existing.Validate();
            var stone=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Data/Phase7Canonical/SanctuaryStone.asset");if(stone==null)throw new InvalidDataException("Preserved shared stone kit missing.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var vigia=ScriptableObject.CreateInstance<EnemyDefinition>();vigia.Id="veldrath:vigia-corteza";vigia.DisplayName="Vigía de Corteza";vigia.Role=EnemyRole.Boss;
            vigia.PrototypeOnly=false;vigia.CanonicalDesignReference="GDD v3 §8.1; F9; art candidate, balance P0 provisional";vigia.DirectionalArt=art;
            vigia.Views=Enumerable.Range(0,8).Select(n=>art.Frame(0,n)).ToArray();vigia.Radius=.75f;vigia.Height=2.7f;vigia.ChaseSpeed=2;vigia.MaximumDefense=30;
            vigia.SightRange=12;vigia.KeepSightRange=15;vigia.SightAngle=240;vigia.KeepSightAngle=280;vigia.LeashRadius=13;
            vigia.Coins=45;vigia.BasicMaterials=3;vigia.EliteMaterials=1;vigia.BossMaterials=1;
            vigia.Attacks=new[]{Attack("Barrido del Vigía",14,3,125,.95f,.28f,1.1f),Attack("Muros de raíces",11,4.5f,360,1.6f,.35f,1.6f)};
            var vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();vitals.MaximumHealth=300;vitals.DamageProtection=.05f;vigia.Vitals=vitals;
            AssetDatabase.CreateAsset(vitals,Folder+"/VigiaVitalsP0.asset");AssetDatabase.CreateAsset(vigia,Folder+"/VigiaP0.asset");vigia.Validate();
            var definition=ScriptableObject.CreateInstance<VeldrathDungeonDefinition>();definition.Index=0;definition.DisplayName="Raíces del Primer Lamento";
            definition.MechanismClue="El mural muestra tres señales enlazadas: I → III → II.\n\nDespeja la cámara y activa los tótems en ese orden. Si no coincide, la secuencia vuelve al principio; puedes reintentarlo.";
            definition.Profiles=new[]{existing.Wolf,existing.BarkGuardian,vigia};
            EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=new Vector3(x,0,z),Yaw=180};
            definition.Encounters=new[]{new ArenaWave{Label="Cámara del mural",Enemies=new[]{Spawn(EnemyRole.Normal,-5,26),Spawn(EnemyRole.Normal,5,29)}},new ArenaWave{Label="Cámara de savia",Enemies=new[]{Spawn(EnemyRole.Elite,0,60),Spawn(EnemyRole.Normal,-5,56)}},new ArenaWave{Label="Vigía de Corteza",Enemies=new[]{Spawn(EnemyRole.Boss,0,96)}}};
            definition.EncounterTriggers=new[]{new Vector3(0,0,19),new Vector3(0,0,53),new Vector3(0,0,86)};
            definition.MechanismPositions=new[]{new Vector3(-8,0,35),new Vector3(0,0,37),new Vector3(8,0,35)};
            definition.MuralPosition=new Vector3(-9,0,26);definition.SecretPosition=new Vector3(-20,0,32);definition.GatePosition=new Vector3(0,0,44);definition.GateWidth=14;
            definition.SecretReward=new[]{new ItemStack("material.coins",60),new ItemStack("material.biome",2)};definition.Validate();
            var previous=SceneManager.GetActiveScene();var preview=EditorSceneManager.OpenPreviewScene(PhaseSevenScenes.Reference);Scene scene=default;
            try
            {
                var names=new HashSet<string>{"CameraTarget","Main Camera","Directional Light","InputRoot","EventSystem","ThirdPersonCameraRig","Protagonist_Provisional","ProtagonistSceneBinding","VeldrathEncounterDirector","VeldrathSoftFill"};
                var group=new GameObject("SharedCampaignServices");SceneManager.MoveGameObjectToScene(group,preview);
                foreach(var root in preview.GetRootGameObjects())if(names.Contains(root.name))root.transform.SetParent(group.transform,true);
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
                var services=Object.Instantiate(group);services.name="FirstLamentCampaignServices";SceneManager.MoveGameObjectToScene(services,scene);
                var binding=services.GetComponentInChildren<ProtagonistSceneBinding>();binding.Player.transform.SetPositionAndRotation(new Vector3(0,.035f,1),Quaternion.identity);
                var arena=services.GetComponentInChildren<ArenaDirector>();arena.ConfigureScene(binding,definition.Profiles,definition.Encounters);arena.AutoStartAtDemoThreshold=false;
                var geometry=new GameObject("FirstLamentRootboundRuins");var cells=FirstLamentLayout.Cells();result.floorCells=cells.Count;
                foreach(var cell in cells)
                {
                    Vector3 centre=new Vector3(cell.x*4,0,cell.y*4);
                    Part(geometry.transform,"RootboundFlagstone",stone,existing.Stone,centre+Vector3.down*.25f,new Vector3(3.98f,.25f,3.98f));
                    Collider(geometry.transform,"FloorCollision",centre+Vector3.down*.2f,new Vector3(4,.4f,4));
                    foreach(var side in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})if(!cells.Contains(cell+side))
                    {
                        Vector3 p=centre+new Vector3(side.x*2,0,side.y*2);Vector3 scale=side.x==0?new Vector3(4.5f,2.8f,.65f):new Vector3(.65f,2.8f,4.5f);
                        Part(geometry.transform,"MossyRuinsWall",stone,existing.Stone,p,scale);Collider(geometry.transform,"WallCollision",p+Vector3.up*1.4f,scale);result.walls++;
                    }
                }
                var surface=geometry.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();var nav=surface.navMeshData;if(nav==null)throw new InvalidOperationException("First Lament navigation bake failed.");
                surface.RemoveData();AssetDatabase.CreateAsset(nav,Folder+"/FirstLamentNavigation.asset");surface.navMeshData=nav;surface.AddData();
                var scenario=ScriptableObject.CreateInstance<InventoryScenario>();scenario.Id=definition.SceneId;scenario.PersistenceFolder="CanonicalFirstLament";scenario.IntroMessage=definition.DisplayName;
                scenario.ShowTrialControls=false;scenario.Starter=Array.Empty<ItemStack>();scenario.Sources=Array.Empty<InventoryScenario.Source>();AssetDatabase.CreateAsset(scenario,Folder+"/FirstLamentInventory.asset");
                var host=new GameObject("FirstLamentInventoryHost").AddComponent<InventoryDemoHost>();host.Scenario=scenario;
                var rests=new List<RestPoint>();for(int i=0;i<2;i++)
                {
                    var go=new GameObject(i==0?"FirstLamentEntryRest":"FirstLamentThresholdRest");go.transform.position=new Vector3(0,0,i==0?4:77);
                    var point=go.AddComponent<RestPoint>();var serialized=new SerializedObject(point);serialized.FindProperty("restPointId").stringValue=PhaseSevenScenes.LocalRestId(0,i==1);serialized.ApplyModifiedPropertiesWithoutUndo();rests.Add(point);
                }
                var world=new GameObject("FirstLamentWorldDirector").AddComponent<VeldrathWorldDirector>();world.Host=host;world.RestPoints=rests.ToArray();world.EncounterTriggers=definition.EncounterTriggers;world.AutomaticEncounters=false;
                RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.36f,.40f,.32f);
                RenderSettings.fog=true;RenderSettings.fogColor=new Color(.13f,.17f,.13f);RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=.012f;
                EditorSceneManager.SaveScene(scene,PhaseSevenScenes.FirstLament);
                var scenes=EditorBuildSettings.scenes.ToList();if(!scenes.Any(s=>s.path==PhaseSevenScenes.FirstLament))scenes.Add(new EditorBuildSettingsScene(PhaseSevenScenes.FirstLament,true));EditorBuildSettings.scenes=scenes.ToArray();
                // Activation last. This is one dungeon under development, not a declaration that F9 is complete.
                AssetDatabase.CreateAsset(definition,"Assets/Game/Resources/F9Dungeon1.asset");AssetDatabase.SaveAssets();
            }
            finally{EditorSceneManager.ClosePreviewScene(preview);if(scene.IsValid())EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);}
        }

        static EnemyAttackDefinition Attack(string label,float damage,float range,float arc,float windup,float active,float recovery)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=range,ArcDegrees=arc,Windup=windup,ActiveSeconds=active,Recovery=recovery,Cooldown=.65f};
        static void Part(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Vector3 scale)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;go.transform.localScale=scale;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;}
        static void Collider(Transform parent,string name,Vector3 position,Vector3 size)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=position;go.AddComponent<BoxCollider>().size=size;}
    }
}
