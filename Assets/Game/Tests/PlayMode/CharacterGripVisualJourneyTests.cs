#if UNITY_EDITOR
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class CharacterGripVisualJourneyTests:WeaponJourneyFixture
    {
        [UnityTest] public IEnumerator StaffFingersExposeTheHandleAcrossEightViewsAndTwoWardrobes()
        {
            string folder="Docs/CharacterPolish/20261202_01/Views-"+System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var clothes=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;avatar.enabled=false;clothes.enabled=false;Equip(WeaponKind.Staff);
            int differences=0;
            for(int look=0;look<2;look++)for(int d=0;d<8;d++){
                clothes.Apply(look==0?new CharacterIdentity():new CharacterIdentity{Upper=2,Gloves=1,Cape=1});
                rig.Output.transform.position=origin+Quaternion.AngleAxis(-45*d,Vector3.up)*Vector3.forward*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(origin+Vector3.up*.9f);
                avatar.Present(0);clothes.Present();hands.Present();Assert.That(avatar.DirectionIndex,Is.EqualTo(d));
                Assert.That(Vector3.Distance(hands.GripWorldPosition(),hands.WeaponRenderer.transform.parent.position),Is.LessThan(.001f));
                yield return null;
                var after=Read(rig.Output,folder+"/look"+look+"-view"+d+"-after.png");
                var finger=hands.HandOccluder;var current=finger.sprite;var position=finger.transform.localPosition;
                var full=clothes.CompositeSprite;var frame=hands.CurrentFrame;var point=hands.CurrentBinding.LeftHand?frame.Left:frame.Right;
                int x=Mathf.Clamp(Mathf.FloorToInt(point.x)-4,0,(int)full.rect.width-9),y=Mathf.Clamp(Mathf.FloorToInt(point.y)-3,0,(int)full.rect.height-8);
                var rect=new Rect(x,y,9,8);var region=rect;region.position+=full.rect.position;
                var old=Sprite.Create(full.texture,region,Vector2.one*.5f,full.pixelsPerUnit,0,SpriteMeshType.FullRect);
                try{
                    finger.sprite=old;finger.transform.localPosition=(Vector3)((rect.center-full.pivot)/full.pixelsPerUnit)+Vector3.back*.0002f;
                    var before=Read(rig.Output,folder+"/look"+look+"-view"+d+"-before.png");
                    for(int i=0;i<after.Length;i++)if(!after[i].Equals(before[i]))differences++;
                }finally{finger.sprite=current;finger.transform.localPosition=position;Object.Destroy(old);}
            }
            Assert.That(differences,Is.GreaterThan(8),"The change must affect real rendered handle pixels, not just socket numbers.");
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"views\":16,\"changedPixels\":"+differences+",\"scope\":\"Offscreen existing camera, old rectangular hand patch compared with new fingers. Not human artistic acceptance.\"}");
        }
        private static Color32[] Read(Camera camera,string file)
        {
            camera.Render();var old=RenderTexture.active;
            try{RenderTexture.active=camera.targetTexture;var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(file,image.EncodeToPNG());var result=image.GetPixels32();Object.Destroy(image);return result;}
            finally{RenderTexture.active=old;}
        }
    }
}
#endif
