using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class AxeQRearPoseConfigurationTests
    {
        public static void AssertControlledClipUpgrade(string path)
        {
            string view=Path.GetFileNameWithoutExtension(path).Substring("Axe_Special_".Length),expected=File.ReadAllText(".phase-backups/AxeQRearClipsBefore_20261107_01/"+path);
            string Guid(int pose)=>Regex.Match(File.ReadAllText("Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_"+view+"_"+pose+".png.meta"),@"guid: ([a-f0-9]+)").Groups[1].Value;
            expected=expected.Replace(Guid(6),Guid(3)).Replace(Guid(7),Guid(4));
            Assert.That(File.ReadAllText(path),Is.EqualTo(expected),"Only the two existing sprite GUID substitutions are allowed; all timing/settings/events/bindings stay byte-identical.");
        }
        [TestCase("BackLeft")][TestCase("Back")][TestCase("BackRight")]
        public void RearQUsesExistingBackFacingRaiseAndStrikeWithIdenticalTiming(string view)
        {
            string path="Assets/Game/Art/Phase3Weapons_v001/Clips/Axe_Special_"+view+".anim";AssertControlledClipUpgrade(path);
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);var keys=AnimationUtility.GetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"));int[] order={0,3,4,4,4,2,2,0};Assert.That(keys.Length,Is.EqualTo(8));
            for(int i=0;i<8;i++){Assert.That(keys[i].value.name,Is.EqualTo("Axe_"+view+"_"+order[i]));Assert.That(keys[i].time,Is.EqualTo(i/8f*.5f).Within(.00001f));}Assert.That(clip.length,Is.EqualTo(.5f));
        }
    }
}
