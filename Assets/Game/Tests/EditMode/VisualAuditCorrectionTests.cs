using System.IO;
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class VisualAuditCorrectionTests
    {
        [Test] public void LateralWalkFeetTouchTheRegisteredGroundWithoutDetachedSourceMarks()
        {
            foreach(string direction in new[]{"Left","Right"})for(int f=0;f<8;f++){
                string file="Assets/Game/Art/Phase2PixelMotion/MotionFrames/Walk_"+direction+"_"+f+".png";
                var image=new Texture2D(2,2);
                try{
                    Assert.That(image.LoadImage(File.ReadAllBytes(file)),Is.True);var pixels=image.GetPixels32();
                    var seen=new bool[pixels.Length];int components=0,largest=0,bodyBottom=-1;
                    for(int i=0;i<pixels.Length;i++){
                        if(seen[i]||pixels[i].a==0)continue;components++;var queue=new System.Collections.Generic.List<int>{i};seen[i]=true;int bottom=image.height;
                        for(int n=0;n<queue.Count;n++){
                            int x=queue[n]%image.width,y=queue[n]/image.width;bottom=Math.Min(bottom,y);
                            for(int yy=Math.Max(0,y-1);yy<=Math.Min(image.height-1,y+1);yy++)for(int xx=Math.Max(0,x-1);xx<=Math.Min(image.width-1,x+1);xx++){
                                int k=yy*image.width+xx;if(!seen[k]&&pixels[k].a!=0){seen[k]=true;queue.Add(k);}
                            }
                        }
                        if(queue.Count>largest){largest=queue.Count;bodyBottom=bottom;}
                    }
                    Assert.That(bodyBottom,Is.EqualTo(20),file+" body must touch the existing ground pivot, not a mark below its feet.");
                    Assert.That(components,Is.EqualTo(1),file+" detached source mark remains.");
                }finally{UnityEngine.Object.DestroyImmediate(image);}
            }
        }
        [Test] public void WalkLeftHasNoFarSourceIslandAndTheBeforeControlExposesExactlyFourChangedPixels()
        {
            const string file="Assets/Game/Art/Phase2PixelMotion/MotionFrames/Walk_Left_2.png";
            var actual=new Texture2D(2,2);var before=new Texture2D(2,2);
            try{
                Assert.That(before.LoadImage(File.ReadAllBytes(".phase-backups/VisualAuditMotionIsland_20261105_01/"+file)),Is.True);
                // Preserve the original four-pixel correction proof at its historical
                // checkpoint. A later, independently tested grounding repair intentionally
                // re-registers the whole lateral walk pose.
                Assert.That(actual.LoadImage(File.ReadAllBytes(".phase-backups/VisualAuditProfileGrounding_20261107_01/"+file)),Is.True);
                // Compare both original PNG streams. alphaIsTransparency import expands RGB in
                // alpha-zero padding; that importer behavior is unrelated to the four source pixels.
                var old=before.GetPixels32();var current=actual.GetPixels32();int changed=0;
                Assert.That(actual.width,Is.EqualTo(before.width));Assert.That(actual.height,Is.EqualTo(before.height));
                for(int i=0;i<old.Length;i++)if(!old[i].Equals(current[i])){
                    changed++;Assert.That(i%actual.width,Is.EqualTo(3));Assert.That(i/actual.width,Is.InRange(34,37));Assert.That(old[i].a,Is.EqualTo(255));Assert.That(current[i].a,Is.Zero);
                }
                Assert.That(changed,Is.EqualTo(4),"Body, approved head, feet and all other pixels must remain identical.");
                Assert.That(actual.LoadImage(File.ReadAllBytes(file)),Is.True);
                for(int y=34;y<=37;y++)Assert.That(actual.GetPixel(3,y).a,Is.Zero,"The original detached mark must remain absent in the latest source.");
            }finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(actual);}
        }
        [Test] public void DefaultVolumeProfileContainsNoUnusableScriptSubassets()
        {
            Assert.That(AssetDatabase.GetScriptableObjectsWithMissingScriptCount("Assets/Settings/DefaultVolumeProfile.asset"),Is.Zero);
        }
        [Serializable]private sealed class ComponentRow{public string name,type,json;public long localId;}
        [Serializable]private sealed class RenderRows{public ComponentRow[] components;}
        [Test]public void RenderingRepairRetainsAllNineteenValidSubassetIdsTypesAndSettings()
        {
            var before=JsonUtility.FromJson<RenderRows>(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/render-residue-repair-20261105-01/before/render-detail.json"));
            Assert.That(before.components.Length,Is.EqualTo(19));var current=AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/DefaultVolumeProfile.asset");
            foreach(var row in before.components){
                var found=current.SingleOrDefault(c=>c!=null&&c.name==row.name&&c.GetType().FullName==row.type);
                Assert.That(found,Is.Not.Null,row.name);AssetDatabase.TryGetGUIDAndLocalFileIdentifier(found,out string guid,out long id);
                Assert.That(id,Is.EqualTo(row.localId),row.name);Assert.That(EditorJsonUtility.ToJson(found),Is.EqualTo(row.json),row.name);
            }
        }
    }
}
