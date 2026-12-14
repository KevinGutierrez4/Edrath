using System;
using System.Linq;
using Edrath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class CinematicMenuEditTests
    {
        CinematicMenuLibrary Library=>Resources.Load<CinematicMenuLibrary>("UICinematic/CinematicMenuLibrary");
        [Test]public void RegisteredPairsResolveAndShaderHasNoErrors()
        {
            var lib=Library;Assert.That(lib,Is.Not.Null);lib.Validate();
            foreach(var entry in lib.Regions)
            {
                var a=Resources.Load<Texture2D>(entry.NormalResource);var b=Resources.Load<Texture2D>(entry.RuinResource);
                Assert.That(a,Is.Not.Null,entry.NormalResource);Assert.That(b,Is.Not.Null,entry.RuinResource);Assert.That(a,Is.Not.SameAs(b));
                Assert.That(a.width,Is.EqualTo(b.width));Assert.That(a.height,Is.EqualTo(b.height));
                string pa=AssetDatabase.GetAssetPath(a),pb=AssetDatabase.GetAssetPath(b);
                Assert.That(System.IO.File.ReadAllBytes(pa).SequenceEqual(System.IO.File.ReadAllBytes(pb)),Is.False,"Destruction is authored artwork, not a tint of the same bytes");
                var importer=(TextureImporter)AssetImporter.GetAtPath(pb);Assert.That(importer.mipmapEnabled,Is.False);Assert.That(importer.isReadable,Is.False);Assert.That(importer.maxTextureSize,Is.LessThanOrEqualTo(2048));
            }
            var shader=Resources.Load<Shader>("UICinematic/CinematicPlate");Assert.That(shader,Is.Not.Null);Assert.That(shader.isSupported,Is.True);Assert.That(ShaderUtil.ShaderHasError(shader),Is.False);
        }
        [TestCase(1)] [TestCase(2)]public void EveryRegionAndCycleHoldsItsPhysicalVisionForOneSecond(int mode)
        {
            var lib=Library;float rise=mode==1?.42f:.22f;
            for(int shot=0;shot<8;shot++)
            {
                int region=shot%4;double onset=lib.Regions[region].VisionAt+Math.Sin((shot/4)*1.79+region*.3)*.45;
                double start=shot*lib.SecondsPerRegion+onset+rise;
                for(int i=1;i<100;i++)Assert.That(CinematicTimeline.Sample(lib,start+i*.01,false,mode).Vision,Is.EqualTo(1).Within(.0001),"Full authored devastated state must be held");
                Assert.That(CinematicTimeline.Sample(lib,start-.1,false,mode).Vision,Is.LessThan(1));Assert.That(CinematicTimeline.Sample(lib,start+1.15,false,mode).Vision,Is.LessThan(1));
            }
        }
        [Test]public void CameraNeverRestartsOrChangesBetweenNormalAndRuinedStates()
        {
            var lib=Library;
            for(double time=0;time<224;time+=.031)
            {
                var a=CinematicTimeline.Sample(lib,time,false,0);var b=CinematicTimeline.Sample(lib,time,false,2);
                Assert.That(b.Pan,Is.EqualTo(a.Pan));Assert.That(b.Zoom,Is.EqualTo(a.Zoom));
                var next=CinematicTimeline.Sample(lib,time+.01,false,2);
                if(next.Region==b.Region){Assert.That((next.Pan-b.Pan).magnitude,Is.LessThan(.00003));Assert.That(Mathf.Abs(next.Zoom-b.Zoom),Is.LessThan(.00003));}
                Assert.That(CinematicTimeline.Sample(lib,time,true,0).Pan,Is.EqualTo(Vector2.zero));Assert.That(a.Vision,Is.Zero);
            }
        }
        [Test]public void RegionalCutOccursOnlyBehindOpaqueCurtain()
        {
            var lib=Library;
            for(int i=1;i<=8;i++){double cut=i*lib.SecondsPerRegion;Assert.That(CinematicTimeline.Sample(lib,cut-.001,false,2).Curtain,Is.GreaterThan(.999f));Assert.That(CinematicTimeline.Sample(lib,cut,false,2).Curtain,Is.EqualTo(1));}
        }
    }
}
