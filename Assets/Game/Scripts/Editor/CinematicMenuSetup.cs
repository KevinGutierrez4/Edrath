using System;
using System.IO;
using Edrath.UI;
using UnityEditor;
using UnityEngine;
namespace Edrath.Editor
{
    public static class CinematicMenuSetup
    {
        public static void Prepare()
        {
            if(Application.unityVersion!="6000.5.5f1")throw new InvalidOperationException("Pinned Editor required");
            AssetDatabase.Refresh();const string folder="Assets/Game/Resources/UICinematic/";
            foreach(string path in Directory.GetFiles(folder,"*.png"))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.maxTextureSize=2048;importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.alphaSource=TextureImporterAlphaSource.None;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            const string pathLibrary=folder+"CinematicMenuLibrary.asset";var library=AssetDatabase.LoadAssetAtPath<CinematicMenuLibrary>(pathLibrary);
            if(library==null){library=ScriptableObject.CreateInstance<CinematicMenuLibrary>();AssetDatabase.CreateAsset(library,pathLibrary);}
            library.SecondsPerRegion=28;library.TransitionSeconds=1.4f;
            library.Regions=new[]{
                Region("veldrath","Veldrath","Bosque Marchito","UIIdentity/VeldrathGate","VeldrathRuin",new Color(.48f,.43f,.32f),new Vector4(.15f,0,.92f,.25f),12.4f),
                Region("nivoria","Nivoria","Antártida Eterna","UICinematic/NivoriaNormal_v001","NivoriaRuin",new Color(.32f,.42f,.55f),new Vector4(.1f,0,.6f,.3f),14.1f),
                Region("xalkora","Xal’Kora","Jungla Devoradora","UICinematic/XalKoraNormal_v001","XalKoraRuin",new Color(.34f,.26f,.43f),new Vector4(.2f,0,.95f,.4f),10.8f),
                Region("ignaroth","Ignaroth","Reino de las Cenizas","UICinematic/IgnarothNormal_v001","IgnarothRuin",new Color(.45f,.24f,.20f),new Vector4(.4f,0,1,.36f),15.5f)};
            library.Validate();EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
            File.WriteAllText("Docs/UI/CinematicVeldrath_20261202_01/Import.json","{\"success\":true,\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"pairs\":4,\"newImages\":7}");
        }
        static CinematicRegion Region(string id,string title,string subtitle,string normal,string ruin,Color atmosphere,Vector4 water,float time)=>new CinematicRegion{Id=id,Title=title,Subtitle=subtitle,NormalResource=normal,RuinResource="UICinematic/"+ruin+"_v001",Atmosphere=atmosphere,WaterBounds=water,VisionAt=time};
    }
}
