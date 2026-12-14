#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

namespace Edrath.Tests
{
    public sealed class ProtagonistJourneyTests
    {
        private ProtagonistController player;private ThirdPersonCameraRig rig;private GameplayInputReader reader;
        private PlayerMovementSettings profile;private Keyboard keyboard;private Gamepad pad;private Mouse mouse;
        private Transform view;private readonly List<GameObject> fixtures=new List<GameObject>();private string evidence;
        private static readonly Vector3 TestOrigin=new Vector3(1000,0,1000);
        private InputFocusTestScope inputScope;
        [UnitySetUp] public IEnumerator SetUp()
        {
            inputScope=new InputFocusTestScope();
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.PrototypeRoom,LoadSceneMode.Single);yield return null;yield return null;
            PreviousCameraRegression.Select();
            player=UnityEngine.Object.FindFirstObjectByType<ProtagonistController>();rig=UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            reader=UnityEngine.Object.FindFirstObjectByType<GameplayInputReader>();Assert.That(player,Is.Not.Null);
            player.enabled=false;rig.enabled=false;
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled=false;
            keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),player.transform,rig.Output,new InputDevice[]{keyboard,pad,mouse});
            profile=UnityEngine.Object.Instantiate(player.Settings);player.ApplySettings(profile);
            view=new GameObject("MovementViewFixture").transform;fixtures.Add(view.gameObject);view.rotation=Quaternion.Euler(17,0,0);player.BindInput(reader,view);
            Box("TestGround",TestOrigin+Vector3.down*.5f,new Vector3(80,1,80));
            Physics.SyncTransforms();player.Teleport(TestOrigin,Quaternion.identity);rig.SnapToTarget();
            evidence=Path.GetFullPath("Docs/Verification/Protagonist/captures-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));Directory.CreateDirectory(evidence);
            yield return null;
        }
        private GameObject Box(string name,Vector3 position,Vector3 scale)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);obj.name=name;obj.transform.position=position;obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Floor.mat");fixtures.Add(obj);return obj;
        }
        private void Step(Vector2 input,int frames=60,float dt=1f/60) {for(int i=0;i<frames;i++)player.Step(input,dt);}
        private IEnumerator Keys(params Key[] keys)
        {
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;yield return null;reader.Sample();
        }
        [UnityTest] public IEnumerator EightKeyboardDirectionsUseTheExistingInputFunnelAndHaveNoDiagonalBonus()
        {
            Key[][] keys={new[]{Key.W},new[]{Key.W,Key.D},new[]{Key.D},new[]{Key.D,Key.S},new[]{Key.S},new[]{Key.S,Key.A},new[]{Key.A},new[]{Key.A,Key.W}};
            Vector2[] expected={Vector2.up,new Vector2(1,1),Vector2.right,new Vector2(1,-1),Vector2.down,new Vector2(-1,-1),Vector2.left,new Vector2(-1,1)};
            float minimum=float.PositiveInfinity,maximum=0;
            for(int i=0;i<keys.Length;i++){
                yield return Keys();player.Teleport(TestOrigin,Quaternion.identity);yield return Keys(keys[i]);
                Assert.That(Vector2.Dot(reader.Frame.Move.normalized,expected[i].normalized),Is.GreaterThan(.999f));
                Step(reader.Frame.Move,60);var delta=Vector3.ProjectOnPlane(player.transform.position-TestOrigin,Vector3.up);
                Assert.That(delta.magnitude,Is.GreaterThan(3));
                Assert.That(Vector3.Dot(delta.normalized,new Vector3(expected[i].x,0,expected[i].y).normalized),Is.GreaterThan(.995f));
                Assert.That(player.Motor.Grounded,Is.True);Assert.That(Vector3.Dot(player.transform.forward,delta.normalized),Is.GreaterThan(.995f));
                minimum=Mathf.Min(minimum,delta.magnitude);maximum=Mathf.Max(maximum,delta.magnitude);
            }
            Assert.That(maximum-minimum,Is.LessThan(.035f));Debug.Log("[PLAYER-MEASURE] eightDirections min="+minimum+" max="+maximum);
            yield return Keys(Key.LeftArrow);Assert.That(reader.Frame.Move.x,Is.LessThan(-.99f));
        }
        [UnityTest] public IEnumerator GamepadKeepsAnalogMagnitudeAndMovementIsRelativeToTheView()
        {
            view.rotation=Quaternion.Euler(17,90,0);
            foreach(float magnitude in new[]{.35f,.75f,1f}){
                player.Teleport(TestOrigin,Quaternion.identity);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(0,magnitude)});yield return null;yield return null;reader.Sample();
                Assert.That(reader.ActiveDevice,Is.EqualTo(InputDeviceKind.Gamepad));
                float wanted=reader.Frame.Move.magnitude*profile.MoveSpeed;Step(reader.Frame.Move);
                Assert.That(player.RequestedPlanarVelocity.magnitude,Is.EqualTo(wanted).Within(.01f));
                Assert.That(player.transform.position.x-TestOrigin.x,Is.GreaterThan(.5f));Assert.That(Mathf.Abs(player.transform.position.z-TestOrigin.z),Is.LessThan(.03f));
            }
            yield return Capture("01-gamepad-camera-relative",1920,1080);
        }
        [UnityTest] public IEnumerator AccelerationDecelerationAndDirectionReversalAreBounded()
        {
            player.Step(Vector2.up,1f/60);Assert.That(player.RequestedPlanarVelocity.magnitude,Is.LessThan(.25f));
            Step(Vector2.up);Assert.That(player.RequestedPlanarVelocity.magnitude,Is.EqualTo(profile.MoveSpeed).Within(.001f));
            var before=player.transform.position;player.Step(Vector2.zero,1f/60);
            Assert.That(player.RequestedPlanarVelocity.magnitude,Is.GreaterThan(3.5f));
            Step(Vector2.zero,30);Assert.That(player.RequestedPlanarVelocity.magnitude,Is.LessThan(.001f));
            Assert.That(Vector3.Distance(before,player.transform.position),Is.LessThan(.6f));
            Step(Vector2.down);Assert.That(player.RequestedPlanarVelocity.z,Is.LessThan(-3.99f));
            Assert.That(Vector3.Angle(player.transform.forward,Vector3.back),Is.LessThan(.1f));yield return null;
        }
        [UnityTest] public IEnumerator NativeCollisionStopsAtWallsAndItsLayerMaskNegativeControlIsReal()
        {
            var wall=Box("Wall",TestOrigin+new Vector3(0,1.5f,3),new Vector3(8,3,.4f));Physics.SyncTransforms();
            Step(Vector2.up,150);Assert.That(player.transform.position.z-TestOrigin.z,Is.LessThan(2.48f));
            Assert.That((player.Motor.Collisions&CollisionFlags.Sides)!=0,Is.True);Assert.That(player.Motor.Grounded,Is.True);
            yield return Capture("02a-wall-blocked",1920,1080);
            float blockedZ=player.transform.position.z;wall.GetComponent<Collider>().enabled=false;Step(Vector2.up,30);
            Assert.That(player.transform.position.z-blockedZ,Is.GreaterThan(1.5f),"Removing the obstacle must change the journey.");
            yield return Capture("02b-wall-removed-negative-control",1920,1080);
        }
        [UnityTest] public IEnumerator GravityLandsAndHoldsGroundAtDifferentFrameRates()
        {
            foreach(int fps in new[]{30,60,120}){
                player.Teleport(TestOrigin+Vector3.up*3,Quaternion.identity);Step(Vector2.zero,(int)(fps*.3f),1f/fps);
                Assert.That(player.transform.position.y,Is.EqualTo(2.1f).Within(.035f));Assert.That(player.Motor.Grounded,Is.False);
                Step(Vector2.zero,fps*2,1f/fps);Assert.That(player.Motor.Grounded,Is.True);Assert.That(Mathf.Abs(player.transform.position.y),Is.LessThan(.07f));
                var standing=player.transform.position;Step(Vector2.zero,fps,1f/fps);Assert.That(Vector3.Distance(standing,player.transform.position),Is.LessThan(.004f));
            }
            int mask=profile.GroundLayers;profile.GroundLayers=0;player.Motor.ProbeGround(false);Assert.That(player.Motor.Grounded,Is.False);
            profile.GroundLayers=mask;player.Motor.ProbeGround(false);Assert.That(player.Motor.Grounded,Is.True);
            yield return Capture("03-ground-contact",1920,1080);
        }
        [UnityTest] public IEnumerator RampContactIsStableAndDimensionsCanBeConfigured()
        {
            var ramp=Box("Ramp20",TestOrigin+Vector3.up,new Vector3(8,.3f,8));ramp.transform.rotation=Quaternion.Euler(-20,0,0);Physics.SyncTransforms();
            player.Teleport(TestOrigin+new Vector3(0,1.8f,-2),Quaternion.identity);Step(Vector2.zero,120);Assert.That(player.Motor.Grounded,Is.True);
            float initialY=player.transform.position.y;int offGround=0;
            for(int i=0;i<70;i++){player.Step(Vector2.up,1f/60);if(!player.Motor.Grounded)offGround++;}
            Assert.That(player.transform.position.y-initialY,Is.GreaterThan(.8f));Assert.That(offGround,Is.LessThanOrEqualTo(2));
            profile.Height=2.2f;profile.Radius=.45f;player.ApplySettings(profile);
            Assert.That(player.Motor.Capsule.height,Is.EqualTo(2.2f));Assert.That(player.Motor.Capsule.center.y,Is.EqualTo(1.1f));
            yield return Capture("04-ramp-and-configurable-body",1920,1080);
        }
        [UnityTest] public IEnumerator HeldSideAndBackwardInputDoNotCreateACameraCharacterFeedbackLoop()
        {
            player.BindInput(reader,rig.Output.transform);
            foreach(var direction in new[]{Vector2.left,Vector2.down}){
                player.Teleport(TestOrigin,Quaternion.identity);rig.SnapToTarget();Vector3 expected=direction==Vector2.left?Vector3.left:Vector3.back;
                float maxTurn=0;var last=rig.Output.transform.rotation;
                for(int i=0;i<240;i++){
                    player.Step(direction,1f/60);rig.Step(1f/60);
                    Assert.That(Vector3.Dot(player.DesiredDirection.normalized,expected),Is.GreaterThan(.999f));
                    maxTurn=Mathf.Max(maxTurn,Quaternion.Angle(last,rig.Output.transform.rotation));last=rig.Output.transform.rotation;
                }
                Assert.That(Vector3.Dot((player.transform.position-TestOrigin).normalized,expected),Is.GreaterThan(.999f));
                Assert.That(Vector3.Angle(Vector3.ProjectOnPlane(rig.Output.transform.forward,Vector3.up),player.transform.forward),Is.LessThan(.2f));
                Assert.That(maxTurn,Is.LessThan(2.1f));
            }
            yield return Capture("05-backward-held-camera-behind",1920,1080);
        }
        [UnityTest] public IEnumerator ProductionUpdateFollowsRealKeyboardAndFramesTheMovingActorAtSeveralAspects()
        {
            player.BindInput(reader,rig.Output.transform);rig.SnapToTarget();player.enabled=true;rig.enabled=true;
            var begin=player.transform.position;int firstFrame=Time.frameCount;float start=Time.realtimeSinceStartup;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            while(Time.realtimeSinceStartup-start<.8f){Assert.That(Time.realtimeSinceStartup-start,Is.LessThan(10));yield return new WaitForEndOfFrame();}
            Assert.That(Time.frameCount-firstFrame,Is.GreaterThan(15));Assert.That(Vector3.Distance(begin,player.transform.position),Is.GreaterThan(1));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            player.enabled=false;rig.enabled=false;Step(Vector2.zero,60);rig.SnapToTarget();
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,960),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){
                rig.Output.aspect=(float)size.x/size.y;rig.SnapToTarget();
                foreach(float y in new[]{.1f,profile.Height-.05f}){var p=rig.Output.WorldToViewportPoint(player.transform.position+Vector3.up*y);Assert.That(p.z,Is.GreaterThan(0));Assert.That(p.x,Is.InRange(.05f,.95f));Assert.That(p.y,Is.InRange(.03f,.97f));}
                yield return Capture("06-aspect-"+size.x+"x"+size.y,size.x,size.y);
            }
            Debug.Log("[PLAYER-LIVE] frames="+(Time.frameCount-firstFrame)+" displacement="+Vector3.Distance(begin,player.transform.position));
        }
        [UnityTest] public IEnumerator CinemachineAvoidsObstaclesWithTheActualActorAndDoesNotTreatItsBodyAsAnObstacle()
        {
            player.BindInput(reader,rig.Output.transform);
            Box("CameraWall",TestOrigin+new Vector3(0,2,-2.5f),new Vector3(12,4,.4f));
            Physics.SyncTransforms();rig.SnapToTarget();
            int mask=rig.Settings.ObstacleLayers;
            Assert.That(mask&(1<<player.gameObject.layer),Is.Zero);
            for(int i=0;i<180;i++){
                player.Step(Vector2.zero,1f/60);rig.Step(1f/60);
                Assert.That(Physics.Linecast(player.CameraReference.position+Vector3.up*rig.Settings.TargetPivotHeight,
                    rig.Output.transform.position,mask,QueryTriggerInteraction.Ignore),Is.False);
                Assert.That(Physics.CheckSphere(rig.Output.transform.position,rig.Follower.AvoidObstacles.CameraRadius-.015f,
                    mask,QueryTriggerInteraction.Ignore),Is.False);
            }
            Assert.That(Vector3.Distance(rig.Output.transform.position,player.transform.position),Is.LessThan(4));
            yield return Capture("07-actor-camera-wall-resolved",1920,1080);
            Vector3 last=rig.Output.transform.position;float maxStep=0;
            for(int i=0;i<150;i++){
                player.Step(Vector2.up,1f/60);rig.Step(1f/60);
                maxStep=Mathf.Max(maxStep,Vector3.Distance(last,rig.Output.transform.position));last=rig.Output.transform.position;
            }
            Assert.That(maxStep,Is.LessThan(.5f));
            Step(Vector2.zero,60);for(int i=0;i<240;i++)rig.Step(1f/60);
            var offset=rig.Output.transform.position-player.transform.position;
            Assert.That(offset.y,Is.EqualTo(rig.Settings.Height).Within(.03f));
            Assert.That(Vector3.ProjectOnPlane(offset,Vector3.up).magnitude,
                Is.EqualTo(rig.Settings.Distance*Mathf.Cos(rig.Settings.Inclination*Mathf.Deg2Rad)).Within(.04f));
            var resting=rig.Output.transform.position;float jitter=0;
            for(int i=0;i<120;i++){player.Step(Vector2.zero,1f/60);rig.Step(1f/60);jitter=Mathf.Max(jitter,Vector3.Distance(resting,rig.Output.transform.position));}
            Assert.That(jitter,Is.LessThan(.001f));
            Debug.Log("[PLAYER-CAMERA] recoveryStep="+maxStep+" restJitter="+jitter);
        }
        [UnityTest] public IEnumerator PrototypeRoomRunsTheActorAndKeepsTheOrthographicCameraRecoverable()
        {
            // Use the actual room, composition root and PlayerLoop, not the isolated test floor.
            player.Teleport(new Vector3(-3,0,-1.5f),Quaternion.identity);
            player.BindInput(reader,rig.Output.transform);rig.SnapToTarget();player.enabled=true;rig.enabled=true;
            EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled=true;
            var binding=UnityEngine.Object.FindFirstObjectByType<ProtagonistSceneBinding>();
            yield return Keys(Key.W,Key.D);
            float until=Time.realtimeSinceStartup+.4f;
            while(Time.realtimeSinceStartup<until)yield return null;
            yield return Keys();until=Time.realtimeSinceStartup+.4f;
            while(Time.realtimeSinceStartup<until)yield return null;
            Assert.That(player.Motor.Grounded,Is.True);Assert.That(rig.Target,Is.EqualTo(player.CameraReference));
            Assert.That(Vector3.Distance(player.transform.position,new Vector3(-3,0,-1.5f)),Is.GreaterThan(.4f));
            yield return new WaitForEndOfFrame();
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(evidence,"08-prototype-game-view.png"),image.EncodeToPNG());UnityEngine.Object.Destroy(image);
            binding.ToggleCamera();yield return null;Assert.That(rig.Output.orthographic,Is.True);
            Assert.That(rig.Output.GetComponent<OrthographicFollowRig>().Target,Is.EqualTo(player.CameraReference));
            binding.ToggleCamera();yield return null;Assert.That(rig.Output.orthographic,Is.False);
            binding.ResetTrial();yield return null;
            Assert.That(Vector3.Distance(player.transform.position,new Vector3(-3,0,-1.5f)),Is.LessThan(.07f));
            Assert.That(UnityEngine.Object.FindObjectsByType<GameplayInputReader>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            yield return Capture("09-prototype-provisional-actor",1920,1080);
        }
        [UnityTest] public IEnumerator ReleasingAndRestartingMovementRebasesToTheRearCameraWithoutOscillation()
        {
            player.BindInput(reader,rig.Output.transform);
            yield return Keys(Key.S);
            for(int i=0;i<240;i++){player.Step(reader.Frame.Move,1f/60);rig.Step(1f/60);}
            Assert.That(Vector3.Dot(player.DesiredDirection.normalized,Vector3.back),Is.GreaterThan(.999f));
            yield return Keys();
            for(int i=0;i<60;i++){player.Step(reader.Frame.Move,1f/60);rig.Step(1f/60);}
            var forward=Vector3.ProjectOnPlane(rig.Output.transform.forward,Vector3.up).normalized;
            Assert.That(Vector3.Dot(forward,Vector3.back),Is.GreaterThan(.999f));
            yield return Keys(Key.W);
            var before=player.transform.position;
            for(int i=0;i<120;i++){
                player.Step(reader.Frame.Move,1f/60);rig.Step(1f/60);
                Assert.That(Vector3.Dot(player.DesiredDirection.normalized,forward),Is.GreaterThan(.999f));
            }
            Assert.That(Vector3.Dot((player.transform.position-before).normalized,forward),Is.GreaterThan(.999f));
            yield return Capture("10-release-rebase-to-current-camera",1920,1080);
        }
        private IEnumerator Capture(string name,int width,int height)
        {
            rig.Output.aspect=(float)width/height;rig.SnapToTarget();yield return null;
            float deadline=Time.realtimeSinceStartup+45;while(ShaderUtil.anythingCompiling){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
            var old=rig.Output.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
            try{rig.Output.targetTexture=rt;rig.Output.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
                File.WriteAllBytes(Path.Combine(evidence,name+".png"),texture.EncodeToPNG());
                File.WriteAllText(Path.Combine(evidence,name+".json"),JsonUtility.ToJson(new Shot{name=name,frame=Time.frameCount,position=player.transform.position,velocity=player.Motor.Velocity,grounded=player.Motor.Grounded,cameraPosition=rig.Output.transform.position},true));
                Debug.Log("[PLAYER-SHOT] "+name+" frame="+Time.frameCount+" actor="+player.transform.position);
            }finally{rig.Output.targetTexture=old;RenderTexture.active=active;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(texture);}
        }
        [Serializable] private sealed class Shot{public string name;public int frame;public Vector3 position,velocity,cameraPosition;public bool grounded;}
        [UnityTearDown] public IEnumerator TearDown()
        {
            if(player!=null)player.enabled=false;if(rig!=null)rig.enabled=false;
            foreach(var go in fixtures)if(go!=null)UnityEngine.Object.Destroy(go);fixtures.Clear();
            if(keyboard!=null&&keyboard.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            if(pad!=null&&pad.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            if(mouse!=null&&mouse.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            if(profile!=null)UnityEngine.Object.Destroy(profile);yield return null;
            inputScope?.Dispose();inputScope=null;
        }
    }
}
#endif
