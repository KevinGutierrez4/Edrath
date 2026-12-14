using Edrath.Exploration;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalWhisperContracts
    {
        [Test]public void SixLocalCluesMatchRoutesAndCarryEquivalentVisualText()
        {
            var bank=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers");Assert.That(bank,Is.Not.Null);bank.Validate();
            for(int crossing=0;crossing<3;crossing++)for(int route=0;route<2;route++)
            {
                var hint=bank.Find(crossing,route);
                Assert.That(hint.TrueHint,Is.EqualTo(route==VeldrathDungeonRules.TrueWhisper(crossing)));
                Assert.That(hint.Text.Length,Is.GreaterThan(20));Assert.That(hint.VisualAlternative.Length,Is.GreaterThan(20));
                var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(hint.Clip));var settings=importer.defaultSampleSettings;
                Assert.That(importer.forceToMono,Is.True);Assert.That(settings.preloadAudioData,Is.True);
                Assert.That(settings.loadType,Is.EqualTo(AudioClipLoadType.DecompressOnLoad));Assert.That(settings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
                var samples=new float[hint.Clip.samples];Assert.That(hint.Clip.GetData(samples,0),Is.True);
                float peak=0;foreach(float sample in samples)peak=Mathf.Max(peak,Mathf.Abs(sample));
                Assert.That(peak,Is.GreaterThan(.01f).And.LessThan(1));
            }
        }
        [Test]public void DuplicateRouteIsRejectedBeforePlayback()
        {
            var bank=Object.Instantiate(Resources.Load<GroveWhisperLibrary>("F9GroveWhispers"));
            try{bank.Hints[1]=bank.Hints[0];Assert.Throws<System.ArgumentException>(()=>bank.Validate());}
            finally{Object.DestroyImmediate(bank);}
        }
    }
}
