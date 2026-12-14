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
    public sealed class ChargedSpecialJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Shot{public string file,source,weapon;public int look,direction,pose;}
        [Serializable]private sealed class Gallery{public string utc;public List<Shot> entries=new List<Shot>();}
        [UnityTest,Timeout(240000)]public IEnumerator ActualEmbeddedPosesRenderWithOriginalAndObservedUserAppearance()
        {
            string folder="Docs/Verification/ChargedSpecial/play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var report=new Gallery{utc=DateTime.UtcNow.ToString("O")};
            actor.enabled=false;avatar.enabled=false;avatar.Animator.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();appearance.enabled=false;
            var hands=actor.GetComponent<WeaponHandSockets>();hands.enabled=false;
            actor.GetComponent<WeaponAnimationBridge>().enabled=false;
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            var visuals=actor.GetComponent<WeaponAnimationBridge>().Visuals;
            for(int look=0;look<2;look++){
                appearance.Apply(look==0?new CharacterIdentity():new CharacterIdentity{Mark=1,Lower=4,Footwear=1,Scarf=1,Belt=2});
                foreach(WeaponKind weapon in Enum.GetValues(typeof(WeaponKind))){Equip(weapon);
                    for(int direction=0;direction<8;direction++){
                        rig.Output.transform.position=origin+Quaternion.Euler(0,-45*direction,0)*Vector3.forward*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);
                        for(int pose=0;pose<8;pose++){
                            var source=visuals.Pose(weapon,direction,pose);avatar.Portrait.sprite=source;appearance.Present();hands.Present();
                            Assert.That(hands.Embedded,Is.True);Assert.That(hands.WeaponRenderer.enabled,Is.False,"No independent prop over baked action");
                            yield return new WaitForEndOfFrame();
                            string name="look"+look+"-"+weapon+"-d"+direction+"-p"+pose;
                            File.WriteAllBytes(folder+"/"+name+"-composite.png",appearance.CompositeSprite.texture.EncodeToPNG());
                            var previous=RenderTexture.active;rig.Output.Render();RenderTexture.active=rig.Output.targetTexture;
                            var shot=new Texture2D(rig.Output.pixelWidth,rig.Output.pixelHeight,TextureFormat.RGBA32,false);shot.ReadPixels(new Rect(0,0,shot.width,shot.height),0,0);shot.Apply();
                            File.WriteAllBytes(folder+"/"+name+"-world.png",shot.EncodeToPNG());Object.Destroy(shot);RenderTexture.active=previous;
                            report.entries.Add(new Shot{file=name,source=source.name,weapon=weapon.ToString(),look=look,direction=direction,pose=pose});
                        }
                    }
                }
            }
            File.WriteAllText(folder+"/index.json",JsonUtility.ToJson(report,true));Assert.That(report.entries.Count,Is.EqualTo(512));Debug.Log("[CHARGED-SPECIAL-VISUAL] "+folder+" 512 actual rendered diagnostic poses; original and user appearance. Not512 combat activations.");
        }
    }
}
#endif
