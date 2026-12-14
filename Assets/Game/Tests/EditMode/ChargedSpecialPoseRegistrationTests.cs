using System;
using System.IO;
using System.Linq;
using Edrath.Character;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class ChargedSpecialPoseRegistrationTests
    {
        [Serializable]private sealed class Registration{public int dx,dy,referenceCut;}
        [Serializable]private sealed class Next{public float[] head,neck;public int cut;}
        [Serializable]private sealed class Entry{public string name,path,reference,candidate;public Registration registration;public Next next;public int approvedPixels;}
        [Serializable]private sealed class Report{public Entry[] entries;}
        [TestCase("Front")][TestCase("Back")]
        public void RaisedStaffRetainsOneApprovedHeadAtTheActualNeckAndTheOriginalBody(string view)
        {
            var e=JsonUtility.FromJson<Report>(File.ReadAllText("Docs/Verification/ChargedSpecial/head-candidate-20261107-02/registration.json")).entries.Single(r=>r.name=="Staff_"+view+"_3");
            var image=new Texture2D(2,2);var donor=new Texture2D(2,2);var before=new Texture2D(2,2);
            try{
                bool neckUpgrade=WeaponNeckIntegrityTests.Upgraded(e.path);if(neckUpgrade)WeaponNeckIntegrityTests.AssertControlledUpgrade(e.path);
                string inspected=neckUpgrade?WeaponNeckIntegrityTests.Before+e.path:e.path;
                Assert.That(File.ReadAllBytes(inspected),Is.EqualTo(File.ReadAllBytes(e.candidate)),"Preserved raised-head repair must match its original inspected registration");
                Assert.That(File.ReadAllBytes(e.path+".meta"),Is.EqualTo(File.ReadAllBytes(".phase-backups/ChargedSpecialBefore_20261107_01/"+e.path+".meta")),"Import, pivot and GUID unchanged");
                image.LoadImage(File.ReadAllBytes(inspected));donor.LoadImage(File.ReadAllBytes(e.reference));before.LoadImage(File.ReadAllBytes(".phase-backups/ChargedSpecialBefore_20261107_01/"+e.path));var current=image.GetPixels32();var old=before.GetPixels32();var reference=donor.GetPixels32();int count=0;
                for(int y=e.registration.referenceCut;y<donor.height;y++)for(int x=0;x<donor.width;x++){var p=reference[y*donor.width+x];if(p.a==0)continue;Assert.That(current[(y+e.registration.dy)*image.width+x+e.registration.dx],Is.EqualTo(p),"Approved head at actual neck "+x+","+y);count++;}
                Assert.That(count,Is.EqualTo(e.approvedPixels));for(int y=0;y<98;y++)for(int x=0;x<image.width;x++)Assert.That(current[y*image.width+x],Is.EqualTo(old[y*image.width+x]),"Protected lower body");
                if(!neckUpgrade){var source=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary").Sources.Single(s=>s.Sprite.name==e.name);Assert.That(source.Head,Is.EqualTo(new Vector2(e.next.head[0],e.next.head[1])));Assert.That(source.Cut,Is.EqualTo(e.next.cut));Assert.That(source.Neck,Is.EqualTo(new Vector2(e.next.neck[0],e.next.neck[1])));}
            }finally{UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(donor);UnityEngine.Object.DestroyImmediate(before);}
        }
        [Test]public void EveryOtherWeaponPoseAndAllClipAndImportFilesRemainByteIdentical()
        {
            const string root="Assets/Game/Art/Phase3Weapons_v001/",backup=".phase-backups/ChargedSpecialBefore_20261107_01/";int protectedFiles=0;
            foreach(var file in Directory.GetFiles(root,"*",SearchOption.AllDirectories)){
                string path=file.Replace('\\','/');if(path.EndsWith("/poses.json")||path.EndsWith("/Staff_Front_3.png")||path.EndsWith("/Staff_Back_3.png"))continue;
                if(R1AnatomyTests.IsR1(path)){R1AnatomyTests.AssertControlledR1();protectedFiles++;continue;}
                if(AnatomyCervicalTests.Controlled(path)){AnatomyCervicalTests.AssertControlled(path);protectedFiles++;continue;}
                if(AnatomyWeaponJawTests.Controlled(path)){AnatomyWeaponJawTests.AssertControlled(path);protectedFiles++;continue;}
                if(WeaponNeckIntegrityTests.Upgraded(path)){WeaponNeckIntegrityTests.AssertControlledUpgrade(path);protectedFiles++;continue;}
                if(path.EndsWith("/Axe_Special_BackLeft.anim")||path.EndsWith("/Axe_Special_Back.anim")||path.EndsWith("/Axe_Special_BackRight.anim")){AxeQRearPoseConfigurationTests.AssertControlledClipUpgrade(path);protectedFiles++;continue;}
                Assert.That(File.ReadAllBytes(path),Is.EqualTo(File.ReadAllBytes(backup+path)),path);protectedFiles++;
            }Assert.That(protectedFiles,Is.GreaterThan(600));
        }
    }
}
