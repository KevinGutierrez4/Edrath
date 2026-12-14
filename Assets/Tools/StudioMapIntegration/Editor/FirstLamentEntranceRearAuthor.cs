using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.StudioMap.Editor
{
    public static partial class FirstLamentArchitectureAuthor
    {
        // Presentation only: the return interaction and its existing physics retain ownership.
        public static string CloseEntranceRearInEditor(string id)
        {
            var scene=Open();
            var physics=All<Collider>(scene).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
            var navigation=File.ReadAllBytes(Navigation);
            string prefabPath=EntranceArt+"/FirstLamentReturnEntrance.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var owner=prefab.GetComponent<FirstLamentEntrancePresentation>();
                var parent=owner.Architecture.transform;
                // The forest face remains in front at -3.549; all closing geometry is behind it.
                // A watertight core seals the mortar joints, with shallow reverse-facing courses.
                var masonry=new Geo();
                EntranceRearBox(masonry,new Vector3(0,2.5f,-3.66f),new Vector3(5.4f,5.06f,.12f));
                for(int row=0;row<8;row++)for(int column=0;column<6;column++)
                {
                    float x=-2.7f+(column+.5f)*.9f;
                    TargetBlock(masonry,new Vector3(x,.30f+row*.63f,-3.78f),Vector3.left,Vector3.back,.882f,.612f,.075f,.018f);
                }
                EntranceRearBox(masonry,new Vector3(0,.09f,-3.81f),new Vector3(5.56f,.24f,.38f));
                EntranceRearBox(masonry,new Vector3(0,4.98f,-3.81f),new Vector3(5.56f,.18f,.38f));
                SaveEntranceRear(masonry,"RearMasonryClosure",parent,"RecessedPassageStone");
                // Two small roots anchor the reverse side in the existing visual language.
                var roots=new Geo();
                foreach(float side in new[]{-1f,1f})
                    EntranceRearRoot(roots,new[]{new Vector3(side*2.75f,.01f,-4.0f),new Vector3(side*2.42f,.5f,-3.92f),new Vector3(side*2.51f,1.9f,-3.87f),new Vector3(side*2.29f,3.5f,-3.86f),new Vector3(side*2.55f,4.9f,-3.86f)});
                SaveEntranceRear(roots,"RearAnchoringRoots",parent,"ConnectedRootBark",true);
                owner.Triangles=parent.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                if(owner.Triangles>12000)throw new IOException("Rear exceeds existing triangle budget");
                PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();
            if(physics.Count!=All<Collider>(scene).Count()||physics.Any(p=>p.Value!=EditorJsonUtility.ToJson(p.Key))||!navigation.SequenceEqual(File.ReadAllBytes(Navigation)))
                throw new IOException("Original physics/navigation changed");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var entry=All<FirstLamentEntrancePresentation>(scene).Single();
            var receipt=new EntranceReceipt{id=id,action="back",utc=DateTime.UtcNow.ToString("O"),success=true,physicsPreserved=true,navigationPreserved=true,triangles=entry.Triangles,renderers=entry.GetComponentsInChildren<Renderer>().Length};
            string json=JsonUtility.ToJson(receipt,true);
            Directory.CreateDirectory(EntranceDoc+"/Runs");File.WriteAllText(EntranceDoc+"/Runs/"+id+".json",json);return json;
        }
        static void SaveEntranceRear(Geo geo,string name,Transform parent,string material,bool smooth=false)
        {
            var child=parent.Find(name);
            if(child==null){EntranceSave(geo,name,parent,AssetDatabase.LoadAssetAtPath<Material>(EntranceArt+"/"+material+".mat"),smooth);return;}
            var mesh=geo.Mesh(name);if(smooth)SmoothTarget(mesh);
            var asset=AssetDatabase.LoadAssetAtPath<Mesh>(EntranceArt+"/"+name+".asset");
            if(asset==null||child.GetComponent<MeshFilter>().sharedMesh!=asset)throw new IOException("Preserve unexpected authored rear mesh");
            EditorUtility.CopySerialized(mesh,asset);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(asset);
        }
        static void EntranceRearBox(Geo g,Vector3 c,Vector3 size)
        {
            Vector3 a=c-size*.5f,b=c+size*.5f;
            g.Quad(new Vector3(a.x,a.y,a.z),new Vector3(a.x,b.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,a.y,a.z));
            g.Quad(new Vector3(a.x,a.y,b.z),new Vector3(b.x,a.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(a.x,b.y,b.z));
            g.Quad(new Vector3(a.x,a.y,a.z),new Vector3(a.x,a.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,b.y,a.z));
            g.Quad(new Vector3(b.x,a.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,a.y,b.z));
            g.Quad(new Vector3(a.x,b.y,a.z),new Vector3(a.x,b.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,b.y,a.z));
            g.Quad(new Vector3(a.x,a.y,a.z),new Vector3(b.x,a.y,a.z),new Vector3(b.x,a.y,b.z),new Vector3(a.x,a.y,b.z));
        }
        static void EntranceRearRoot(Geo g,Vector3[] points)
        {
            const int sides=6;
            Vector3 P(int ring,int side)
            {float angle=side*Mathf.PI*2/sides;float radius=Mathf.Lerp(.14f,.025f,ring/(float)(points.Length-1));return points[ring]+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);}
            for(int ring=0;ring<points.Length-1;ring++)for(int s=0;s<sides;s++)
                g.Quad(P(ring,s),P(ring,(s+1)%sides),P(ring+1,(s+1)%sides),P(ring+1,s));
            for(int s=0;s<sides;s++){g.Tri(points[0],P(0,(s+1)%sides),P(0,s));g.Tri(points[points.Length-1],P(points.Length-1,s),P(points.Length-1,(s+1)%sides));}
        }
    }
}
