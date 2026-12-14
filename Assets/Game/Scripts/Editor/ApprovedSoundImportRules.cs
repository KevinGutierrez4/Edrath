using System;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    // Creation/import policy only for the sixteen user-approved R02 recordings.
    public sealed class ApprovedSoundImportRules:AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if(!assetPath.StartsWith("Assets/Game/Resources/GameAudio_r02/",StringComparison.Ordinal))return;
            var importer=(AudioImporter)assetImporter;importer.forceToMono=true;importer.loadInBackground=false;
            var settings=importer.defaultSampleSettings;settings.compressionFormat=AudioCompressionFormat.PCM;
            settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData=true;importer.defaultSampleSettings=settings;
        }
    }
}
