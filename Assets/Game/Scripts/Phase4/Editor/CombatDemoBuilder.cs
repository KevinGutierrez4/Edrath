using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Enemies.Editor
{
    public static class CombatDemoBuilder
    {
        const string Folder="Assets/Game/Data/Phase4Demo";
        static T Save<T>(T value,string name) where T:UnityEngine.Object
        {
            string path=Folder+"/"+name+".asset";
            if(File.Exists(path))throw new IOException("Refusing to overwrite "+path);
            AssetDatabase.CreateAsset(value,path);return value;
        }
        static Sprite[] Views(string name,float height)
        {
            string path=Folder+"/"+name+".png";
            File.Copy("ArtDirection/candidates/Phase4Enemies_v001/"+name+"_source.png",path,false);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.isReadable=true;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
            importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int width=texture.width/4,h=texture.height/2;
            var result=new Sprite[8];
            for(int i=0;i<8;i++)
            {
                var rect=new Rect(i%4*width,(1-i/4)*h,width,h);
                var sprite=Sprite.Create(texture,rect,new Vector2(.5f,.035f),h/height,0,SpriteMeshType.FullRect);
                sprite.name=name+"_View"+i;result[i]=Save(sprite,sprite.name);
            }
            return result;
        }
        static EnemyDefinition Profile(EnemyRole role,Sprite[] light,Sprite[] armored)
        {
            var vitals=ScriptableObject.CreateInstance<CharacterGameplayProfile>();
            vitals.MaximumHealth=role==EnemyRole.Boss?420:role==EnemyRole.Elite?160:role==EnemyRole.Armored?100:65;
            vitals.DamageProtection=0;Save(vitals,role+"Vitals");
            var p=ScriptableObject.CreateInstance<EnemyDefinition>();p.Id="trial-"+role.ToString().ToLowerInvariant();
            p.DisplayName=role==EnemyRole.Boss?"Custodio de ensayo":role+" · efigie de ensayo";p.Role=role;p.Vitals=vitals;
            p.Views=role==EnemyRole.Boss||role==EnemyRole.Elite||role==EnemyRole.Armored?armored:light;
            p.SightRange=12;p.KeepSightRange=14;p.LeashRadius=27;p.SightAngle=150;p.KeepSightAngle=190;
            p.Coins=role==EnemyRole.Boss?60:role==EnemyRole.Elite?20:8;p.EliteMaterials=role==EnemyRole.Elite?1:0;p.BossMaterials=role==EnemyRole.Boss?1:0;
            var strike=new EnemyAttackDefinition{Label="Tajo anunciado",Damage=9,Windup=.7f,Recovery=.85f,Range=1.9f};
            if(role==EnemyRole.Armored||role==EnemyRole.Elite){p.MaximumDefense=40;p.PhysicalMultiplier=.85f;p.ChaseSpeed=2.1f;}
            if(role==EnemyRole.Flying){p.HoverHeight=.45f;p.ChaseSpeed=3.1f;p.Height=1.3f;strike.Label="Picado bajo";strike.Windup=.85f;}
            if(role==EnemyRole.Ranged||role==EnemyRole.Afflicter||role==EnemyRole.Support)
            {
                p.PreferredDistance=4;p.ChaseSpeed=2.4f;
                strike=new EnemyAttackDefinition{Label=role==EnemyRole.Afflicter?"Dardo venenoso":"Dardo anunciado",Delivery=EnemyDelivery.Projectile,Kind=DamageKind.Magic,Damage=8,Range=7,Windup=1,Recovery=1,ProjectileSpeed=7,ProjectileRange=13};
                if(role==EnemyRole.Afflicter)strike.Affliction=EnemyAffliction.Poison;
            }
            p.Attacks=new[]{strike};
            if(role==EnemyRole.Support)p.Attacks=new[]{new EnemyAttackDefinition{Label="Restauración aliada",Delivery=EnemyDelivery.HealAllies,Damage=15,Range=7,Windup=1,Recovery=1.4f},strike};
            if(role==EnemyRole.Boss)
            {
                p.Height=2.5f;p.Radius=.6f;p.MaximumDefense=65;p.ChaseSpeed=2.1f;p.ControlDurationMultiplier=.3f;p.MagicMultiplier=.85f;
                p.Attacks=new[]{
                    new EnemyAttackDefinition{Label="Barrido del custodio",Damage=18,Range=2.8f,ArcDegrees=140,Windup=1.1f,ActiveSeconds=.25f,Recovery=1.1f},
                    new EnemyAttackDefinition{Label="Dardos en abanico",Delivery=EnemyDelivery.Projectile,Kind=DamageKind.Magic,Damage=10,Range=9,ProjectileCount=3,Windup=1.25f,Recovery=1,ProjectileSpeed=7},
                    new EnemyAttackDefinition{Label="Corona de ensayo",Delivery=EnemyDelivery.Radial,Kind=DamageKind.Magic,Damage=12,Range=9,ProjectileCount=10,MinimumPhase=2,Windup=1.4f,Recovery=1.2f,ProjectileSpeed=6,BurstRadius=3.5f}
                };
            }
            p.Validate();return Save(p,role.ToString());
        }
        static GameObject Block(Transform parent,string name,Vector3 at,Vector3 scale,Material material)
        {
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);
            g.transform.position=at;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=material;return g;
        }
        public static void Build()
        {
            if(EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Compilation failed.");
            if(File.Exists(PhaseFourScenes.CombatDemo)||Directory.Exists(Folder))throw new IOException("Demo already exists; inspect it instead of rebuilding.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var light=Views("EffigyLight_v001",1.8f);var armored=Views("EffigyArmored_v001",1.8f);
            var profiles=Enum.GetValues(typeof(EnemyRole)).Cast<EnemyRole>().Select(r=>Profile(r,light,armored)).ToArray();
            var scene=EditorSceneManager.OpenScene(PhaseOneScenes.PrototypeRoom,OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,PhaseFourScenes.CombatDemo,true);
            scene=EditorSceneManager.OpenScene(PhaseFourScenes.CombatDemo,OpenSceneMode.Single);
            var binding=UnityEngine.Object.FindAnyObjectByType<ProtagonistSceneBinding>();
            if(binding==null)throw new InvalidOperationException("Original protagonist binding missing.");
            // Remove only environment/fixture collision objects from this new scene.
            foreach(var collider in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include))
                if(collider!=null&&collider.GetComponentInParent<ProtagonistController>()==null)UnityEngine.Object.DestroyImmediate(collider.gameObject);
            foreach(var root in scene.GetRootGameObjects())
                if(root.name=="RestPointCanvas"||root.name=="CameraTestCanvas"||root.name=="FixtureFrontMarker"||root.name=="TemporaryCameraTarget_NotProtagonist")
                    UnityEngine.Object.DestroyImmediate(root);
            foreach(var view in UnityEngine.Object.FindObjectsByType<PrototypeRoomView>(FindObjectsInactive.Include))UnityEngine.Object.DestroyImmediate(view);
            var geometry=new GameObject("CombatArenaGeometry");
            var floor=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Floor.mat");
            var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Stone.mat");
            Block(geometry.transform,"ArenaFloor",new Vector3(0,-.5f,2),new Vector3(24,1,30),floor);
            Block(geometry.transform,"WestBoundary",new Vector3(-12,1,2),new Vector3(.5f,2,30),stone);
            Block(geometry.transform,"EastBoundary",new Vector3(12,1,2),new Vector3(.5f,2,30),stone);
            Block(geometry.transform,"NorthBoundary",new Vector3(0,1,17),new Vector3(24,2,.5f),stone);
            Block(geometry.transform,"SouthBoundary",new Vector3(0,1,-13),new Vector3(24,2,.5f),stone);
            Block(geometry.transform,"CoverWest",new Vector3(-4,1,3),new Vector3(1.4f,2,2.8f),stone);
            Block(geometry.transform,"CoverEast",new Vector3(4,1,3),new Vector3(1.4f,2,2.8f),stone);
            for(int i=0;i<6;i++)Block(geometry.transform,"FloorJoint"+i,new Vector3(0,.002f,-10+i*5),new Vector3(22,.008f,.025f),stone).GetComponent<Collider>().enabled=false;
            var surface=geometry.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.BuildNavMesh();
            if(surface.navMeshData==null||!NavMesh.SamplePosition(Vector3.zero,out _,2,NavMesh.AllAreas))throw new InvalidOperationException("Bake produced no central navigation.");
            AssetDatabase.CreateAsset(surface.navMeshData,Folder+"/ArenaNavigation.asset");
            binding.Player.transform.SetPositionAndRotation(new Vector3(0,.05f,-7),Quaternion.identity);
            var director=new GameObject("CombatDemoDirector").AddComponent<ArenaDirector>();
            var waves=new[]{
                new ArenaWave{Label="Lectura de ataque · normal y resistente",Enemies=new[]{Spawn(EnemyRole.Normal,-2,0),Spawn(EnemyRole.Armored,2,1)}},
                new ArenaWave{Label="Distancia, veneno y apoyo",Enemies=new[]{Spawn(EnemyRole.Ranged,-3,5),Spawn(EnemyRole.Afflicter,3,5),Spawn(EnemyRole.Support,0,8)}},
                new ArenaWave{Label="Especial de vuelo bajo y élite",Enemies=new[]{Spawn(EnemyRole.Flying,-2,3),Spawn(EnemyRole.Elite,2,4)}},
                new ArenaWave{Label="Custodio · dos fases",Enemies=new[]{Spawn(EnemyRole.Boss,0,5)}}
            };
            director.ConfigureScene(binding,profiles,waves);
            director.HostileEffects=Resources.Load<WeaponFxLibrary>("WeaponFxLibrary");
            director.SpriteMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase2PixelMotion/PixelBillboardLit.mat");
            director.ShadowMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase2PixelMotion/PixelContactShadow.mat");
            var line=new Material(Shader.Find("Edrath/PrototypeTelegraph"));line.SetColor("_BaseColor",Color.white);
            director.TelegraphMaterial=Save(line,"Telegraph");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var settings=EditorBuildSettings.scenes.ToList();if(settings.All(s=>s.path!=PhaseFourScenes.CombatDemo)){settings.Add(new EditorBuildSettingsScene(PhaseFourScenes.CombatDemo,true));EditorBuildSettings.scenes=settings.ToArray();}
            AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/Phase4/Evidence/scene-build-20261109-02.json",JsonUtility.ToJson(new BuildEvidence{utc=DateTime.UtcNow.ToString("O"),success=true,scene=scene.path,profiles=profiles.Length,waves=waves.Length,sprites=16},true));
            Debug.Log("[PHASE4] Independent demo saved, 8 roles, 4 encounters, baked navigation, unchanged protagonist/camera source.");
        }
        static EnemySpawn Spawn(EnemyRole role,float x,float z)=>new EnemySpawn{Role=role,Position=new Vector3(x,0,z),Yaw=180};
        [Serializable]class BuildEvidence{public string utc,scene;public bool success;public int profiles,waves,sprites;}
    }
}