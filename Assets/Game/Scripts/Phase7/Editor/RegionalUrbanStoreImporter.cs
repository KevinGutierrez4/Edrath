using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static class RegionalUrbanStoreImporter
    {
        const string Evidence="Docs/Phase9/Evidence/UrbanRevision_20261122_01";
        [Serializable]sealed class Receipt{public bool success;public string utc,error;public Model[] models;public string[] materials,grass,water;}
        [Serializable]sealed class Model{public string path;public Vector3 size,centre;public int triangles,renderers;public bool lod;}
        [Serializable]sealed class Payload{public PayloadFile[] files;}
        [Serializable]sealed class PayloadFile{public string path,source,sha256;}
        public static void CommitVerifiedPayload()
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};
            try
            {
                var payload=JsonUtility.FromJson<Payload>(File.ReadAllText(Evidence+"/VerifiedPayload.json"));
                foreach(var file in payload.files)
                {
                    string target=Path.GetFullPath(file.path),assets=Path.GetFullPath("Assets")+Path.DirectorySeparatorChar;
                    if(!target.StartsWith(assets,StringComparison.OrdinalIgnoreCase)||file.path.Contains("..")||Hash(file.source)!=file.sha256)throw new IOException("Payload path/hash rejected.");
                    if(File.Exists(file.path)&&Hash(file.path)!=file.sha256)throw new IOException("Preserve existing asset: "+file.path);
                }
                AssetDatabase.StartAssetEditing();
                try{foreach(var file in payload.files.OrderByDescending(f=>f.path.EndsWith(".meta"))){Directory.CreateDirectory(Path.GetDirectoryName(file.path));if(!File.Exists(file.path))File.Copy(file.source,file.path);}}
                finally{AssetDatabase.StopAssetEditing();}
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);Audit(receipt);
                if(receipt.models.Length<20||receipt.grass.Length<10||receipt.water.Length<4)throw new InvalidDataException("Import not proven by actual models/textures/water graph.");receipt.success=true;
            }
            catch(Exception error){receipt.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Evidence+"/StoreImport02.json",JsonUtility.ToJson(receipt,true));if(!receipt.success)throw new InvalidOperationException(receipt.error);
        }
        static string Hash(string path){using(var hash=System.Security.Cryptography.SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
        public static void Import()
        {
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O")};
            try
            {
                foreach(string name in new[]{"architecture","grass","water"})
                {
                    string path="Temp/Phase9UrbanImports/"+name+".unitypackage";if(!File.Exists(path))throw new FileNotFoundException("Inspected staged package required",path);AssetDatabase.ImportPackage(Path.GetFullPath(path),false);
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);AssetDatabase.SaveAssets();Audit(receipt);receipt.success=true;
            }
            catch(Exception e){receipt.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Evidence+"/StoreImport01.json",JsonUtility.ToJson(receipt,true));if(!receipt.success)throw new InvalidOperationException(receipt.error);
        }
        static void Audit(Receipt receipt)
        {
            const string architecture="Assets/EmaceArt/Slavic World Free";var models=new List<Model>();
            foreach(var path in AssetDatabase.FindAssets("t:Prefab",new[]{architecture}).Select(AssetDatabase.GUIDToAssetPath))
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);var renderers=prefab.GetComponentsInChildren<MeshRenderer>(true);if(renderers.Length==0)continue;var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                models.Add(new Model{path=path,size=bounds.size,centre=bounds.center,triangles=prefab.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh==null?0:Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(int)f.sharedMesh.GetIndexCount(s)/3)),renderers=renderers.Length,lod=prefab.GetComponentInChildren<LODGroup>()!=null});
            }
            receipt.models=models.ToArray();receipt.materials=AssetDatabase.FindAssets("t:Material",new[]{architecture}).Select(AssetDatabase.GUIDToAssetPath).ToArray();receipt.grass=AssetDatabase.FindAssets("t:Texture",new[]{"Assets/ALP_Assets/GrassFlowersFREE"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();receipt.water=AssetDatabase.FindAssets("",new[]{"Assets/IgniteCoders/Simple Water Shader"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".mat")||p.EndsWith(".shadergraph")).ToArray();
        }
    }
}
