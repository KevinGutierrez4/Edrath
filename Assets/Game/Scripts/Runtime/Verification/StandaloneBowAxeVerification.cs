using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using Inputs=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        [Serializable]private sealed class AxeFacingSample{public string phase,sprite;public float cameraYaw,progress,facingDot;public int direction;public Vector3 root,facing,attack;}
        private IEnumerator AxeFacingJourney(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat,WeaponTrainingTarget target)
        {
            var actions=actor.GetComponent<CharacterActions>();var vitals=actor.GetComponent<CharacterVitals>();var avatar=actor.GetComponent<PixelMotionAvatar>();var rows=new List<AxeFacingSample>();var origin=new Vector3(300,0,300);
            OrbitNeutral();yield return OrbitCombatComplete(actions,combat);if(!combat.TryEquip(WeaponKind.Axe))throw new InvalidOperationException(combat.LastMessage);
            try{foreach(float yaw in new[]{0f,90f}){
                while(combat.SpecialRemaining(Time.time)>0)yield return new WaitForEndOfFrame();
                vitals.RestoreAtRest();actor.Teleport(origin,Quaternion.Euler(0,yaw+180,0));rig.SetOrbitAngles(yaw,17);var before=actor.transform.forward;target.transform.position=origin+before*1.25f;target.Vitals.RestoreAtRest();target.SetDefense(50);Physics.SyncTransforms();OrbitNeutral();yield return OrbitWait(.08f);
                void Sample(string phase){rows.Add(new AxeFacingSample{phase=phase,cameraYaw=yaw,progress=actions.NormalizedTime,sprite=avatar.Portrait.sprite.name,direction=avatar.DirectionIndex,root=actor.transform.forward,facing=actions.PresentationFacing,attack=combat.AttackDirection,facingDot=Vector3.Dot(before,actions.PresentationFacing)});}
                Sample("before");CaptureScreen("axe-q-"+yaw+"-before");int activations=combat.Activations;float stamina=vitals.Stamina.Value;var rules=combat.Progression.Resolve(combat.Definition,WeaponMove.Special);
                Add("Native Axe Q opposite camera setup "+yaw,reader.CameraLookEnabled&&Vector3.Dot(before,reader.Frame.Aim)<-.99f,"Actual free-camera aim is opposite actor facing; not an already-aligned fixture.");
                Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Q));yield return OrbitWait(.04f);OrbitNeutral();Sample("start");CaptureScreen("axe-q-"+yaw+"-start");
                bool stable=combat.Activations==activations+1&&Vector3.Dot(before,combat.AttackDirection)>.999f;float deadline=Time.realtimeSinceStartup+5;bool captured=false;
                while(actions.Busy){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Native Axe Q did not complete");stable&=Vector3.Dot(before,actions.PresentationFacing)>.999f;Sample("active");if(!captured&&actions.NormalizedTime>=.4f){CaptureScreen("axe-q-"+yaw+"-impact");captured=true;}yield return new WaitForEndOfFrame();}
                yield return OrbitCombatComplete(actions,combat);Sample("after");CaptureScreen("axe-q-"+yaw+"-after");
                Add("Native Axe Q keeps facing through return "+yaw,stable&&captured&&Vector3.Dot(before,actor.transform.forward)>.999f,"Real Q, active phases and return to idle; attack direction never follows the opposite camera.");
                Add("Native Axe Q preserves rupture and payment "+yaw,target.Hits==1&&target.DefenseBreaks==1&&target.Defense==0&&Mathf.Abs(target.LastHit.Amount-rules.Damage)<.01f&&Mathf.Abs(vitals.Stamina.Value-(stamina-rules.Stamina))<.01f,"One front target, 50 defense broken; unchanged resolved damage and stamina payment.");
            }
                yield return AxeRearPoseJourney(actor,rig,reader,combat,target);
                // Actual player renders of the two corrected frontal carry views,
                // also covered by the 152-pose all-weapon inspection above.
                if(!combat.TryEquip(WeaponKind.Bow))throw new InvalidOperationException(combat.LastMessage);actor.Teleport(origin,Quaternion.identity);
                // As in CaptureOrbitCombatViews, suspend only this invisible contact
                // fixture during pose inspection. Its real collision stayed enabled
                // throughout both Q attacks above. No room collider is changed.
                var fixture=target.GetComponent<Collider>();bool fixtureEnabled=fixture.enabled;fixture.enabled=false;Physics.SyncTransforms();
                try{for(int d=0;d<2;d++){
                    rig.SetOrbitAngles(180-45*d,17);yield return OrbitWait(.1f);var hand=actor.GetComponent<WeaponHandSockets>();
                    Add("Native Bow outward frontal grip "+d,avatar.DirectionIndex==d&&hand.WeaponRenderer.flipX&&CorrectHeldGrip(actor),"Same registered hand and grip; actor not mirrored; view="+avatar.DirectionIndex+" mirror="+hand.WeaponRenderer.flipX+" fixtureColliderSuspended="+!fixture.enabled);CaptureScreen("bow-front-"+d);
                    foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})CaptureOrbitWorld(rig,avatar,size,"bow-front-"+d);
                }}finally{fixture.enabled=fixtureEnabled;Physics.SyncTransforms();}
            }finally{OrbitNeutral();File.WriteAllLines(Path.Combine(directory,"axe-q-facing.jsonl"),rows.ConvertAll(r=>JsonUtility.ToJson(r)));}
        }
    }
}
