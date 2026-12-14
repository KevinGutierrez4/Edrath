using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath.Editor
{
    [InitializeOnLoad] public static class CanonicalContentAuthor
    {
        public const string Art="Assets/Game/Art/Phase7Canonical_v001";
        public const string Evidence="Docs/Architecture/Evidence/Phase7CanonicalCompletion_20261117_01";
        [Serializable] sealed class Request { public string id,action; }
        static CanonicalContentAuthor(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            const string inbox="Temp/Phase7CanonicalAuthor.json";
            if(AssetDatabase.IsAssetImportWorkerProcess()||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(inbox))return;
            var r=JsonUtility.FromJson<Request>(File.ReadAllText(inbox));
            if(r==null||string.IsNullOrEmpty(r.id)||!System.Text.RegularExpressions.Regex.IsMatch(r.id,"^[a-zA-Z0-9_-]+$"))return;
            File.Move(inbox,"Temp/Phase7CanonicalAuthor_"+r.id+".json");Directory.CreateDirectory(Evidence);
            try
            {
                if(r.action=="import-art")ImportArt();
                else if(r.action=="probe")Probe();
                else if(r.action=="build-sanctuary")CanonicalSanctuaryBuilder.Build();
                else if(r.action=="dress-sanctuary")CanonicalSanctuaryBuilder.Dress();
                else if(r.action=="import-core-icon")ImportCoreIcon();
                else if(r.action=="rest-alcoves")CanonicalSanctuaryBuilder.RestAlcoves();
                else if(r.action=="normalize-sanctuary")CanonicalSanctuaryBuilder.Normalize();
                else if(r.action=="clarify-seals")CanonicalSanctuaryBuilder.ClarifySeals();
                else if(r.action=="campaign-entry")ConfigureCampaignEntry();
                else if(r.action=="play-campaign")PlayCampaign();
                else throw new ArgumentException("Unknown fixed canonical author action");
                File.WriteAllText(Evidence+"/"+r.id+".json","{\"success\":true,\"action\":\""+r.action+"\",\"utc\":\""+DateTime.UtcNow.ToString("O")+"\"}");
            }
            catch(Exception e){File.WriteAllText(Evidence+"/"+r.id+".json",JsonUtility.ToJson(new Failure{error=e.ToString(),utc=DateTime.UtcNow.ToString("O")},true));Debug.LogException(e);}
        }
        [Serializable] sealed class Failure {public bool success;public string error,utc;}
        // Playing the forest on its own intentionally starts the preserved trial, without Boot's
        // campaign services. Use the same entry scene as the player instead of inventing a second boot.
        public static void ConfigureCampaignEntry()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before configuring campaign entry.");
            var boot=AssetDatabase.LoadAssetAtPath<SceneAsset>(Edrath.Core.PhaseOneScenes.Boot);
            if(boot==null)throw new FileNotFoundException("Existing Boot scene is required.");
            UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene=boot;
        }
        [MenuItem("Edrath/Jugar campaña principal (Boot)")]
        public static void PlayCampaign()
        {
            ConfigureCampaignEntry();EditorApplication.EnterPlaymode();
        }
        [Serializable] sealed class Slice { public string id; public int width,height,cell;public Vector2[] pivots; }
        static void ImportCoreIcon()
        {
            const string path="Assets/Game/Resources/InventoryIconsR2/quest.nucleus_sap.png";
            if(File.Exists(path))throw new IOException("Preserve existing core icon.");
            File.Copy("ArtDirection/candidates/Phase7Canonical_v001/nucleo-source.png",path);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=64;
            importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=128;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
            if(AssetDatabase.LoadAssetAtPath<Sprite>(path)==null)throw new InvalidDataException("Core icon import failed.");
        }
        public static void ImportArt()
        {
            Directory.CreateDirectory(Art);
            foreach(string id in new[]{"ciervo","explorador","lobo","corteza"})
            {
                string bankPath=Art+"/"+id+".asset";
                if(File.Exists(bankPath)){var existing=AssetDatabase.LoadAssetAtPath<ActorDirectionalArt>(bankPath);if(existing!=null&&existing.Complete)continue;throw new IOException("Preserve incomplete bank for diagnosis: "+bankPath);}
                string source="ArtDirection/candidates/Phase7Canonical_v001/"+id+"-source.png",path=Art+"/"+id+".png";
                if(File.Exists(path)){if(!File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(path)))throw new IOException("Preserve different existing texture: "+path);}else File.Copy(source,path);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.isReadable=true;
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.SaveAndReimport();
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(texture.width<512||texture.height<512)throw new InvalidDataException("Unexpected small sheet: "+id);
                int cell=texture.width/8;var pixels=texture.GetPixels32();var bank=ScriptableObject.CreateInstance<ActorDirectionalArt>();bank.SourceId="phase7/canonical/"+id+"-v001";
                AssetDatabase.CreateAsset(bank,bankPath);var pivots=new Vector2[64];
                for(int row=0;row<8;row++)for(int dir=0;dir<8;dir++)
                {
                    // Source columns: front, front-right, right, rear-right, rear, rear-left, left, front-left.
                    int col=dir,x=Mathf.RoundToInt(col*texture.width/8f),y=Mathf.RoundToInt((7-row)*texture.height/8f);
                    int width=Mathf.RoundToInt((col+1)*texture.width/8f)-x,height=Mathf.RoundToInt((8-row)*texture.height/8f)-y;
                    int minX=width,maxX=-1,minY=height;
                    for(int py=0;py<height;py++)for(int px=0;px<width;px++)if(pixels[(y+py)*texture.width+x+px].a>=128){minX=Math.Min(minX,px);maxX=Math.Max(maxX,px);minY=Math.Min(minY,py);}
                    if(maxX<0)throw new InvalidDataException("Empty sprite "+id+"/"+row+"/"+dir);
                    var pivot=new Vector2(Mathf.Round((minX+maxX)*.5f)/width,minY/(float)height);pivots[row*8+dir]=pivot;
                    // No SpriteEditor package or existing importer rects are changed.
                    var sprite=Sprite.Create(texture,new Rect(x,y,width,height),pivot,64,0,SpriteMeshType.FullRect);
                    sprite.name=id+"_pose"+row+"_dir"+dir;AssetDatabase.AddObjectToAsset(sprite,bank);bank.Frames[row*8+dir]=sprite;
                }
                EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/"+id+"-slices.json",JsonUtility.ToJson(new Slice{id=id,width=texture.width,height=texture.height,cell=cell,pivots=pivots},true));
            }
        }
        [Serializable]sealed class ProbeData{public string scene;public string[] roots,bindings;}
        static void Probe()
        {
            var scene=SceneManager.GetActiveScene();
            File.WriteAllText(Evidence+"/scene-probe.json",JsonUtility.ToJson(new ProbeData{scene=scene.path,roots=scene.GetRootGameObjects().Select(r=>r.name+" ["+string.Join(",",r.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name))+ "]").ToArray(),bindings=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Edrath.Player.ProtagonistSceneBinding>(true)).Select(b=>b.name+" root="+b.transform.root.name).ToArray()},true));
        }
    }
}
