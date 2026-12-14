using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        public static void BuildCharacterPolish(string id)=>BuildIntegratedCampaign(id,"Docs/CharacterPolish/20261202_01",BuildOptions.CompressWithLz4HC);
        public static void BuildApprovedAudioAnimation(string id)=>BuildIntegratedCampaign(id,"Docs/CharacterPolish/AudioR02Integration_20261202_01",BuildOptions.CompressWithLz4HC);
    }
    public static class CharacterPolishBuild
    {
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-sector-id");
            if(index<0||index+1>=args.Length)throw new ArgumentException("Fresh build id required");string id=args[index+1];
            int kitIndex=Array.IndexOf(args,"-sector-kit");bool r02=kitIndex>=0&&kitIndex+1<args.Length&&args[kitIndex+1]=="r02";
            string evidence=r02?"Docs/CharacterPolish/AudioR02Integration_20261202_01":"Docs/CharacterPolish/20261202_01";
            Directory.CreateDirectory(StudioMapIntegrationAuthor.Doc+"/Runs");Directory.CreateDirectory(evidence+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Pinned Editor required");if(r02)StudioMapIntegrationAuthor.BuildApprovedAudioAnimation(id);else StudioMapIntegrationAuthor.BuildCharacterPolish(id);EditorApplication.Exit(0);}
            catch(Exception error){File.WriteAllText(evidence+"/Runs/"+id+"-error.txt",error.ToString());Debug.LogException(error);EditorApplication.Exit(2);}
        }
    }
}
