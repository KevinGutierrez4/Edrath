using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        public static void BuildMotionPolish(string id)=>BuildIntegratedCampaign(id,"ArtDirection/candidates/CharacterMotionPolish_v005",BuildOptions.CompressWithLz4HC);
    }
    public static class CharacterMotionPolishBuild
    {
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-sector-id");
            if(i<0||i+1>=args.Length)throw new ArgumentException("Fresh cumulative build id required.");
            Directory.CreateDirectory(StudioMapIntegrationAuthor.Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Pinned Unity required.");StudioMapIntegrationAuthor.BuildMotionPolish(args[i+1]);EditorApplication.Exit(0);}
            catch(Exception error){File.WriteAllText("ArtDirection/candidates/CharacterMotionPolish_v005/BuildError.txt",error.ToString());Debug.LogException(error);EditorApplication.Exit(2);}
        }
    }
}
