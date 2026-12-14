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
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using Inputs=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
#if UNITY_EDITOR
        [Serializable]private sealed class EditorOrbitCombatResult{public string instrument="editor-windowed",utc,output;public bool success;public Check[] checks;}
        // Reuse the opt-in player journey in Editor tests without starting Boot,
        // claiming native evidence, owning devices, or calling Application.Quit.
        public static IEnumerator VerifyOrbitCombatInEditor(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat,UnityEngine.InputSystem.Keyboard keyboard,UnityEngine.InputSystem.Mouse mouse,UnityEngine.InputSystem.Gamepad pad,string output)
        {
            var root=new GameObject("OrbitCombatEditorProbe_ExplicitTestOnly");var runner=root.AddComponent<StandaloneVerificationRunner>();runner.enabled=false;
            runner.directory=output;runner.keyboard=keyboard;runner.mouse=mouse;runner.pad=pad;
            try{
                yield return runner.OrbitCombatJourney(actor,rig,reader,combat);
                var failed=runner.verdict.checks.Where(c=>!c.passed).Select(c=>c.name+": "+c.detail).ToArray();
                File.WriteAllText(Path.Combine(output,"editor-combat-checks.json"),JsonUtility.ToJson(new EditorOrbitCombatResult{utc=DateTime.UtcNow.ToString("O"),output=output,success=failed.Length==0&&runner.verdict.checks.Count>0,checks=runner.verdict.checks.ToArray()},true));
                if(failed.Length>0)throw new InvalidOperationException("Editor combat checks failed: "+string.Join("; ",failed));
            }finally{Destroy(root);}
        }
#endif
        [Serializable]private sealed class OrbitCombatPose{
            public string weapon,stage,sprite,state,expected;public int direction,frame,width,height;public float gripError,phase;public bool upright,embedded,held,valid,fixtureColliderSuspended;
        }
        private void CaptureOrbitCombatViews(ProtagonistController actor,ThirdPersonCameraRig rig,WeaponCombat combat,string stage,WeaponMove move,Collider fixture,List<OrbitCombatPose> rows)
        {
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hand=actor.GetComponent<WeaponHandSockets>();
            bool enabledBefore=fixture.enabled;float heading=actor.transform.eulerAngles.y;int frame=Time.frameCount;float now=Time.time;
            // This is a synchronous pose inspection, not eight real-time attacks.
            // Only the invisible damage-fixture collider is suspended; room/floor
            // geometry and the camera's collision settings remain untouched.
            fixture.enabled=false;Physics.SyncTransforms();
            try{
                for(int d=0;d<8;d++){
                    rig.SetOrbitAngles(heading+180-d*45,17);avatar.Present(0);appearance.Present();hand.Present();
                    string expected=stage=="Charge"?WeaponVisualSet.ChargeState(combat.Equipped,d):stage=="Guard"?PixelMotionSet.State(PixelGait.Idle,d):move==WeaponMove.Trap?PixelActionSet.State(CharacterAction.Dodge,d):WeaponVisualSet.State(combat.Equipped,move,d);
                    var target=rig.Output.targetTexture;if(target==null)throw new InvalidOperationException("Integer world buffer required for combat capture.");rig.Output.Render();var active=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                    try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(directory,"orbit-combat-"+combat.Equipped+"-"+stage+"-"+d+".png"),image.EncodeToPNG());}
                    finally{RenderTexture.active=active;Destroy(image);}
                    float error=hand.WeaponRenderer.enabled?Vector3.Distance(hand.GripWorldPosition(),hand.WeaponRenderer.transform.parent.position):0;
                    bool upright=Vector3.Dot(avatar.Portrait.transform.up,Vector3.up)>.9999f;
                    rows.Add(new OrbitCombatPose{weapon=combat.Equipped.ToString(),stage=stage,direction=d,frame=frame,width=target.width,height=target.height,sprite=avatar.Portrait.sprite.name,state=avatar.CurrentState,expected=expected,gripError=error,phase=actor.GetComponent<CharacterActions>().NormalizedTime,upright=upright,embedded=hand.Embedded,held=hand.WeaponRenderer.enabled,fixtureColliderSuspended=true,valid=avatar.DirectionIndex==d&&avatar.CurrentState==expected&&upright&&error<.001f&&hand.WeaponRenderer.enabled==!hand.Embedded&&actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon")==1});
                }
                if(Time.frameCount!=frame||Time.time!=now)throw new InvalidOperationException("Combat pose inspection advanced gameplay time unexpectedly.");
            }finally{fixture.enabled=enabledBefore;Physics.SyncTransforms();rig.SetOrbitAngles(heading,17);avatar.Present(0);appearance.Present();hand.Present();}
        }
        private IEnumerator OrbitCombatComplete(CharacterActions actions,WeaponCombat combat)
        {
            float deadline=Time.realtimeSinceStartup+6;while(actions.Busy||combat.World.ActiveShots>0){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Native free-camera combat did not complete.");yield return new WaitForEndOfFrame();}yield return OrbitWait(.35f);
        }
        private IEnumerator OrbitCombatMidpoint(CharacterActions actions)
        {
            float deadline=Time.realtimeSinceStartup+4;
            while(actions.Action==CharacterAction.Attack&&actions.NormalizedTime<.35f){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Combat midpoint was not reached.");yield return new WaitForEndOfFrame();}
            if(actions.Action!=CharacterAction.Attack||actions.NormalizedTime>=1)throw new InvalidOperationException("Mid-action combat pose was not available; no neutral frame counted as its witness.");
        }
        private IEnumerator OrbitCombatJourney(ProtagonistController actor,ThirdPersonCameraRig rig,GameplayInputReader reader,WeaponCombat combat)
        {
            var actions=actor.GetComponent<CharacterActions>();var vitals=actor.GetComponent<CharacterVitals>();var avatar=actor.GetComponent<PixelMotionAvatar>();var rows=new List<OrbitCombatPose>();var origin=new Vector3(300,0,300);
            var root=new GameObject("OrbitCombatTarget_NoAI");var collider=root.AddComponent<CapsuleCollider>();collider.height=1.8f;collider.center=Vector3.up*.9f;collider.radius=.3f;
            var profile=ScriptableObject.CreateInstance<CharacterGameplayProfile>();profile.MaximumHealth=5000;profile.DamageProtection=0;var health=root.AddComponent<CharacterVitals>();health.Configure(profile,2);health.enabled=false;var target=root.AddComponent<WeaponTrainingTarget>();target.SetDefense(0);
            try{
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
                    OrbitNeutral();yield return OrbitWait(.1f);vitals.RestoreAtRest();if(!combat.TryEquip(kind))throw new InvalidOperationException(combat.LastMessage);actor.Teleport(origin,Quaternion.identity);rig.SetOrbitAngles(0,17);
                    root.transform.position=origin+Vector3.forward*(kind==WeaponKind.Axe||kind==WeaponKind.Rapier?1.25f:3);target.Vitals.RestoreAtRest();target.SetDefense(0);Physics.SyncTransforms();yield return OrbitWait(.1f);
                    // Guard is the existing idle/held-weapon presentation; no new clip.
                    Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.LeftShift));yield return OrbitWait(.04f);Add("Native free camera "+kind+" guard input",combat.Blocking,"Actual Shift input with world navigation gated.");CaptureOrbitCombatViews(actor,rig,combat,"Guard",WeaponMove.Basic,collider,rows);OrbitNeutral();yield return OrbitWait(.05f);
                    foreach(var move in new[]{WeaponMove.Basic,WeaponMove.Strong,WeaponMove.Special}){
                        float targetDistance=kind==WeaponKind.Axe||kind==WeaponKind.Rapier?1.25f:kind==WeaponKind.Bow&&move==WeaponMove.Special?combat.Catalogue.RainDistance:3;
                        vitals.RestoreAtRest();actor.Teleport(origin,Quaternion.identity);rig.SetOrbitAngles(0,17);root.transform.position=origin+Vector3.forward*targetDistance;target.Vitals.RestoreAtRest();target.SetDefense(0);Physics.SyncTransforms();OrbitNeutral();yield return OrbitWait(.08f);
                        if(kind==WeaponKind.Rapier&&move==WeaponMove.Special){
                            Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.LeftShift));yield return OrbitWait(.04f);bool parried=!vitals.Receive(new DamageHit(20,root,2,direction:Vector3.back));
                            Add("Native free camera real parry opens counter",parried&&combat.CounterAvailable&&combat.Parries>0,"Front team2 fixture hit passed through the real guard filter; no fabricated counter flag.");OrbitNeutral();yield return OrbitWait(.03f);
                        }
                        int before=combat.Activations;var aim=reader.Frame.Aim;
                        if(move==WeaponMove.Special)Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Q));
                        else Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f),buttons=move==WeaponMove.Basic?(ushort)1:(ushort)2});
                        yield return OrbitWait(.04f);
                        if(move==WeaponMove.Strong&&combat.Definition.ChargesStrong){
                            Add("Native free camera "+kind+" charge begins",combat.IsCharging,"Actual strong input in free mode.");CaptureOrbitCombatViews(actor,rig,combat,"Charge",move,collider,rows);yield return OrbitWait(1.23f);OrbitNeutral();yield return OrbitWait(.04f);
                        }else OrbitNeutral();
                        if(!actions.Busy||actions.Action!=CharacterAction.Attack)throw new InvalidOperationException("Free camera "+kind+" "+move+" did not enter its existing attack state: "+combat.LastMessage);
                        yield return OrbitCombatMidpoint(actions);
                        CaptureOrbitCombatViews(actor,rig,combat,move.ToString(),move,collider,rows);
                        yield return OrbitCombatComplete(actions,combat);
                        Add("Native free camera "+kind+" "+move+" delivers one activation and damage",combat.Activations==before+1&&target.Hits>=1&&Vector3.Dot(aim,Vector3.forward)>.99f,"Real input, restored fixture collider, unchanged payment/flight/window rules; aim="+aim+" hits="+target.Hits);
                    }
                    if(kind==WeaponKind.Bow){
                        vitals.RestoreAtRest();actor.Teleport(origin,Quaternion.identity);rig.SetOrbitAngles(0,17);root.transform.position=origin+Vector3.forward*1.2f;target.Vitals.RestoreAtRest();target.SetDefense(0);Physics.SyncTransforms();OrbitNeutral();yield return OrbitWait(.08f);int before=combat.Activations;
                        Inputs.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.R));yield return OrbitWait(.04f);OrbitNeutral();yield return OrbitCombatMidpoint(actions);CaptureOrbitCombatViews(actor,rig,combat,"Trap",WeaponMove.Trap,collider,rows);yield return OrbitCombatComplete(actions,combat);
                        Add("Native free camera bow trap controls real fixture",combat.Activations==before+1&&target.Hits==1&&target.Controlled,"Real R input, existing trap collision and root duration.");
                    }
                }
                Add("Native free camera 152 combat poses keep views and hands",rows.Count==152&&rows.All(r=>r.valid),"96 attack/special poses,16 charge,32 guard(idle+prop),8 trap(Dodge). Synchronous pose renders; thirteen real actions and guard/parry are checked separately.");
                yield return AxeFacingJourney(actor,rig,reader,combat,target);
            }finally{File.WriteAllLines(Path.Combine(directory,"orbit-combat-poses.jsonl"),rows.Select(JsonUtility.ToJson));OrbitNeutral();combat.World.ClearTransients();Destroy(root);Destroy(profile);}
        }
    }
}
