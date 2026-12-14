using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class WeaponNeckIntegrityTests
    {
        public const string Before=".phase-backups/NeckIntegrityBefore_20261108_01/";
        public const string Registration="Docs/Verification/NeckIntegrity/candidate-20261108-01/registration.json";
        [Serializable]public sealed class Shift{public int dx,dy;}
        [Serializable]public sealed class Point{public int x,y;}
        [Serializable]public sealed class Pose{public int cosMicros,sinMicros,referenceCut;public string reference;public int[] pivot,referencePivot;public Point[] foreground;}
        [Serializable]public sealed class Next{public float[] head,neck;public int cut;}
        [Serializable]public sealed class Entry{public string name,path,candidate,reference;public int referenceCut;public Shift old;public Pose pose;public Next next;}
        [Serializable]public sealed class Report{public Entry[] entries;}
        public static Entry[] Entries()=>JsonUtility.FromJson<Report>(File.ReadAllText(AnatomyForegroundTests.Evidence(Registration))).entries;
        public static bool Upgraded(string path)=>Entries().Any(e=>e.path==path);
        public static void AssertControlledUpgrade(string path)
        {
            var e=Entries().Single(r=>r.path==path);
            bool jaw=AnatomyWeaponJawTests.Controlled(path);if(jaw)AnatomyWeaponJawTests.AssertControlled(path);
            string inspected=jaw?AnatomyWeaponJawTests.Before+path:path;
            if(!jaw)AnatomyWeaponJawTests.VerifyWeaponRevision(path,e.candidate);
            else Assert.That(File.ReadAllBytes(inspected),Is.EqualTo(File.ReadAllBytes(AnatomyForegroundTests.Evidence(e.candidate))),"Historical neck registration independently preserved "+path);
            Assert.That(File.ReadAllBytes(path+".meta"),Is.EqualTo(File.ReadAllBytes(Before+path+".meta")),"GUID/pivot/import retained");
        }
        [Test]public void RegisteredHeadsKeepEveryOtherBodyHandAndWeaponPixelAndTheApprovedHeadIdentity()
        {
            var entries=Entries();Assert.That(entries.Length,Is.EqualTo(55));int bodyPixels=0,headPixels=0,changes=0;
            var oldTexture=new Texture2D(2,2);var reference=new Texture2D(2,2);var texture=new Texture2D(2,2);
            try{foreach(var e in entries){
                AssertControlledUpgrade(e.path);oldTexture.LoadImage(File.ReadAllBytes(Before+e.path));reference.LoadImage(File.ReadAllBytes(e.reference));texture.LoadImage(File.ReadAllBytes(AnatomyWeaponJawTests.Controlled(e.path)?AnatomyWeaponJawTests.Before+e.path:AnatomyForegroundTests.Evidence(e.candidate)));
                int w=texture.width,h=texture.height,rw=reference.width;var old=oldTexture.GetPixels32();var actual=texture.GetPixels32();var donor=reference.GetPixels32();var mask=new HashSet<int>();
                for(int y=e.referenceCut;y<reference.height;y++)for(int x=0;x<rw;x++)if(donor[y*rw+x].a!=0)mask.Add((y+e.old.dy)*w+x+e.old.dx);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                    int i=y*w+x;bool body=old[i].a!=0&&!mask.Contains(i);if(body){Assert.That(actual[i],Is.EqualTo(old[i]),e.name+" original body/weapon "+x+","+y);bodyPixels++;continue;}
                    double dx=x-e.pose.pivot[0],dy=y-e.pose.pivot[1];int sx=(int)Math.Floor((e.pose.cosMicros*dx+e.pose.sinMicros*dy)/1e6+e.pose.referencePivot[0]+.5),sy=(int)Math.Floor((-e.pose.sinMicros*dx+e.pose.cosMicros*dy)/1e6+e.pose.referencePivot[1]+.5);
                    Color32 expected=sx>=0&&sx<rw&&sy>=e.referenceCut&&sy<reference.height?donor[sy*rw+sx]:new Color32();
                    Assert.That(actual[i],Is.EqualTo(expected),e.name+" canonical head or cleared old head "+x+","+y);if(expected.a!=0)headPixels++;if(!actual[i].Equals(old[i]))changes++;
                }
                int support=(e.pose.pivot[1]-1)*w+e.pose.pivot[0];Assert.That(old[support].a,Is.EqualTo(255),e.name+" actual source neck support");Assert.That(mask.Contains(support),Is.False,"Support must be torso, not old head");
                // Raised forearms/collar may legitimately occlude the first few
                // neck rows. Measure the mapped neck boundary, not a fixed box
                // around a pivot hidden behind those preserved foreground pixels.
                int contacts=0;for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
                    int i=y*w+x;if(actual[i].a==0||old[i].a!=0&&!mask.Contains(i))continue;
                    double dx=x-e.pose.pivot[0],dy=y-e.pose.pivot[1];int sy=(int)Math.Floor((-e.pose.sinMicros*dx+e.pose.cosMicros*dy)/1e6+e.pose.referencePivot[1]+.5);if(sy<e.referenceCut||sy>=e.referenceCut+8)continue;
                    for(int yy=-1;yy<=1;yy++)for(int xx=-1;xx<=1;xx++){int k=(y+yy)*w+x+xx;if(actual[k].a!=0&&old[k].a!=0&&!mask.Contains(k))contacts++;}
                }
                Assert.That(contacts,Is.GreaterThan(1),e.name+" canonical neck needs multiple contacts to original torso");
            }}finally{UnityEngine.Object.DestroyImmediate(oldTexture);UnityEngine.Object.DestroyImmediate(reference);UnityEngine.Object.DestroyImmediate(texture);}
            Assert.That(bodyPixels,Is.GreaterThan(100000));Assert.That(headPixels,Is.GreaterThan(20000));Assert.That(changes,Is.GreaterThan(5000),"Baseline must be a real negative control");
        }
        [Test]public void RuntimeHeadAndNeckUseTheSamePoseWhileAllOtherAnatomicalLandmarksStayIdentical()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var visual=Resources.Load<WeaponVisualSet>("WeaponVisualSet");int changed=0;
            foreach(var e in Entries()){
                var source=library.Sources.Single(s=>s.Sprite.name==e.name);Assert.That(source.HeadPose.Enabled,Is.True,e.name);var p=source.HeadPose;
                // Side-view bow poses translate the intact head with the new stance.
                int offset=e.name.StartsWith("Bow_",StringComparison.Ordinal) ? Mathf.RoundToInt(source.Sprite.rect.width-2*e.next.head[0]) : 0;
                Assert.That(source.Head.x,Is.EqualTo(e.next.head[0]+offset).Within(.001f),e.name);
                Assert.That(p.Pivot,Is.EqualTo(new Vector2Int(e.pose.pivot[0]+offset,e.pose.pivot[1])),e.name);Assert.That(source.Neck,Is.EqualTo((Vector2)p.Pivot));Assert.That(source.Cut,Is.EqualTo(e.next.cut));
                Assert.That(p.ReferencePixel(p.Pivot.x,p.Pivot.y),Is.EqualTo(new Vector2Int(e.pose.referencePivot[0],e.pose.referencePivot[1])));Assert.That(p.CosMicros,Is.EqualTo(e.pose.cosMicros));Assert.That(p.SinMicros,Is.EqualTo(e.pose.sinMicros));Assert.That(AssetDatabase.GetAssetPath(p.Reference),Is.EqualTo(e.reference));
                Assert.That(visual.HeadLandmarks[Array.IndexOf(visual.Poses,source.Sprite)],Is.EqualTo(source.Head));changed++;
            }Assert.That(changed,Is.EqualTo(55));
        }
        [Test]public void LegacyFaceAndHairFollowTheRegisteredHeadAndCannotRepaintForegroundBody()
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");int compared=0;
            using(var cache=new LegacyCosmeticSpriteCache()){
                cache.SetIdentity(new CharacterIdentity{HairStyle=1,HairColor=2,Eyes=1,Face=2});
                foreach(var e in Entries()){
                    var source=library.Sources.Single(s=>s.Sprite.name==e.name);var pose=source.HeadPose;Assert.That(pose.Enabled,Is.True,e.name);var original=source.Sprite.texture.GetPixels32();var actual=cache.Resolve(source.Sprite,source.Direction).texture.GetPixels32();var donor=cache.Resolve(pose.Reference,source.Direction).texture.GetPixels32();var canonical=pose.Reference.texture.GetPixels32();int w=(int)source.Sprite.rect.width,rw=(int)pose.Reference.rect.width;var foreground=new HashSet<int>(pose.Foreground.Select(p=>p.y*w+p.x));
                    for(int y=0;y<source.Sprite.rect.height;y++)for(int x=0;x<w;x++){int i=y*w+x;if(foreground.Contains(i)){Assert.That(actual[i],Is.EqualTo(original[i]));continue;}var p=pose.ReferencePixel(x,y);if(p.x<0||p.x>=rw||p.y<pose.ReferenceCut||p.y>=pose.Reference.rect.height)continue;int k=p.y*rw+p.x;if(canonical[k].a!=0||donor[k].a!=0){Assert.That(actual[i],Is.EqualTo(donor[k]),e.name+" customized pose "+x+","+y);compared++;}}
                }
            }Assert.That(compared,Is.GreaterThan(20000));
        }
    }
}
