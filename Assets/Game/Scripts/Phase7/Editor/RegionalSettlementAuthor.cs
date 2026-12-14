using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Phase6;
using Edrath.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class RegionalSettlementAuthor
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/Settlements_v001";
        const string Evidence="Docs/Phase9/Evidence/FreeImplementation_20261121_01";
        static VeldrathGround ground;static VeldrathRegionalRoadNetwork roads;static Material stone,wood,plaster,roof,iron,glass;
        static int meshIndex;
        static Material Mat(string name,Color color)
        {
            // Original, tiled colour variation. No external source texture or package material is edited.
            var texture=new Texture2D(32,32,TextureFormat.RGB24,true){name=name+"Grain",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};
            var random=new System.Random(name.Aggregate(17,(s,c)=>unchecked(s*31+c)));
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                bool seam=name.Contains("Stone")?(y%8==0||(x+(y/8%2)*8)%16==0):name.Contains("Timber")?x%8==0:y%8==0;
                float v=seam?.66f:.88f+(float)random.NextDouble()*.2f;texture.SetPixel(x,y,color*v);
            }
            texture.Apply();AssetDatabase.CreateAsset(texture,Folder+"/"+name+"Grain.asset");
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};mat.SetTexture("_BaseMap",texture);mat.SetFloat("_Smoothness",.08f);AssetDatabase.CreateAsset(mat,Folder+"/"+name+".mat");return mat;
        }
        static GameObject Box(Transform root,string name,Vector3 p,Vector3 scale,Material mat,bool collision=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);go.transform.localPosition=p;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(collision)go.layer=LayerMask.NameToLayer("Ground");else Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        static void Beam(Transform root,Vector3 a,Vector3 b,float width,Material mat)
        {var go=Box(root,"Joinery",(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b),width),mat);go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        static void Combine(Transform root)
        {
            foreach(var group in root.GetComponentsInChildren<MeshFilter>().GroupBy(m=>m.GetComponent<MeshRenderer>().sharedMaterial).ToArray())
            {
                var parts=group.ToArray();var mesh=new Mesh{name=root.name+"_"+meshIndex++};mesh.CombineMeshes(parts.Select(m=>new CombineInstance{mesh=m.sharedMesh,transform=root.worldToLocalMatrix*m.transform.localToWorldMatrix}).ToArray(),true,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/"+mesh.name+".asset");
                foreach(var part in parts){Object.DestroyImmediate(part.GetComponent<MeshRenderer>());Object.DestroyImmediate(part);}
                var combined=new GameObject("Surface_"+group.Key.name);combined.transform.SetParent(root,false);combined.AddComponent<MeshFilter>().sharedMesh=mesh;combined.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
            }
        }
        static void House(Transform parent,VeldrathSettlementContent.Building spec)
        {
            var root=new GameObject(spec.Id);root.transform.SetParent(parent);root.transform.position=spec.Position;root.transform.rotation=Quaternion.Euler(0,spec.Yaw,0);
            float w=spec.Size.x,d=spec.Size.y,h=3.1f,baseDepth=1.7f;
            Box(root.transform,"StoneFoundation",new Vector3(0,-baseDepth*.5f,0),new Vector3(w+.3f,baseDepth,d+.3f),stone,true);
            // Separate front piers leave a visible doorway; the house is an exterior shell, not a new interior/dungeon.
            Box(root.transform,"BackWall",new Vector3(0,h/2,d/2),new Vector3(w,h,.3f),plaster,true);
            foreach(float side in new[]{-1f,1f})
            {
                Box(root.transform,"GableWall",new Vector3(side*w/2,h/2,0),new Vector3(.3f,h,d),plaster,true);
                Box(root.transform,"FrontPier",new Vector3(side*(w/4+.55f),h/2,-d/2),new Vector3(w/2-1.1f,h,.3f),plaster,true);
                Box(root.transform,"CornerPost",new Vector3(side*(w/2-.08f),h/2,-d/2-.18f),new Vector3(.22f,h+.2f,.22f),wood);
                Box(root.transform,"Shutter",new Vector3(side*w*.32f,1.65f,-d/2-.18f),new Vector3(.9f,1,.16f),wood);
                Box(root.transform,"DarkWindow",new Vector3(side*w*.32f,1.65f,-d/2-.28f),new Vector3(.62f,.75f,.05f),glass);
                Box(root.transform,"Mullion",new Vector3(side*w*.32f,1.65f,-d/2-.32f),new Vector3(.07f,.78f,.06f),wood);
                Beam(root.transform,new Vector3(side*(w/2-.1f),.3f,-d/2-.19f),new Vector3(side*1.25f,2.8f,-d/2-.19f),.12f,wood);
            }
            Box(root.transform,"Lintel",new Vector3(0,2.75f,-d/2),new Vector3(2.2f,.7f,.32f),wood,true);
            Box(root.transform,"ClosedDoor",new Vector3(0,1.2f,-d/2+.1f),new Vector3(1.8f,2.4f,.2f),wood,true);
            Box(root.transform,"DoorStrap",new Vector3(0,.85f,-d/2-.03f),new Vector3(1.65f,.09f,.06f),iron);
            Box(root.transform,"RoofTie",new Vector3(0,h,-d/2-.2f),new Vector3(w+.7f,.22f,.24f),wood);
            // Sloping slabs and ridge, deliberate low polygon silhouette; roof colliders are excluded from ground navigation.
            float rise=1.65f,half=w/2+.65f,angle=Mathf.Atan2(rise,half)*Mathf.Rad2Deg;
            foreach(float side in new[]{-1f,1f}){var slab=Box(root.transform,"WeatheredRoof",new Vector3(side*half/2,h+rise/2,0),new Vector3(Mathf.Sqrt(half*half+rise*rise),.22f,d+1.3f),roof);slab.transform.localRotation=Quaternion.Euler(0,0,-side*angle);}
            Box(root.transform,"Ridge",new Vector3(0,h+rise+.08f,0),new Vector3(.24f,.25f,d+1.5f),wood);
            Box(root.transform,"Chimney",new Vector3(w*.28f,h+1.2f,d*.2f),new Vector3(.6f,2.2f,.6f),stone);
            // Three physical approach steps follow the real foundation. Placement reserves a clear front courtyard.
            for(int i=0;i<3;i++)Box(root.transform,"ThresholdStep",new Vector3(0,-.12f-i*.14f,-d/2-.35f-i*.35f),new Vector3(2.15f,.28f+i*.28f,.4f),stone,true);
            Combine(root.transform);
        }
        static float RoadDistance(Vector2 p)
        {
            float best=float.PositiveInfinity;foreach(var route in roads.Routes)for(int i=1;i<route.Points.Length;i++){var a=new Vector2(route.Points[i-1].x,route.Points[i-1].z);var b=new Vector2(route.Points[i].x,route.Points[i].z);var v=b-a;best=Mathf.Min(best,Vector2.Distance(p,a+v*Mathf.Clamp01(Vector2.Dot(p-a,v)/v.sqrMagnitude)));}return best;
        }
        public static void Build()
        {
            try
            {
                if(AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Settlement version already exists.");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
                var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);ground=Object.FindAnyObjectByType<VeldrathGround>();roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");
                stone=Mat("ColdStone",new Color(.28f,.30f,.28f));wood=Mat("OldTimber",new Color(.22f,.18f,.15f));plaster=Mat("AshPlaster",new Color(.46f,.43f,.36f));roof=Mat("SlateRoof",new Color(.20f,.25f,.25f));iron=Mat("Iron",new Color(.13f,.16f,.16f));glass=Mat("UnlitWindows",new Color(.08f,.12f,.12f));
                var root=new GameObject("VeldrathSettlements");var buildings=new List<VeldrathSettlementContent.Building>();
                var anchors=new[]{new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};
                for(int town=0;town<2;town++)
                {
                    int added=0;var candidates=new List<Vector2>();for(int x=-22;x<=22;x+=10)for(int z=-22;z<=22;z+=10)candidates.Add(anchors[town]+new Vector2(x,z));
                    foreach(var p in candidates.OrderBy(p=>Mathf.Abs((p-anchors[town]).magnitude-22)))
                    {
                        if(Vector2.Distance(p,anchors[town])>30||RoadDistance(p)<9||buildings.Any(b=>Vector2.Distance(p,new Vector2(b.Position.x,b.Position.z))<12)||Vector2.Distance(p,new Vector2(244.6f,26.6f))<9)continue;
                        if(ground.RegionalSurface.RiverTerrain.Nearest(p,out var water,out float distance)&&distance<12)continue;
                        var position=ground.At(p);var toward=anchors[town]-p;float yaw=Mathf.Atan2(-toward.x,-toward.y)*Mathf.Rad2Deg;
                        var spec=new VeldrathSettlementContent.Building{Id="F9Town"+(town+1)+"Building"+(added+1),Settlement=town,Position=position+Vector3.up*.12f,Yaw=yaw,Size=new Vector2(6+(added%2),5.5f)};
                        House(root.transform,spec);buildings.Add(spec);if(++added==5)break;
                    }
                    if(added<3)throw new InvalidOperationException("Insufficient accessible settlement lots: "+town+"/"+added);
                }
                var counter=new GameObject("RegionalServiceCounter");Box(counter.transform,"Counter",new Vector3(0,.55f,0),new Vector3(1.7f,1.1f,.65f),wood,true);Box(counter.transform,"WorkSurface",new Vector3(0,1.12f,0),new Vector3(1.9f,.12f,.85f),stone);Combine(counter.transform);var prefab=PrefabUtility.SaveAsPrefabAsset(counter,Folder+"/ServiceCounter.prefab");Object.DestroyImmediate(counter);
                var services=new List<VeldrathSettlementContent.Service>();
                for(int town=0;town<2;town++)for(int s=0;s<3;s++)
                {
                    var p=anchors[town]+new Vector2(-5+s*5,-7);var pos=ground.At(p);
                    services.Add(new VeldrathSettlementContent.Service{Id="campaign:f9:town"+town+":service"+s,Label=s==0?"Suministros":s==1?"Mesa de trabajo":"Herrería",Kind=s==0?ResourceSourceKind.Merchant:s==1?ResourceSourceKind.Workbench:ResourceSourceKind.Blacksmith,Position=pos,Visual=prefab});
                }
                // Two small broken boundary groups in reserved settlement lots, no dungeon alteration.
                for(int i=0;i<2;i++)
                {
                    var ruin=new GameObject("F9BoundaryRuins"+i);ruin.transform.SetParent(root.transform);ruin.transform.position=ground.At(anchors[i]+new Vector2(23,0));
                    for(int j=0;j<5;j++){Box(ruin.transform,"BrokenStone",new Vector3(j*.85f, .25f+(j%3)*.12f,0),new Vector3(.8f,.5f+(j%3)*.24f,.8f),stone,true);}
                    Box(ruin.transform,"BrokenPier",new Vector3(0,1.3f,0),new Vector3(1.1f,2.6f,1),stone,true);Combine(ruin.transform);
                }
                var data=ScriptableObject.CreateInstance<VeldrathSettlementContent>();data.Buildings=buildings.ToArray();data.Services=services.ToArray();data.Validate();AssetDatabase.CreateAsset(data,"Assets/Game/Resources/F9Settlements.asset");
                var nav=Object.FindAnyObjectByType<NavMeshSurface>();nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Folder+"/SettlementNavigation.asset");EditorUtility.SetDirty(nav);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/SettlementsAuthor01.json",JsonUtility.ToJson(data,true));EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(Evidence+"/SettlementsAuthor01-error.txt",e.ToString());EditorApplication.Exit(1);}
        }
    }
}
