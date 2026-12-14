using System;
using System.IO;
using Edrath.Veldrath;
using UnityEditor;
using UnityEngine;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor{public static void BuildRouteContinuity(string id)=>BuildIntegratedCampaign(id,RouteContinuityAuthor.Doc,BuildOptions.CompressWithLz4HC);}
    public static class RouteContinuityAuthor
    {
        public const string Doc="Docs/Phase9/RouteContinuity_20261201_01";
        const string Output="Assets/Game/Resources/F9RouteContinuity.asset";
        static T Asset<T>(string path)where T:UnityEngine.Object=>AssetDatabase.LoadAssetAtPath<T>(path)??throw new IOException("Missing existing resource "+path);
        static void Configure(string id)
        {
            if(File.Exists(Output))throw new IOException("Preserve existing continuity configuration.");
            var data=ScriptableObject.CreateInstance<RouteContinuityAssets>();
            var landscape="Assets/Game/Art/Phase9LandscapeFinish_v001/";var polish="Assets/Game/Art/Phase9EnvironmentPolish_v001/";
            data.Layers=new[]{
                new RouteContinuityAssets.Layer{Name="VergeGrass",Mesh=Asset<Mesh>(landscape+"DarkGrass_Quad.asset"),Material=Asset<Material>(landscape+"DarkGrass.mat")},
                new RouteContinuityAssets.Layer{Name="ForestLeaves",Mesh=Asset<Mesh>(landscape+"Broadleaf_Quad.asset"),Material=Asset<Material>(landscape+"Broadleaf.mat")},
                new RouteContinuityAssets.Layer{Name="OldRoots",Mesh=Asset<Mesh>(polish+"D1_Signature2D.asset"),Material=Asset<Material>(polish+"D1_Signature.mat"),Ground=true},
                new RouteContinuityAssets.Layer{Name="AncientStone",Mesh=Asset<Mesh>("Assets/Game/Art/Phase9NaturalFinish_v002/SharedChippedStone.asset"),Material=Asset<Material>(polish+"OldSapRootFragments.mat")}
            };
            data.Validate();AssetDatabase.CreateAsset(data,Output);AssetDatabase.SaveAssets();
            File.WriteAllText(Doc+"/Runs/"+id+".json","{\"success\":true,\"newConfigurationOnly\":true,\"layers\":4,\"originalMeshesAndMaterialsModified\":false,\"sceneModified\":false}");
        }
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string key){int i=Array.IndexOf(args,key);if(i<0||i+1>=args.Length)throw new ArgumentException(key);return args[i+1];}
            Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Editor required.");if(Read("-sector-action")=="configure")Configure(Read("-sector-id"));else StudioMapIntegrationAuthor.BuildRouteContinuity(Read("-sector-id"));EditorApplication.Exit(0);}
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+Read("-sector-id")+"-error.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(2);}
        }
    }
}
