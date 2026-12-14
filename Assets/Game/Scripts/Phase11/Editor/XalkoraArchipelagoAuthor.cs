using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraArchipelagoAuthor
    {
        const string Folder="Assets/Game/Resources/Phase11/Architecture";
        public static void Prepare()
        {
            if(File.Exists(Folder+"/Library.asset"))throw new IOException("Preserve authored architecture");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();var entries=new List<XalkoraVisualLibrary.Entry>();var converted=new Dictionary<Material,Material>();
            for(int id=0;id<3;id++)
            {
                string[] names={"01a","02a","03a"};string path="Assets/EmaceArt/Slavic World Free/Prefabs/Town/Building/EA03_Town_House_Comp_"+names[id]+"_PRE.prefab";var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)throw new FileNotFoundException(path);var root=new GameObject("JungleHouse"+id);var model=UnityEngine.Object.Instantiate(source,root.transform);model.name="NativeArchitecture";
                try
                {
                    var excluded=new HashSet<Renderer>();foreach(var lod in model.GetComponentsInChildren<LODGroup>()){var levels=lod.GetLODs();foreach(var level in levels.Skip(1))foreach(var r in level.renderers)if(r!=null)excluded.Add(r);foreach(var r in levels[0].renderers)excluded.Remove(r);UnityEngine.Object.DestroyImmediate(lod);}foreach(var r in excluded)r.gameObject.SetActive(false);
                    var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);float scale=8/Mathf.Max(bounds.size.x,bounds.size.z);model.transform.localScale=Vector3.one*scale;model.transform.localPosition=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z)*scale;
                    foreach(var r in renderers)r.sharedMaterials=r.sharedMaterials.Select(original=>{if(converted.TryGetValue(original,out var existing))return existing;var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="HumidArchitecture_"+converted.Count};var texture=original.HasProperty("_BaseMap")?original.GetTexture("_BaseMap"):original.HasProperty("_MainTex")?original.GetTexture("_MainTex"):null;if(texture!=null)m.SetTexture("_BaseMap",texture);m.color=new Color(.79f,.85f,.64f);m.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(m,Folder+"/Material"+converted.Count+".mat");converted.Add(original,m);return m;}).ToArray();
                    foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;var box=root.AddComponent<BoxCollider>();box.size=new Vector3(bounds.size.x*.8f,bounds.size.y*.82f,bounds.size.z*.8f)*scale;box.center=Vector3.up*box.size.y*.5f;
                    entries.Add(new XalkoraVisualLibrary.Entry{id="House"+id,prefab=PrefabUtility.SaveAsPrefabAsset(root,Folder+"/House"+id+".prefab")});
                }
                finally{UnityEngine.Object.DestroyImmediate(root);}
            }
            var library=ScriptableObject.CreateInstance<XalkoraVisualLibrary>();library.entries=entries.ToArray();AssetDatabase.CreateAsset(library,Folder+"/Library.asset");AssetDatabase.SaveAssets();Directory.CreateDirectory("Docs/Phase11/ArchipelagoImplementation");File.WriteAllText("Docs/Phase11/Verification/Prepared.json","{\"success\":true,\"houses\":3,\"originalsChanged\":false}");EditorApplication.Exit(0);
        }
    }
}
