using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Inventory;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Phase6.Editor
{
    // Original, rerunnable art authoring. No downloads, package changes or original assets.
    public static class InventoryDesignBuilder
    {
        const string Folder="Assets/Game/Resources/InventoryProps",Icons="Assets/Game/Resources/InventoryIconsR2";
        static Material[] palette;static readonly List<Mesh> temporary=new List<Mesh>();
        [Serializable]sealed class PropStats{public string kind;public int renderers,triangles;public bool solid;}
        [Serializable]sealed class PropsReport{public List<PropStats> props;}
        public static void Prepare()
        {
            Directory.CreateDirectory(Folder);Directory.CreateDirectory(Icons);AssetDatabase.Refresh();
            Color32[] colors={new Color32(96,64,43,255),new Color32(51,39,31,255),new Color32(137,98,58,255),new Color32(42,49,57,255),new Color32(115,125,127,255),new Color32(201,188,143,255),new Color32(49,86,83,255),new Color32(160,124,57,255),new Color32(86,90,85,255),new Color32(64,91,59,255),new Color32(115,91,147,255),new Color32(133,53,54,255)};
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new InvalidOperationException("Installed URP Lit shader required.");palette=new Material[colors.Length];
            for(int i=0;i<colors.Length;i++){string path=Folder+"/Palette"+i+".mat";palette[i]=AssetDatabase.LoadAssetAtPath<Material>(path);if(palette[i]==null){var material=new Material(shader){name="InventoryPalette"+i};material.SetColor("_BaseColor",colors[i]);material.SetFloat("_Smoothness",.12f);material.SetFloat("_Metallic",i==3||i==4?.25f:0);AssetDatabase.CreateAsset(material,path);palette[i]=material;}}
            foreach(ResourceSourceKind kind in Enum.GetValues(typeof(ResourceSourceKind)))if(!File.Exists(Folder+"/"+kind+".prefab"))Build(kind);
            foreach(var item in ItemCatalogue.All)if(!File.Exists(Icons+"/"+item.Id+".png"))DrawIcon(item);
            AssetDatabase.SaveAssets();
            var stats=new List<PropStats>();foreach(ResourceSourceKind kind in Enum.GetValues(typeof(ResourceSourceKind))){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+kind+".prefab");stats.Add(new PropStats{kind=kind.ToString(),renderers=prefab.GetComponentsInChildren<Renderer>(true).Length,triangles=prefab.GetComponentsInChildren<MeshFilter>(true).Sum(f=>Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)(f.sharedMesh.GetIndexCount(s)/3))),solid=prefab.GetComponent<BoxCollider>()!=null});}
            const string evidence="Docs/Phase6/Evidence/InventoryDesign-20261115-01";Directory.CreateDirectory(evidence);File.WriteAllText(evidence+"/AuthoredProps.json",JsonUtility.ToJson(new PropsReport{props=stats},true));
        }
        static Transform Group(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        static GameObject Part(Transform group,string name,PrimitiveType shape,Vector3 position,Vector3 size,int color,Vector3 rotation=default)
        {var go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(group,false);go.transform.localPosition=position;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(rotation);Object.DestroyImmediate(go.GetComponent<Collider>());go.GetComponent<Renderer>().sharedMaterial=palette[color];return go;}
        static void Box(Transform group,string name,float x,float y,float z,float w,float h,float d,int color,Vector3 rotation=default)=>Part(group,name,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),color,rotation);
        static Mesh Flat(Vector3[] points,int[] indices)
        {var vertices=new Vector3[indices.Length];var triangles=new int[indices.Length];for(int i=0;i<indices.Length;i++)vertices[i]=points[indices[i]];for(int i=0;i<indices.Length;i+=3){triangles[i]=i;triangles[i+1]=i+2;triangles[i+2]=i+1;}var mesh=new Mesh();mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();temporary.Add(mesh);return mesh;}
        static void Shape(Transform parent,string name,Vector3 at,Vector3 size,int color,bool crystal=false)
        {
            Vector3[] points={new Vector3(-.5f,0,-.4f),new Vector3(.45f,0,-.45f),new Vector3(.5f,0,.5f),new Vector3(-.45f,0,.4f),new Vector3(-.32f,.6f,-.25f),new Vector3(.35f,.5f,-.28f),new Vector3(.3f,.6f,.35f),new Vector3(-.3f,.5f,.28f),new Vector3(.05f,crystal?1.6f:.85f,0)};
            int[] faces={0,1,5,0,5,4,1,2,6,1,6,5,2,3,7,2,7,6,3,0,4,3,4,7,4,5,8,5,6,8,6,7,8,7,4,8,0,3,2,0,2,1};
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=size;go.GetComponent<MeshFilter>().sharedMesh=Flat(points,faces);go.GetComponent<Renderer>().sharedMaterial=palette[color];
        }
        static void Bake(Transform group,string path)
        {
            var filters=group.GetComponentsInChildren<MeshFilter>();var materials=filters.Select(f=>f.GetComponent<Renderer>().sharedMaterial).Distinct().ToArray();var meshes=new List<Mesh>();var batches=new List<CombineInstance>();
            foreach(var material in materials){var inputs=filters.Where(f=>f.GetComponent<Renderer>().sharedMaterial==material).Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray();var mesh=new Mesh();mesh.CombineMeshes(inputs,true,true);meshes.Add(mesh);batches.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.identity});}
            var final=new Mesh{name=Path.GetFileNameWithoutExtension(path)};final.CombineMeshes(batches.ToArray(),false,false);AssetDatabase.CreateAsset(final,path);foreach(var mesh in meshes)Object.DestroyImmediate(mesh);
            foreach(Transform child in group.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh=final;group.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }
        static void Build(ResourceSourceKind kind)
        {
            var root=new GameObject(kind.ToString());try{
                var view=root.AddComponent<InventoryPropView>();var model=Group(root.transform,"Model");var body=Group(model,"Body");Transform gather=null,lid=null;
                if(kind==ResourceSourceKind.Chest)
                {
                    Box(body,"Inner",0,.28f,0,1.24f,.52f,.72f,1);
                    for(int i=0;i<6;i++){float x=-.5f+i*.2f;Box(body,"FrontPlank",x,.29f,-.38f,.185f,.49f,.07f,i%2==0?0:2);Box(body,"BackPlank",x,.29f,.38f,.185f,.49f,.07f,0);}
                    Box(body,"LeftSide",-.64f,.29f,0,.06f,.5f,.78f,0);Box(body,"RightSide",.64f,.29f,0,.06f,.5f,.78f,0);
                    for(int side=-1;side<=1;side+=2){Box(body,"Band",side*.42f,.29f,-.425f,.075f,.55f,.035f,3);for(int y=0;y<3;y++)Box(body,"Rivet",side*.42f,.12f+y*.17f,-.448f,.035f,.035f,.02f,7);}
                    Box(body,"Latch",0,.43f,-.439f,.16f,.2f,.05f,7);Box(body,"Keyhole",0,.42f,-.468f,.035f,.07f,.01f,1);
                    lid=Group(model,"Lid");lid.localPosition=new Vector3(0,.56f,.4f);var top=Group(lid,"LidMesh");
                    Box(top,"LidWood",0,.08f,-.4f,1.33f,.17f,.85f,0);for(int i=0;i<6;i++)Box(top,"TopPlank",-.54f+i*.215f,.18f,-.4f,.2f,.03f,.84f,i%2==0?0:2);
                    for(int side=-1;side<=1;side+=2)Box(top,"LidBand",side*.42f,.205f,-.4f,.08f,.025f,.88f,3);Bake(top,Folder+"/ChestLid.asset");view.Lid=lid;
                }
                if(kind==ResourceSourceKind.Mineral)
                {
                    for(int i=0;i<4;i++)Shape(body,"OreRock",new Vector3((i%2-.5f)*.45f,0,(i/2-.5f)*.36f),new Vector3(.65f,.35f+i*.04f,.6f),8);
                    gather=Group(model,"Crystals");for(int i=0;i<5;i++)Shape(gather,"Crystal",new Vector3((i-2)*.13f,.16f,(i%2)*.16f-.08f),new Vector3(.18f,.25f+i*.055f,.2f),i%2==0?10:4,true);
                }
                if(kind==ResourceSourceKind.Plant)
                {
                    Shape(body,"Soil",Vector3.zero,new Vector3(.65f,.13f,.5f),1);gather=Group(model,"Leaves");
                    for(int i=0;i<5;i++){float angle=i*72*Mathf.Deg2Rad;Box(body,"Stem",Mathf.Cos(angle)*.08f,.2f,Mathf.Sin(angle)*.08f,.025f,.4f,.025f,9);var leaf=new GameObject("Leaf",typeof(MeshFilter),typeof(MeshRenderer));leaf.transform.SetParent(gather,false);leaf.transform.localRotation=Quaternion.Euler(0,i*72,0);leaf.transform.localPosition=Vector3.up*.17f;leaf.GetComponent<MeshFilter>().sharedMesh=Flat(new[]{new Vector3(0,0,0),new Vector3(-.12f,.1f,.2f),new Vector3(0,.2f,.46f),new Vector3(.12f,.1f,.2f),new Vector3(0,.14f,.22f)},new[]{0,1,4,1,2,4,2,3,4,3,0,4,4,1,0,4,2,1,4,3,2,4,0,3});leaf.GetComponent<Renderer>().sharedMaterial=palette[i%2==0?9:6];Shape(gather,"Flower",new Vector3(Mathf.Cos(angle)*.08f,.39f,Mathf.Sin(angle)*.08f),Vector3.one*.13f,10);}
                }
                if(kind==ResourceSourceKind.Quest)
                {
                    Box(body,"Foot",0,.08f,0,.7f,.16f,.7f,8);Box(body,"Column",0,.36f,0,.42f,.42f,.42f,8);Box(body,"Top",0,.63f,0,.65f,.12f,.65f,4);gather=Group(model,"Offering");Box(gather,"Parchment",0,.72f,0,.36f,.025f,.27f,5,new Vector3(0,15,0));Shape(gather,"Seal",new Vector3(.05f,.75f,0),new Vector3(.1f,.045f,.1f),11);
                }
                if(kind==ResourceSourceKind.Merchant)
                {
                    Box(body,"Counter",0,.75f,0,1.65f,.13f,.85f,0);Box(body,"FrontBoards",0,.35f,-.35f,1.6f,.66f,.08f,2);
                    for(int side=-1;side<=1;side+=2)Box(body,"Post",side*.75f,.94f,.32f,.09f,1.88f,.09f,1);
                    for(int i=0;i<7;i++)Box(body,"Canopy",-.79f+i*.26f,1.78f,0,.25f,.08f,1.1f,i%2==0?6:1,new Vector3(-8,0,0));
                    for(int i=0;i<3;i++){Part(body,"Bottle",PrimitiveType.Cylinder,new Vector3(-.52f+i*.19f,.9f,0),new Vector3(.1f,.1f,.1f),i==0?11:i==1?9:10);Box(body,"Cork",-.52f+i*.19f,1.04f,0,.055f,.05f,.055f,2);}Box(body,"Tray",.4f,.85f,0,.5f,.05f,.38f,1);for(int i=0;i<3;i++)Part(body,"Coins",PrimitiveType.Cylinder,new Vector3(.25f+i*.14f,.9f,0),new Vector3(.13f,.025f,.13f),7);
                }
                if(kind==ResourceSourceKind.Workbench||kind==ResourceSourceKind.Blacksmith)
                {
                    for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)Box(body,"Leg",x*.58f,.36f,z*.3f,.13f,.72f,.13f,1);
                    Box(body,"Crossbar",0,.23f,0,1.35f,.1f,.12f,2);for(int i=0;i<5;i++)Box(body,"TopBoard",-.61f+i*.305f,.78f,0,.29f,.12f,.86f,0);
                    if(kind==ResourceSourceKind.Workbench){Box(body,"Scroll",-.25f,.85f,0,.58f,.025f,.48f,5,new Vector3(0,-12,0));Box(body,"RolledEdge",-.5f,.88f,0,.06f,.06f,.48f,5);Shape(body,"Ingredient",new Vector3(.3f,.85f,0),new Vector3(.18f,.18f,.18f),10,true);Box(body,"Tool",.46f,.86f,.15f,.045f,.045f,.4f,3,new Vector3(0,25,0));}
                    else{Box(body,"AnvilBase",-.15f,.91f,0,.65f,.13f,.45f,3);Box(body,"AnvilWaist",-.15f,1.05f,0,.3f,.2f,.3f,3);Box(body,"AnvilFace",-.15f,1.2f,0,.7f,.1f,.45f,4);Shape(body,"Horn",new Vector3(.25f,1.1f,0),new Vector3(.48f,.14f,.3f),4);Box(body,"HammerHandle",.45f,.88f,.08f,.055f,.055f,.55f,2,new Vector3(0,25,0));Box(body,"HammerHead",.55f,.92f,-.12f,.26f,.15f,.13f,3);}
                }
                Bake(body,Folder+"/"+kind+"Body.asset");if(gather!=null){Bake(gather,Folder+"/"+kind+"Gatherable.asset");view.Gatherable=gather.gameObject;}
                var selection=Group(root.transform,"Selection");for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){Box(selection,"Corner",x*.8f,.015f,z*.55f,.18f,.018f,.035f,7);Box(selection,"Corner",x*.87f,.015f,z*.48f,.035f,.018f,.18f,7);}Bake(selection,Folder+"/"+kind+"Selection.asset");view.Selection=selection;selection.gameObject.SetActive(false);
                if(kind==ResourceSourceKind.Chest||kind>=ResourceSourceKind.Merchant){var box=root.AddComponent<BoxCollider>();box.center=new Vector3(0,.4f,0);box.size=new Vector3(kind==ResourceSourceKind.Chest?1.3f:1.6f,.8f,.82f);var obstacle=root.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;obstacle.center=box.center;obstacle.size=box.size;obstacle.carving=true;}
                PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+kind+".prefab");
            }finally{Object.DestroyImmediate(root);foreach(var mesh in temporary)if(mesh!=null)Object.DestroyImmediate(mesh);temporary.Clear();}
        }
        sealed class Pixels
        {
            public readonly Texture2D Texture=new Texture2D(64,64,TextureFormat.RGBA32,false);readonly Color32[] data=new Color32[4096];
            public void Dot(int x,int y,Color32 c){if(x>=0&&x<64&&y>=0&&y<64)data[y*64+x]=c;}
            public void Rect(int x,int y,int w,int h,Color32 c){for(int py=y;py<y+h;py++)for(int px=x;px<x+w;px++)Dot(px,py,c);}
            public void Line(int ax,int ay,int bx,int by,Color32 c,int width=2){int n=Math.Max(Math.Abs(bx-ax),Math.Abs(by-ay));for(int i=0;i<=n;i++){float t=n==0?0:(float)i/n;Rect(Mathf.RoundToInt(Mathf.Lerp(ax,bx,t)),Mathf.RoundToInt(Mathf.Lerp(ay,by,t)),width,width,c);}}
            public void Circle(int x,int y,int radius,Color32 c,bool fill=true){for(int py=-radius;py<=radius;py++)for(int px=-radius;px<=radius;px++){int d=px*px+py*py;if(d<=radius*radius&&(fill||d>=(radius-2)*(radius-2)))Dot(x+px,y+py,c);}}
            public void Poly(int[] xs,int[] ys,Color32 color){for(int y=0;y<64;y++)for(int x=0;x<64;x++){bool inside=false;for(int i=0,j=xs.Length-1;i<xs.Length;j=i++)if((ys[i]>y)!=(ys[j]>y)&&x<(float)(xs[j]-xs[i])*(y-ys[i])/(ys[j]-ys[i])+xs[i])inside=!inside;if(inside)Dot(x,y,color);}}
            public void Save(string path){Texture.SetPixels32(data);Texture.Apply();File.WriteAllBytes(path,Texture.EncodeToPNG());Object.DestroyImmediate(Texture);}
        }
        static void DrawIcon(ItemDefinition item)
        {
            var p=new Pixels();Color32 ink=new Color32(25,25,33,255),paper=new Color32(210,193,145,255),light=new Color32(235,221,178,255),metal=new Color32(137,154,164,255),wood=new Color32(124,82,49,255),red=new Color32(176,66,74,255),green=new Color32(97,147,91,255),blue=new Color32(80,133,184,255),purple=new Color32(151,105,183,255),gold=new Color32(195,152,71,255);string id=item.Id;
            if(item.Effect!=ItemEffect.None&&!id.StartsWith("scroll.",StringComparison.Ordinal)&&id!="ration.explorer")
            {
                Color32 liquid=item.Effect==ItemEffect.Health?red:item.Effect==ItemEffect.Stamina?green:item.Effect==ItemEffect.Mana?blue:item.Effect==ItemEffect.Antidote?new Color32(61,165,130,255):item.Effect==ItemEffect.Thermal?new Color32(198,127,58,255):item.Effect==ItemEffect.Concentration?purple:light;
                p.Poly(new[]{23,41,41,49,49,44,20,15,15,23},new[]{49,49,43,35,13,8,8,13,35,43},ink);p.Rect(25,47,14,7,metal);p.Rect(24,53,16,5,wood);p.Poly(new[]{25,39,39,45,45,41,23,19,19,25},new[]{47,47,41,34,15,12,12,15,34,41},new Color32(80,98,105,255));p.Poly(new[]{20,44,44,40,24,20},new[]{30,30,16,13,13,16},liquid);p.Line(23,33,23,40,light,2);p.Rect(26,18,13,9,paper);
                if(item.Effect==ItemEffect.Antidote)p.Poly(new[]{28,37,34},new[]{19,25,19},green);else if(item.Effect==ItemEffect.Concentration){p.Circle(32,22,5,ink,false);p.Dot(32,22,purple);}else if(item.Effect==ItemEffect.Thermal){p.Line(28,19,36,25,red);p.Line(28,25,36,19,blue);}else if(item.Effect==ItemEffect.Purify)p.Poly(new[]{32,36,32,28},new[]{27,22,17,22},gold);else{p.Rect(31,19,3,7,liquid);p.Rect(28,21,9,3,liquid);}
            }
            else if(id.StartsWith("scroll.",StringComparison.Ordinal)||item.Category==ItemCategory.Quest)
            {
                p.Rect(12,9,39,46,ink);p.Rect(14,11,35,42,paper);p.Rect(11,48,42,7,wood);p.Rect(11,49,39,4,light);p.Rect(11,8,42,6,wood);p.Rect(13,9,38,3,light);p.Line(20,43,43,43,wood,1);p.Line(20,39,35,39,wood,1);
                if(id=="scroll.fire")p.Poly(new[]{23,22,28,31,31,40,42,36,28},new[]{20,27,33,24,38,30,23,18,17},red);
                else if(id=="scroll.ice"){for(int i=0;i<3;i++){float a=i*60*Mathf.Deg2Rad;p.Line(32-(int)(12*Mathf.Cos(a)),27-(int)(12*Mathf.Sin(a)),32+(int)(12*Mathf.Cos(a)),27+(int)(12*Mathf.Sin(a)),blue);}}
                else if(id=="scroll.shadow"){p.Circle(32,27,11,ink,false);p.Circle(32,27,4,purple);p.Line(19,27,23,32,purple);p.Line(41,32,45,27,purple);}
                else if(id=="scroll.rupture"){p.Poly(new[]{22,32,42,40,32,24},new[]{34,38,34,23,17,23},blue);p.Line(34,38,29,28,light,3);p.Line(29,28,35,25,light,3);p.Line(35,25,30,17,light,3);}
                else if(id=="scroll.heal"){p.Circle(32,27,12,green,false);p.Rect(29,19,6,17,green);p.Rect(24,24,16,6,green);}
                else if(id=="scroll.repulsion"){p.Circle(32,27,5,gold,false);for(int i=-1;i<=1;i+=2){p.Line(32+i*8,27,32+i*15,27,purple);p.Line(32+i*15,27,32+i*11,31,purple);p.Line(32+i*15,27,32+i*11,23,purple);}}
                else if(id=="scroll.void"){p.Circle(32,27,12,purple);p.Circle(33,28,8,ink);p.Circle(35,30,3,light);}
                else{p.Circle(32,27,11,gold);p.Poly(new[]{32,38,32,26},new[]{35,27,19,27},red);}
            }
            else if(id=="ration.explorer"){p.Poly(new[]{14,18,45,50,47,17},new[]{12,44,44,14,9,9},ink);p.Rect(18,13,28,26,wood);p.Rect(16,35,32,9,paper);p.Line(18,18,44,31,gold,3);p.Rect(29,11,4,32,metal);}
            else if(item.Category==ItemCategory.Weapon)
            {
                if(id=="weapon.bow"){p.Line(26,7,26,56,light,1);for(int i=0;i<23;i++){float a=Mathf.Lerp(-Mathf.PI*.5f,Mathf.PI*.5f,i/22f);p.Rect(25+(int)(Mathf.Cos(a)*21),32+(int)(Mathf.Sin(a)*24),4,4,wood);}p.Line(12,30,49,30,metal);p.Poly(new[]{52,44,44},new[]{31,35,27},light);}
                else if(id=="weapon.axe"){p.Line(20,8,38,53,ink,6);p.Line(21,9,39,53,wood,3);p.Poly(new[]{32,24,25,44,54,52,40},new[]{51,42,33,34,40,53,56},ink);p.Poly(new[]{33,28,29,44,50,48,40},new[]{50,42,38,38,42,50,53},metal);p.Line(29,39,46,40,light);}
                else if(id=="weapon.rapier"){p.Line(17,10,47,54,ink,4);p.Line(19,13,48,55,metal,2);p.Line(13,24,32,15,gold,3);p.Line(17,10,22,17,wood,3);p.Circle(16,9,3,gold);}
                else{p.Line(23,7,33,47,ink,6);p.Line(25,8,35,47,wood,3);p.Poly(new[]{34,24,26,35,45,44},new[]{43,50,58,61,55,47},ink);p.Poly(new[]{34,28,30,36,41,40},new[]{45,51,57,58,54,48},blue);p.Line(33,49,36,56,light);}
            }
            else if(item.Category==ItemCategory.Armor){p.Poly(new[]{19,12,17,25,32,39,47,52,45,43,21},new[]{54,43,35,39,36,39,35,43,54,12,12},ink);p.Poly(new[]{21,17,25,32,39,47,43,40,24},new[]{50,42,44,40,44,42,50,15,15},wood);p.Line(22,47,26,17,metal,3);p.Line(42,47,38,17,metal,3);p.Rect(24,28,17,4,gold);p.Rect(29,37,7,5,metal);}
            else if(item.Category==ItemCategory.Relic){p.Circle(32,32,22,ink);p.Circle(32,32,19,gold);p.Circle(32,32,15,wood);p.Poly(new[]{32,43,32,21},new[]{49,32,15,32},purple);p.Line(30,41,33,45,light);p.Rect(27,51,10,7,gold);}
            else if(id=="material.coins"){for(int i=0;i<3;i++){p.Circle(22+i*10,22+i*9,12,ink);p.Circle(22+i*10,22+i*9,10,gold);p.Circle(22+i*10,22+i*9,7,wood,false);p.Line(22+i*10,17+i*9,22+i*10,27+i*9,light);}}
            else if(id=="material.plant"){p.Line(29,9,35,53,wood,3);for(int i=0;i<4;i++){int x=i%2==0?19:44,y=19+i*9;p.Poly(new[]{32,x,x-4,31},new[]{y,y+8,y-1,y-3},green);}}
            else if(id=="material.tool"){p.Line(17,9,37,49,wood,5);p.Poly(new[]{29,50,54,42,34,25},new[]{52,49,42,39,43,44},metal);p.Line(15,17,48,27,ink,5);p.Line(15,18,48,28,metal,2);}
            else if(id=="material.basic"||id=="material.ore"){for(int i=0;i<3;i++){int x=12+i*12,y=13+i%2*12;p.Poly(new[]{x,x+7,x+22,x+20,x+3},new[]{y,y+22,y+17,y+3,y-2},ink);p.Poly(new[]{x+3,x+8,x+18,x+16,x+5},new[]{y+1,y+18,y+14,y+4,y+1},metal);}if(id=="material.ore")p.Line(20,22,33,35,gold,3);}
            else
            {
                int variant=id=="material.core"?4:id=="material.boss"?3:id=="material.elite"?2:id.StartsWith("material.region.",StringComparison.Ordinal)?int.Parse(id.Substring(id.Length-1)):1;Color32 tint=new[]{purple,green,blue,new Color32(75,157,134,255),red}[variant%5];
                p.Poly(new[]{31,48,46,34,16,18},new[]{58,43,18,7,20,45},ink);p.Poly(new[]{31,43,41,33,21,23},new[]{53,41,21,12,23,42},tint);p.Line(30,49,28,24,light);p.Line(32,15,40,29,metal);if(id=="material.core"){p.Circle(33,33,9,gold,false);p.Circle(33,33,3,light);}else if(id=="material.boss")p.Rect(26,29,13,4,gold);else if(id=="material.elite")p.Line(27,25,37,40,gold,3);
            }
            string path=Icons+"/"+item.Id+".png";p.Save(path);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        }
    }
}
