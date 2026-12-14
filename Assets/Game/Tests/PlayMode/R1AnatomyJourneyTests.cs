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
    public sealed class R1AnatomyJourneyTests:WeaponJourneyFixture
    {
        [UnityTest,Timeout(180000)]public IEnumerator OriginalAndShirtRenderAllThreeActualFrontClipsAndRelatedAxePoses()
        {
            string folder="Docs/DevelopmentRoadmap/Phase2Review/R1Correction/Evidence/play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var rows=new List<string>();
            Equip(WeaponKind.Axe);actor.enabled=false;avatar.enabled=false;combat.enabled=false;combat.World.ClearTransients();combat.World.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();appearance.enabled=false;var hands=actor.GetComponent<WeaponHandSockets>();hands.enabled=false;
            var bridge=actor.GetComponent<WeaponAnimationBridge>();bridge.enabled=false;rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            for(int look=0;look<2;look++){
                appearance.Apply(new CharacterIdentity{Upper=look});
                foreach(string move in new[]{"Basic","Strong","Special"})for(int slot=0;slot<8;slot++){
                    View(0);avatar.Animator.enabled=true;string state="Axe_"+move+"_Front";avatar.Animator.Play(Animator.StringToHash("Base Layer."+state),0,(slot+.1f)/8);avatar.Animator.Update(0);avatar.Animator.enabled=false;
                    appearance.Present();hands.Present();Assert.That(hands.Embedded,Is.True);Assert.That(hands.WeaponRenderer.enabled,Is.False);Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));
                    yield return new WaitForEndOfFrame();Capture("look"+look+"-"+state+"-slot"+slot);rows.Add("look="+look+" state="+state+" slot="+slot+" source="+avatar.Portrait.sprite.name+" clip-sampling=true combat-input=false");
                }
                for(int d=0;d<8;d++)for(int pose=0;pose<8;pose++){
                    View(d);avatar.Animator.enabled=false;var source=bridge.Visuals.Pose(WeaponKind.Axe,d,pose);avatar.Portrait.sprite=source;appearance.Present();hands.Present();yield return new WaitForEndOfFrame();Capture("look"+look+"-"+source.name);rows.Add("look="+look+" source="+source.name+" direct-source=true");
                }
            }
            File.WriteAllLines(folder+"/index.txt",rows);Assert.That(rows.Count,Is.EqualTo(176));Debug.Log("[R1-ANATOMY-WORLD] "+folder+" 48 real-clip samples and128 direct-pose samples. Not176 combat activations.");
            void View(int d){rig.Output.transform.position=origin+Quaternion.Euler(0,-45*d,0)*Vector3.forward*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);}
            void Capture(string name){File.WriteAllBytes(folder+"/"+name+"-composite.png",appearance.CompositeSprite.texture.EncodeToPNG());var prev=RenderTexture.active;var camera=rig.Output;camera.Render();var target=camera.targetTexture;var shot=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);try{RenderTexture.active=target;shot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);shot.Apply();File.WriteAllBytes(folder+"/"+name+"-world.png",shot.EncodeToPNG());}finally{RenderTexture.active=prev;Object.Destroy(shot);}}
        }
    }
}
#endif
