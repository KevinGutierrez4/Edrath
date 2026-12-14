#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class AxeQRearPoseJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Row{public string file,sprite,state;public int look,direction;public float phase,pitch;public bool expected,upright,embedded;}
        [Serializable]private sealed class Report{public string utc;public List<Row> rows=new List<Row>();public int activations,hits,bad;}
        [UnityTest,Timeout(180000)]public IEnumerator RealSpecialRendersAllEightViewsAtUserPitchAndKeepsBackFacingBody()
        {
            string folder="Docs/Verification/AxeQPose/play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var report=new Report{utc=DateTime.UtcNow.ToString("O")};var target=Target(Vector3.forward*1.3f,50);var appearance=actor.GetComponent<CharacterAppearance>();var hand=actor.GetComponent<WeaponHandSockets>();var camera=rig.Output;camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;actor.BindInput(null,null);Equip(WeaponKind.Axe);
            try{for(int look=0;look<2;look++){
                while(combat.SpecialRemaining(Time.time)>0)yield return null;vitals.RestoreAtRest();target.Vitals.RestoreAtRest();appearance.Apply(look==0?new CharacterIdentity():new CharacterIdentity{Lower=4,Footwear=1,Scarf=1,Belt=2,Mark=1});actor.Teleport(origin,Quaternion.identity);int activations=combat.Activations;
                Assert.That(combat.TryUse(WeaponMove.Special,actor.transform.forward,Time.time),Is.True);report.activations++;
                foreach(float phase in new[]{.15f,.35f,.75f}){
                    while(actions.NormalizedTime<phase&&actions.Busy)yield return null;Assert.That(actions.Busy,Is.True,"Actual attack phase required");float timeScale=Time.timeScale;Time.timeScale=0;
                    try{yield return new WaitForEndOfFrame();foreach(float pitch in new[]{17f,38f})for(int d=0;d<8;d++){
                        var horizontal=Quaternion.Euler(0,-45*d,0)*Vector3.forward;camera.transform.position=origin+Vector3.up*.9f+horizontal*4.5f+Vector3.up*(4.5f*Mathf.Tan(pitch*Mathf.Deg2Rad));camera.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);appearance.Present();hand.Present();
                        bool rear=d>=3&&d<=5;int slot=Mathf.Min(7,Mathf.FloorToInt(actions.NormalizedTime*8+.0001f));int[] next=rear?new[]{0,3,4,4,4,2,2,0}:new[]{0,6,7,7,7,2,2,0};string expected="Axe_"+PixelMotionSet.Views[d]+"_"+next[slot],file="look"+look+"-d"+d+"-phase"+Mathf.RoundToInt(phase*100)+"-pitch"+pitch+".png";
                        bool correct=avatar.DirectionIndex==d&&avatar.Portrait.sprite.name==expected;if(!correct)report.bad++;report.rows.Add(new Row{file=file,sprite=avatar.Portrait.sprite.name,state=avatar.CurrentState,look=look,direction=d,phase=actions.NormalizedTime,pitch=pitch,expected=correct,upright=Vector3.Dot(avatar.Portrait.transform.up,Vector3.up)>.999f,embedded=hand.Embedded&&!hand.WeaponRenderer.enabled});
                        var previous=RenderTexture.active;camera.Render();var rt=camera.targetTexture;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);try{RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+file,image.EncodeToPNG());}finally{RenderTexture.active=previous;Object.Destroy(image);}
                    }}finally{Time.timeScale=timeScale;}
                }
                yield return Complete();Assert.That(combat.Activations,Is.EqualTo(activations+1));Assert.That(target.Hits,Is.EqualTo(1));Assert.That(target.DefenseBreaks,Is.EqualTo(1));report.hits+=target.Hits;
            }}finally{Time.timeScale=1;File.WriteAllText(folder+"/trace.json",JsonUtility.ToJson(report,true));}
            Assert.That(report.rows.Count,Is.EqualTo(96));Assert.That(report.bad,Is.Zero,"Rear Q must use back-facing raise/strike; all other view slots retained. "+folder);Assert.That(report.rows.TrueForAll(r=>r.upright&&r.embedded),Is.True);Debug.Log("[AXE-Q-REAR-VISUAL] "+folder+" two real attacks,96 frozen pose-view renders at17/38degrees; no repeated attacks fabricated.");
        }
    }
}
#endif
