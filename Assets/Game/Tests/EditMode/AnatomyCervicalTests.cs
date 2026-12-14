using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AnatomyCervicalTests
    {
        public const string Before=".phase-backups/AnatomyMotionBefore_20261108_01/";
        private const string Registration="ArtDirection/candidates/Phase3Weapons_v001/cervical-registration-v001.json";
        [Serializable] public sealed class Shift { public int dx,dy; }
        [Serializable] public sealed class PixelChange { public int x,y,referenceX,referenceY; public string before,after; }
        [Serializable] public sealed class Entry { public string name,path,before,after,reference; public Shift registration; public PixelChange[] changes; }
        [Serializable] public sealed class Report { public Entry[] entries; }
        public static Entry[] Entries()=>JsonUtility.FromJson<Report>(File.ReadAllText(Registration)).entries;
        public static bool Controlled(string path)=>Entries().Any(e=>e.path==path);
        private static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
        public static void AssertControlled(string path)
        {
            var e=Entries().Single(r=>r.path==path);
            Assert.That(Hash(File.ReadAllBytes(path)),Is.EqualTo(e.after),"Entire controlled output");
            Assert.That(Hash(File.ReadAllBytes(Before+path)),Is.EqualTo(e.before),"Preserved negative source");
            Assert.That(File.ReadAllBytes(path+".meta"),Is.EqualTo(File.ReadAllBytes(Before+path+".meta")),"Import, pivot and GUID retained");
        }
        [Test] public void NineRepairsMatchTheirOwnDirectionalNeckAndKeepEveryPixelOutsideTheRegisteredMask()
        {
            Assert.That(Entries().Length,Is.EqualTo(9));int changed=0;
            var before=new Texture2D(2,2);var actual=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try{foreach(var e in Entries()){
                AssertControlled(e.path);before.LoadImage(File.ReadAllBytes(Before+e.path));actual.LoadImage(File.ReadAllBytes(e.path));reference.LoadImage(File.ReadAllBytes(e.reference));
                var old=before.GetPixels32();var now=actual.GetPixels32();var donor=reference.GetPixels32();var map=e.changes.ToDictionary(p=>p.y*actual.width+p.x);
                for(int i=0;i<now.Length;i++)if(map.TryGetValue(i,out var p)){
                    Assert.That(now[i],Is.Not.EqualTo(old[i]),e.name+" real correction");
                    Assert.That(now[i],Is.EqualTo(donor[p.referenceY*reference.width+p.referenceX]),e.name+" registered directional donor");changed++;
                }else Assert.That(now[i],Is.EqualTo(old[i]),e.name+" protected face/body/hand/weapon "+i);
                Assert.That(e.changes.Length,Is.InRange(1,279));
            }}finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(actual);UnityEngine.Object.DestroyImmediate(reference);}
            Assert.That(changed,Is.GreaterThan(1000));
        }
        [TestCase("Axe_Front_1")][TestCase("Axe_Front_2")][TestCase("Axe_Front_5")]
        public void DuplicateFrontJawIsRejectedInTheOriginalAndAbsentInTheCurrentSource(string name)
        {
            var e=Entries().Single(r=>r.name==name);var old=new Texture2D(2,2);var actual=new Texture2D(2,2);
            try{old.LoadImage(File.ReadAllBytes(Before+e.path));actual.LoadImage(File.ReadAllBytes(e.path));Assert.That(WidestSkinRow(old,e),Is.GreaterThanOrEqualTo(16),"Historical defect must remain demonstrable");Assert.That(WidestSkinRow(actual,e),Is.LessThanOrEqualTo(9),"A second jaw is wider than the directional neck");}
            finally{UnityEngine.Object.DestroyImmediate(old);UnityEngine.Object.DestroyImmediate(actual);}
        }
        private static int WidestSkinRow(Texture2D image,Entry e)
        {
            var skin=new[]{"704b43","a8755f","cea184","edc8a0"};var p=image.GetPixels32();int max=0;
            for(int y=99+e.registration.dy;y<=107+e.registration.dy;y++){int count=0;for(int x=114+e.registration.dx-50;x<=144+e.registration.dx-50;x++){var c=p[y*image.width+x];if(c.a!=0&&skin.Contains(c.r.ToString("x2")+c.g.ToString("x2")+c.b.ToString("x2")))count++;}max=Math.Max(max,count);}return max;
        }
    }
}
