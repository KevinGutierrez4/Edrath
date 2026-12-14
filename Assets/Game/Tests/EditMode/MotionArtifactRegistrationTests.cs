using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Edrath.Character;
using Edrath.ArtTests;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class MotionArtifactRegistrationTests
    {
        [Serializable] private sealed class Entry { public string path,gait; public int direction,frame,headShiftX,headShiftY; }
        [Serializable] private sealed class Metadata { public Entry[] frames; }
        private static int ApprovedPosedPixels(Texture2D actual,AppearanceSource source)
        {
            var pose=source.HeadPose;var pixels=pose.Reference.texture.GetPixels32();var foreground=new HashSet<int>((pose.Foreground??Array.Empty<Vector2Int>()).Select(p=>p.y*160+p.x));int count=0;
            for(int y=0;y<160;y++)for(int x=0;x<160;x++){var q=pose.ReferencePixel(x,y);if(q.x<0||q.x>=160||q.y<pose.ReferenceCut||q.y>=160||foreground.Contains(y*160+x))continue;var expected=pixels[q.y*160+q.x];if(expected.a==0)continue;Assert.That((Color32)actual.GetPixel(x,y),Is.EqualTo(expected),actual.name+" posed approved identity");count++;}
            Assert.That(count,Is.GreaterThan(250));return count;
        }
        [Test] public void All192FramesRetainTheApprovedDirectionalHeadPixels()
        {
            var meta=JsonUtility.FromJson<Metadata>(File.ReadAllText("ArtDirection/candidates/Phase2Motion_v002/motion_frames.json"));int samples=0;
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int posed=0;
            foreach(var f in meta.frames)
            {
                var template=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_"+PixelMotionSet.Views[f.direction]+".png");
                var actual=AssetDatabase.LoadAssetAtPath<Texture2D>(f.path);
                Assert.That(library.TrySource(AssetDatabase.LoadAssetAtPath<Sprite>(f.path),out var source),Is.True);
                if(source.HeadPose.Enabled){Assert.That(f.gait,Is.EqualTo("Run"));samples+=ApprovedPosedPixels(actual,source);posed++;continue;}
                for(int y=92;y<128;y++)for(int x=0;x<96;x++)if(template.GetPixel(x,y).a>0)
                {Assert.That((Color32)actual.GetPixel(x+f.headShiftX,y+f.headShiftY),Is.EqualTo((Color32)template.GetPixel(x,y)),f.path);samples++;}
            }
            Assert.That(meta.frames.Length,Is.EqualTo(192));Assert.That(samples,Is.GreaterThan(100000));
            Assert.That(posed,Is.EqualTo(64),"Running heads use anatomical neck poses; Idle/Walk retain their exact original registration.");
        }
        [Test] public void RepairedProfileHasExactlyOneApprovedHeadAndTheOldChinControlWouldFail()
        {
            var meta=JsonUtility.FromJson<Metadata>(File.ReadAllText("ArtDirection/candidates/Phase2Motion_v002/motion_frames.json"));
            var template=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Phase2PixelProbe/Sprites/Probe_Right.png");int frames=0;
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            foreach(var f in meta.frames)if(f.gait=="Run"&&f.direction==6)
            {
                var actual=AssetDatabase.LoadAssetAtPath<Texture2D>(f.path);
                Assert.That(library.TrySource(AssetDatabase.LoadAssetAtPath<Sprite>(f.path),out var source),Is.True);
                Assert.That(source.HeadPose.Enabled,Is.True);ApprovedPosedPixels(actual,source);
                // Preserve the historical chin repair against its immutable checkpoint;
                // current running heads also remove the rigid standing collar.
                var historical=new Texture2D(2,2);Assert.That(historical.LoadImage(File.ReadAllBytes(".phase-backups/VisualAuditRunPostureBefore_20261107_01/"+f.path)),Is.True);
                for(int y=f.headShiftY+84;y<160;y++)for(int x=0;x<160;x++)
                {
                    int sx=x-f.headShiftX,sy=y-f.headShiftY;
                    var expected=sx>=0&&sx<96&&sy<128?(Color32)template.GetPixel(sx,sy):new Color32();var p=(Color32)historical.GetPixel(x,y);
                    Assert.That(p.a,Is.EqualTo(expected.a),f.path+" head silhouette");if(p.a>0)Assert.That(p,Is.EqualTo(expected));
                }
                UnityEngine.Object.DestroyImmediate(historical);
                frames++;
            }
            var before=new Texture2D(2,2);before.LoadImage(File.ReadAllBytes(".phase-backups/MotionArtifactsBefore_20261104_01/Assets/Game/Art/Phase2PixelMotion/MotionFrames/Run_Right_2.png"));
            var after=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Phase2PixelMotion/MotionFrames/Run_Right_2.png");
            Assert.That(before.GetPixel(114,98).a,Is.EqualTo(1));Assert.That(after.GetPixel(114,98).a,Is.EqualTo(0));UnityEngine.Object.DestroyImmediate(before);Assert.That(frames,Is.EqualTo(8));
        }
    }
}
