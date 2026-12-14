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
        [Serializable]private sealed class RearQRow{public string phase,sprite;public int direction;public float progress,facingDot;public bool targetColliderEnabled;}
        private IEnumerator AxeRearPoseJourney(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat,WeaponTrainingTarget target)
        {
            var actions=actor.GetComponent<CharacterActions>();var avatar=actor.GetComponent<PixelMotionAvatar>();var vitals=actor.GetComponent<CharacterVitals>();var appearance=actor.GetComponent<CharacterAppearance>();var saved=appearance.Identity.Copy();var origin=new Vector3(300,0,300);var rows=new List<RearQRow>();
            try{appearance.Apply(new CharacterIdentity{Lower=4,Footwear=1,Scarf=1,Belt=2,Mark=1});foreach(int d in new[]{3,4,5}){
                OrbitNeutral();yield return OrbitCombatComplete(actions,combat);while(combat.SpecialRemaining(Time.time)>0)yield return new WaitForEndOfFrame();vitals.RestoreAtRest();actor.Teleport(origin,Quaternion.identity);rig.SetOrbitAngles(180-45*d,38);target.transform.position=origin+Vector3.forward*1.25f;target.Vitals.RestoreAtRest();target.SetDefense(50);Physics.SyncTransforms();yield return OrbitWait(.1f);var before=actor.transform.forward;int activations=combat.Activations;float stamina=vitals.Stamina.Value;var rules=combat.Progression.Resolve(combat.Definition,WeaponMove.Special);
                void Record(string phase){rows.Add(new RearQRow{phase=phase,direction=avatar.DirectionIndex,progress=actions.NormalizedTime,sprite=avatar.Portrait.sprite.name,facingDot=Vector3.Dot(before,actions.PresentationFacing),targetColliderEnabled=target.GetComponent<Collider>().enabled});}
                Record("before");CaptureScreen("axe-rear-q-d"+d+"-before");
                Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Q));yield return OrbitWait(.04f);OrbitNeutral();
                Add("Native rear Axe Q actual input "+d,combat.Activations==activations+1&&actions.Action==CharacterAction.Attack,"Actual Q with rear camera at38degrees; fixture stays enabled in front of actor, clear of rear camera boom.");
                yield return OrbitCombatMidpoint(actions);Record("impact");CaptureScreen("axe-rear-q-d"+d+"-impact");
                Add("Native rear Axe Q coherent impact pose "+d,avatar.DirectionIndex==d&&avatar.Portrait.sprite.name=="Axe_"+PixelMotionSet.Views[d]+"_4"&&Vector3.Dot(before,actions.PresentationFacing)>.999f,"Existing back-facing strike drawing, same sprite plane and actor facing; no crossed-behind-back pose7.");
                if(d==4)foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})CaptureOrbitWorld(rig,avatar,size,"axe-rear-q-impact");
                yield return OrbitCombatComplete(actions,combat);Record("after");CaptureScreen("axe-rear-q-d"+d+"-after");
                Add("Native rear Axe Q rupture payment and return "+d,target.Hits==1&&target.DefenseBreaks==1&&target.Defense==0&&Mathf.Abs(target.LastHit.Amount-rules.Damage)<.01f&&Mathf.Abs(vitals.Stamina.Value-(stamina-rules.Stamina))<.01f&&Vector3.Dot(before,actor.transform.forward)>.999f,"Unchanged resolved damage/stamina/cooldown; one actual rupture contact and return without reversing the actor.");
            }}finally{appearance.Apply(saved);OrbitNeutral();File.WriteAllLines(Path.Combine(directory,"axe-rear-q-poses.jsonl"),rows.ConvertAll(r=>JsonUtility.ToJson(r)));}
        }
    }
}
