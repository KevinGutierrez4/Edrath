using System;
using System.IO;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Verification
{
    // Opt-in second real game window. No desktop-input API, simulated focus or
    // normal-user save access. Node records the independent native process exit.
    public sealed class NativeFocusPeer : MonoBehaviour
    {
        private string directory;private float started;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if(Application.isEditor)return;var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-edrath-focus-peer");if(index<0||index+1>=args.Length)return;
            var directory=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(directory);Bootstrap.PersistenceRootOverride=Path.Combine(directory,"persistent");Application.runInBackground=true;
            var root=new GameObject("NativeFocusPeer_ExplicitCommandLineOnly");DontDestroyOnLoad(root);var peer=root.AddComponent<NativeFocusPeer>();peer.directory=directory;peer.started=Time.realtimeSinceStartup;
            File.WriteAllText(Path.Combine(directory,"started.json"),"{\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"focused\":"+Application.isFocused.ToString().ToLowerInvariant()+"}");
        }
        private void OnApplicationFocus(bool value){if(directory!=null)File.AppendAllText(Path.Combine(directory,"focus.jsonl"),"{\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"focused\":"+value.ToString().ToLowerInvariant()+"}\n");}
        private void Update(){if(directory!=null&&Time.realtimeSinceStartup-started>=8){File.WriteAllText(Path.Combine(directory,"completed.json"),"{\"success\":true,\"seconds\":"+(Time.realtimeSinceStartup-started).ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");Application.Quit(0);}}
    }
}
