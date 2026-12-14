using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Editor
{
    public static class ArboledaVoiceAuthor
    {
        const string Target="Assets/Game/Audio/Phase9Arboleda_v001";
        const string Bank="Assets/Game/Resources/F9GroveWhispers.asset";
        [Serializable]sealed class Input{public Entry[] files;}
        [Serializable]sealed class Entry{public string id,text,visualAudioAlternative,file,sha256;public int crossing,route;public bool trueHint;}
        [Serializable]sealed class ClipAudit{public string path,loadType,compression;public int channels,frequency,samples;public float seconds;public bool forceMono,preload;}
        [Serializable]sealed class Audit{public bool success;public string scope,utc;public ClipAudit[] clips;}
        public static void Import()
        {
            if(File.Exists(Bank)||Directory.Exists(Target))throw new IOException("Voice candidate already exists; inspect instead of overwriting.");
            var input=JsonUtility.FromJson<Input>(File.ReadAllText("ArtDirection/audio/Phase9ArboledaPlayback_v001/preparation.json"));
            if(input?.files==null||input.files.Length!=6)throw new InvalidDataException("Six prepared local hints required.");
            foreach(var entry in input.files)
            {
                if(entry.id!="crossing-"+entry.crossing+"-"+(entry.route==0?"left":"right")||entry.crossing<0||entry.crossing>2||entry.route<0||entry.route>1)
                    throw new InvalidDataException("Invalid clue identity.");
                using(var hasher=System.Security.Cryptography.SHA256.Create())
                using(var stream=File.OpenRead(entry.file))
                    if(BitConverter.ToString(hasher.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!=entry.sha256)throw new InvalidDataException("Voice source changed.");
            }
            Directory.CreateDirectory(Target);AssetDatabase.Refresh();
            var bank=ScriptableObject.CreateInstance<GroveWhisperLibrary>();
            bank.Provenance="D1-C · installed local Microsoft Helena Desktop es-ES · provisional; visual equivalent on each clue";
            bank.Hints=new GroveWhisperLibrary.Hint[6];var audit=new Audit{utc=DateTime.UtcNow.ToString("O"),clips=new ClipAudit[6],scope="New local clue assets only; no existing audio/mixer changes. No human listening approval."};
            for(int i=0;i<input.files.Length;i++)
            {
                var entry=input.files[i];string path=Target+"/"+entry.id+".wav";File.Copy(entry.file,path);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);
                importer.forceToMono=true;importer.loadInBackground=false;
                var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;settings.preloadAudioData=true;
                importer.defaultSampleSettings=settings;importer.SaveAndReimport();
                importer=(AudioImporter)AssetImporter.GetAtPath(path);settings=importer.defaultSampleSettings;
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                bank.Hints[i]=new GroveWhisperLibrary.Hint{Id=entry.id,Crossing=entry.crossing,Route=entry.route,TrueHint=entry.trueHint,Text=entry.text,VisualAlternative=entry.visualAudioAlternative,Clip=clip};
                audit.clips[i]=new ClipAudit{path=path,loadType=settings.loadType.ToString(),compression=settings.compressionFormat.ToString(),channels=clip.channels,frequency=clip.frequency,samples=clip.samples,seconds=clip.length,forceMono=importer.forceToMono,preload=settings.preloadAudioData};
            }
            bank.Validate();AssetDatabase.CreateAsset(bank,Bank);AssetDatabase.SaveAssets();audit.success=true;
            File.WriteAllText("Docs/Phase9/Evidence/ArboledaVoiceImport.json",JsonUtility.ToJson(audit,true));
        }
    }
}
