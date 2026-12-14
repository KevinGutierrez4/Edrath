using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class ActionHeadRegistrationTests
    {
        [Serializable]private sealed class Point{public int x,y;}
        [Serializable]private sealed class Pose{public int cosMicros,sinMicros,referenceCut;public int[] pivot,referencePivot;}
        [Serializable]private sealed class Registration{public string donor;public int dx,dy,cut,canonicalPixels,protectedBelow;public float[] head;public Point[] foreground;public Pose pose;}
        [Serializable]private sealed class Entry{public string path;public Registration headRegistration;}
        [Serializable]private sealed class Entries{public Entry[] frames;}
        [Serializable]private sealed class Source{public string path;public float[] left,right;}
        [Serializable]private sealed class Sources{public Source[] sources;}
        [Test]public void ActionHeadsKeepApprovedPixelsAndHandsWithoutChangingLowerBody()
        {
            var entries=JsonUtility.FromJson<Entries>(File.ReadAllText("ArtDirection/candidates/Phase2Actions_v003/action_frames.json")).frames.Where(e=>!string.IsNullOrEmpty(e.headRegistration?.donor)).ToArray();
            // This historical repair protects the landmarks that existed when it ran.
            // Later palm calibration must not move its guard box onto removed generated hair.
            // Current anatomical palms/fingertips have separate regression tests.
            var sources=JsonUtility.FromJson<Sources>(File.ReadAllText(".phase-backups/VisualAuditActionHeads_20261105_01/Assets/Game/Art/ModularAppearance_v001/parts.json")).sources;
            Assert.That(entries.Length,Is.EqualTo(200));var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            var donor=new Texture2D(2,2);var original=new Texture2D(2,2);var actual=new Texture2D(2,2);int changed=0,identityPixels=0;
            try{foreach(var e in entries){
                var registration=e.headRegistration;var source=sources.Single(s=>s.path==e.path);
                bool posed=registration.pose!=null&&(registration.pose.cosMicros!=0||registration.pose.sinMicros!=0);
                string baseline=".phase-backups/VisualAuditActionHeads_20261105_01/"+e.path;if(!File.Exists(baseline))baseline=".phase-backups/VisualAuditBefore_20261105_01/"+e.path;
                bool foregroundRepair=AnatomyForegroundTests.Controlled(e.path);if(foregroundRepair)AnatomyForegroundTests.AssertControlled(e.path);
                string inspected=foregroundRepair?AnatomyForegroundTests.Before+e.path:e.path;
                Assert.That(donor.LoadImage(File.ReadAllBytes(registration.donor)),Is.True);Assert.That(original.LoadImage(File.ReadAllBytes(baseline)),Is.True);Assert.That(actual.LoadImage(File.ReadAllBytes(inspected)),Is.True);
                var old=original.GetPixels32();var current=actual.GetPixels32();var template=donor.GetPixels32();
                var foreground=new HashSet<int>((registration.foreground??Array.Empty<Point>()).Select(p=>p.y*160+p.x));
                Assert.That(foreground.Count,Is.LessThan(registration.canonicalPixels*.4),e.path+" excessive head occlusion");
                foreach(int i in foreground)Assert.That(current[i],Is.EqualTo(old[i]),e.path+" foreground arm/clothing must remain source pixels");
                bool InHand(float[] h,int x,int y)=>x>=Mathf.FloorToInt(h[0])-5&&x<=Mathf.FloorToInt(h[0])+5&&y>=Mathf.FloorToInt(h[1])-4&&y<=Mathf.FloorToInt(h[1])+4;
                bool Hand(int x,int y)=>InHand(source.left,x,y)||InHand(source.right,x,y);
                for(int y=0;y<160;y++)for(int x=0;x<160;x++){
                    int i=y*160+x;if(!old[i].Equals(current[i]))changed++;
                    if(y<(posed?registration.protectedBelow:registration.cut-8)||Hand(x,y)&&old[i].a!=0)Assert.That(current[i],Is.EqualTo(old[i]),e.path+" protected body/hand "+x+","+y);
                    int sx=x-registration.dx,sy=y-registration.dy;
                    if(posed){var p=registration.pose;double dx=x-p.pivot[0],dy=y-p.pivot[1];sx=(int)Math.Floor((p.cosMicros*dx+p.sinMicros*dy)/1000000+p.referencePivot[0]+.5);sy=(int)Math.Floor((-p.sinMicros*dx+p.cosMicros*dy)/1000000+p.referencePivot[1]+.5);}
                    if(sx>=0&&sx<160&&sy>=(posed?registration.pose.referenceCut:100)&&sy<160&&template[sy*160+sx].a!=0&&!foreground.Contains(i)){
                        Assert.That(current[i],Is.EqualTo(template[sy*160+sx]),e.path+" approved head "+x+","+y);identityPixels++;
                    }
                }
                Assert.That(library.TrySource(AssetDatabase.LoadAssetAtPath<Sprite>(e.path),out var runtime),Is.True);
                Assert.That(runtime.Cut,Is.EqualTo(registration.cut));Assert.That(runtime.Head,Is.EqualTo(new Vector2(registration.head[0],registration.head[1])));
                Assert.That(runtime.HeadPose.Enabled,Is.EqualTo(posed),e.path+" pose metadata");
            }}finally{UnityEngine.Object.DestroyImmediate(donor);UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(actual);}
            Assert.That(identityPixels,Is.GreaterThan(50000));Assert.That(changed,Is.GreaterThan(1000),"The old generated heads must be a real negative control.");
            Debug.Log("[ACTION-HEAD-REGISTRATION] frames="+entries.Length+" approved pixels="+identityPixels+" changed source pixels="+changed+" hands and lower body preserved.");
        }
    }
}
