using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Edrath.Xalkora.Editor
{
    public static class XalkoraVisualAuthor
    {
        public static void Prepare()
        {
            const string target="Assets/Game/Resources/Phase11/XalkoraVisualLibrary.asset";Directory.CreateDirectory(Path.GetDirectoryName(target));
            if(File.Exists(target))throw new IOException("Preserve existing Xal'Kora art library");
            var paths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Game/Art/Phase9FirstLamentKit_v001/Prefabs"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();if(paths.Length<20)throw new IOException("Existing imported ruin/root kit missing");
            var library=ScriptableObject.CreateInstance<XalkoraVisualLibrary>();library.entries=paths.Select(p=>new XalkoraVisualLibrary.Entry{id=Path.GetFileNameWithoutExtension(p),prefab=AssetDatabase.LoadAssetAtPath<GameObject>(p)}).ToArray();AssetDatabase.CreateAsset(library,target);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/Phase11/Visuals");var receipt=JsonUtility.ToJson(new Receipt{success=true,prefabs=paths.Length,library=target},true);File.WriteAllText("Docs/Phase11/Visuals/LibraryPrepared.json",receipt);File.WriteAllText("Docs/Phase11/Verification/Prepared.json",receipt);EditorApplication.Exit(0);
        }
        [Serializable]sealed class Receipt{public bool success;public int prefabs;public string library;}
    }
}
