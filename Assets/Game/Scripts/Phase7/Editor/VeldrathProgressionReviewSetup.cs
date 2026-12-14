using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Edrath.Veldrath.Editor
{
    public static class VeldrathProgressionReviewSetup
    {
        public static void Prepare()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT");Directory.CreateDirectory(root);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string target="Assets/Game/Resources/VeldrathSoundscape.asset";
            var bank=AssetDatabase.LoadAssetAtPath<VeldrathSoundscapeBank>(target);
            if(bank==null){bank=ScriptableObject.CreateInstance<VeldrathSoundscapeBank>();AssetDatabase.CreateAsset(bank,target);}
            var prologue=AssetDatabase.LoadAssetAtPath<Edrath.Prologue.PrologueContent>("Assets/Game/Prologue/Completion/PrologueContent.asset");
            bank.Score=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/VeldrathProgression_20261211/CanopyScore.wav");bank.Combat=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/VeldrathProgression_20261211/RootPulse.wav");
            bank.ForestBed=prologue.villageBed;bank.DungeonBed=prologue.ruinsBed;bank.EarthStep=prologue.earthStep;bank.StoneStep=prologue.stoneStep;bank.Detail=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Audio/VeldrathProgression_20261211/CanopyDetail.wav");
            if(bank.Score==null||bank.Combat==null||bank.ForestBed==null||bank.Detail==null)throw new InvalidOperationException("Soundscape requires actual imported audio");
            EditorUtility.SetDirty(bank);AssetDatabase.SaveAssets();
            File.WriteAllText(root+"/Prepared.json","{\"success\":true,\"buildCreated\":false,\"newMusicSeconds\":64}");EditorApplication.Exit(0);
        }
    }
}
