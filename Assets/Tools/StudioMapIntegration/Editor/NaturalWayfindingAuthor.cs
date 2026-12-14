using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        public static void BuildNaturalWayfinding(string id) => BuildIntegratedCampaign(id, NaturalWayfindingAuthor.Doc, BuildOptions.CompressWithLz4HC);
    }
    public static class NaturalWayfindingAuthor
    {
        public const string Doc = "Docs/Phase9/NaturalWayfinding_20261201_01";
        public static void Batch()
        {
            try
            {
                if (Application.unityVersion != "6000.5.5f1") throw new InvalidOperationException("Pinned Unity required.");
                var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-sector-id");
                if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("Fresh build id required.");
                StudioMapIntegrationAuthor.BuildNaturalWayfinding(args[index + 1]); EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Directory.CreateDirectory(Doc + "/Runs"); File.WriteAllText(Doc + "/Runs/BuildError-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".txt", error.ToString());
                Debug.LogException(error); EditorApplication.Exit(2);
            }
        }
    }
}
