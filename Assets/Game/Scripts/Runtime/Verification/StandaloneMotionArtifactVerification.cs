using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        [Serializable] private sealed class MotionSample { public string equipment,gait,sprite; public int direction,frame; public float camera,speed; public Vector3 position; public bool held,effects; }
        [Serializable] private sealed class MotionTrace { public string utc; public List<MotionSample> samples=new List<MotionSample>(); }
        private IEnumerator MotionArtifactJourney(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat)
        {
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var bridge=actor.GetComponent<WeaponAnimationBridge>();
            var brain=rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>();bool previousRig=rig.enabled,previousBrain=brain.enabled;
            var trace=new MotionTrace();var hud=FindAnyObjectByType<WeaponPrototypeHud>();var vitals=actor.GetComponent<CharacterVitals>();
            // Diagnostic camera angles only inside this explicit verifier; the preceding
            // normal journey has already exercised the real Cinemachine follow.
            rig.enabled=false;brain.enabled=false;appearance.Apply(new CharacterIdentity());
            Action<float> cameraAngle=angle=>{rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,angle,0)*Vector3.back*4.5f+Vector3.up*1.8f;rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);};
            for(int mode=-1;mode<4;mode++)
            {
                string label=mode<0?"Unarmed":((WeaponKind)mode).ToString();
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                hud.Arena.Enter(true);vitals.RestoreAtRest();combat.enabled=mode>=0;combat.World.ClearTransients();combat.World.enabled=mode>=0;bridge.enabled=mode>=0;
                if(mode>=0&&!combat.TryEquip((WeaponKind)mode))throw new InvalidOperationException(combat.LastMessage);
                actor.BindInput(reader,null);yield return null;
                int activations=combat.Activations;
                foreach(float angle in new[]{0f,90f})foreach(float magnitude in new[]{.5f,1f})
                {
                    var views=new HashSet<int>();bool valid=true;string gait=magnitude<1?"Walk":"Run";
                    for(int d=0;d<8;d++)
                    {
                        var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;
                        UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(direction.x,direction.z)*magnitude});
                        float until=Time.time+.27f;while(Time.time<until){cameraAngle(angle);yield return new WaitForEndOfFrame();}
                        avatar.Present(0);hands.Present();views.Add(avatar.DirectionIndex);
                        bool effects=FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy);
                        valid&=avatar.Gait==(magnitude<1?PixelGait.Walk:PixelGait.Run)&&avatar.CurrentState.StartsWith(gait+"_")&&actor.GetComponent<CharacterActions>().Action==CharacterAction.None&&combat.Activations==activations&&!effects&&(mode<0?!hands.WeaponRenderer.enabled:CorrectHeldGrip(actor));
                        trace.samples.Add(new MotionSample{equipment=label,gait=avatar.Gait.ToString(),sprite=avatar.Portrait.sprite.name,direction=avatar.DirectionIndex,frame=Time.frameCount,camera=angle,speed=avatar.ActualSpeed,position=actor.transform.position,held=hands.WeaponRenderer.enabled,effects=effects});
                        CaptureScreen("50-"+label+"-"+gait+"-heading"+d+"-cam"+angle);
                    }
                    Add(label+" "+gait+" eight views camera "+angle,valid&&views.Count==8,"Real virtual pad -> input reader -> motor -> Animator; no movement effects, one held prop or fully unarmed. Views="+views.Count);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());var release=actor.transform.rotation;
                    float stop=Time.time+.4f;while(Time.time<stop){cameraAngle(angle);yield return new WaitForEndOfFrame();}
                    Add(label+" "+gait+" release camera "+angle,avatar.Gait==PixelGait.Idle&&Quaternion.Angle(release,actor.transform.rotation)<.1f,"Actual release returns to idle without a new facing change.");
                }
                var directions=new[]{new[]{Key.W},new[]{Key.W,Key.D},new[]{Key.D},new[]{Key.D,Key.S},new[]{Key.S},new[]{Key.S,Key.A},new[]{Key.A},new[]{Key.A,Key.W}};
                bool keyboardValid=true;
                for(int d=0;d<directions.Length;d++)
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(directions[d]));float until=Time.time+.3f;
                    while(Time.time<until){cameraAngle(0);yield return new WaitForEndOfFrame();}
                    keyboardValid&=avatar.Gait==PixelGait.Run&&avatar.CurrentState.StartsWith("Run_")&&actor.GetComponent<CharacterActions>().Action==CharacterAction.None&&combat.Activations==activations&&!FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy);
                    CaptureScreen("55-"+label+"-keyboard-heading"+d);
                }
                Add(label+" keyboard eight directions no phantom combat",keyboardValid,"Real Keyboard WASD and diagonals; zero attack/defense actions, activations or LineRenderers from movement.");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());float keyboardStop=Time.time+.4f;while(Time.time<keyboardStop)yield return new WaitForEndOfFrame();
                Add(label+" keyboard release idle",avatar.Gait==PixelGait.Idle,"All movement keys released in a real player input update.");
                bool pointerValid=true;int beforePointer=combat.Activations;float manaBefore=vitals.Mana.Value;
                var inside=new Vector2(Screen.width*.6f,Screen.height*.45f);
                foreach(var outside in new[]{new Vector2(-8,Screen.height*.5f),new Vector2(Screen.width+8,Screen.height*.5f),new Vector2(Screen.width*.5f,-8),new Vector2(Screen.width*.5f,Screen.height+8)})foreach(ushort button in new ushort[]{1,2})
                {
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=outside});yield return null;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=outside,buttons=button});yield return null;yield return new WaitForEndOfFrame();
                    pointerValid&=!actor.GetComponent<CharacterActions>().Busy&&combat.Activations==beforePointer&&vitals.Mana.Value==manaBefore;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside,buttons=button});yield return null;yield return null;
                    pointerValid&=!actor.GetComponent<CharacterActions>().Busy;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside});yield return null;yield return null;
                }
                Add(label+" outside pointer press and re-entry rejected",pointerValid&&!FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy),"Four physical viewport boundaries, left/right buttons, held re-entry; no phantom action, resource payment or effect. Intentional world clicks tested by the original journey.");
                // Exact frame from the user's profile anomaly, after the real journey.
                actor.Teleport(actor.transform.position,Quaternion.Euler(0,90,0));cameraAngle(0);avatar.Present(0);avatar.enabled=false;
                avatar.Animator.Play(Animator.StringToHash("Base Layer.Run_Right"),0,2.2f/8);avatar.Animator.Update(0);hands.Present();yield return new WaitForEndOfFrame();
                Add(label+" repaired Run_Right_2",avatar.Portrait.sprite.name=="Run_Right_2"&&avatar.Portrait.sprite.texture.GetPixel(114,98).a==0,"Old generated chin tip was opaque here; exact approved head now joins the source neck. Original clip and frame reference retained.");
                CaptureScreen("54-"+label+"-RunRight-frame2");avatar.enabled=true;
            }
            trace.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(Path.Combine(directory,"motion-artifact-trace.json"),JsonUtility.ToJson(trace,true));
            combat.World.enabled=true;combat.enabled=true;bridge.enabled=true;actor.BindInput(reader,rig.Output.transform);rig.enabled=previousRig;brain.enabled=previousBrain;rig.SnapToTarget();
            yield return R1AnatomyJourney(actor,rig,combat);
            yield return AnatomySourceJourney(actor,rig,combat);
        }
    }
}
