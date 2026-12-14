using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Edrath.Editor
{
    // Explicit, opt-in package operation. Never runs an installation on its own.
    [InitializeOnLoad]
    public static class CinemachinePackageSetup
    {
        private const string PendingKey = "Edrath.Camera.CinemachineInstall";
        private const string PackageId = "com.unity.cinemachine";
        private const string Version = "3.1.7";
        private const string ReportPath = "Docs/Verification/ThirdPersonCamera/PackageInstall.json";
        private static AddRequest add;
        private static ListRequest list;
        private static double deadline;

        [Serializable] private sealed class Report
        {
            public bool success;
            public string packageId, version, unityVersion, resolvedPath, message, utc;
        }

        static CinemachinePackageSetup()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            EditorApplication.update += Poll;
            deadline = EditorApplication.timeSinceStartup + 600;
        }

        [MenuItem("Tools/El Ultimo Mandato/Camara/Instalar Cinemachine autorizado")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play before installing.");
            if (SessionState.GetBool(PendingKey, false)) throw new InvalidOperationException("Installation already pending.");
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            if (File.Exists(ReportPath)) throw new IOException("Installation report already exists. Inspect it before repeating installation.");
            SessionState.SetBool(PendingKey, true);
            deadline = EditorApplication.timeSinceStartup + 600;
            add = Client.Add(PackageId + "@" + Version);
            Debug.Log("[EDRATH-CAMERA-PACKAGE] Requested " + PackageId + "@" + Version);
        }

        private static void Poll()
        {
            if (!SessionState.GetBool(PendingKey, false)) return;
            if (EditorApplication.timeSinceStartup > deadline) { Finish(null, "UPM timeout after 600 seconds."); return; }
            if (add != null)
            {
                if (!add.IsCompleted) return;
                if (add.Status != StatusCode.Success) { Finish(null, add.Error?.message ?? "UPM add failed."); return; }
                add = null;
            }
            // Listing also recovers verification after a package-induced domain reload.
            if (list == null) { list = Client.List(true, true); return; }
            if (!list.IsCompleted) return;
            if (list.Status != StatusCode.Success) { Finish(null, list.Error?.message ?? "UPM list failed."); return; }
            var package = list.Result.FirstOrDefault(p => p.name == PackageId && p.version == Version);
            Finish(package, package == null ? "Requested package/version was not resolved." : "Resolved through Unity Package Manager.");
        }

        private static void Finish(UnityEditor.PackageManager.PackageInfo package, string message)
        {
            SessionState.SetBool(PendingKey, false);
            var result = new Report { success = package != null, packageId = PackageId,
                version = package?.version ?? "", resolvedPath = package?.resolvedPath ?? "",
                unityVersion = Application.unityVersion, message = message, utc = DateTime.UtcNow.ToString("O") };
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            File.WriteAllText(ReportPath, JsonUtility.ToJson(result, true));
            Debug.Log("[EDRATH-CAMERA-PACKAGE] success=" + result.success + " " + message);
            add = null; list = null;
        }
    }
}
