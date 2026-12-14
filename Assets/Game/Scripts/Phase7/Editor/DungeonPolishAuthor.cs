using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Editor
{
    public static class DungeonPolishAuthor
    {
        const string Art="Assets/Game/Art/VeldrathDungeonPolish_v001",Res="Assets/Game/Resources/VeldrathDungeonPolish";
        const string Kit="Assets/Game/Art/Phase9LivingDungeons_v001/Prefabs/";
        static readonly string[] Scenes={"VeldrathFirstLament","VeldrathWhisperGrove","VeldrathBlackPollen","VeldrathSanctuary"};
        [Serializable]sealed class Row{public int dungeon,props,solids,newLights;public string scene;public string[] reused;public LightRow[] originalLights;public float fogDensity;public Color ambient;}
        [Serializable]sealed class LightRow{public string name,mode,kind;public float intensity,range;}
        [Serializable]sealed class Receipt{public bool success;public Row[] scenes;}
        static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static readonly List<string> reused=new List<string>();
        static DungeonPolishContent content;static Transform dressing,physics;
        static Material stone,earth,bark,bronze;static int dungeon;
        static readonly List<Vector3> reserved=new List<Vector3>();static readonly List<BoxCollider> solids=new List<BoxCollider>();
        static void Folder(string p){if(AssetDatabase.IsValidFolder(p))return;Folder(Path.GetDirectoryName(p).Replace('\\','/'));AssetDatabase.CreateFolder(Path.GetDirectoryName(p).Replace('\\','/'),Path.GetFileName(p));}
        static T Required<T>(string path)where T:UnityEngine.Object{var a=AssetDatabase.LoadAssetAtPath<T>(path);if(a==null)throw new IOException("Retained resource missing: "+path);return a;}
        static Material Surface(string id,string source,Color tint,float worldScale=.45f)
        {
            if(materials.TryGetValue(id,out var cached))return cached;
            var original=Required<Material>(source);var m=new Material(original){name=id,enableInstancing=true};
            m.SetColor("_BaseColor",tint);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.12f);
            if(m.HasProperty("_WorldScale"))m.SetFloat("_WorldScale",worldScale);
            AssetDatabase.CreateAsset(m,Art+"/Materials/"+id+".mat");materials[id]=m;reused.Add(source);return m;
        }
        public static void Build()
        {
            string output=Environment.GetEnvironmentVariable("EDRATH_DUNGEON_AUDIT_OUTPUT");if(string.IsNullOrEmpty(output))throw new IOException("Fresh output required");
            if(AssetDatabase.IsValidFolder(Res))throw new IOException("Preserve existing dressing; refinement needs a backed up revision");
            Folder(Art+"/Materials");Folder(Art+"/Meshes");Folder(Art+"/Prefabs");Folder(Res);
            var rows=new List<Row>();
            for(dungeon=1;dungeon<=4;dungeon++)
            {
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+Scenes[dungeon-1]+".unity",OpenSceneMode.Single);
                var roots=scene.GetRootGameObjects();var row=new Row{dungeon=dungeon,scene=scene.path,fogDensity=RenderSettings.fogDensity,ambient=RenderSettings.ambientLight,
                    originalLights=roots.SelectMany(g=>g.GetComponentsInChildren<Light>(true)).Select(l=>new LightRow{name=l.name,mode=l.lightmapBakeType.ToString(),kind=l.type.ToString(),intensity=l.intensity,range=l.range}).ToArray()};
                reused.Clear();
                stone=Surface("D"+dungeon+"_WeatheredStone","Assets/Game/Art/Phase9DungeonComposition_v001/Materials/C4_WornFloor.mat",new Color(.76f,.76f,.65f),.48f);
                earth=Surface("D"+dungeon+"_PlantingEarth","Assets/Game/Art/Phase9DungeonComposition_v001/Materials/C2_ForestLoam.mat",new Color(.42f,.40f,.28f),.7f);
                bark=Surface("D"+dungeon+"_OldWood","Assets/Game/Data/Phase7Canonical/SanctuaryRoot.mat",new Color(.23f,.22f,.145f));
                bronze=Surface("D"+dungeon+"_OxidizedMetal","Assets/Game/Data/Phase7Canonical/SanctuaryStone.mat",new Color(.24f,.21f,.12f));
                var g=new GameObject("D"+dungeon+"_ProductionDressing");content=g.AddComponent<DungeonPolishContent>();content.Dungeon=dungeon;
                dressing=new GameObject("Dressing").transform;dressing.SetParent(g.transform,false);physics=new GameObject("Collision").transform;physics.SetParent(g.transform,false);
                reserved.Clear();solids.Clear();reserved.Add(new Vector3(0,0,1));reserved.AddRange(roots.SelectMany(r=>r.GetComponentsInChildren<Edrath.Persistence.RestPoint>(true)).Select(r=>r.transform.position));
                reserved.AddRange(Edrath.Inventory.VeldrathQuestCatalogue.Load().nodes.Where(n=>n.scene=="d"+(dungeon-1)).Select(n=>new Vector3(n.x,0,n.z)));
                if(dungeon<4){var definition=VeldrathDungeonDefinition.Load(dungeon-1);reserved.AddRange(definition.MechanismPositions);reserved.Add(definition.MuralPosition);reserved.Add(definition.SecretPosition);}
                else reserved.AddRange(new[]{new Vector3(6,0,49),new Vector3(0,0,63),new Vector3(8.8f,0,76.5f)});
                var sourceMaterials=roots.SelectMany(r=>r.GetComponentsInChildren<Renderer>(true)).SelectMany(r=>r.sharedMaterials).Where(m=>m!=null&&m.name.EndsWith("WetStone",StringComparison.Ordinal)).Distinct().ToArray();
                var swaps=new List<DungeonPolishContent.SurfaceSwap>();
                foreach(var original in sourceMaterials)
                {
                    var m=new Material(original){name="D"+dungeon+"_MatteWetStone",enableInstancing=true};m.SetFloat("_Smoothness",.12f);m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    AssetDatabase.CreateAsset(m,Art+"/Materials/"+m.name+".mat");swaps.Add(new DungeonPolishContent.SurfaceSwap{Original=original,Replacement=m});reused.Add(AssetDatabase.GetAssetPath(original));
                }
                content.Surfaces=swaps.ToArray();content.ScaleFloors=dungeon==3?new[]{new DungeonPolishContent.ScaleFloor{Ancestor="Env_08_OpenSarcophagus",HorizontalSpan=2.7f},new DungeonPolishContent.ScaleFloor{Ancestor="Env_07_BurialNiches",HorizontalSpan=2.5f}}:Array.Empty<DungeonPolishContent.ScaleFloor>();
                content.TabletPrefab=Tablet();content.TotemPrefab=MechanismHousing();
                if(dungeon==1)Ruins();else if(dungeon==2)Grove();else if(dungeon==3)Nursery();else Sanctuary();
                content.AuthoredCutaway=dressing.GetComponentsInChildren<Renderer>(true);row.props=content.AuthoredProps;row.solids=content.SolidProps;row.newLights=g.GetComponentsInChildren<Light>().Length;row.reused=reused.Distinct().ToArray();
                PrefabUtility.SaveAsPrefabAsset(g,Res+"/D"+dungeon+".prefab");UnityEngine.Object.DestroyImmediate(g);rows.Add(row);
                // The inspected campaign scene is deliberately never saved.
            }
            File.WriteAllText(output+"/Authored.json",JsonUtility.ToJson(new Receipt{success=true,scenes=rows.ToArray()},true));
            Debug.Log("[DUNGEON-POLISH] Four production dressing prefabs authored; zero campaign scenes saved.");
        }
        static Mesh BoxMesh(string name,Vector3 size)
        {
            var s=new Shape();s.Box(Vector3.zero,size);return SaveMesh(name,s);
        }
        static Mesh SaveMesh(string id,Shape shape)
        {if(meshes.TryGetValue(id,out var cached))return cached;var m=shape.Mesh(id);AssetDatabase.CreateAsset(m,Art+"/Meshes/"+id+".asset");meshes[id]=m;return m;}
        static GameObject MeshPart(Transform parent,string name,Mesh mesh,Material mat,Vector3 at,Quaternion rotation)
        {var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=at;g.transform.localRotation=rotation;g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;}
        static GameObject Tablet()
        {
            var g=new GameObject("D"+dungeon+"_NarrativeTablet");var s=new Shape();
            s.RingPrism(new Vector3(0,.06f,0),.48f,.33f,.13f,6);s.Box(new Vector3(0,.17f,-.03f),new Vector3(.64f,.10f,.49f));
            MeshPart(g.transform,"ErodedSlate",SaveMesh("TabletSlate",s),stone,Vector3.zero,Quaternion.Euler(0,17,0));
            var marks=new Shape();for(int i=0;i<4;i++)marks.Box(new Vector3((i%2)*.09f-.04f,.224f,-.17f+i*.1f),new Vector3(.32f-(i%2)*.09f,.008f,.012f));
            MeshPart(g.transform,"CarvedTraces",SaveMesh("TabletTraces",marks),earth,Vector3.zero,Quaternion.Euler(0,17,0));
            var prefab=PrefabUtility.SaveAsPrefabAsset(g,Art+"/Prefabs/D"+dungeon+"_Tablet.prefab");UnityEngine.Object.DestroyImmediate(g);return prefab;
        }
        static GameObject MechanismHousing()
        {
            var g=new GameObject("D"+dungeon+"_MechanismHousing");var s=new Shape();
            s.RingPrism(new Vector3(0,.12f,.035f),.30f,.28f,.24f,8);s.RingPrism(new Vector3(0,.81f,.05f),.245f,.20f,1.14f,7);
            s.RingPrism(new Vector3(0,1.44f,.05f),.27f,.25f,.12f,8);
            MeshPart(g.transform,"WeatheredCarvedStem",SaveMesh("MechanismStem",s),dungeon==2?bark:stone,Vector3.zero,Quaternion.identity);
            if(dungeon==3)
            {
                var wheel=new Shape();for(int i=0;i<16;i++){float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;var p=new Vector3(Mathf.Cos(a)*.23f,.92f+Mathf.Sin(a)*.23f,-.235f);var q=new Vector3(Mathf.Cos(b)*.23f,.92f+Mathf.Sin(b)*.23f,-.235f);wheel.Beam(p,q,.024f);}
                for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;wheel.Beam(new Vector3(0,.92f,-.235f),new Vector3(Mathf.Cos(a)*.23f,.92f+Mathf.Sin(a)*.23f,-.235f),.02f);}
                MeshPart(g.transform,"VentilationWheel",SaveMesh("VentilationWheel",wheel),bronze,Vector3.zero,Quaternion.identity);
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(g,Art+"/Prefabs/D"+dungeon+"_Housing.prefab");UnityEngine.Object.DestroyImmediate(g);return prefab;
        }
        static GameObject Prop(string file,string label,Vector3 at,float span,float yaw=0,bool solid=true,bool byHeight=false)
        {
            var asset=Required<GameObject>(Kit+file+".prefab");reused.Add(Kit+file+".prefab");var g=new GameObject(label);g.transform.SetParent(dressing,false);g.transform.localPosition=at;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(asset);model.transform.SetParent(g.transform,false);
            var renderers=model.GetComponentsInChildren<MeshRenderer>();var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
            float scale=span/Mathf.Max(.01f,byHeight?b.size.y:Mathf.Max(b.size.x,b.size.z));model.transform.localScale*=scale;
            // Ground using the imported model, never a guessed pivot.
            b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);model.transform.localPosition+=Vector3.up*(at.y-b.min.y);
            if(solid&&!Solid(g.transform,renderers))return null;content.AuthoredProps++;return g;
        }
        static bool Solid(Transform source,MeshRenderer[] rs)
        {
            var g=new GameObject(source.name+"_Solid");g.transform.SetParent(physics,false);g.transform.localPosition=source.localPosition;g.transform.localRotation=source.localRotation;
            bool first=true;Bounds bounds=default;foreach(var r in rs){var f=r.GetComponent<MeshFilter>();if(f==null)continue;var b=f.sharedMesh.bounds;var m=g.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;for(int i=0;i<8;i++){var p=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}}
            var box=g.AddComponent<BoxCollider>();box.center=bounds.center;box.size=bounds.size;
            Vector3 original=source.localPosition;bool clear=false;
            foreach(float offset in new[]{0f,2,-2,4,-4})
            {
                source.localPosition=original+Vector3.forward*offset;g.transform.localPosition=source.localPosition;Physics.SyncTransforms();var b=box.bounds;
                bool blocked=reserved.Any(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(Mathf.Clamp(p.x,b.min.x,b.max.x),Mathf.Clamp(p.z,b.min.z,b.max.z)))<1.45f);
                if(!blocked&&!solids.Any(c=>c.bounds.Intersects(b))){clear=true;break;}
            }
            if(!clear){UnityEngine.Object.DestroyImmediate(g);UnityEngine.Object.DestroyImmediate(source.gameObject);return false;}
            var obstacle=g.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=box.center;obstacle.size=box.size;obstacle.carving=true;obstacle.carveOnlyStationary=true;obstacle.carvingTimeToStationary=0;content.SolidProps++;solids.Add(box);return true;
        }
        static void Lamp(string label,Vector3 p,Color color,float intensity,float range)
        {var g=new GameObject(label);g.transform.SetParent(dressing,false);g.transform.localPosition=p;var l=g.AddComponent<Light>();l.type=LightType.Point;l.lightmapBakeType=LightmapBakeType.Realtime;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;}
        static void Rubble(Vector3 p,int count=4)
        {
            var s=new Shape();for(int i=0;i<count;i++)s.RingPrism(new Vector3(Mathf.Sin(i*2.1f)*.7f,.10f,Mathf.Cos(i*1.7f)*.45f),.25f+i*.025f,.19f,.20f,5);
            MeshPart(dressing,"GroundedRuinFragments",SaveMesh("Rubble"+count,s),stone,p,Quaternion.Euler(0,p.z*11,0));content.AuthoredProps++;
        }
        static void Ruins()
        {
            foreach(var p in new[]{new Vector3(-11,0,21),new Vector3(11,0,39),new Vector3(-8,0,55),new Vector3(8,0,65),new Vector3(-11,0,89),new Vector3(11,0,99)})
            {Prop("16_RootColumn","RootboundBrokenPillar",p,2.3f,p.z*13,true,true);Rubble(p+Vector3.forward*1.6f);}
            foreach(var p in new[]{new Vector3(10,0,25),new Vector3(-10,0,39),new Vector3(8,0,58),new Vector3(-8,0,69),new Vector3(10,0,88),new Vector3(-10,0,99)})Rubble(p,6);
            foreach(float z in new[]{29f,60,94})Lamp("WarmRoomReadability",new Vector3(0,3.7f,z),new Color(.86f,.72f,.49f),1.0f,11);
        }
        static void Grove()
        {
            foreach(var p in new[]{new Vector3(-11,0,21),new Vector3(9,0,23),new Vector3(31,0,55),new Vector3(18,0,72),new Vector3(-10.5f,0,84),new Vector3(10.5f,0,102),new Vector3(7.8f,0,135),new Vector3(27,0,120)})
            {Prop("04_HollowLog","WeatheredFallenLog",p,2.3f,p.x*7,true);Rubble(p+Vector3.forward*1.5f,3);}
            foreach(var p in new[]{new Vector3(-10,0,40),new Vector3(32,0,72),new Vector3(-11,0,94),new Vector3(28,0,135)})Prop("17_BotanicalRelief","OvergrownMemorial",p,1.8f,110,true,true);
            Lamp("CanopyFilteredLight",new Vector3(24,4,62),new Color(.62f,.74f,.48f),.7f,10);
        }
        static void Seedbed(Vector3 p,float yaw)
        {
            var g=new GameObject("AbandonedNurseryBed");g.transform.SetParent(dressing,false);g.transform.localPosition=p;g.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var rim=new Shape();rim.Box(new Vector3(0,.3f,-.49f),new Vector3(2.3f,.6f,.13f));rim.Box(new Vector3(0,.3f,.49f),new Vector3(2.3f,.6f,.13f));rim.Box(new Vector3(-1.08f,.3f,0),new Vector3(.14f,.6f,.86f));rim.Box(new Vector3(1.08f,.3f,0),new Vector3(.14f,.6f,.86f));
            MeshPart(g.transform,"CrackedNurseryStone",SaveMesh("SeedbedRim",rim),stone,Vector3.zero,Quaternion.identity);
            MeshPart(g.transform,"OldSeedbedEarth",BoxMesh("SeedbedEarth",new Vector3(2,.16f,.84f)),earth,new Vector3(0,.43f,0),Quaternion.identity);
            var stems=new Shape();for(int i=0;i<7;i++)stems.Beam(new Vector3(-.8f+i*.26f,.5f,(i%2==0?-.16f:.16f)),new Vector3(-.85f+i*.26f,.75f+(i%3)*.12f,(i%2==0?-.1f:.24f)),.025f);
            MeshPart(g.transform,"WitheredSeedlingStems",SaveMesh("SeedbedStems",stems),bark,Vector3.zero,Quaternion.identity);
            if(Solid(g.transform,g.GetComponentsInChildren<MeshRenderer>()))content.AuthoredProps++;
        }
        static void Nursery()
        {
            foreach(float z in new[]{25f,38,53,68,82,95})Seedbed(new Vector3(z%2==0?-7.4f:7.4f,0,z),z%2==0?5:-8);
            foreach(var p in new[]{new Vector3(-7,0,27),new Vector3(7,0,65),new Vector3(-8,0,93),new Vector3(10,0,129)})Prop("07_BurialNiches","ViveroCryptRemains",p,2.3f,p.x>0?-90:90,true,true);
            foreach(float z in new[]{31f,60,88})Lamp("CryptAirflowReadability",new Vector3(0,4,z),new Color(.70f,.73f,.53f),.7f,9);
        }
        static void Sanctuary()
        {
            foreach(var p in new[]{new Vector3(-8.8f,0,15),new Vector3(8.8f,0,19),new Vector3(-9,0,34),new Vector3(9,0,42),new Vector3(-9,0,60),new Vector3(9,0,77)})
                Prop("17_BotanicalRelief","WeatheredRitualRelief",p,2.0f,p.x>0?-90:90,true,true);
            foreach(var p in new[]{new Vector3(-9,0,12),new Vector3(9,0,30),new Vector3(-9,0,56),new Vector3(8.5f,0,78)})Rubble(p,6);
            Lamp("MemoryChamberReadability",new Vector3(0,4,38),new Color(.82f,.74f,.52f),.75f,10);
            Lamp("GuardianCourtReadability",new Vector3(0,4,64),new Color(.83f,.72f,.47f),.8f,11);
        }
        sealed class Shape
        {
            readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> triangles=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=v.Count;var normal=Vector3.Cross(b-a,c-a).normalized;v.AddRange(new[]{a,b,c,d});n.AddRange(Enumerable.Repeat(normal,4));uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
            public void Box(Vector3 c,Vector3 size){var a=size*.5f;Quad(c+new Vector3(-a.x,-a.y,-a.z),c+new Vector3(-a.x,a.y,-a.z),c+new Vector3(a.x,a.y,-a.z),c+new Vector3(a.x,-a.y,-a.z));Quad(c+new Vector3(a.x,-a.y,a.z),c+new Vector3(a.x,a.y,a.z),c+new Vector3(-a.x,a.y,a.z),c+new Vector3(-a.x,-a.y,a.z));Quad(c+new Vector3(-a.x,-a.y,a.z),c+new Vector3(-a.x,a.y,a.z),c+new Vector3(-a.x,a.y,-a.z),c+new Vector3(-a.x,-a.y,-a.z));Quad(c+new Vector3(a.x,-a.y,-a.z),c+new Vector3(a.x,a.y,-a.z),c+new Vector3(a.x,a.y,a.z),c+new Vector3(a.x,-a.y,a.z));Quad(c+new Vector3(-a.x,a.y,-a.z),c+new Vector3(-a.x,a.y,a.z),c+new Vector3(a.x,a.y,a.z),c+new Vector3(a.x,a.y,-a.z));Quad(c+new Vector3(-a.x,-a.y,a.z),c+new Vector3(-a.x,-a.y,-a.z),c+new Vector3(a.x,-a.y,-a.z),c+new Vector3(a.x,-a.y,a.z));}
            public void RingPrism(Vector3 center,float rx,float rz,float height,int sides){for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides,b=(i+1)*2*Mathf.PI/sides;var p=new Vector3(Mathf.Cos(a)*rx,0,Mathf.Sin(a)*rz);var q=new Vector3(Mathf.Cos(b)*rx,0,Mathf.Sin(b)*rz);Quad(center+p-Vector3.up*height*.5f,center+p+Vector3.up*height*.5f,center+q+Vector3.up*height*.5f,center+q-Vector3.up*height*.5f);Quad(center+Vector3.up*height*.5f,center+q+Vector3.up*height*.5f,center+p+Vector3.up*height*.5f,center+Vector3.up*height*.5f);}}
            public void Beam(Vector3 a,Vector3 b,float radius){var side=Vector3.Cross((b-a).normalized,Vector3.forward).normalized*radius;if(side.sqrMagnitude<.00001f)side=Vector3.right*radius;var depth=Vector3.Cross((b-a).normalized,side).normalized*radius;Quad(a-side-depth,b-side-depth,b+side-depth,a+side-depth);Quad(a+side+depth,b+side+depth,b-side+depth,a-side+depth);Quad(a-side+depth,b-side+depth,b-side-depth,a-side-depth);Quad(a+side-depth,b+side-depth,b+side+depth,a+side+depth);}
            public Mesh Mesh(string name){var m=new Mesh{name=name};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetColors(Enumerable.Repeat(Color.white,v.Count).ToList());m.SetTriangles(triangles,0);m.RecalculateBounds();return m;}
        }
    }
}
