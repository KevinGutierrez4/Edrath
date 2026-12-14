using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AnatomyWeaponJawTests
    {
        public const string Before=".phase-backups/AnatomyMotionBefore_20261108_01/";
        private const string ReportPath="Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion/WeaponJawFinal/registration.json";
        [Serializable]public sealed class Shift{public int dx,dy;}
        [Serializable]public sealed class Change{public int x,y,referenceX,referenceY;public string before,after;}
        [Serializable]public sealed class Entry{public string name,path,candidate,reference;public Shift old;public Change[] changes;}
        [Serializable]public sealed class Report{public Entry[] entries;}
        public static Entry[] Entries()=>JsonUtility.FromJson<Report>(File.ReadAllText(AnatomyForegroundTests.Evidence(ReportPath))).entries;
        public static bool Controlled(string path)=>Entries().Any(e=>e.path==path);
        // Check the whole current sprite against its registered predecessor before
        // evaluating the earlier, independently archived neck and jaw corrections.
        public static byte[] VerifyWeaponRevision(string path,string registered)
        {
            var current=File.ReadAllBytes(path);
            var expected=File.ReadAllBytes(AnatomyForegroundTests.Evidence(registered));
            string key=Path.GetFileNameWithoutExtension(path);
            bool staff=key.StartsWith("Staff_",StringComparison.Ordinal);
            bool bow=key.StartsWith("Bow_",StringComparison.Ordinal)&&!key.StartsWith("Bow_Front_")&&!key.StartsWith("Bow_Back_");
            if(!staff&&!bow){Assert.That(current,Is.EqualTo(expected),key);return current;}
            var a=new Texture2D(2,2);
            var b=new Texture2D(2,2);
            try{
                Assert.True(a.LoadImage(expected));Assert.True(b.LoadImage(current));
                Assert.AreEqual(a.width,b.width);Assert.AreEqual(a.height,b.height);
                var old=a.GetPixels32();var live=b.GetPixels32();
                var row=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Single(r=>r.Sprite.name==key);
                int shift=Mathf.RoundToInt(2*row.Head.x-a.width);
                int n=0,left=a.width,right=0,bottom=a.height,top=0;
                var palette=new HashSet<int>{0x16939e,0xedfff4,0x83fff7,0x29ddd7,0xe9ad69,0x813f2b,0xffce89};
                for(int i=0;i<old.Length;i++){
                    int x=i%a.width,y=i/a.width;
                    if(bow){
                        bool head=y>=row.Cut&&Mathf.Abs(x+.5f-(a.width-row.Head.x))<15;
                        int target=head?x+shift:a.width-1-x;
                        if(!old[i].Equals(live[y*a.width+target]))Assert.Fail(key+" mismatched directional pixel "+i);
                    }else if(!old[i].Equals(live[i])){
                        var c=live[i];
                        if(old[i].a!=255||c.a!=255||!palette.Contains(c.r<<16|c.g<<8|c.b))Assert.Fail(key+" unexpected change "+i);
                        n++;left=Math.Min(left,x);right=Math.Max(right,x);bottom=Math.Min(bottom,y);top=Math.Max(top,y);
                    }
                }
                if(staff){
                    Assert.Greater(n,10,key);Assert.Less(right-left,9,key);Assert.Less(top-bottom,9,key);
                    Assert.True(Enumerable.Range(0,old.Length).Any(i=>i%a.width>=left&&i%a.width<=right&&i/a.width>=bottom&&i/a.width<=top&&old[i].g>115&&old[i].b>old[i].r+18),key+" crystal anchor");
                }
                return expected;
            }finally{UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
        }
        public static void AssertControlled(string path){var e=Entries().Single(e=>e.path==path);VerifyWeaponRevision(path,e.candidate);Assert.That(File.ReadAllBytes(path+".meta"),Is.EqualTo(File.ReadAllBytes(Before+path+".meta")),"GUID/import/pivot retained");}
        private static bool Skin(Color32 c)=>c.a!=0&&new uint[]{0x704b43,0xa8755f,0xcea184,0xedc8a0}.Contains((uint)(c.r<<16|c.g<<8|c.b));
        [Test]public void CurrentSourcesMatchEveryRegisteredPixelAndPreserveAllPixelsOutsideTheExplicitMasks()
        {
            Assert.That(Entries().Length,Is.EqualTo(163));int changed=0;var old=new Texture2D(2,2);var actual=new Texture2D(2,2);var reference=new Texture2D(2,2);
            try{foreach(var e in Entries()){
                AssertControlled(e.path);old.LoadImage(File.ReadAllBytes(Before+e.path));actual.LoadImage(File.ReadAllBytes(AnatomyForegroundTests.Evidence(e.candidate)));reference.LoadImage(File.ReadAllBytes(e.reference));var before=old.GetPixels32();var now=actual.GetPixels32();var donor=reference.GetPixels32();var map=e.changes.ToDictionary(p=>p.y*actual.width+p.x);
                for(int i=0;i<now.Length;i++)if(map.TryGetValue(i,out var p)){Assert.That(now[i],Is.EqualTo(donor[p.referenceY*reference.width+p.referenceX]),e.name+" specific directional neck");Assert.That(now[i],Is.Not.EqualTo(before[i]));changed++;}else Assert.That(now[i],Is.EqualTo(before[i]),e.name+" protected pixel "+i);
            }}finally{UnityEngine.Object.DestroyImmediate(old);UnityEngine.Object.DestroyImmediate(actual);UnityEngine.Object.DestroyImmediate(reference);}Assert.That(changed,Is.GreaterThan(3000));
        }
        [Test]public void CandidatesPreserveHandsMaterialColoursAndEveryCurrentCanonicalHeadPixelWithoutNewEnclosedTransparentHoles()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var old=new Texture2D(2,2);var candidate=new Texture2D(2,2);
            try{foreach(var e in Entries()){
                old.LoadImage(File.ReadAllBytes(Before+e.path));candidate.LoadImage(File.ReadAllBytes(AnatomyForegroundTests.Evidence(e.candidate)));var before=old.GetPixels32();var now=candidate.GetPixels32();int w=candidate.width,h=candidate.height;var source=library.Sources.Single(s=>s.Sprite.name==e.name);
                var outside=new HashSet<int>();var queue=new Queue<int>();void Add(int x,int y){if(x<0||x>=w||y<0||y>=h)return;int k=y*w+x;if(now[k].a==0&&outside.Add(k))queue.Enqueue(k);}
                for(int x=0;x<w;x++){Add(x,0);Add(x,h-1);}for(int y=0;y<h;y++){Add(0,y);Add(w-1,y);}while(queue.Count>0){int k=queue.Dequeue(),x=k%w,y=k/w;Add(x-1,y);Add(x+1,y);Add(x,y-1);Add(x,y+1);}
                foreach(var p in e.changes){int k=p.y*w+p.x;Assert.That(Skin(before[k])||new uint[]{0x11151d,0x1e242b,0x303940,0x4b555b}.Contains((uint)(before[k].r<<16|before[k].g<<8|before[k].b)),Is.True,"Only excess skin/adjacent ink, no wood or metal colours");if(now[k].a==0)Assert.That(outside.Contains(k),Is.True,e.name+" new forearm/torso hole");foreach(var hand in new[]{source.LeftHand,source.RightHand})Assert.That(Mathf.Abs(p.x-hand.x)>8||Mathf.Abs(p.y-hand.y)>8,Is.True,e.name+" hand region");
                    if(source.HeadPose.Enabled){// The jaw witness coordinates predate the translation of the directional head.
                        int dx=e.name.StartsWith("Bow_",StringComparison.Ordinal)&&!e.name.StartsWith("Bow_Front_")&&!e.name.StartsWith("Bow_Back_")
                            ? Mathf.RoundToInt(2*source.Head.x-source.Sprite.rect.width) : 0;
                        var q=source.HeadPose.ReferencePixel(p.x+dx,p.y);if(q.x>=0&&q.x<source.HeadPose.Reference.rect.width&&q.y>=source.HeadPose.ReferenceCut&&q.y<source.HeadPose.Reference.rect.height)Assert.That(source.HeadPose.Reference.texture.GetPixel(q.x,q.y).a,Is.Zero,e.name+" canonical head protected");}
                    else {int x=p.x-e.old.dx,y=p.y-e.old.dy;if(x>=0&&x<160&&y>=108&&y<160)Assert.Fail(e.name+" current approved head must not change");}
                }
            }}finally{UnityEngine.Object.DestroyImmediate(old);UnityEngine.Object.DestroyImmediate(candidate);}
        }
        [TestCase("Staff_Front_0")][TestCase("Axe_Front_1")][TestCase("Rapier_Front_0")][TestCase("Bow_FrontLeft_0")]
        public void EachWeaponRejectsTheOriginalBroadJawAndShowsTheDirectionalNeck(string name)
        {
            var e=Entries().SingleOrDefault(e=>e.name==name);
            if(e==null&&name=="Axe_Front_1"){var c=AnatomyCervicalTests.Entries().Single(c=>c.name==name);e=new Entry{name=c.name,path=c.path,reference=c.reference,old=new Shift{dx=c.registration.dx,dy=c.registration.dy}};}
            Assert.That(e,Is.Not.Null,"A demonstrated source witness, not a raised-arm width.");var before=new Texture2D(2,2);var actual=new Texture2D(2,2);
            try{before.LoadImage(File.ReadAllBytes(Before+e.path));actual.LoadImage(File.ReadAllBytes(e.path));Assert.That(MaxWidth(before,e),Is.GreaterThanOrEqualTo(12),"Preserved negative witness");Assert.That(MaxWidth(actual,e),Is.LessThanOrEqualTo(9),name+" duplicate jaw must disappear");}
            finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(actual);}
        }
        private static int MaxWidth(Texture2D image,Entry e){int max=0;var p=image.GetPixels32();string referenceName=Path.GetFileNameWithoutExtension(e.reference);var reference=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Single(s=>s.Sprite.name==referenceName);int x0=(int)Math.Floor(reference.Head.x+.5)-15+e.old.dx;for(int y=99+e.old.dy;y<=107+e.old.dy;y++){int n=0;for(int x=x0;x<=x0+30;x++)if(Skin(p[y*image.width+x]))n++;max=Math.Max(max,n);}return max;}
    }
}
