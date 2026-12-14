#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.UI;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
using Inputs=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Tests
{
    // Device events traverse the production reader, control, motor, Brain and avatar.
    // Focus callbacks are explicitly simulated here; native window focus is a separate gate.
    public sealed class CameraOrbitJourneyTests
    {
        private InputFocusTestScope focus;
        private Mouse mouse;private Keyboard keyboard;private Gamepad pad;
        private ProtagonistSceneBinding binding;private ProtagonistController actor;
        private GameplayInputReader reader;private ThirdPersonOrbitControl control;private ThirdPersonCameraRig rig;
        private CharacterActions actions;private CharacterVitals vitals;private WeaponCombat combat;private PixelMotionAvatar avatar;
        private ThirdPersonOrbitSettings settings;private InputActionAsset source;private string sourceJson,captures;
        private readonly List<GameObject> objects=new List<GameObject>();
        private readonly List<ScriptableObject> temporaryProfiles=new List<ScriptableObject>();
        [Serializable] private sealed class MotionRow {public string equipment,sprite,gait;public int look,direction,pixelScale;public float magnitude,pitch;public bool customized;public Vector3 position;}
        private Vector2 Center=>new Vector2(Screen.width*.5f,Screen.height*.5f);
        [UnitySetUp] public IEnumerator Begin()
        {
            focus=new InputFocusTestScope();
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.PrototypeRoom,LoadSceneMode.Single);yield return null;yield return null;
            binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();actor=binding.Player;rig=binding.CameraRig;
            reader=Object.FindAnyObjectByType<GameplayInputReader>();actions=actor.GetComponent<CharacterActions>();vitals=actor.GetComponent<CharacterVitals>();
            combat=actor.GetComponent<WeaponCombat>();avatar=actor.GetComponent<PixelMotionAvatar>();vitals.enabled=false;
            mouse=Inputs.AddDevice<Mouse>();keyboard=Inputs.AddDevice<Keyboard>();pad=Inputs.AddDevice<Gamepad>();
            source=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");sourceJson=source.ToJson();
            reader.Initialize(source,actor.transform.Find("WeaponAimOrigin"),rig.Output,new InputDevice[]{mouse,keyboard,pad});actor.BindInput(reader,rig.Output.transform);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="OrbitJourneyFloor";floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(80,1,80);objects.Add(floor);
            Physics.SyncTransforms();actor.Teleport(new Vector3(300,0,300),Quaternion.identity);rig.SnapToTarget();
            settings=ScriptableObject.CreateInstance<ThirdPersonOrbitSettings>();binding.ConfigureOrbitProfile(settings);control=binding.OrbitControl;
            control.ApplyApplicationFocus(true);control.ResumeWorld();Neutral();yield return Ready();
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))combat.UnlockForTraining(kind);
            captures=Path.GetFullPath("Docs/Verification/VisualAuditAndCamera/orbit-play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));Directory.CreateDirectory(captures);
        }
        private void Neutral(){Inputs.QueueStateEvent(mouse,new MouseState{position=Center});Inputs.QueueStateEvent(keyboard,new KeyboardState());Inputs.QueueStateEvent(pad,new GamepadState());}
        private IEnumerator Frames(int count){for(int i=0;i<count;i++)yield return null;}
        private IEnumerator Ready(){float deadline=Time.realtimeSinceStartup+5;while(!control.WorldControlReady){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Orbit must acquire world control.");yield return null;}yield return null;}
        private IEnumerator Settle(float seconds=.55f){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
        private IEnumerator Look(Vector2 pixels){Inputs.QueueStateEvent(mouse,new MouseState{position=Center,delta=pixels});yield return null;Inputs.QueueStateEvent(mouse,new MouseState{position=Center});yield return Settle();}
        private IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var tex=ScreenCapture.CaptureScreenshotAsTexture();Assert.That(tex,Is.Not.Null);File.WriteAllBytes(Path.Combine(captures,name+".png"),tex.EncodeToPNG());Object.Destroy(tex);}
        private void FiniteCamera(){var p=rig.Output.transform.position;Assert.That(float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z),Is.True);Assert.That(float.IsFinite(rig.RenderedYaw)&&float.IsFinite(rig.RenderedPitch),Is.True);}
        [UnityTest] public IEnumerator MouseFullTurnKeepsRootStillAndPresentsAllEightUprightViews()
        {
            var start=actor.transform.position;var facing=actor.transform.rotation;int activation=combat.Activations;float mana=vitals.Mana.Value;var views=new HashSet<int>();float angle=0,last=rig.RenderedYaw;
            for(int i=0;i<8;i++){
                yield return Look(new Vector2(45/control.Settings.MouseSensitivity.x,0));
                angle+=Mathf.DeltaAngle(last,rig.RenderedYaw);last=rig.RenderedYaw;views.Add(avatar.DirectionIndex);
                Assert.That(Vector3.Dot(avatar.Portrait.transform.up,Vector3.up),Is.GreaterThan(.9999f));FiniteCamera();yield return Capture("mouse-view-"+avatar.DirectionIndex);
            }
            Assert.That(angle,Is.EqualTo(360).Within(1));Assert.That(views.Count,Is.EqualTo(8));
            Assert.That(Vector3.Distance(start,actor.transform.position),Is.LessThan(.01f));Assert.That(Quaternion.Angle(facing,actor.transform.rotation),Is.LessThan(.1f));
            Assert.That(combat.Activations,Is.EqualTo(activation));Assert.That(vitals.Mana.Value,Is.EqualTo(mana));
            Assert.That(source.ToJson(),Is.EqualTo(sourceJson));Assert.That(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName).actions.Count,Is.EqualTo(13));
            Debug.Log("[ORBIT-DEVICE] mouse actual turn="+angle+" views="+string.Join(",",views)+" rootDelta="+Vector3.Distance(start,actor.transform.position));
        }
        [UnityTest] public IEnumerator RightStickLooksLeftStickMovesAndReleaseHasNoResidualDiagonal()
        {
            var start=actor.transform.position;float yaw=rig.RenderedYaw;Inputs.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right});yield return Settle(.6f);
            Inputs.QueueStateEvent(pad,new GamepadState());yield return Settle();Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,rig.RenderedYaw)),Is.GreaterThan(30));Assert.That(Vector3.Distance(start,actor.transform.position),Is.LessThan(.01f));
            Inputs.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(1,1),rightStick=new Vector2(.5f,0)});
            for(int i=0;i<20;i++){yield return null;Assert.That(actor.DesiredDirection.magnitude,Is.EqualTo(1).Within(.001));var expected=actor.ResolveMovementIntent(reader.Frame.Move);Assert.That(Vector3.Angle(expected,actor.DesiredDirection),Is.LessThan(3));}
            Neutral();yield return Settle();Assert.That(actor.RequestedPlanarVelocity.magnitude,Is.LessThan(.001));
            Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.D));yield return Settle(.25f);Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return Frames(1);Inputs.QueueStateEvent(keyboard,new KeyboardState());yield return Settle();
            Assert.That(actor.RequestedPlanarVelocity.magnitude,Is.LessThan(.001));var resting=actor.transform.position;var stoppedFacing=actor.transform.rotation;yield return Settle(.3f);
            Assert.That(Vector3.Distance(resting,actor.transform.position),Is.LessThan(.002f));Assert.That(Quaternion.Angle(stoppedFacing,actor.transform.rotation),Is.LessThan(.1f));
            Assert.That(source.ToJson(),Is.EqualTo(sourceJson));Debug.Log("[ORBIT-DEVICE] rightStick look, leftStick normalized movement, W+D staggered release completed.");
        }
        [UnityTest] public IEnumerator PitchLimitsInversionAndObstacleRecoveryKeepCameraOutsideGeometry()
        {
            for(int i=0;i<3;i++)yield return Look(new Vector2(0,1000));Assert.That(rig.RenderedPitch,Is.EqualTo(control.Settings.MinimumPitch).Within(.1f));
            for(int i=0;i<3;i++)yield return Look(new Vector2(0,-1000));Assert.That(rig.RenderedPitch,Is.EqualTo(control.Settings.MaximumPitch).Within(.1f));
            control.Settings.InvertY=true;yield return Look(new Vector2(0,-1000));Assert.That(rig.RenderedPitch,Is.EqualTo(control.Settings.MinimumPitch).Within(.1f));
            control.Settings.InvertY=false;rig.SetOrbitAngles(0,17);yield return Settle();var clear=rig.Output.transform.position;
            var pivot=rig.Target.position+Vector3.up*rig.Settings.TargetPivotHeight;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(wall);wall.name="OrbitJourneyThinWall";wall.transform.position=Vector3.Lerp(pivot,clear,.65f);wall.transform.localScale=new Vector3(4,5,.15f);Physics.SyncTransforms();yield return Settle(.3f);
            Assert.That(Vector3.Distance(pivot,rig.Output.transform.position),Is.LessThan(Vector3.Distance(pivot,clear)-.5f));
            Assert.That(Physics.CheckSphere(rig.Output.transform.position,rig.Follower.AvoidObstacles.CameraRadius-.015f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),Is.False);
            var obstructed=rig.Output.transform.position;wall.SetActive(false);Physics.SyncTransforms();yield return Frames(1);float first=Vector3.Distance(obstructed,rig.Output.transform.position);
            Assert.That(first,Is.LessThan(Vector3.Distance(obstructed,clear)*.8f));yield return Settle(3);Assert.That(Vector3.Distance(clear,rig.Output.transform.position),Is.LessThan(.15f));FiniteCamera();
            Debug.Log("[ORBIT-COLLISION] thin wall recovery firstStep="+first+" finalError="+Vector3.Distance(clear,rig.Output.transform.position));yield return Capture("collision-recovered");
            // A narrow passage and low ceiling exercise free orbit's full pitch
            // range, with the same near-plane envelope used by the live Brain.
            foreach(var side in new[]{-1,1}){var flank=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(flank);flank.transform.position=new Vector3(300+side*.85f,1.5f,297);flank.transform.localScale=new Vector3(.15f,3,12);}
            var ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(ceiling);ceiling.transform.position=new Vector3(300,3.4f,297);ceiling.transform.localScale=new Vector3(1.8f,.15f,12);Physics.SyncTransforms();
            var overlaps=new List<string>();var ignoredSubject=new List<string>();
            foreach(float horizontal in new[]{0f,90f,180f,270f})foreach(float vertical in new[]{control.Settings.MinimumPitch,17,control.Settings.MaximumPitch}){
                rig.SetOrbitAngles(horizontal,vertical);yield return Frames(3);FiniteCamera();
                float radius=rig.Follower.AvoidObstacles.CameraRadius-.015f;
                Assert.That(rig.Follower.AvoidObstacles.CameraRadius,Is.GreaterThanOrEqualTo(rig.Settings.CameraRadius));
                foreach(var hit in Physics.OverlapSphere(rig.Output.transform.position,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){
                    string witness="yaw="+horizontal+" pitch="+vertical+" camera="+rig.Output.transform.position.ToString("F5")+" radius="+radius+" collider="+hit.name+" layer="+hit.gameObject.layer+" closest="+hit.ClosestPoint(rig.Output.transform.position).ToString("F5");
                    if(((1<<hit.gameObject.layer)&rig.Settings.ObstacleLayers.value)!=0)overlaps.Add(witness);
                    else{Assert.That(hit.GetComponent<ProtagonistController>(),Is.EqualTo(actor),"Only the intentionally excluded subject may overlap in this fixture.");ignoredSubject.Add(witness);}
                }
                yield return Capture("passage-"+horizontal+"-"+vertical);
            }
            File.WriteAllLines(Path.Combine(captures,"passage-overlaps.txt"),overlaps);File.WriteAllLines(Path.Combine(captures,"passage-ignored-subject.txt"),ignoredSubject);Debug.Log("[ORBIT-PASSAGE] "+captures+" geometryOverlaps="+overlaps.Count+" excludedSubject="+ignoredSubject.Count);Assert.That(overlaps,Is.Empty,"Free camera envelope in narrow passage must clear geometry.");
        }
        [UnityTest] public IEnumerator PauseDiscardsLookHeldButtonsAndHeldMovementUntilNeutral()
        {
            int count=combat.Activations;float mana=vitals.Mana.Value;Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return Frames(3);
            Assert.That(control.IsPaused,Is.True);Assert.That(Time.timeScale,Is.Zero);Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));Assert.That(Cursor.visible,Is.True);
            Assert.That(Object.FindObjectsByType<CameraPauseView>(FindObjectsSortMode.None).Length,Is.EqualTo(1));float yaw=rig.RenderedYaw;var at=actor.transform.position;
            Inputs.QueueStateEvent(mouse,new MouseState{position=Center,buttons=1,delta=new Vector2(2000,500)});Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return Frames(4);
            Assert.That(Mathf.DeltaAngle(yaw,rig.RenderedYaw),Is.EqualTo(0).Within(.001));Assert.That(actor.transform.position,Is.EqualTo(at));
            yield return Capture("pause-menu");control.ResumeWorld();yield return Ready();yield return Frames(4);
            Assert.That(combat.Activations,Is.EqualTo(count));Assert.That(vitals.Mana.Value,Is.EqualTo(mana));Assert.That(actor.RequestedPlanarVelocity.magnitude,Is.LessThan(.001));Assert.That(Mathf.DeltaAngle(yaw,rig.RenderedYaw),Is.EqualTo(0).Within(.1));
            Neutral();yield return Frames(3);Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return Settle(.2f);Assert.That(actor.RequestedPlanarVelocity.magnitude,Is.GreaterThan(1));
            Neutral();yield return Settle();Inputs.QueueStateEvent(mouse,new MouseState{position=Center,buttons=1});yield return Frames(3);Assert.That(combat.Activations,Is.EqualTo(count+1),"A fresh world click still attacks.");
            Neutral();yield return Settle();Assert.That(Time.timeScale,Is.EqualTo(1));FiniteCamera();
        }
        [UnityTest] public IEnumerator FocusCallbackSuspendsAndExplicitResumeDoesNotApplyBackgroundLook()
        {
            float yaw=rig.RenderedYaw;int activations=combat.Activations;control.ApplyApplicationFocus(false);yield return Frames(2);
            Assert.That(control.IsPaused,Is.True);Assert.That(Time.timeScale,Is.Zero);Assert.That(reader.GameplayBlocked,Is.True);Assert.That(Cursor.visible,Is.True);
            Inputs.QueueStateEvent(mouse,new MouseState{position=Center,buttons=1,delta=new Vector2(3000,2000)});Inputs.QueueStateEvent(pad,new GamepadState{rightTrigger=1,rightStick=Vector2.one});yield return Frames(3);
            control.ApplyApplicationFocus(true);yield return Frames(3);Assert.That(control.IsPaused,Is.True,"Focus gain must not resume by itself.");control.ResumeWorld();yield return Ready();Neutral();yield return Frames(4);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,rig.RenderedYaw)),Is.LessThan(.1f));Assert.That(combat.Activations,Is.EqualTo(activations));Assert.That(Time.timeScale,Is.EqualTo(1));
            Debug.Log("[ORBIT-FOCUS-SIMULATED] loss blocks look/actions; focus gain alone keeps pause; explicit resume discards background deltas.");
        }
        [UnityTest] public IEnumerator ExistingCreatorAndArsenalPauseWorldAndKeepOneControllerAndProp()
        {
            control.PauseWorld();control.OpenAppearance();yield return Frames(3);var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Assert.That(creator,Is.Not.Null);Assert.That(control.HasModal,Is.True);Assert.That(Time.timeScale,Is.Zero);
            creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Cancel").onClick.Invoke();yield return Frames(4);yield return Ready();Assert.That(Time.timeScale,Is.EqualTo(1));
            control.PauseWorld();control.OpenArsenal();yield return Frames(3);var arsenal=Object.FindAnyObjectByType<WeaponArsenalView>();Assert.That(arsenal,Is.Not.Null);Assert.That(Time.timeScale,Is.Zero);arsenal.Close();yield return Frames(4);yield return Ready();
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){Assert.That(combat.TryEquip(kind),Is.True);yield return Frames(2);Assert.That(actor.GetComponentsInChildren<WeaponHandSockets>(true).Length,Is.EqualTo(1));}
            Assert.That(Object.FindObjectsByType<ThirdPersonOrbitControl>(FindObjectsSortMode.None).Length,Is.EqualTo(1));Assert.That(Object.FindObjectsByType<ThirdPersonCameraRig>(FindObjectsSortMode.None).Length,Is.EqualTo(1));Assert.That(Time.timeScale,Is.EqualTo(1));
        }
        [UnityTest]public IEnumerator WorldOrbitDoesNotSubmitTheSelectedPrototypeHudButPauseStillReceivesGamepadSubmit()
        {
            var room=Object.FindAnyObjectByType<PrototypeRoomView>();Assert.That(room,Is.Not.Null);int submitted=0;room.RestButton.onClick.AddListener(()=>submitted++);
            // PrototypeRoomView selects RestButton on entry. Free look must not also
            // send a world-gamepad button to that UI selection.
            Assert.That(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,Is.EqualTo(room.RestButton.gameObject));
            Inputs.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return Frames(4);Assert.That(submitted,Is.Zero,"World control must not submit the prototype HUD.");
            Neutral();yield return Frames(3);control.PauseWorld();yield return Frames(2);Inputs.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return Ready();Assert.That(control.IsPaused,Is.False,"Pause UI retains gamepad Submit to selected Continue button.");Neutral();yield return Frames(2);
        }
        [UnityTest]public IEnumerator FreeOrbitBasicInputHitsAFrontTargetForEveryWeapon()
        {
            var failures=new List<string>();var results=new List<string>();
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
                Neutral();yield return Frames(3);actor.Teleport(new Vector3(300,0,300),Quaternion.identity);rig.SetOrbitAngles(0,17);vitals.RestoreAtRest();Assert.That(combat.TryEquip(kind),Is.True);
                var root=new GameObject("OrbitAimTarget_"+kind+"_NoAI");objects.Add(root);root.transform.position=actor.transform.position+Vector3.forward*(kind==WeaponKind.Axe||kind==WeaponKind.Rapier?1.25f:3);
                var collider=root.AddComponent<CapsuleCollider>();collider.height=1.8f;collider.center=Vector3.up*.9f;collider.radius=.3f;
                var profile=ScriptableObject.CreateInstance<CharacterGameplayProfile>();profile.MaximumHealth=5000;profile.DamageProtection=0;temporaryProfiles.Add(profile);var health=root.AddComponent<CharacterVitals>();health.Configure(profile,2);health.enabled=false;var target=root.AddComponent<WeaponTrainingTarget>();target.SetDefense(0);Physics.SyncTransforms();yield return Frames(3);
                var aim=reader.Frame.Aim;int activations=combat.Activations;Inputs.QueueStateEvent(mouse,new MouseState{position=Center,buttons=1});yield return Frames(3);Neutral();
                float deadline=Time.realtimeSinceStartup+5;while(actions.Busy||combat.World.ActiveShots>0){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
                string line=kind+" aim="+aim.ToString("F5")+" cameraForward="+rig.Output.transform.forward.ToString("F5")+" hits="+target.Hits+" activations="+(combat.Activations-activations);results.Add(line);
                if(target.Hits!=1||combat.Activations!=activations+1||Vector3.Dot(aim,Vector3.forward)<.99f)failures.Add(line);root.SetActive(false);yield return Frames(2);
            }
            File.WriteAllLines(Path.Combine(captures,"free-orbit-aim.txt"),results);Debug.Log("[ORBIT-AIM] "+captures+" "+string.Join("; ",results));Assert.That(failures,Is.Empty,"Free camera forward must aim in front, not at the near actor-height plane intersection.");
        }
        [UnityTest,Timeout(180000)]public IEnumerator FreeOrbitCombatKeepsRealActionsDamageAndAllEightPresentationViews()
        {
            yield return Edrath.Verification.StandaloneVerificationRunner.VerifyOrbitCombatInEditor(actor,rig,reader,combat,keyboard,mouse,pad,captures);
            Assert.That(File.ReadAllLines(Path.Combine(captures,"orbit-combat-poses.jsonl")).Length,Is.EqualTo(152));
            Debug.Log("[ORBIT-COMBAT-EDITOR] Real actions/contacts plus152 diagnostic pose renders. Not native evidence. "+captures);
        }
        [UnityTest]public IEnumerator UncommittedChargeCancelsWithoutPaymentAndGamepadPauseRestoresClockOnSceneUnload()
        {
            foreach(var kind in new[]{WeaponKind.Staff,WeaponKind.Bow}){
                Assert.That(combat.TryEquip(kind),Is.True);vitals.RestoreAtRest();int count=combat.Activations,arrows=combat.Ammunition.Count;float mana=vitals.Mana.Value;
                Inputs.QueueStateEvent(mouse,new MouseState{position=Center,buttons=2});yield return Frames(3);Assert.That(combat.IsCharging,Is.True);
                control.PauseWorld();yield return Frames(2);Neutral();yield return Frames(2);control.ResumeWorld();yield return Ready();yield return Frames(3);
                Assert.That(combat.IsCharging,Is.False);Assert.That(actions.Busy,Is.False);Assert.That(combat.Activations,Is.EqualTo(count));Assert.That(combat.Ammunition.Count,Is.EqualTo(arrows));Assert.That(vitals.Mana.Value,Is.EqualTo(mana));
            }
            Inputs.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Start));yield return Frames(8);Assert.That(control.IsPaused,Is.True);Assert.That(Object.FindObjectsByType<CameraPauseView>().Length,Is.EqualTo(1));
            Neutral();yield return Frames(3);Inputs.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Start));yield return Ready();Assert.That(Time.timeScale,Is.EqualTo(1));Neutral();yield return Frames(2);
            control.PauseWorld();var scene=actor.gameObject.scene;var empty=SceneManager.CreateScene("OrbitUnloadCleanup");SceneManager.SetActiveScene(empty);yield return SceneManager.UnloadSceneAsync(scene);yield return Frames(2);
            Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));Assert.That(Object.FindAnyObjectByType<ThirdPersonOrbitControl>(),Is.Null);
            Debug.Log("[ORBIT-LIFECYCLE] Staff/Bow charge canceled with no activation or payment; Start hold creates one pause; unloading paused scene restores clock/cursor.");
        }
        [UnityTest] public IEnumerator PreviousAndLegacyModesRecoverAndRuntimeReinitializeKeepsSharedActionsUntouched()
        {
            control.PauseWorld();control.UsePreviousMode();yield return Frames(3);Assert.That(rig.IsFreeOrbit,Is.False);Assert.That(reader.CameraLookEnabled,Is.False);Assert.That(actor.ContinuousCameraMovement,Is.False);Assert.That(Time.timeScale,Is.EqualTo(1));
            control.UseLegacyMode();yield return Frames(2);Assert.That(rig.Output.orthographic,Is.True);control.UseFreeMode(true);yield return Ready();Assert.That(rig.IsFreeOrbit,Is.True);Assert.That(rig.Output.orthographic,Is.False);
            reader.Initialize(source,actor.transform.Find("WeaponAimOrigin"),rig.Output,new InputDevice[]{mouse,keyboard,pad});Neutral();yield return Frames(3);
            var map=reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName);Assert.That(map.actions.Count,Is.EqualTo(13));Assert.That(map.actions.Select(a=>a.name).Distinct().Count(),Is.EqualTo(13));Assert.That(source.ToJson(),Is.EqualTo(sourceJson));
            control.PauseWorld();yield return Frames(2);control.enabled=false;yield return Frames(2);Assert.That(Time.timeScale,Is.EqualTo(1));Assert.That(reader.GameplayBlocked,Is.False);Assert.That(actor.ContinuousCameraMovement,Is.False);FiniteCamera();
        }
        [UnityTest] public IEnumerator UnarmedAndFourWeaponsKeepWalkingRunningAndCustomizedPartsAtDifferentOrbitAngles()
        {
            var trace=new List<MotionRow>();var appearance=actor.GetComponent<CharacterAppearance>();var bridge=actor.GetComponent<WeaponAnimationBridge>();var sockets=actor.GetComponent<WeaponHandSockets>();
            foreach(bool customized in new[]{false,true}){
                appearance.Apply(customized?new CharacterIdentity{HairStyle=6,HairColor=4,Upper=3,Lower=2,Footwear=2,Cape=2,Scarf=1,Belt=2,Gloves=2,Shoulders=2}:new CharacterIdentity());
                for(int equipment=-1;equipment<4;equipment++){
                    combat.enabled=equipment>=0;bridge.enabled=equipment>=0;if(equipment>=0)Assert.That(combat.TryEquip((WeaponKind)equipment),Is.True);
                    string name=equipment<0?"Unarmed":((WeaponKind)equipment).ToString();
                    foreach(float magnitude in new[]{.5f,1f})for(int d=0;d<8;d++){
                        Neutral();yield return Frames(2);actor.Teleport(new Vector3(300,0,300),Quaternion.identity);
                        float yaw=d%2==0?0:90;rig.SetOrbitAngles(yaw,d%2==0?10:30);
                        var direction=(Vector2)(Quaternion.Euler(0,0,-45*d)*Vector3.up);Inputs.QueueStateEvent(pad,new GamepadState{leftStick=direction*magnitude});yield return Settle(.28f);yield return new WaitForEndOfFrame();
                        Assert.That(avatar.Gait,Is.EqualTo(magnitude<1?PixelGait.Walk:PixelGait.Run));Assert.That(Vector3.Dot(avatar.Portrait.transform.up,Vector3.up),Is.GreaterThan(.9999f));
                        Assert.That(sockets.WeaponRenderer.enabled,Is.EqualTo(equipment>=0));Assert.That(Object.FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy),Is.False);FiniteCamera();
                        trace.Add(new MotionRow{equipment=name,sprite=avatar.Portrait.sprite.name,gait=avatar.Gait.ToString(),look=d,direction=avatar.DirectionIndex,pixelScale=avatar.LogicalPixelsPerTexel,magnitude=magnitude,pitch=rig.RenderedPitch,customized=customized,position=actor.transform.position});
                        yield return Capture((customized?"custom-":"default-")+name+"-"+avatar.Gait+"-"+d);
                    }
                    Neutral();yield return Settle();Assert.That(avatar.Gait,Is.EqualTo(PixelGait.Idle));
                }
            }
            File.WriteAllLines(Path.Combine(captures,"motion-trace.jsonl"),trace.Select(JsonUtility.ToJson));Assert.That(trace.Count,Is.EqualTo(160));
            Debug.Log("[ORBIT-MOTION] 160 actual input/motor/Brain samples, unarmed+four weapons, default+combined, Walk/Run, eight headings, pitch10/30 and yaw0/90. "+captures);
        }
        [UnityTest,Timeout(180000)]public IEnumerator FourActualGameViewResolutionsRenderOrbitWeaponsAndPauseWithoutClippingControls()
        {
            var assembly=typeof(UnityEditor.Editor).Assembly;var sizesType=assembly.GetType("UnityEditor.GameViewSizes");var catalog=sizesType.BaseType.GetProperty("instance",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).GetValue(null);
            var group=sizesType.GetProperty("currentGroup").GetValue(catalog);var gt=group.GetType();int first=(int)gt.GetMethod("GetTotalCount").Invoke(group,null),added=0;
            var wt=assembly.GetType("UnityEditor.GameView");var window=EditorWindow.GetWindow(wt);var selection=wt.GetProperty("selectedSizeIndex",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);int previous=(int)selection.GetValue(window);
            var sizeType=assembly.GetType("UnityEditor.GameViewSize");var modeType=assembly.GetType("UnityEditor.GameViewSizeType");int frames=0;
            try{
                foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){
                    var entry=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(modeType,"FixedResolution"),size.x,size.y,"Edrath orbit temporary verification"});gt.GetMethod("AddCustomSize").Invoke(group,new[]{entry});selection.SetValue(window,first+added++);window.Focus();window.Repaint();
                    float deadline=Time.realtimeSinceStartup+25;while(Screen.width!=size.x||Screen.height!=size.y||ShaderUtil.anythingCompiling){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
                    control.ApplyApplicationFocus(true);control.ResumeWorld();Neutral();yield return Ready();
                    foreach(WeaponKind weapon in Enum.GetValues(typeof(WeaponKind))){Assert.That(combat.TryEquip(weapon),Is.True);rig.SetOrbitAngles(135,25);yield return Settle(.2f);yield return Capture("resolution-"+weapon+"-"+size.x+"x"+size.y);frames++;Assert.That(avatar.LogicalPixelsPerTexel,Is.GreaterThanOrEqualTo(1));}
                    control.PauseWorld();yield return Frames(2);Canvas.ForceUpdateCanvases();var menu=Object.FindAnyObjectByType<CameraPauseView>();
                    foreach(var button in menu.GetComponentsInChildren<UnityEngine.UI.Button>()){
                        var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                        foreach(var corner in corners)Assert.That(new Rect(-1,-1,size.x+2,size.y+2).Contains(RectTransformUtility.WorldToScreenPoint(null,corner)),Is.True,"Pause button outside screen: "+button.name);
                    }
                    yield return Capture("resolution-pause-"+size.x+"x"+size.y);frames++;control.ResumeWorld();yield return Ready();
                }
            }finally{selection.SetValue(window,previous);for(int i=added-1;i>=0;i--)gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{first+i});window.Repaint();}
            Assert.That(frames,Is.EqualTo(20));Debug.Log("[ORBIT-RESOLUTIONS] 16 actual GameView world+UI weapon captures and four pause captures at requested resolutions. "+captures);
        }
        [UnityTearDown] public IEnumerator End()
        {
            if(control!=null)control.enabled=false;Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(mouse!=null&&mouse.added)Inputs.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)Inputs.RemoveDevice(keyboard);if(pad!=null&&pad.added)Inputs.RemoveDevice(pad);
            foreach(var item in objects)if(item!=null)Object.Destroy(item);objects.Clear();if(settings!=null)Object.Destroy(settings);focus?.Dispose();yield return null;
            foreach(var profile in temporaryProfiles)if(profile!=null)Object.Destroy(profile);temporaryProfiles.Clear();
        }
    }
}
#endif
