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
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class DungeonInteriorPolishAuthor
    {
        const string Rooms="Assets/Game/Art/Phase9FirstLamentRooms_v001/";
        const string Concept="Assets/Game/Art/Phase9FirstLamentConceptTarget_v001/";
        [Serializable]sealed class ApplyReceipt{public bool success;public string utc,error;public DressedScene[] scenes;}
        [Serializable]sealed class DressedScene{public string path;public int authoredTriangles,reusedTriangles,props,hiddenLegacy,collidersBefore,collidersAfter;public string invariantsBefore,invariantsAfter;}
        static T[] All<T>(Scene s)where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
        static string Invariants(Scene scene)
        {
            var rows=All<Collider>(scene).Select(c=>GlobalObjectId.GetGlobalObjectIdSlow(c)+"|"+EditorJsonUtility.ToJson(c)+"|"+EditorJsonUtility.ToJson(c.transform)).ToList();
            rows.AddRange(All<NavMeshSurface>(scene).Select(n=>EditorJsonUtility.ToJson(n)));
            rows.AddRange(All<Edrath.Persistence.RestPoint>(scene).Select(n=>EditorJsonUtility.ToJson(n)+EditorJsonUtility.ToJson(n.transform)));
            rows.AddRange(All<Camera>(scene).Select(n=>EditorJsonUtility.ToJson(n)));
            rows.AddRange(All<MonoBehaviour>(scene).Where(n=>n!=null&&n.GetComponentInParent<DungeonInteriorPresentation>()==null).Select(n=>n.GetType().FullName+"|"+EditorJsonUtility.ToJson(n)));
            rows.Sort(StringComparer.Ordinal);using(var hash=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n",rows)))).Replace("-","").ToLowerInvariant();
        }
        public static string ApplyInEditor(string id)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new IOException("Stop Play before presentation authoring");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new IOException("Preserve unsaved scenes");
            if(Directory.Exists(Art)||File.Exists(Doc+"/Applied.json"))throw new IOException("Presentation already authored; inspect rather than duplicate");
            Directory.CreateDirectory(Doc+"/Backup/Scenes");
            foreach(var path in Scenes.Skip(1))foreach(string file in new[]{path,path+".meta"}){string backup=Doc+"/Backup/Scenes/"+Path.GetFileName(file);if(!File.Exists(backup))File.Copy(file,backup,false);else if(!File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(backup)))throw new IOException("Original scene differs from recovery copy: "+file);}
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();var receipt=new ApplyReceipt{utc=DateTime.UtcNow.ToString("O")};
            try{AssetDatabase.StartAssetEditing();try{receipt.scenes=Enumerable.Range(1,3).Select(ApplyScene).ToArray();}finally{AssetDatabase.StopAssetEditing();}AssetDatabase.SaveAssets();receipt.success=true;}
            catch(Exception e){receipt.error=e.ToString();File.WriteAllText(Doc+"/ApplyFailure.json",JsonUtility.ToJson(receipt,true));throw;}
            File.WriteAllText(Doc+"/Applied.json",JsonUtility.ToJson(receipt,true));return "D2/D3/D4 presentation authored; D1 and exterior untouched. "+Doc+"/Applied.json";
        }
        static DressedScene ApplyScene(int index)
        {
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene(Scenes[index],OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            var receipt=new DressedScene{path=Scenes[index],collidersBefore=All<Collider>(scene).Length};receipt.invariantsBefore=Invariants(scene);
            try
            {
                var root=new GameObject("DungeonInteriorPresentation_v001");SceneManager.MoveGameObjectToScene(root,scene);var marker=root.AddComponent<DungeonInteriorPresentation>();marker.Dungeon=index+1;
                var visual=new GameObject("Presentation");visual.transform.SetParent(root.transform,false);marker.VisualRoot=visual;
                var stone=Clone("D"+(index+1)+"_WeatheredStone",Concept+"WeatheredAshlar.mat",index==1?new Color(.40f,.43f,.33f):index==2?new Color(.42f,.43f,.39f):new Color(.58f,.56f,.44f));
                var floor=Clone("D"+(index+1)+"_WornPaving",Rooms+"Floor_A.mat",index==1?new Color(.33f,.39f,.28f):index==2?new Color(.38f,.40f,.34f):new Color(.47f,.47f,.36f),index==2?.25f:.13f);
                var earth=Clone("D"+(index+1)+"_DampEarth",Rooms+"DampEarth.mat",new Color(.22f,.25f,.17f));
                var bark=Clone("D"+(index+1)+"_RidgedRoots",Concept+"RidgedRootBark.mat",new Color(.32f,.28f,.20f));
                var recess=Clone("D"+(index+1)+"_DarkRecess",Concept+"RecessedMortar.mat",new Color(.15f,.17f,.14f));
                var bronze=Clone("D"+(index+1)+"_AgedTrim","Assets/Game/Art/Phase9FirstLamentEntrance_v002/AgedBrazierIron.mat",new Color(.31f,.28f,.19f));
                var warm=Glow("D"+(index+1)+"_LampEmbers",new Color(.72f,.34f,.10f));
                var moss=Clone("D"+(index+1)+"_FernFoliage",Rooms+"Moss.mat",new Color(.21f,.31f,.15f));if(moss.HasProperty("_Cull"))moss.SetFloat("_Cull",0);
                var kit=new Kit();string Zone(float z)=>"Zone"+Mathf.FloorToInt(z/(index==3?26:28));
                Geo Mesh(string name,float z,Material m)=>kit.Get(Zone(z)+"_"+name,m);
                var oldFloors=All<Renderer>(scene).Where(r=>r.name==(index==3?"Flagstone":"GroveGround")).ToArray();
                var oldWalls=All<Renderer>(scene).Where(r=>r.name==(index==3?"RootboundWall":"GroveBoundary")).ToArray();
                var disabled=new List<Renderer>();
                if(index==3)foreach(var t in All<Transform>(scene).Where(t=>t.name=="RootVault"||t.name=="AncientSapPillar"||t.name=="AncientWallRoots"))foreach(var r in t.GetComponentsInChildren<Renderer>(true)){r.enabled=false;disabled.Add(r);}
                foreach(var r in oldWalls){r.enabled=false;disabled.Add(r);}
                foreach(var r in oldFloors)
                {
                    if(index==1&&r.GetComponent<GroveHiddenPath>()!=null){r.sharedMaterial=floor;continue;}
                    r.enabled=false;disabled.Add(r);
                    float tile=index==3?2:4,step=tile/3;var p=r.transform.position;
                    if(index==1)
                    {
                        Mesh("ContinuousForestSoil",p.z,earth).Quad(new Vector3(p.x-2,.006f,p.z-2),new Vector3(p.x-2,.006f,p.z+2),new Vector3(p.x+2,.006f,p.z+2),new Vector3(p.x+2,.006f,p.z-2));
                        if(Hash(p.x,p.z)<.20f)Mesh("ForgottenFlagstoneFragments",p.z,floor).Box(new Vector3(p.x+.5f,-.015f,p.z-.4f),new Vector3(1.4f,.08f,.85f),Hash(p.z,p.x)*35,.06f);
                        continue;
                    }
                    for(int a=0;a<3;a++)for(int b=0;b<3;b++)
                    {float x=p.x-tile*.5f+step*(a+.5f),z=p.z-tile*.5f+step*(b+.5f),h=Hash(x,z);bool bare=index==1&&h>.18f;Mesh(bare?"ForestEarth":"Paving",z,bare?earth:floor).Paver(x,z,step,(h-.5f)*2.2f);}
                }
                var cells=index==1?WhisperGroveLayout.Cells():index==2?BlackPollenLayout.Cells():new HashSet<Vector2Int>();
                var edges=new List<(Vector3 p,Vector3 n)>();
                if(index<3)
                {
                    foreach(var cell in cells.OrderBy(c=>c.y).ThenBy(c=>c.x))
                    foreach(var side in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
                    if(!cells.Contains(cell+side))edges.Add((new Vector3(cell.x*4+side.x*2,0,cell.y*4+side.y*2),new Vector3(side.x,0,side.y)));
                }
                else
                {for(int z=-2;z<80;z+=4){edges.Add((new Vector3(-11.8f,0,z),Vector3.left));edges.Add((new Vector3(11.8f,0,z),Vector3.right));}for(int x=-10;x<=10;x+=4){edges.Add((new Vector3(x,0,-3),Vector3.back));edges.Add((new Vector3(x,0,81),Vector3.forward));}}
                if(edges.Count>180)throw new InvalidOperationException("Boundary inventory exceeded its authored layout budget");
                int edgeNumber=0;
                foreach(var e in edges)
                {
                    float h=Hash(e.p.x,e.p.z);var tangent=new Vector3(-e.n.z,0,e.n.x);
                    if(index==1)
                    {
                        var g=Mesh("RootEmbankments",e.p.z,bark);
                        g.Mound(e.p+e.n*.75f+Vector3.down*.05f,new Vector3(e.n.x==0?2.6f:1.6f,1.1f+h*.9f,e.n.z==0?2.6f:1.6f),edgeNumber);
                        var start=e.p+e.n*.4f;
                        g.Tube(new[]{start-tangent*1.8f+Vector3.up*.1f,start+e.n*.25f+Vector3.up*(1.5f+h),start+e.n*.7f+Vector3.up*(4+h*1.8f),start+e.n*2+tangent*2+Vector3.up*(7+h*2)},.5f+h*.3f,9);
                        g.Tube(new[]{start+e.n*1.2f+Vector3.up*1.4f,start-tangent*1.1f+e.n*.25f+Vector3.up*.25f,start-tangent*2+Vector3.up*.05f},.23f);
                        if(edgeNumber%9==0)PlaceOutside(visual.transform,edgeNumber%18==0?5:4,edgeNumber%18==0?"TreeBroad":"TreeSlender",e.p,e.n,7.5f+h*2,h*360);
                        if(edgeNumber%4==0)SpriteTree(visual.transform,e.p+e.n*(3+h*2),5+h*3,h*360);
                        if(!WhisperGroveLayout.Cells().Any(c=>WhisperGroveLayout.HiddenCrossing(c)>=0&&Vector3.Distance(new Vector3(c.x*4,0,c.y*4),e.p)<5))
                        for(int leaf=0;leaf<3;leaf++)Mesh("ForestFerns",e.p.z,moss).Fern(e.p-e.n*(.3f+h*.5f)+tangent*(leaf-1)*1.15f,.45f+h*.4f,h*360+leaf*35);
                    }
                    else
                    {
                        float yaw=e.n.x==0?0:90;var g=Mesh("Masonry",e.p.z,stone);var mortar=Mesh("Recesses",e.p.z,recess);
                        mortar.Box(e.p+e.n*.22f+Vector3.up*3.4f,new Vector3(e.n.x==0?4.25f:.55f,6.8f,e.n.z==0?4.25f:.55f));
                        for(int row=0;row<7;row++)for(int col=0;col<3;col++)
                        {float offset=(col-1)*1.34f+(row%2==0?.12f:-.12f);g.Box(e.p+tangent*offset+Vector3.up*(.48f+row*.96f),new Vector3(1.28f,.91f,.5f),yaw,.055f);}
                        if(index==2&&edgeNumber%7==0)
                        {
                            var niche=Mesh("CryptNiches",e.p.z,bronze);var p=e.p-e.n*.35f+Vector3.up*1.35f;
                            mortar.Box(p,new Vector3(e.n.x==0?1.35f:.08f,1.6f,e.n.z==0?1.35f:.08f));
                            var arch=Enumerable.Range(0,17).Select(i=>p+tangent*(Mathf.Cos(i*Mathf.PI/16)*.8f)+Vector3.up*(.55f+Mathf.Sin(i*Mathf.PI/16)*.75f)).ToArray();niche.Tube(arch,.10f,8,false);
                            g.Box(p+Vector3.down*.85f,new Vector3(e.n.x==0?1.7f:.6f,.18f,e.n.z==0?1.7f:.6f));
                        }
                    }
                    edgeNumber++;
                }
                if(index>=2)
                {
                    if(index==2)foreach(var row in cells.GroupBy(c=>c.y))
                    {
                        float min=row.Min(c=>c.x)*4-2,max=row.Max(c=>c.x)*4+2,mid=(min+max)*.5f,r=(max-min)*.5f;
                        var roof=Mesh("Vault",row.Key*4,stone);float Y(float x)=>6.8f+2.4f*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((x-mid)/r,2)));
                        for(float x=min;x<max-.1f;x+=1)roof.Quad(new Vector3(x,Y(x),row.Key*4-2),new Vector3(x+1,Y(x+1),row.Key*4-2),new Vector3(x+1,Y(x+1),row.Key*4+2),new Vector3(x,Y(x),row.Key*4+2));
                        if(row.Key%2==0)Mesh("VaultRibs",row.Key*4,bronze).Arch(new Vector3(mid,0,row.Key*4),r,6.7f,2.4f,.16f);
                        if(row.Key==11||row.Key==19||row.Key==27)Mesh("PassageVoussoirs",row.Key*4,stone).StoneArch(new Vector3(mid,0,row.Key*4),r-.2f,3.7f,3,.6f);
                        if(row.Key==cells.Max(c=>c.y)||row.Key==cells.Min(c=>c.y))
                        for(float x=min;x<max-.1f;x+=1){float z=row.Key*4+(row.Key==cells.Max(c=>c.y)?2:-2);var a=new Vector3(x,6.7f,z);var b=new Vector3(x,Y(x),z);var c=new Vector3(x+1,Y(x+1),z);var d=new Vector3(x+1,6.7f,z);roof.Quad(a,b,c,d);roof.Quad(d,c,b,a);}
                    }
                    else
                    {
                        for(float z=-3;z<81;z+=3)for(float x=-12;x<12;x+=1)
                        {float Y(float p)=>6.8f+3.8f*Mathf.Sqrt(Mathf.Max(0,1-p*p/144));Mesh("SacredVault",z,stone).Quad(new Vector3(x,Y(x),z),new Vector3(x+1,Y(x+1),z),new Vector3(x+1,Y(x+1),z+3),new Vector3(x,Y(x),z+3));}
                        foreach(float z in new[]{5f,20,31,45,56,71,79})
                        {
                            Mesh("CeremonialRibs",z,bronze).Arch(new Vector3(0,0,z),11.65f,6.7f,3.8f,.24f);
                            for(int side=-1;side<=1;side+=2){var p=new Vector3(side*10.5f,0,z);Mesh("ColumnBases",z,stone).Box(p+Vector3.up*.2f,new Vector3(1.5f,.4f,1.5f));Prop(visual.transform,13,"Column",p+Vector3.up*.35f,6.5f,side*90);}
                        }
                        foreach(float z in new[]{16f,35,63}){Mesh("CeremonialInlays",z,bronze).Disc(new Vector3(0,.012f,z),4.9f,4.73f);Mesh("CeremonialInlays",z,bronze).Disc(new Vector3(0,.013f,z),3.65f,3.59f);}
                        foreach(float z in new[]{-3f,81f})for(float x=-12;x<12;x+=1)
                        {float Y(float p)=>6.8f+3.8f*Mathf.Sqrt(Mathf.Max(0,1-p*p/144));var g=Mesh("VaultEndClosure",z,stone);var a=new Vector3(x,6.7f,z);var b=new Vector3(x,Y(x),z);var c=new Vector3(x+1,Y(x+1),z);var d=new Vector3(x+1,6.7f,z);g.Quad(a,b,c,d);g.Quad(d,c,b,a);}
                        foreach(float z in new[]{24f,48f})Mesh("CeremonialDoorways",z,stone).StoneArch(new Vector3(0,0,z),10.7f,3.4f,5.7f,.65f);
                    }
                }
                DressLandmarks(index,visual.transform,kit,stone,bark,bronze,warm);
                marker.HiddenLegacy=disabled.ToArray();marker.AuthoredTriangles=kit.Save("D"+(index+1),visual.transform);
                marker.Gates=GatePresentation(index,visual.transform,bark);
                marker.AuthoredTriangles+=marker.Gates.Sum(g=>Triangles(g.Mesh));
                marker.ReusedProps=visual.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Reused_"));
                marker.LocalLights=visual.GetComponentsInChildren<Light>();
                marker.SourceTriangles=visual.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh!=null).Sum(m=>Triangles(m.sharedMesh));
                marker.SourceTriangles+=marker.Gates.Sum(g=>Triangles(g.Mesh));
                if(marker.SourceTriangles>1200000)throw new InvalidOperationException("Dungeon presentation exceeded its geometry budget");
                receipt.authoredTriangles=marker.AuthoredTriangles;receipt.reusedTriangles=marker.SourceTriangles-marker.AuthoredTriangles;receipt.props=marker.ReusedProps;receipt.hiddenLegacy=disabled.Count;
                ConfigureLighting(scene,index);receipt.collidersAfter=All<Collider>(scene).Length;receipt.invariantsAfter=Invariants(scene);
                if(receipt.invariantsBefore!=receipt.invariantsAfter)throw new InvalidOperationException("Physics/navigation/rest invariants changed");
                if(root.GetComponentsInChildren<Collider>(true).Length!=0)throw new InvalidOperationException("Presentation cannot own physics");
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");return receipt;
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        }
        static void PlaceOutside(Transform parent,int number,string kind,Vector3 p,Vector3 normal,float height,float yaw)
        {var go=Prop(parent,number,kind,p+normal*3,height,yaw);var b=VisualBounds(go);float extent=Mathf.Abs(normal.x)*b.extents.x+Mathf.Abs(normal.z)*b.extents.z,clear=Vector3.Dot(b.center-p,normal)-extent;if(clear<.2f)go.transform.position+=normal*(.2f-clear);}
        static void SpriteTree(Transform parent,Vector3 point,float height,float yaw)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase7Vegetation_v001/Prefabs/TwistedTree.prefab");
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);go.name="Reused_ForestSilhouette";go.transform.SetParent(parent,false);go.transform.position=point;go.transform.localRotation=Quaternion.Euler(0,yaw,0);var b=VisualBounds(go);go.transform.localScale*=height/Mathf.Max(.01f,b.size.y);b=VisualBounds(go);go.transform.position+=Vector3.up*(point.y-b.min.y);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        }
        static void DressLandmarks(int index,Transform parent,Kit kit,Material stone,Material bark,Material metal,Material warm)
        {
            var amber=new Color(.95f,.63f,.31f);var cool=new Color(.39f,.58f,.48f);
            if(index==1)
            {
                var distant=Clone("D2_DistantForest","Assets/Game/Art/Phase9FirstLamentEntrance_v002/DistantMutedForest.mat",new Color(.14f,.19f,.15f));
                distant.SetColor("_EmissionColor",new Color(.12f,.16f,.13f));var backdrop=kit.Get("ForestBackdrop",distant);
                backdrop.Quad(new Vector3(-45,-3,160),new Vector3(-45,40,160),new Vector3(65,40,160),new Vector3(65,-3,160),true);
                backdrop.Quad(new Vector3(65,-3,-22),new Vector3(65,40,-22),new Vector3(-45,40,-22),new Vector3(-45,-3,-22),true);
                backdrop.Quad(new Vector3(-45,-3,-22),new Vector3(-45,40,-22),new Vector3(-45,40,160),new Vector3(-45,-3,160),true);
                backdrop.Quad(new Vector3(65,-3,160),new Vector3(65,40,160),new Vector3(65,40,-22),new Vector3(65,-3,-22),true);
                backdrop.Quad(new Vector3(-45,40,-22),new Vector3(65,40,-22),new Vector3(65,40,160),new Vector3(-45,40,160),true);
                foreach(var p in new[]{new Vector3(-10,0,9),new Vector3(11,0,29),new Vector3(33,0,60),new Vector3(-12,0,95),new Vector3(30,0,128)})
                {Prop(parent,21,"MossRock",p,1.3f,p.z*7);Prop(parent,24,"StumpCluster",p+Vector3.forward*3,1.7f,p.z*3);Lamp(parent,"FilteredForestLight",p+Vector3.up*4,cool,6,16);}
                foreach(var p in new[]{new Vector3(-10,0,21),new Vector3(34,0,63),new Vector3(-13,0,92),new Vector3(29,0,122)})Prop(parent,25,"VioletGrowth",p,1.15f,p.z);
                foreach(float z in new[]{14f,51,83,116})
                {
                    var row=WhisperGroveLayout.Cells().Where(c=>c.y==Mathf.RoundToInt(z/4)).ToArray();float left=row.Min(c=>c.x)*4-2.4f,right=row.Max(c=>c.x)*4+2.4f,center=(left+right)*.5f;
                    var g=kit.Get("CanopyRoot"+z,bark);g.Arch(new Vector3(center,0,z),(right-left)*.5f,4.8f,2.5f,.30f);
                    foreach(float x in new[]{left,right})g.Tube(new[]{new Vector3(x,0,z-1.5f),new Vector3(x,1.8f,z-.4f),new Vector3(x,4.8f,z)},.52f,9,false);
                }
                Lamp(parent,"EntryAmber",new Vector3(-6,3,7),amber,4,12);
                foreach(var p in new[]{new Vector3(0,8,30),new Vector3(24,8,60),new Vector3(0,8,96),new Vector3(16,8,128)})Lamp(parent,"CanopySoftLight",p,new Color(.67f,.74f,.49f),10,22);
            }
            else if(index==2)
            {
                foreach(float z in new[]{8f,30,60,88,123})
                {
                    for(int side=-1;side<=1;side+=2){var p=new Vector3(side*(z>110?12:8.6f),0,z);Prop(parent,27,"StoneRubble",p+Vector3.forward*3,.65f,z*9);Prop(parent,32,"BonePile",p,.42f,side*90);Lamp(parent,"CryptAmber",p+Vector3.up*2.8f,amber,6,13);}
                }
                foreach(var p in new[]{new Vector3(-17,0,26),new Vector3(17,0,65),new Vector3(-17,0,93),new Vector3(11,0,129)})Prop(parent,25,"VioletGrowth",p,.85f,p.z);
                foreach(float z in new[]{12f,35,66,93,130})for(int side=-1;side<=1;side+=2)MushroomSprite(parent,new Vector3(side*8.8f,0,z));
                foreach(float z in new[]{41f,74,103})Lamp(parent,"CryptPassageLight",new Vector3(0,4,z),amber,5,13);
                foreach(var p in BlackPollenLayout.Valves)
                {
                    float side=Mathf.Sign(p.x);var g=kit.Get("VentGrilles",metal);var center=new Vector3(side*17.7f,2.8f,p.z);
                    for(int j=0;j<7;j++)g.Box(center+Vector3.up*((j-3)*.14f),new Vector3(.10f,.045f,1.5f));
                    Lamp(parent,"VentCoolFill",p+Vector3.up*3.5f,cool,4,9);
                }
            }
            else
            {
                foreach(float z in new[]{9f,29,53,72})for(int side=-1;side<=1;side+=2)
                {var p=new Vector3(side*9.8f,0,z);Prop(parent,28,"Brazier",p,1.1f,side*90);Lamp(parent,"CeremonialBrazier",p+Vector3.up*2.6f,amber,5.5f,14);}
                foreach(float z in new[]{12f,38,65})for(int side=-1;side<=1;side+=2)
                {
                    var g=kit.Get("RootButtresses",bark);g.Tube(new[]{new Vector3(side*11,0,z-3),new Vector3(side*11.1f,2,z),new Vector3(side*10.8f,5.5f,z+2),new Vector3(side*8,8.7f,z+4),new Vector3(side*3,10,z+5)},.58f,10);
                }
                Prop(parent,20,"AltarRuins",new Vector3(6,0,76),2.4f,180);Prop(parent,16,"Runestone",new Vector3(-7,0,76),2.5f,15);
                Lamp(parent,"AltarSoftFill",new Vector3(0,5,68),cool,6,18);
                foreach(float z in new[]{23f,47})Lamp(parent,"VaultThresholdLight",new Vector3(0,5,z),amber,6,16);
            }
        }
        static void ConfigureLighting(Scene scene,int index)
        {
            foreach(var l in All<Light>(scene))
            {if(l.name=="Directional Light")l.intensity=index==1?.48f:.32f;else if(l.name=="VeldrathSoftFill")l.intensity=index==1?.25f:.28f;}
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=index==1?new Color(.28f,.32f,.26f):index==2?new Color(.24f,.26f,.23f):new Color(.27f,.28f,.24f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogDensity=index==1?.018f:index==2?.015f:.012f;
            RenderSettings.fogColor=index==1?new Color(.11f,.16f,.13f):index==2?new Color(.075f,.10f,.085f):new Color(.11f,.12f,.10f);
        }
        static void MushroomSprite(Transform parent,Vector3 point)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Phase7Vegetation_v001/Prefabs/Mushrooms.prefab");var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent.gameObject.scene);
            go.name="Reused_CryptMushrooms";go.transform.SetParent(parent,false);go.transform.position=point;var b=VisualBounds(go);go.transform.localScale*=.55f/Mathf.Max(.01f,b.size.y);b=VisualBounds(go);go.transform.position+=Vector3.up*(point.y-b.min.y);foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        }
        static DungeonInteriorPresentation.GateArt[] GatePresentation(int index,Transform parent,Material material)
        {
            string[] names=index==1?new[]{"WhisperCrossingGate0","WhisperCrossingGate1","WhisperCrossingGate2"}:index==2?new[]{"PollenVentilationGate"}:new[]{"RootGate0","RootGate1"};
            var result=new List<DungeonInteriorPresentation.GateArt>();
            for(int gate=0;gate<names.Length;gate++)
            {
                float width=index==1?WhisperGroveLayout.GateWidths[gate]:index==2?VeldrathDungeonDefinition.Load(2).GateWidth:22;var g=new Geo();
                for(float x=-width*.5f+.3f;x<width*.5f;x+=1.35f)
                {float h=Hash(x,gate);g.Tube(new[]{new Vector3(x,0,.25f),new Vector3(x+.25f,1.3f,-.1f),new Vector3(x-.35f,2.7f,.15f),new Vector3(x+.25f,3.6f+h*.5f,.3f)},.20f+h*.08f,8);}
                foreach(float y in new[]{.7f,1.9f})g.Tube(new[]{new Vector3(-width*.5f,y,0),new Vector3(-width*.25f,y+.35f,-.1f),new Vector3(width*.1f,y-.3f,.15f),new Vector3(width*.5f,y+.25f,0)},.12f,8,false);
                string name="D"+(index+1)+"_CurvedGate"+gate;g.Save(name,parent,material);var temp=parent.Find(name);var mesh=temp.GetComponent<MeshFilter>().sharedMesh;Object.DestroyImmediate(temp.gameObject);
                result.Add(new DungeonInteriorPresentation.GateArt{RootName=names[gate],Mesh=mesh,Material=material});
            }
            return result.ToArray();
        }
    }
}
