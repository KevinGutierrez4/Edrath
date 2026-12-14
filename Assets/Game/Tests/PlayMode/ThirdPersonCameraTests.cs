#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.CameraSystem;
using Edrath.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class ThirdPersonCameraTests
    {
        private ThirdPersonCameraRig rig;
        private ThirdPersonCameraSettings profile;
        private CameraTargetPreview preview;
        private readonly List<GameObject> obstacles=new List<GameObject>();
        private string captures;
        private UnityEngine.Camera camera;
        private Transform target;
        private InputFocusTestScope inputScope;
        [UnitySetUp] public IEnumerator SetUp()
        {
            inputScope=new InputFocusTestScope();
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.PrototypeRoom,LoadSceneMode.Single);
            yield return null;yield return null;
            PreviousCameraRegression.Select();
            rig=UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>();Assert.That(rig,Is.Not.Null);
            // Preserve the approved camera journeys against their isolated, archived fixture.
            // Never let these scripted journeys write the protagonist's transform.
            var actor=UnityEngine.Object.FindFirstObjectByType<Edrath.Player.ProtagonistController>();
            if(actor!=null)actor.gameObject.SetActive(false);
            preview=Resources.FindObjectsOfTypeAll<CameraTargetPreview>().Single(p=>p.gameObject.scene.path==PhaseOneScenes.PrototypeRoom);
            preview.gameObject.SetActive(true);target=preview.transform;target.SetPositionAndRotation(new Vector3(-3,0,-1.5f),Quaternion.identity);
            foreach(string name in new[]{"CameraTestPanel","CameraTestTitle","CameraRouteButton","CameraTurnButton","CameraStopButton","CameraObstacleButton","CameraLegacyButton"})
                foreach(var t in target.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)))if(t.name==name)t.gameObject.SetActive(true);
            camera=rig.Output;camera.GetComponent<OrthographicFollowRig>().Bind(target);rig.Bind(target);rig.UsePerspective();
            preview.Stop();profile=UnityEngine.Object.Instantiate(rig.Settings);rig.SetSettings(profile);rig.enabled=false;
            captures=Path.GetFullPath("Docs/Verification/ThirdPersonCamera/captures-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"));
            Directory.CreateDirectory(captures);Physics.SyncTransforms();rig.SnapToTarget();
        }
        private void Advance(int frames=120,float dt=1f/60) {for(int i=0;i<frames;i++)rig.Step(dt);}
        private void Framed()
        {
            foreach(float y in new[]{0.1f,0.9f,1.75f}) {
                var p=camera.WorldToViewportPoint(target.position+Vector3.up*y);
                Assert.That(p.z,Is.GreaterThan(camera.nearClipPlane));
                Assert.That(p.x,Is.InRange(.05f,.95f));Assert.That(p.y,Is.InRange(.03f,.97f));
            }
        }
        private GameObject Obstacle(PrimitiveType type,Vector3 position,Vector3 scale)
        {
            var obj=GameObject.CreatePrimitive(type);obj.name="CameraTestObstacle";obj.transform.position=position;obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Environment/Phase1_Stone.mat");
            obstacles.Add(obj);Physics.SyncTransforms();return obj;
        }
        private bool Occluded() => Physics.Linecast(target.position+Vector3.up*profile.TargetPivotHeight,camera.transform.position,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        private void ClearEnvelope()
        {
            float radius=rig.Follower.AvoidObstacles.CameraRadius-.015f;
            Assert.That(Physics.CheckSphere(camera.transform.position,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),Is.False,
                "Camera safety envelope overlaps geometry at "+camera.transform.position);
        }
        [UnityTest] public IEnumerator FollowsWithoutDistanceHeightDriftOrStationaryJitter()
        {
            Framed();float maxDistanceError=0,maxHeightError=0;
            for(int i=0;i<240;i++){
                target.position+=Vector3.forward/120;rig.Step(1f/60);
                var offset=camera.transform.position-target.position;
                maxDistanceError=Mathf.Max(maxDistanceError,Mathf.Abs(Vector3.ProjectOnPlane(offset,Vector3.up).magnitude-profile.Distance*Mathf.Cos(profile.Inclination*Mathf.Deg2Rad)));
                maxHeightError=Mathf.Max(maxHeightError,Mathf.Abs(offset.y-profile.Height));Framed();
            }
            Assert.That(maxDistanceError,Is.LessThan(.25f));Assert.That(maxHeightError,Is.LessThan(.02f));
            Advance();var p=camera.transform.position;float jitter=0;
            for(int i=0;i<180;i++){rig.Step(1f/60);jitter=Mathf.Max(jitter,Vector3.Distance(p,camera.transform.position));}
            Assert.That(jitter,Is.LessThan(.001f));
            Debug.Log("[CAMERA-MEASURE] distanceError="+maxDistanceError+" heightError="+maxHeightError+" stationaryJitter="+jitter);
            yield return Capture("01-follow",1920,1080);
        }
        [UnityTest] public IEnumerator TurnsSmoothlyAndReturnsBehindTheTarget()
        {
            target.rotation=Quaternion.Euler(0,90,0);float maxStep=0;var previous=camera.transform.rotation;
            for(int i=0;i<240;i++){
                rig.Step(1f/60);maxStep=Mathf.Max(maxStep,Quaternion.Angle(previous,camera.transform.rotation));previous=camera.transform.rotation;
                ClearEnvelope();if(i==24)yield return Capture("02-turn-transition",1920,1080);
            }
            var forward=Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized;
            Assert.That(Vector3.Angle(forward,target.forward),Is.LessThan(.1f));
            Assert.That(maxStep,Is.LessThan(2.1f));Framed();
            Assert.That(Vector3.Dot(camera.transform.position-target.position,target.forward),Is.LessThan(-5.5f));
            Debug.Log("[CAMERA-MEASURE] maxTurnStep60Hz="+maxStep);
            yield return Capture("03-behind-after-turn",1920,1080);
        }
        [UnityTest] public IEnumerator AutomaticLateUpdateFollowsOnTheActualPlayerLoop()
        {
            rig.enabled=true;yield return null;
            int firstFrame=Time.frameCount;var firstPosition=camera.transform.position;float started=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-started<1.25f || Time.frameCount-firstFrame<60){
                Assert.That(Time.realtimeSinceStartup-started,Is.LessThan(20));
                target.position+=Vector3.forward*(Time.deltaTime*.7f);
                yield return new WaitForEndOfFrame();
                Assert.That(Mathf.Abs(camera.transform.position.y-target.position.y-profile.Height),Is.LessThan(.03f));
                Framed();ClearEnvelope();
            }
            Assert.That(Time.frameCount-firstFrame,Is.GreaterThanOrEqualTo(59));
            Assert.That(Vector3.Distance(firstPosition,camera.transform.position),Is.GreaterThan(.5f));
            string shot=Path.Combine(captures,"11-live-game-view.png");
            ScreenCapture.CaptureScreenshot(shot);
            float deadline=Time.realtimeSinceStartup+15;
            while(!File.Exists(shot)){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
            Debug.Log("[CAMERA-LIVE] advancedFrames="+(Time.frameCount-firstFrame)+" screen="+Screen.width+"x"+Screen.height);
            yield return Capture("12-live-camera-render",1920,1080);
            rig.enabled=false;
        }
        [UnityTest] public IEnumerator WallOcclusionHasANegativeControlAndDampedRecovery()
        {
            var wall=Obstacle(PrimitiveType.Cube,target.position+new Vector3(0,1.7f,-3),new Vector3(4,3.4f,.5f));
            profile.ObstacleLayers=0;rig.SnapToTarget();Assert.That(Occluded(),Is.True,"Negative control must detect blocked sight line.");
            profile.ObstacleLayers=Physics.DefaultRaycastLayers;rig.SnapToTarget();ClearEnvelope();
            Assert.That(Occluded(),Is.False);Framed();
            float close=Vector3.Distance(camera.transform.position,target.position);
            Assert.That(close,Is.LessThan(4));yield return Capture("04-wall-resolved",1920,1080);
            wall.SetActive(false);Physics.SyncTransforms();var old=camera.transform.position;rig.Step(1f/60);
            Assert.That(Vector3.Distance(old,camera.transform.position),Is.LessThan(.5f),"Recovery must not jump straight to full boom length.");
            float maxRecoveryStep=0;
            for(int i=0;i<240;i++){old=camera.transform.position;rig.Step(1f/60);maxRecoveryStep=Mathf.Max(maxRecoveryStep,Vector3.Distance(old,camera.transform.position));ClearEnvelope();}
            Assert.That(maxRecoveryStep,Is.LessThan(.5f));Assert.That(Vector3.Distance(camera.transform.position,target.position),Is.GreaterThan(close+1));
            Debug.Log("[CAMERA-MEASURE] maxRecoveryStep60Hz="+maxRecoveryStep);
            yield return Capture("05-obstacle-recovery",1920,1080);
        }
        [UnityTest] public IEnumerator TreeStructureNearPlaneAndTurningStayOutsideColliders()
        {
            var tree=Obstacle(PrimitiveType.Capsule,target.position+new Vector3(0,2,-3),new Vector3(1.2f,2,1.2f));
            rig.SnapToTarget();ClearEnvelope();Assert.That(Occluded(),Is.False);Framed();
            yield return Capture("06-tree-resolved",1920,1080);
            tree.SetActive(false);
            Obstacle(PrimitiveType.Cube,target.position+new Vector3(-3,1.7f,0),new Vector3(.5f,3.4f,4));
            Physics.SyncTransforms();rig.SnapToTarget();target.rotation=Quaternion.Euler(0,90,0);
            for(int i=0;i<240;i++){rig.Step(1f/60);ClearEnvelope();}
            Assert.That(Occluded(),Is.False);yield return Capture("07-structure-after-turn",1920,1080);
        }
        [UnityTest] public IEnumerator DifferentAspectRatiosKeepTheWholeReferenceVisible()
        {
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,960),new Vector2Int(2560,1080),new Vector2Int(900,1600)}) {
                camera.aspect=(float)size.x/size.y;rig.SnapToTarget();Framed();ClearEnvelope();
                yield return Capture("08-aspect-"+size.x+"x"+size.y,size.x,size.y);
            }
        }
        [UnityTest] public IEnumerator TemporaryUiWorksWithKeyboardMouseAndGamepadWithoutFreeOrbit()
        {
            var kb=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();var pad=UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>();var mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");ReadOnlyArray<InputDevice>? previousDevices=asset.devices;
            try {
                asset.devices=new InputDevice[]{kb,pad,mouse};
                EventSystem.current.SetSelectedGameObject(preview.TurnButton.gameObject);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb,new KeyboardState(Key.Enter));yield return null;yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb,new KeyboardState());yield return null;
                Assert.That(Mathf.DeltaAngle(0,target.eulerAngles.y),Is.EqualTo(90).Within(.1f));
                EventSystem.current.SetSelectedGameObject(preview.RouteButton.gameObject);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return null;yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState());yield return null;
                Assert.That(preview.PlayingRoute,Is.True);preview.Stop();
                var centre=RectTransformUtility.WorldToScreenPoint(null,preview.RouteButton.transform.position);
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=centre,buttons=1});yield return null;yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=centre});yield return null;yield return null;
                Assert.That(preview.PlayingRoute,Is.True,"Mouse click must run the fixture route.");preview.Stop();
                EventSystem.current.GetComponent<InputSystemUIInputModule>().enabled=false;
                rig.SnapToTarget();var rotation=camera.transform.rotation;var position=camera.transform.position;var facing=target.rotation;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.one,leftStick=Vector2.right});
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(40,40),delta=new Vector2(500,200)});
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb,new KeyboardState(Key.W,Key.D));yield return null;yield return null;rig.Step(1f/60);
                Assert.That(Quaternion.Angle(target.rotation,facing),Is.LessThan(.001f));
                Assert.That(Quaternion.Angle(camera.transform.rotation,rotation),Is.LessThan(.001f));
                Assert.That(Vector3.Distance(camera.transform.position,position),Is.LessThan(.001f));
                yield return Capture("09-device-input-no-orbit",1920,1080);
            } finally {asset.devices=previousDevices;UnityEngine.InputSystem.InputSystem.RemoveDevice(kb);UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);}
        }
        [UnityTest] public IEnumerator LegacyCameraIsRecoverableAndFrameRatesConverge()
        {
            rig.UseLegacy();Assert.That(camera.orthographic,Is.True);Assert.That(camera.GetComponent<OrthographicFollowRig>().enabled,Is.True);
            yield return Capture("10-legacy-recovery",1920,1080);
            rig.UsePerspective();rig.enabled=false;Assert.That(camera.orthographic,Is.False);
            var positions=new List<Vector3>();
            foreach(int fps in new[]{30,60,120}) {
                target.rotation=Quaternion.identity;rig.SnapToTarget();target.rotation=Quaternion.Euler(0,90,0);
                Advance(fps*4,1f/fps);positions.Add(camera.transform.position);
            }
            Assert.That(Vector3.Distance(positions[0],positions[1]),Is.LessThan(.02f));Assert.That(Vector3.Distance(positions[1],positions[2]),Is.LessThan(.02f));
            Assert.That(UnityEngine.Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Length,Is.Zero);
            Assert.That(UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Length,Is.Zero);
        }
        private IEnumerator Capture(string name,int width,int height)
        {
            float deadline=Time.realtimeSinceStartup+45;while(ShaderUtil.anythingCompiling){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;}
            var old=camera.targetTexture;float aspect=camera.aspect;var active=RenderTexture.active;
            var rt=new RenderTexture(width,height,24);var image=new Texture2D(width,height,TextureFormat.RGB24,false);
            try {
                camera.targetTexture=rt;camera.aspect=(float)width/height;
                camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                string file=Path.Combine(captures,name+".png");File.WriteAllBytes(file,image.EncodeToPNG());
                File.WriteAllText(Path.Combine(captures,name+".json"),JsonUtility.ToJson(new Shot {test=name,width=width,height=height,frame=Time.frameCount,
                    perspective=!camera.orthographic,position=camera.transform.position,target=target.position,angles=camera.transform.eulerAngles,fov=camera.fieldOfView},true));
                Assert.That(new FileInfo(file).Length,Is.GreaterThan(10000));Debug.Log("[CAMERA-SHOT] "+name+" frame="+Time.frameCount+" camera="+camera.transform.position+" target="+target.position);
            } finally {camera.targetTexture=old;camera.aspect=aspect;RenderTexture.active=active;rt.Release();UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(image);}
        }
        [Serializable] private sealed class Shot {public string test;public int width,height,frame;public bool perspective;public Vector3 position,target,angles;public float fov;}
        [UnityTearDown] public IEnumerator TearDown()
        {
            foreach(var o in obstacles)if(o!=null)UnityEngine.Object.Destroy(o);obstacles.Clear();
            if(profile!=null)UnityEngine.Object.Destroy(profile);
            camera.targetTexture=null;yield return null;
            inputScope?.Dispose();inputScope=null;
        }
    }
}
#endif
