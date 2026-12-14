using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Player;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        private IEnumerator R1AnatomyJourney(ProtagonistController actor,ThirdPersonCameraRig rig,WeaponCombat combat)
        {
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var bridge=actor.GetComponent<WeaponAnimationBridge>();var brain=rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            bool motorOn=actor.enabled,avatarOn=avatar.enabled,animatorOn=avatar.Animator.enabled,appearanceOn=appearance.enabled,handsOn=hands.enabled,bridgeOn=bridge.enabled,combatOn=combat.enabled,worldOn=combat.World.enabled,rigOn=rig.enabled,brainOn=brain.enabled;
            var identity=appearance.Identity.Copy();var equipped=combat.Equipped;var cameraPosition=rig.Output.transform.position;var cameraRotation=rig.Output.transform.rotation;var rows=new List<string>();
            try{
                Add("R1 native Axe equipped",combat.TryEquip(WeaponKind.Axe),"Real equipment selection before diagnostic clip sampling; previous weapon restored afterwards.");
                combat.World.ClearTransients();combat.World.enabled=false;combat.enabled=false;actor.enabled=false;avatar.enabled=false;appearance.enabled=false;hands.enabled=false;bridge.enabled=false;rig.enabled=false;brain.enabled=false;
                var source=bridge.Visuals.Pose(WeaponKind.Axe,0,0).texture;var pixels=source.GetPixels32();var reference=avatar.Motion.Frame(PixelGait.Idle,0,0).texture;var donor=reference.GetPixels32();int face=0;bool exact=true,seam=true;for(int y=110;y<160;y++)for(int x=0;x<160;x++)if(donor[y*160+x].a!=0){face++;exact&=pixels[y*256+x+50].Equals(donor[y*160+x]);}
                int widest=0;for(int y=99;y<=107;y++){int width=0;for(int x=116;x<=142;x++){var p=pixels[y*256+x];uint c=(uint)(p.r<<16|p.g<<8|p.b);if(p.a!=0&&(c==0x704b43||c==0xa8755f||c==0xcea184||c==0xedc8a0))width++;}widest=Math.Max(widest,width);}
                for(int y=99;y<=109;y++)seam&=pixels[y*256+129].a==255;
                Add("R1 native exact approved545 face",exact&&face==545,"Built texture, canonical neutral head, same(+50,0) registration; opaque pixels="+face);
                Add("R1 native single-jaw neckline",widest<=9,"Built source rows99..107, maximum skin width="+widest+"; original widest22.");
                Add("R1 native continuous neck",seam,"Built texture medial neck corridor99..109 stays opaque.");
                for(int look=0;look<2;look++){
                    appearance.Apply(new CharacterIdentity{Upper=look});
                    foreach(string move in new[]{"Basic","Strong","Special"}){
                        bool valid=true,seenR1=false;
                        for(int slot=0;slot<8;slot++){
                            rig.Output.transform.position=actor.transform.position+Vector3.forward*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);avatar.Present(0);
                            avatar.Animator.enabled=true;string state="Axe_"+move+"_Front";avatar.Animator.Play(Animator.StringToHash("Base Layer."+state),0,(slot+.1f)/8);avatar.Animator.Update(0);avatar.Animator.enabled=false;appearance.Present();hands.Present();
                            seenR1|=avatar.Portrait.sprite.name=="Axe_Front_0";valid&=avatar.Portrait.sprite.name.StartsWith("Axe_Front_")&&hands.Embedded&&!hands.WeaponRenderer.enabled&&actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon")==1;
                            yield return new WaitForEndOfFrame();string file="r1-look"+look+"-"+move+"-slot"+slot;CaptureScreen(file);File.WriteAllBytes(Path.Combine(directory,file+"-composite.png"),appearance.CompositeSprite.texture.EncodeToPNG());rows.Add(file+" source="+avatar.Portrait.sprite.name+" clip-sampling=true combat-input=false");
                        }
                        Add("R1 native clip "+move+" look"+look,valid&&seenR1,"Eight actual Animator clip slots, original or shirt, no duplicate prop. Other uncorrected anatomical poses are retained for human review.");
                    }
                }
                File.WriteAllLines(Path.Combine(directory,"r1-clip-trace.txt"),rows);
            }finally{
                combat.TryEquip(equipped);appearance.Apply(identity);actor.enabled=motorOn;avatar.enabled=avatarOn;avatar.Animator.enabled=animatorOn;appearance.enabled=appearanceOn;hands.enabled=handsOn;bridge.enabled=bridgeOn;combat.enabled=combatOn;combat.World.enabled=worldOn;rig.Output.transform.SetPositionAndRotation(cameraPosition,cameraRotation);rig.enabled=rigOn;brain.enabled=brainOn;avatar.Present(0);appearance.Present();hands.Present();
            }
        }
    }
}
