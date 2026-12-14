#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class NeckIntegrityJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Row{public string source,group;public int look,direction,frame,opaque;public bool posed,embedded;}
        [Serializable]private sealed class Report{public string utc;public List<Row> rows=new List<Row>();}
        [UnityTest,Timeout(360000)]public IEnumerator EveryLocomotionActionAndWeaponFrameRendersWithBaseUserAndChangedHeadAndClothes()
        {
            string folder="Docs/Verification/NeckIntegrity/play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var report=new Report{utc=DateTime.UtcNow.ToString("O")};
            var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");Assert.That(library.Sources.Length,Is.EqualTo(704));var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();
            actor.enabled=false;avatar.enabled=false;avatar.Animator.enabled=false;appearance.enabled=false;hands.enabled=false;actor.GetComponent<WeaponAnimationBridge>().enabled=false;rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            var looks=new[]{new CharacterIdentity(),new CharacterIdentity{Mark=1,Lower=4,Footwear=1,Scarf=1,Belt=2},new CharacterIdentity{HairStyle=4,HairColor=3,HeadShape=1,Upper=3,Scarf=2,Gloves=1,Shoulders=1}};
            try{for(int look=0;look<looks.Length;look++){
                appearance.Apply(looks[look]);foreach(var group in library.Sources.GroupBy(s=>s.Sprite.name.Split('_')[0])){
                    var atlas=new Texture2D(2048,1536,TextureFormat.RGBA32,false);atlas.SetPixels32(new Color32[2048*1536]);int samples=0;
                    try{foreach(var source in group.OrderBy(s=>s.Direction).ThenBy(s=>int.Parse(s.Sprite.name.Split('_').Last()))){
                        if(source.EmbeddedWeapon)Equip((WeaponKind)Enum.Parse(typeof(WeaponKind),group.Key));
                        rig.Output.transform.position=origin+Quaternion.Euler(0,-45*source.Direction,0)*Vector3.forward*4.5f+Vector3.up*3.5f;rig.Output.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);avatar.Portrait.sprite=source.Sprite;appearance.Present();hands.Present();if(!source.EmbeddedWeapon)hands.WeaponRenderer.enabled=false;
                        yield return new WaitForEndOfFrame();var sprite=appearance.CompositeSprite;Assert.That(sprite,Is.Not.Null,source.Sprite.name);var pixels=sprite.texture.GetPixels32();Assert.That(pixels.All(p=>p.a==0||p.a==255),Is.True,"Binary pixel alpha "+source.Sprite.name);Assert.That(sprite.texture.filterMode,Is.EqualTo(FilterMode.Point));Assert.That(sprite.pivot,Is.EqualTo(source.Sprite.pivot));Assert.That(sprite.pixelsPerUnit,Is.EqualTo(source.Sprite.pixelsPerUnit));Assert.That(Vector3.Dot(avatar.Portrait.transform.up,Vector3.up),Is.GreaterThan(.999f));
                        int frame=int.Parse(source.Sprite.name.Split('_').Last()),w=(int)sprite.rect.width,h=(int)sprite.rect.height;atlas.SetPixels32(frame*256+(256-w)/2,(7-source.Direction)*192,w,h,pixels);
                        if(source.EmbeddedWeapon)Assert.That(hands.Embedded&&!hands.WeaponRenderer.enabled,Is.True,"No duplicate prop");
                        report.rows.Add(new Row{source=source.Sprite.name,group=group.Key,look=look,direction=source.Direction,frame=frame,opaque=pixels.Count(p=>p.a!=0),posed=source.HeadPose.Enabled,embedded=source.EmbeddedWeapon});samples++;
                    }atlas.Apply();File.WriteAllBytes(folder+"/look"+look+"-"+group.Key+".png",atlas.EncodeToPNG());Assert.That(samples,Is.EqualTo(64));}finally{Object.Destroy(atlas);}
                }
            }}finally{File.WriteAllText(folder+"/index.json",JsonUtility.ToJson(report,true));}
            Assert.That(report.rows.Count,Is.EqualTo(2112));Assert.That(report.rows.All(r=>r.opaque>300),Is.True);Debug.Log("[NECK-INTEGRITY] "+folder+" 704 source frames x3 appearances; actual runtime layered composites, diagnostic sampling, not2112 gameplay activations.");
        }
    }
}
#endif
