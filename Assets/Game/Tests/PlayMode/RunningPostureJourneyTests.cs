#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class RunningPostureJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Sample{public string file,sprite,equipment;public int look,direction,frame;public bool headPose,held;public float gripError;}
        [Serializable]private sealed class Report{public string utc,scope;public bool corrected;public List<Sample> entries=new List<Sample>();}
        [UnityTest]public IEnumerator EveryRunningPoseRendersWithAttachedHeadAndExistingHandsBeforeAndAfterCorrection()
        {
            string folder="Docs/VisualAuditAndCamera/Evidence/run-posture-play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            actor.enabled=avatar.enabled=false;avatar.Animator.speed=0;var appearance=actor.GetComponent<CharacterAppearance>();appearance.enabled=false;
            actor.GetComponent<WeaponAnimationBridge>().enabled=false;rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            var hands=actor.GetComponent<WeaponHandSockets>();var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");
            bool corrected=library.Sources.Where(s=>s.Sprite.name.StartsWith("Run_")).All(s=>s.HeadPose.Enabled);
            var report=new Report{utc=DateTime.UtcNow.ToString("O"),scope="Exact Animator diagnostic frames, not repeated attacks. Room geometry retained; source pixels and camera buffer captured unretouched.",corrected=corrected};
            foreach(int look in new[]{0,1})foreach(int equipment in corrected?new[]{-1,0,1,2,3}:new[]{-1,0}){
                appearance.Apply(look==0?new CharacterIdentity():new CharacterIdentity{HairStyle=5,Upper=4,Lower=2,Gloves=2,Cape=1});
                if(equipment>=0){combat.enabled=true;Equip((WeaponKind)equipment);}else{combat.World.ClearTransients();combat.enabled=false;}
                for(int d=0;d<8;d++)for(int frame=0;frame<8;frame++){
                    rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,180-d*45,0)*Vector3.back*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);avatar.Present(0);
                    string name="Run_"+PixelMotionSet.Views[d]+"_"+frame;avatar.Animator.Play(Animator.StringToHash("Base Layer."+PixelMotionSet.State(PixelGait.Run,d)),0,(frame+.1f)/8);avatar.Animator.Update(0);
                    Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();yield return new WaitForEndOfFrame();
                    float error=equipment>=0?Vector3.Distance(hands.GripWorldPosition(),hands.WeaponRenderer.transform.parent.position):0;
                    Assert.That(hands.WeaponRenderer.enabled,Is.EqualTo(equipment>=0));Assert.That(error,Is.LessThan(.001f));
                    var camera=rig.Output;camera.Render();var previous=RenderTexture.active;string file="look"+look+"-"+(equipment<0?"Unarmed":((WeaponKind)equipment).ToString())+"-"+name+".png";
                    try{RenderTexture.active=camera.targetTexture;var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+file,image.EncodeToPNG());Object.Destroy(image);}finally{RenderTexture.active=previous;}
                    report.entries.Add(new Sample{file=file,sprite=name,equipment=equipment<0?"Unarmed":((WeaponKind)equipment).ToString(),look=look,direction=d,frame=frame,headPose=corrected,held=hands.WeaponRenderer.enabled,gripError=error});
                }
            }
            Assert.That(report.entries.Count,Is.EqualTo(corrected?640:256));File.WriteAllText(folder+"/index.json",JsonUtility.ToJson(report,true));Debug.Log("[RUN-POSTURE-RENDERS] "+folder+" samples="+report.entries.Count+" corrected="+corrected);
        }
    }
}
#endif
