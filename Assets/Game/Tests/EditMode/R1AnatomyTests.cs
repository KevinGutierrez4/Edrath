using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class R1AnatomyTests
    {
        public const string Source="Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_Front_0.png";
        public const string Before=".phase-backups/R1Before_20261108_01/";
        public const string Reference="Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_Front_0.png";
        public static bool IsR1(string path)=>path==Source;
        private static bool Skin(Color32 p)=>p.a!=0&&((p.r==0x70&&p.g==0x4b&&p.b==0x43)||(p.r==0xa8&&p.g==0x75&&p.b==0x5f)||(p.r==0xce&&p.g==0xa1&&p.b==0x84)||(p.r==0xed&&p.g==0xc8&&p.b==0xa0));
        public static void AssertAnatomy(Color32[] actual,Color32[] reference)
        {
            int face=0;for(int y=110;y<160;y++)for(int x=0;x<160;x++){var p=reference[y*160+x];if(p.a==0)continue;Assert.That(actual[y*256+x+50],Is.EqualTo(p),"Approved face pixel "+x+","+y);face++;}
            Assert.That(face,Is.EqualTo(545));
            // An extra jaw forms a broad horizontal skin run below the intact chin.
            // The neutral approved neckline never reaches ten skin pixels here.
            for(int y=99;y<=107;y++){int skin=0;for(int x=116;x<=142;x++)if(Skin(actual[y*256+x]))skin++;Assert.That(skin,Is.LessThanOrEqualTo(9),"Second-jaw band width at source row "+y+" = "+skin);}
            // A narrow neck must still join the approved chin and the original chest.
            for(int y=99;y<=109;y++)Assert.That(actual[y*256+129].a,Is.EqualTo(255),"Unexpected medial neck hole at "+y);
            var seen=new HashSet<int>();var queue=new Queue<int>();int start=109*256+129,end=98*256+129;queue.Enqueue(start);seen.Add(start);
            while(queue.Count>0){int i=queue.Dequeue();foreach(int delta in new[]{-1,1,-256,256}){int k=i+delta,x=k%256,y=k/256;if(x<124||x>135||y<98||y>110||actual[k].a==0||!seen.Add(k))continue;queue.Enqueue(k);}}
            Assert.That(seen.Contains(end),Is.True,"Chin and chest must remain one opaque neck corridor");
        }
        private static Texture2D Load(string path){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);Assert.That(t.LoadImage(File.ReadAllBytes(path)),Is.True);return t;}
        [Test]public void CurrentSourceHasOneJawAndAContinuousNeckWithTheExactApprovedFace()
        {
            var t=Load(Source);var r=Load(Reference);try{AssertAnatomy(t.GetPixels32(),r.GetPixels32());}finally{UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(r);}
        }
        [Test]public void PreservedOriginalIsARealNegativeControlForTheExtraJaw()
        {
            var t=Load(Before+Source);var r=Load(Reference);try{var error=Assert.Throws<AssertionException>(()=>AssertAnatomy(t.GetPixels32(),r.GetPixels32()));Assert.That(error.Message,Does.Contain("Second-jaw band"));}finally{UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(r);}
        }
        public static void AssertControlledR1()
        {
            var old=Load(Before+Source);var current=Load(Source);var r=Load(Reference);
            try{var a=old.GetPixels32();var b=current.GetPixels32();AssertAnatomy(b,r.GetPixels32());int changes=0;
                for(int y=0;y<192;y++)for(int x=0;x<256;x++){int i=y*256+x;if(!a[i].Equals(b[i])){Assert.That(x,Is.InRange(114,144),"Change outside residual collar X");Assert.That(y,Is.InRange(99,107),"Change outside residual collar Y");changes++;}}
                Assert.That(changes,Is.GreaterThan(100));Assert.That(changes,Is.LessThanOrEqualTo(279));Assert.That(File.ReadAllBytes(Source+".meta"),Is.EqualTo(File.ReadAllBytes(Before+Source+".meta")));
            }finally{UnityEngine.Object.DestroyImmediate(old);UnityEngine.Object.DestroyImmediate(current);UnityEngine.Object.DestroyImmediate(r);}
        }
        [Test]public void CorrectionKeepsAllOtherBodyArmGripWeaponAndImporterPixels(){AssertControlledR1();}
        [Test]public void ATransparentSeamIsRejectedEvenWhenTheJawAndFaceAreValid()
        {
            var t=Load(Source);var r=Load(Reference);try{var a=t.GetPixels32();for(int x=124;x<=135;x++)a[108*256+x]=new Color32();var error=Assert.Throws<AssertionException>(()=>AssertAnatomy(a,r.GetPixels32()));Assert.That(error.Message,Does.Contain("neck hole"));}finally{UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(r);}
        }
    }
}
