#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class BowAxeOrientationJourneyTests:WeaponJourneyFixture
    {
        [Serializable]private sealed class Sample{public string phase,sprite,state;public bool free,opposite;public float progress,facingDot;public int direction;public Vector3 root,facing,attack;}
        [Serializable]private sealed class Trace{public string utc;public List<Sample> samples=new List<Sample>();public int cases,unexpectedTurns;}
        [UnityTest,Timeout(180000)]public IEnumerator RealQPreservesAxeFacingAcrossCameraAimAndItsOpposite()
        {
            string folder="Docs/Verification/BowAxeOrientation/q-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var trace=new Trace{utc=DateTime.UtcNow.ToString("O")};
            var focus=new InputFocusTestScope();var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            var reader=Object.FindAnyObjectByType<GameplayInputReader>();var control=Object.FindAnyObjectByType<ThirdPersonOrbitControl>();if(control!=null)control.enabled=false;
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;rig.Output.transform.position=origin+Vector3.back*5+Vector3.up*2;rig.Output.transform.LookAt(origin+Vector3.up*.9f);
            var north=Target(Vector3.forward*1.3f);var south=Target(Vector3.back*1.3f);Equip(WeaponKind.Axe);
            reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),actor.transform.Find("WeaponAimOrigin"),rig.Output,new InputDevice[]{keyboard,mouse});actor.BindInput(reader,rig.Output.transform);actor.InputSuspended=false;reader.SetGameplayBlocked(false);
            try{
                foreach(bool free in new[]{false,true})foreach(bool opposite in new[]{false,true}){
                    yield return Complete();if(combat.SpecialRemaining(Time.time)>0)yield return new WaitForSeconds(combat.SpecialRemaining(Time.time)+.02f);vitals.RestoreAtRest();reader.SetCameraLookEnabled(free);actor.Teleport(origin,Quaternion.Euler(0,opposite?180:0,0));
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;Vector3 before=actor.transform.forward;int activations=combat.Activations;
                    void Snap(string phase){trace.samples.Add(new Sample{phase=phase,free=free,opposite=opposite,progress=actions.NormalizedTime,sprite=avatar.Portrait.sprite.name,state=avatar.CurrentState,direction=avatar.DirectionIndex,root=actor.transform.forward,facing=actions.PresentationFacing,attack=combat.AttackDirection,facingDot=Vector3.Dot(before,actions.PresentationFacing)});var image=ScreenCapture.CaptureScreenshotAsTexture();try{File.WriteAllBytes(folder+"/"+(free?"free":"previous")+"-"+(opposite?"opposite":"aligned")+"-"+phase+".png",image.EncodeToPNG());}finally{Object.Destroy(image);}}
                    int northHits=north.Hits,southHits=south.Hits;float stamina=vitals.Stamina.Value;
                    yield return new WaitForEndOfFrame();Snap("before");UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q));yield return null;yield return new WaitForEndOfFrame();Snap("start");
                    Assert.That(combat.Activations,Is.EqualTo(activations+1));if(Vector3.Dot(before,combat.AttackDirection)<.99f)trace.unexpectedTurns++;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());foreach(float phase in new[]{.26f,.5f,.9f}){while(actions.Busy&&actions.NormalizedTime<phase)yield return null;yield return new WaitForEndOfFrame();Snap("p"+Mathf.RoundToInt(phase*100));}
                    yield return Complete();yield return new WaitForEndOfFrame();Snap("after");trace.cases++;
                    Assert.That(opposite?south.Hits-southHits:north.Hits-northHits,Is.EqualTo(1),"Rupture must hit the target ahead of the original facing once.");
                    Assert.That(opposite?north.Hits-northHits:south.Hits-southHits,Is.Zero,"No hit behind the actor.");
                    Assert.That(vitals.Stamina.Value,Is.EqualTo(stamina-combat.Definition.Special.Stamina).Within(.01f));
                }
            }finally{File.WriteAllText(folder+"/trace.json",JsonUtility.ToJson(trace,true));UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);focus.Dispose();}
            Assert.That(trace.cases,Is.EqualTo(4));Assert.That(trace.unexpectedTurns,Is.Zero,"Axe Q must not reverse the current facing just because the camera looks the other way. See "+folder+"/trace.json");Assert.That(trace.samples.All(s=>s.facingDot>.999f),Is.True,"Facing must survive every sampled attack phase and return to idle.");Debug.Log("[AXE-Q-ORIENTATION] "+folder+" four actual Q activations and per-phase facing/sprite trace.");
        }
        [UnityTest]public IEnumerator BowCarryOpensOutwardWithTheGripFixedInBothLooksAndAllViews()
        {
            string folder="Docs/Verification/BowAxeOrientation/bow-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var hand=actor.GetComponent<WeaponHandSockets>();var appearance=actor.GetComponent<CharacterAppearance>();var camera=rig.Output;camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;avatar.enabled=false;appearance.enabled=false;hand.enabled=false;Equip(WeaponKind.Bow);int corrected=0,unchanged=0;
            foreach(bool customized in new[]{false,true}){
                appearance.Apply(customized?new CharacterIdentity{Lower=4,Footwear=1,Scarf=1,Belt=2,Mark=1}:new CharacterIdentity());
                for(int d=0;d<8;d++)foreach(var gait in new[]{PixelGait.Idle,PixelGait.Run}){
                    camera.transform.position=origin+Quaternion.AngleAxis(-45*d,Vector3.up)*Vector3.forward*4.5f+Vector3.up*1.8f;camera.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);Assert.That(avatar.DirectionIndex,Is.EqualTo(d));
                    avatar.Portrait.sprite=avatar.Motion.Frame(gait,d,gait==PixelGait.Idle?0:2);appearance.Present();for(int i=0;i<80;i++)hand.Present();
                    var renderer=hand.WeaponRenderer;var binding=hand.CurrentBinding;var socket=renderer.transform.parent;bool mirror=renderer.flipX;var position=renderer.transform.localPosition;var rotation=renderer.transform.localRotation;string name=(customized?"user":"default")+"-"+gait+"-"+PixelMotionSet.Views[d];
                    Assert.That(Vector3.Distance(hand.GripWorldPosition(),socket.position),Is.LessThan(.001f));Assert.That(avatar.Portrait.flipX,Is.False,"Carry orientation must never mirror the character.");
                    // Negative control: render the former binding around the identical
                    // hand, scale and rotation. Only the bow reflection is changed.
                    renderer.flipX=binding.Mirror;var oldGrip=(Vector3)((binding.Grip-renderer.sprite.pivot)/renderer.sprite.pixelsPerUnit);if(binding.Mirror)oldGrip.x=-oldGrip.x;renderer.transform.localPosition=-(rotation*oldGrip*binding.Scale)+Vector3.back*.0001f;
                    var before=Read(camera,folder+"/"+name+"-before.png");renderer.flipX=mirror;renderer.transform.localPosition=position;var after=Read(camera,folder+"/"+name+"-after.png");int differences=before.Where((p,i)=>!p.Equals(after[i])).Count();
                    if(d<=1){Assert.That(differences,Is.GreaterThan(20));Assert.That(mirror,Is.True);corrected++;}else{Assert.That(differences,Is.Zero);unchanged++;}
                    Assert.That(Vector3.Distance(hand.GripWorldPosition(),socket.position),Is.LessThan(.001f));Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));
                }
            }
            Assert.That(corrected,Is.EqualTo(8));Assert.That(unchanged,Is.EqualTo(24));yield return null;Debug.Log("[BOW-CARRY-REVIEW] "+folder+" 32 before/after pairs; same hands/scale/rotation, front reflections only; 24 control renders identical.");
        }
        private static Color32[] Read(Camera camera,string path)
        {
            camera.Render();var previous=RenderTexture.active;var target=camera.targetTexture;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
            try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());return image.GetPixels32();}finally{RenderTexture.active=previous;Object.Destroy(image);}
        }
    }
}
#endif
