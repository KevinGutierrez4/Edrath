using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
namespace Edrath.Nivoria.Editor
{
    public static class NivoriaSettlementAuthor
    {
        const string Folder="Assets/Game/Resources/Nivoria/Settlement",Pack="Assets/EmaceArt/Slavic World Free/Prefabs/";
        static readonly Dictionary<Material,Material> converted=new Dictionary<Material,Material>();
        static Material snow;
        static Material MaterialFor(Material source)
        {
            if(converted.TryGetValue(source,out var prior))return prior;
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Winter_"+source.name};
            var texture=source.HasProperty("_BaseMap")?source.GetTexture("_BaseMap"):source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):null;
            var color=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.HasProperty("_Color")?source.GetColor("_Color"):Color.white;
            material.SetColor("_BaseColor",color*new Color(.8f,.84f,.86f,1));if(texture!=null)material.SetTexture("_BaseMap",texture);material.SetFloat("_Smoothness",.18f);
            AssetDatabase.CreateAsset(material,Folder+"/Material_"+converted.Count+".mat");converted.Add(source,material);return material;
        }
        static GameObject Variant(string path,string name,float width,bool building)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Pack+path);if(source==null)throw new FileNotFoundException(Pack+path);
            var root=new GameObject(name);
            try
            {
                var model=(GameObject)PrefabUtility.InstantiatePrefab(source);model.transform.SetParent(root.transform,false);
                var renderers=model.GetComponentsInChildren<MeshRenderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                float scale=width/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;model.transform.localPosition=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z)*scale;
                var excluded=new HashSet<Renderer>();foreach(var lod in model.GetComponentsInChildren<LODGroup>()){var levels=lod.GetLODs();foreach(var level in levels.Skip(1))foreach(var r in level.renderers)if(r!=null)excluded.Add(r);foreach(var r in levels[0].renderers)excluded.Remove(r);Object.DestroyImmediate(lod);}
                foreach(var renderer in renderers){renderer.sharedMaterials=renderer.sharedMaterials.Select(MaterialFor).ToArray();if(excluded.Contains(renderer))renderer.gameObject.SetActive(false);}
                foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*bounds.size.y*scale*.44f;box.size=new Vector3(bounds.size.x*.8f,bounds.size.y*.88f,bounds.size.z*.8f)*scale;
                if(building)
                {
                    var points=new List<Vector3>();var indices=new List<int>();float cutoff=bounds.size.y*scale*.5f;
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>())
                    {
                        var mesh=filter.sharedMesh;if(mesh==null)continue;var v=mesh.vertices;var t=mesh.triangles;
                        for(int j=0;j<t.Length;j+=3){var a=filter.transform.TransformPoint(v[t[j]]);var b=filter.transform.TransformPoint(v[t[j+1]]);var c=filter.transform.TransformPoint(v[t[j+2]]);var normal=Vector3.Cross(b-a,c-a).normalized;if(normal.y<.35f||(a.y+b.y+c.y)/3<cutoff)continue;int n=points.Count;points.Add(a+normal*.035f);points.Add(b+normal*.035f);points.Add(c+normal*.035f);indices.AddRange(new[]{n,n+1,n+2});}
                    }
                    if(points.Count==0)throw new InvalidDataException("No upward roof faces: "+path);
                    var cover=new Mesh{name=name+"_Snow",indexFormat=IndexFormat.UInt32};cover.SetVertices(points);cover.SetTriangles(indices,0);cover.RecalculateNormals();cover.RecalculateBounds();AssetDatabase.CreateAsset(cover,Folder+"/"+cover.name+".asset");
                    var layer=new GameObject("SnowOnOriginalRoofSurfaces");layer.transform.SetParent(root.transform,false);layer.AddComponent<MeshFilter>().sharedMesh=cover;layer.AddComponent<MeshRenderer>().sharedMaterial=snow;
                }
                return PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+name+".prefab");
            }
            finally{Object.DestroyImmediate(root);}
        }
        public static void Create()
        {
            if(AssetDatabase.LoadAssetAtPath<NivoriaSettlementKit>(Folder+"/Kit.asset")!=null)throw new IOException("Preserve authored kit");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();converted.Clear();
            snow=new Material(Resources.Load<Shader>("Nivoria/FrozenSurface")){name="SettlementSnow",color=new Color(.81f,.88f,.91f)};snow.SetFloat("_SurfaceKind",0);snow.SetFloat("_PaintBlend",.7f);snow.SetTexture("_SurfaceAtlas",Resources.Load<Texture2D>("Nivoria/SurfaceAtlas"));AssetDatabase.CreateAsset(snow,Folder+"/Snow.mat");
            var kit=ScriptableObject.CreateInstance<NivoriaSettlementKit>();
            kit.Buildings=new[]{Variant("Town/Building/EA03_Town_House_Comp_01a_PRE.prefab","House01",10,true),Variant("Town/Building/EA03_Town_House_Comp_02a_PRE.prefab","House02",10,true),Variant("Town/Building/EA03_Town_House_Comp_03a_PRE.prefab","House03",10,true)};
            kit.Table=Variant("Prop/Furniture/EA03_Prop_Tabble_01a_PRE.prefab","Counter",3,false);kit.Barrel=Variant("Prop/Container/EA03_Prop_Container_Barrel_01d_PRE.prefab","Barrel",.8f,false);kit.Crate=Variant("Prop/Container/EA03_Prop_Container_Crate_01a_PRE.prefab","Crate",.9f,false);
            AssetDatabase.CreateAsset(kit,Folder+"/Kit.asset");AssetDatabase.SaveAssets();File.WriteAllText("Docs/Phase10/Settlement_20261207/AuthorResult.json","{\"success\":true,\"buildings\":3,\"props\":3,\"vendorOriginalsChanged\":false}");
        }
    }
}
