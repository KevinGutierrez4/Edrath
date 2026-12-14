using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class RunningPostureRegistrationTests
    {
        private const string Candidate="Docs/VisualAuditAndCamera/Evidence/run-posture-candidate-20261107-03/";
        private const string Before=".phase-backups/VisualAuditRunPostureBefore_20261107_01/";
        [Serializable]private sealed class Point{public int x,y;}
        [Serializable]private sealed class Pose{public int cosMicros,sinMicros,referenceCut;public int[] pivot,referencePivot;}
        [Serializable]private sealed class Original{public string name;public int cut;public float[] left,right;}
        [Serializable]private sealed class Row{public string path,donor,candidate;public int protectedBelow;public Point[] foreground;public Pose pose;public Original original;}
        [Serializable]private sealed class Data{public Row[] entries;}
        private static Color32[] Load(string path){var t=new Texture2D(2,2);try{Assert.That(t.LoadImage(File.ReadAllBytes(path)),Is.True);Assert.That(t.width,Is.EqualTo(160));return t.GetPixels32();}finally{UnityEngine.Object.DestroyImmediate(t);}}
        private static int SourceIndex(Pose p,int x,int y){double dx=x-p.pivot[0],dy=y-p.pivot[1];int sx=(int)Math.Floor((p.cosMicros*dx+p.sinMicros*dy)/1000000+p.referencePivot[0]+.5),sy=(int)Math.Floor((-p.sinMicros*dx+p.cosMicros*dy)/1000000+p.referencePivot[1]+.5);return sx>=0&&sx<160&&sy>=p.referenceCut&&sy<160?sy*160+sx:-1;}
        [Test]public void RunningPostureUsesApprovedHeadPixelsAttachedToTheTorsoRatherThanStandingCollar()
        {
            var rows=JsonUtility.FromJson<Data>(File.ReadAllText(Candidate+"registration.json")).entries;Assert.That(rows.Length,Is.EqualTo(64));int samples=0;
            foreach(var r in rows){var actual=Load(r.path);var donor=Load(r.donor);var foreground=new HashSet<int>(r.foreground.Select(p=>p.y*160+p.x));
                for(int y=0;y<160;y++)for(int x=0;x<160;x++){int i=y*160+x,j=SourceIndex(r.pose,x,y);if(j>=0&&donor[j].a!=0&&!foreground.Contains(i)){Assert.That(actual[i],Is.EqualTo(donor[j]),r.path+" anatomical head at "+x+","+y);samples++;}}}
            Assert.That(samples,Is.GreaterThan(15000));Debug.Log("[RUN-POSTURE] approved head pixels="+samples+" in64 frames.");
        }
        [Test]public void RunningPostureRestoresSourceShirtAtNeckAndPreservesEveryLowerBodyAndPalmPixel()
        {
            var rows=JsonUtility.FromJson<Data>(File.ReadAllText(Candidate+"registration.json")).entries;int restored=0,protectedPixels=0;
            var cloth=new HashSet<string>{"303940","4B555B","66716F","8A958A","172A25","284235","3F5B42","64805A","273743","3C5362","607A85","93AAAC"};
            foreach(var r in rows){var actual=Load(r.path);var before=Load(Before+r.path);var candidate=Load(r.candidate);var raw=Load("Docs/VisualAuditAndCamera/Evidence/run-posture-source-before-20261107-01/raw-"+r.original.name+".png");var donor=Load(r.donor);
                for(int y=0;y<160;y++)for(int x=0;x<160;x++){int i=y*160+x;
                    bool Hand(float[] h)=>x>=Mathf.FloorToInt(h[0])-4&&x<Mathf.FloorToInt(h[0])+5&&y>=Mathf.FloorToInt(h[1])-3&&y<Mathf.FloorToInt(h[1])+5;
                    if(y<r.protectedBelow||Hand(r.original.left)||Hand(r.original.right)){Assert.That(actual[i],Is.EqualTo(before[i]),r.path+" protected body/palm at "+x+","+y);protectedPixels++;}
                    int j=SourceIndex(r.pose,x,y);if(j>=0&&donor[j].a!=0)continue;
                    if(y<r.original.cut-8||y>r.original.cut+8||raw[i].a==0||!cloth.Contains(ColorUtility.ToHtmlStringRGB(raw[i]))||!candidate[i].Equals(raw[i])||before[i].Equals(raw[i]))continue;
                    Assert.That(actual[i],Is.EqualTo(raw[i]),r.path+" original running collar at "+x+","+y);restored++;
                }}
            Assert.That(restored,Is.GreaterThan(100));Assert.That(protectedPixels,Is.GreaterThan(500000));Debug.Log("[RUN-POSTURE] restored source-shirt witnesses="+restored+" protected="+protectedPixels);
        }
    }
}
