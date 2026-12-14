#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Tests
{
    public sealed class ModularAppearanceJourneyTests:WeaponJourneyFixture
    {
        private string folder;
        private void Begin(){folder="Docs/Verification/ModularAppearance/game-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;}
        private void CameraAngle(float angle=0){rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,angle,0)*Vector3.back*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);}
        private void Capture(string name){rig.Output.Render();var old=RenderTexture.active;try{RenderTexture.active=rig.Output.targetTexture;var image=new Texture2D(rig.Output.targetTexture.width,rig.Output.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());Object.Destroy(image);}finally{RenderTexture.active=old;}}
        private CharacterIdentity Look(int i)=>new CharacterIdentity{HairStyle=3+i,HairColor=i,Upper=1+i%5,Lower=1+i%4,Footwear=1+i%3,Cape=i%4,Scarf=i%4,Belt=1+i%3,Gloves=1+i%3,Shoulders=1+i%3,HeadShape=i%2};
        private void CheckParts(){var appearance=actor.GetComponent<CharacterAppearance>();Assert.That(appearance.CompositeSprite,Is.Not.Null);Assert.That(appearance.LayerRenderer(AppearanceLayer.Hair).enabled,Is.True);foreach(var renderer in actor.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name.StartsWith("Appearance_")&&r.enabled)){Assert.That(renderer.sprite.name,Is.EqualTo(avatar.Portrait.sprite.name));Assert.That(renderer.sprite.pivot,Is.EqualTo(avatar.Portrait.sprite.pivot));Assert.That(renderer.transform.parent,Is.SameAs(avatar.Portrait.transform));}Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));}
        [UnityTest]public IEnumerator SixLooksKeepEightViewsThroughActualIdleWalkRunAndWeaponChanges()
        {
            Begin();actor.BindInput(input,null);var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();string stats=JsonUtility.ToJson(combat.Catalogue);int samples=0;
            for(int look=0;look<6;look++){
                appearance.Apply(Look(look));Equip((WeaponKind)(look%4));
                foreach(float magnitude in new[]{0f,.5f,1f})for(int d=0;d<8;d++){
                    var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;
                    input.Frame=new GameplayInputFrame(new Vector2(direction.x,direction.z)*magnitude,Vector3.forward,InputCommand.None);
                    if(magnitude==0)actor.Teleport(actor.transform.position,Quaternion.Euler(0,d*45,0));
                    float end=Time.time+.24f;while(Time.time<end){CameraAngle();yield return new WaitForEndOfFrame();}
                    Assert.That(avatar.Gait,Is.EqualTo(magnitude==0?PixelGait.Idle:magnitude<1?PixelGait.Walk:PixelGait.Run));CheckParts();Assert.That(hands.WeaponRenderer.enabled,Is.True);var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.That(Vector3.Distance(hands.GripWorldPosition(),hand.position),Is.LessThan(.001f));Capture("look"+look+"-"+avatar.Gait+"-heading"+d+"-"+combat.Equipped);samples++;
                }
                input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);yield return new WaitForSeconds(.35f);Assert.That(avatar.Gait,Is.EqualTo(PixelGait.Idle));
            }
            Assert.That(samples,Is.EqualTo(144));Assert.That(JsonUtility.ToJson(combat.Catalogue),Is.EqualTo(stats));Debug.Log("[MODULAR-GAME] "+folder+" actual idle/walk/run samples="+samples);
        }
        [UnityTest]public IEnumerator IndependentLayersAndBowCarryKeepTheExactHandleAndUnchangedOtherWeapons()
        {
            Begin();var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(Look(5));Equip(WeaponKind.Bow);actor.BindInput(input,null);
            input.Frame=new GameplayInputFrame(Vector2.right,Vector3.right,InputCommand.None);float end=Time.time+.5f;while(Time.time<end){CameraAngle();yield return new WaitForEndOfFrame();}
            var hands=actor.GetComponent<WeaponHandSockets>();Assert.That(Mathf.Abs(hands.CarryTilt),Is.EqualTo(35).Within(.1f));CheckParts();Capture("bow-carry-run");
            var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.That(Vector3.Distance(hands.GripWorldPosition(),hand.position),Is.LessThan(.001f));
            appearance.SetLayerVisible(AppearanceLayer.Cape,false);yield return new WaitForEndOfFrame();Assert.That(appearance.LayerRenderer(AppearanceLayer.Cape).enabled,Is.False);Assert.That(appearance.LayerRenderer(AppearanceLayer.Hair).enabled,Is.True);
            appearance.SetLayerVisible(AppearanceLayer.Cape,true);yield return new WaitForEndOfFrame();Assert.That(appearance.LayerRenderer(AppearanceLayer.Cape).enabled,Is.True);
            input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);yield return new WaitForSeconds(.4f);Assert.That(Mathf.Abs(hands.CarryTilt),Is.LessThan(.1f));
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){Equip(kind);yield return new WaitForEndOfFrame();CheckParts();if(kind!=WeaponKind.Bow)Assert.That(hands.CarryTilt,Is.Zero);}
        }
        [UnityTest,Timeout(600000)]public IEnumerator ModularPartsRemainOnRealCombatChargeGuardAndCounterStatesInEightViews()
        {
            Begin();actor.GetComponent<CharacterAppearance>().Apply(Look(3));var hands=actor.GetComponent<WeaponHandSockets>();var source=Target(Vector3.forward*1.3f);int samples=0;
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))for(int d=0;d<8;d++){
                Equip(kind);combat.Ammunition.Add(99);CameraAngle(180-d*45);
                foreach(WeaponMove move in new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special}){
                    if(move==WeaponMove.Special&&combat.SpecialRemaining(Time.time)>0)yield return new WaitForSeconds(combat.SpecialRemaining(Time.time)+.01f);
                    vitals.RestoreAtRest();if(kind==WeaponKind.Rapier&&move==WeaponMove.Special){yield return Parry(source);CameraAngle(180-d*45);}
                    if((kind==WeaponKind.Staff||kind==WeaponKind.Bow)&&move==WeaponMove.Strong){Assert.That(combat.BeginCharge(Vector3.forward,Time.time),Is.True,kind+" begin "+combat.LastMessage);yield return new WaitForSeconds(combat.Definition.Strong.ChargeMinimum+.02f);yield return new WaitForEndOfFrame();CheckParts();Capture(kind+"-charge-"+d);Assert.That(combat.ReleaseCharge(Time.time),Is.True,kind+" release "+combat.LastMessage);}
                    else{Assert.That(combat.TryUse(move,Vector3.forward,Time.time),Is.True,combat.LastMessage);}
                    yield return new WaitForEndOfFrame();CheckParts();Assert.That(hands.Embedded,Is.True);Assert.That(hands.WeaponRenderer.enabled,Is.False);Capture(kind+"-"+move+"-"+d);samples++;yield return Complete();
                }
                actor.BindInput(input,null);input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.Block,InputCommand.Block);yield return null;yield return new WaitForEndOfFrame();Assert.That(combat.Blocking,Is.True,kind+" guard "+d);CheckParts();Capture(kind+"-guard-"+d);input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);yield return null;actor.BindInput(null,null);
            }
            Assert.That(samples,Is.EqualTo(96));Debug.Log("[MODULAR-COMBAT] "+folder+" real attacks="+samples);
        }
    }
}
#endif
