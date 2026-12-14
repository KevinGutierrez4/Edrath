using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
        private IEnumerator AnatomySourceJourney(ProtagonistController actor,ThirdPersonCameraRig rig,WeaponCombat combat)
        {
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var bridge=actor.GetComponent<WeaponAnimationBridge>();var brain=rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            var expected=AnatomyNativeCases.Rows.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Select(line=>line.Trim().Split(' ')).ToDictionary(p=>p[0],p=>p[1]);var checks=new List<string>();
            foreach(var e in expected){var source=library.Sources.Single(s=>s.Sprite.name==e.Key);var pixels=source.Sprite.texture.GetPixels32();var bytes=new byte[pixels.Length*4];for(int i=0;i<pixels.Length;i++){var p=pixels[i];if(p.a==0)continue;bytes[i*4]=p.r;bytes[i*4+1]=p.g;bytes[i*4+2]=p.b;bytes[i*4+3]=p.a;}string actual;using(var sha=SHA256.Create())actual=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();Add("Anatomy built source "+e.Key,actual==e.Value,"Complete opaque source pixels in real player, expected="+e.Value+" actual="+actual);checks.Add(e.Key+" "+actual);}
            Add("Anatomy reviewed source count",expected.Count==185,"Nine cervical registrations,13 foreign-face restorations,163 guarded jaw masks.");File.WriteAllLines(Path.Combine(directory,"anatomy-source-hashes.txt"),checks);
            bool motorOn=actor.enabled,avatarOn=avatar.enabled,animatorOn=avatar.Animator.enabled,appearanceOn=appearance.enabled,handsOn=hands.enabled,bridgeOn=bridge.enabled,combatOn=combat.enabled,worldOn=combat.World.enabled,rigOn=rig.enabled,brainOn=brain.enabled;
            var identity=appearance.Identity.Copy();var equipped=combat.Equipped;var cameraPosition=rig.Output.transform.position;var cameraRotation=rig.Output.transform.rotation;var trace=new List<string>();
            try{
                combat.World.ClearTransients();combat.World.enabled=false;combat.enabled=false;actor.enabled=false;avatar.enabled=false;avatar.Animator.enabled=false;appearance.enabled=false;hands.enabled=false;bridge.enabled=false;rig.enabled=false;brain.enabled=false;
                var focus=library.Sources.Where(s=>expected.ContainsKey(s.Sprite.name)&&!s.EmbeddedWeapon||s.EmbeddedWeapon&&s.Sprite.name.EndsWith("_0")).OrderBy(s=>s.Sprite.name).ToArray();
                var looks=new[]{new CharacterIdentity(),new CharacterIdentity{Upper=1},new CharacterIdentity{HairStyle=4,HairColor=3,Upper=3,Lower=2,Cape=1,Scarf=1,Accessory=2}};
                for(int look=0;look<looks.Length;look++){
                    bool valid=true;appearance.Apply(looks[look]);foreach(var source in focus){
                        bool equippedOk=true;if(source.EmbeddedWeapon)equippedOk=combat.TryEquip((WeaponKind)Enum.Parse(typeof(WeaponKind),source.Sprite.name.Split('_')[0]));
                        rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,-45*source.Direction,0)*Vector3.forward*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);avatar.Present(0);avatar.Portrait.sprite=source.Sprite;appearance.Present();hands.Present();if(!source.EmbeddedWeapon)hands.WeaponRenderer.enabled=false;
                        yield return new WaitForEndOfFrame();string tag="anatomy-look"+look+"-"+source.Sprite.name;CaptureScreen(tag);File.WriteAllBytes(Path.Combine(directory,tag+"-composite.png"),appearance.CompositeSprite.texture.EncodeToPNG());trace.Add(tag+" source="+source.Sprite.name+" direct-pose=true combat-input=false embedded="+source.EmbeddedWeapon+" equipped="+equippedOk+" held="+hands.WeaponRenderer.enabled);
                        valid&=equippedOk&&!hands.WeaponRenderer.enabled&&actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon")==1;
                    }
                    Add("Anatomy native visual sample group "+look,valid&&focus.Length==45&&avatar.Portrait.sprite!=null,"45 actual player renders:13 corrected unarmed actions/movement and32 equipment views; static diagnostic sampling, not45 combat activations.");
                }
            }finally{
                File.WriteAllLines(Path.Combine(directory,"anatomy-visual-trace.txt"),trace);combat.TryEquip(equipped);appearance.Apply(identity);actor.enabled=motorOn;avatar.enabled=avatarOn;avatar.Animator.enabled=animatorOn;appearance.enabled=appearanceOn;hands.enabled=handsOn;bridge.enabled=bridgeOn;combat.enabled=combatOn;combat.World.enabled=worldOn;rig.Output.transform.SetPositionAndRotation(cameraPosition,cameraRotation);rig.enabled=rigOn;brain.enabled=brainOn;avatar.Present(0);appearance.Present();hands.Present();
            }
        }
    }
}
