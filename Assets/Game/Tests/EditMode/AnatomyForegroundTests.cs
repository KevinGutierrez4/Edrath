using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AnatomyForegroundTests
    {
        public const string Before=".phase-backups/AnatomyMotionBefore_20261108_01/";
        internal static string Evidence(string path)
        {
            if(File.Exists(path)) return path;
            string archive=Environment.GetEnvironmentVariable("EDRATH_TEST_ARCHIVE");
            return string.IsNullOrEmpty(archive) ? path : Path.Combine(archive,path);
        }
        public const string Candidate="Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/HeadForeground01/registration.json";
        [Serializable]public sealed class Point{public int x,y,referenceX,referenceY;}
        [Serializable]public sealed class Pose{public Point[] foreground;}
        [Serializable]public sealed class Source{public Pose headPose;}
        [Serializable]public sealed class Entry{public string name,path,candidate,reference;public Point[] mask,changes;public Source previous,next;}
        [Serializable]public sealed class Report{public Entry[] entries;}
        public static Entry[] Entries()=>JsonUtility.FromJson<Report>(File.ReadAllText(AnatomyForegroundTests.Evidence(Candidate))).entries;
        public static bool Controlled(string path)=>Entries().Any(e=>e.path==path);
        // The December locomotion pass replaced five whole run frames. Compare each
        // artwork revision with its own registered pixels and occluder coordinates.
        const string PreRun=".phase-backups/CharacterLocomotionBefore_20261202_01/";
        const string PostRun=".phase-backups/CharacterMouseReviewAssetsBefore_20261203_01/";
        static int[] RunForeground(string key)
        {
            switch(key)
            {
                case "Run_BackRight_1": return new int[]{16887,16888,16889,16890,16891,16892,16893,16894,16895,16896,16897,16899,17048,17049,17050,17051,17052,17053,17054,17209,17210,17216,17217};
                case "Run_BackRight_3": return new int[]{17201,17202,17203,17204,17205,17206,17207,17208,17209,17210,17363,17364,17365,17366,17371,17373,17532};
                case "Run_BackRight_5": return new int[]{16887,16888,16889,16890,16891,16892,16893,16894,16895,16896,16897,17048,17049,17050,17051,17052,17053,17054,17055,17059,17209,17210,17211,17212,17216,17217};
                case "Run_BackRight_6": return new int[]{16886,16887,16888,16889,16890,16891,16892,16893,16894,16895,17047,17048,17049,17050,17051,17052,17053,17208,17209,17215};
                case "Run_Left_3": return new int[]{18320};
                default: return null;
            }
        }
        static string Historical(Entry e) => RunForeground(e.name)==null ? e.path : PreRun+e.path;
        public static void AssertControlled(string path)
        {
            var e=Entries().Single(r=>r.path==path);
            Assert.That(File.ReadAllBytes(Historical(e)),Is.EqualTo(File.ReadAllBytes(AnatomyForegroundTests.Evidence(e.candidate))),"Complete explicit anatomical repair");
            if(RunForeground(e.name)!=null) CollectionAssert.AreEqual(File.ReadAllBytes(PostRun+path),File.ReadAllBytes(path),e.name);
            Assert.That(File.ReadAllBytes(path+".meta"),Is.EqualTo(File.ReadAllBytes(Before+path+".meta")),"Import, GUID, pivot unchanged");
        }
        [Test]public void EveryRestoredPixelBelongsToTheApprovedPosedHeadAndNoAlphaBodyOrHandPixelOutsideTheMaskChanges()
        {
            var entries=Entries();Assert.That(entries.Length,Is.EqualTo(13));int changed=0;
            var before=new Texture2D(2,2);var after=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try{foreach(var e in entries){
                AssertControlled(e.path);before.LoadImage(File.ReadAllBytes(Before+e.path));after.LoadImage(File.ReadAllBytes(Historical(e)));reference.LoadImage(File.ReadAllBytes(e.reference));
                var old=before.GetPixels32();var now=after.GetPixels32();var donor=reference.GetPixels32();var mask=e.mask.ToDictionary(p=>p.y*after.width+p.x);
                for(int i=0;i<old.Length;i++){
                    Assert.That(now[i].a,Is.EqualTo(old[i].a),e.name+" alpha/silhouette must not change");
                    if(mask.TryGetValue(i,out var p)){Assert.That(now[i],Is.EqualTo(donor[p.referenceY*reference.width+p.referenceX]),e.name+" canonical head pixel");if(!old[i].Equals(now[i]))changed++;}
                    else Assert.That(now[i],Is.EqualTo(old[i]),e.name+" unrelated pixel "+i);
                }
            }}finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);UnityEngine.Object.DestroyImmediate(reference);}
            Assert.That(changed,Is.GreaterThan(400),"Baseline must expose the defect; no vacuous repair");
        }
        [Test]public void PreservedOriginalsDemonstrateTheForeignFaceOcclusionInAllThirteenPoses()
        {
            var texture=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try{foreach(var e in Entries()){texture.LoadImage(File.ReadAllBytes(Before+e.path));reference.LoadImage(File.ReadAllBytes(e.reference));var old=texture.GetPixels32();var donor=reference.GetPixels32();Assert.That(e.mask.Count(p=>!old[p.y*texture.width+p.x].Equals(donor[p.referenceY*reference.width+p.referenceX])),Is.GreaterThan(10),e.name+" negative control");}}
            finally{UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(reference);}
        }
        [Test]public void RuntimeForegroundStopsRestoringTheRegisteredForeignFacePixels()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            foreach(var e in Entries()){
                var s=library.Sources.Single(s=>s.Sprite.name==e.name);var p=s.HeadPose;
                var run=RunForeground(e.name);
                if(run==null) Assert.That(p.Foreground.Length,Is.EqualTo(e.next.headPose.foreground.Length),e.name);
                else{
                    Assert.AreEqual(160,s.Sprite.rect.width);
                    CollectionAssert.AreEquivalent(run,p.Foreground.Select(v=>v.y*160+v.x),e.name);
                    var old=e.next.headPose.foreground;
                    foreach(var wrong in e.mask)Assert.False(old.Any(v=>v.x==wrong.x&&v.y==wrong.y),e.name);
                }
                foreach(var wrong in e.mask)Assert.That(p.Foreground.Contains(new Vector2Int(wrong.x,wrong.y)),Is.False,e.name+" raw face must not occlude approved head");
            }
        }
    }
}
