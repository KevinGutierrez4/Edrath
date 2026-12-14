using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    public static class GameSoundImportTasks
    {
        [Serializable]private sealed class Receipt{public bool success;public int clips;public string utc,scope;}
        // Creation settings for this new bank only, never a project-wide audio migration.
        public static void Configure()
        {
            const string folder="Assets/Game/Resources/GameAudio_v001";
            var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{folder}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if(paths.Length!=143)throw new InvalidDataException("143 newly authored sounds required.");
            var args=Environment.GetCommandLineArgs();int position=Array.IndexOf(args,"-sector-id");
            string id=position>=0&&position+1<args.Length?args[position+1]:"audio-authoring";
            string evidence="Docs/CharacterPolish/20261202_01/Runs";Directory.CreateDirectory(evidence);
            string backup=".phase-backups/CharacterPolishAudioImportBefore_20261202_01";
            if(Directory.Exists(backup))throw new IOException("Preserve previous import revision.");Directory.CreateDirectory(backup);
            foreach(string path in paths){if(!path.StartsWith(folder+"/",StringComparison.Ordinal))throw new InvalidDataException(path);File.Copy(path+".meta",backup+"/"+Path.GetFileName(path)+".meta");}
            foreach(string path in paths){
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;importer.loadInBackground=false;
                var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.PCM;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;settings.preloadAudioData=true;
                importer.defaultSampleSettings=settings;importer.SaveAndReimport();
                importer=(AudioImporter)AssetImporter.GetAtPath(path);var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(importer.defaultSampleSettings.compressionFormat!=AudioCompressionFormat.PCM||clip.channels!=1||clip.frequency!=44100)throw new InvalidDataException("Sound import mismatch: "+path);
            }
            File.WriteAllText(evidence+"/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,clips=paths.Length,utc=DateTime.UtcNow.ToString("O"),scope="Creation of GameAudio_v001 bank, PCM mono44100. Original WAV bytes and all previous sound banks unchanged."},true));
        }
    }
}
