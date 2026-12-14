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
using Inputs=UnityEngine.InputSystem.InputSystem;

namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        [Serializable]private sealed class OrbitSample{public string equipment,sprite,gait;public int heading,view,pixelScale;public float yaw,pitch;public Vector3 position;public bool held,effects;}
        [Serializable]private sealed class FocusSample{public string utc;public bool focused,paused,blocked,cursorVisible;public int cursorLock;public float timeScale,yaw;public Vector3 position;}
        [Serializable]private sealed class PeerLaunch{public string utc,executable,method;public int pid;public string[] arguments;}
        [Serializable]private sealed class PeerExit{public string utc,method;public int pid,code;}
        [Serializable]private sealed class FloorMaterialWitness{public string utc,originalMaterial,originalShader,reusedMaterial,reusedShader,source;public bool supported;}
        private static string QuoteNativeArgument(string value)
        {
            var result=new System.Text.StringBuilder("\"");int slashes=0;
            foreach(char c in value){if(c=='\\'){slashes++;continue;}if(c=='\"'){result.Append('\\',slashes*2+1).Append(c);slashes=0;continue;}result.Append('\\',slashes).Append(c);slashes=0;}
            return result.Append('\\',slashes*2).Append('"').ToString();
        }
        private void OrbitNeutral(){Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});Inputs.QueueStateEvent(keyboard,new KeyboardState());Inputs.QueueStateEvent(pad,new GamepadState());}
        private IEnumerator OrbitWait(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return new WaitForEndOfFrame();}
        private IEnumerator OrbitReady(ThirdPersonOrbitControl control){float deadline=Time.realtimeSinceStartup+12;while(!control.WorldControlReady){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Native orbit world control: focused="+Application.isFocused+" paused="+control.IsPaused);yield return new WaitForEndOfFrame();}yield return new WaitForEndOfFrame();}
        private IEnumerator OrbitJourney()
        {
            var binding=FindAnyObjectByType<ProtagonistSceneBinding>();var actor=binding.Player;var rig=binding.CameraRig;var reader=FindAnyObjectByType<GameplayInputReader>();var control=binding.OrbitControl;
            if(control==null)throw new InvalidOperationException("Built scene must contain the configured orbit binding.");
            var actions=actor.GetComponent<CharacterActions>();var combat=actor.GetComponent<WeaponCombat>();var vitals=actor.GetComponent<CharacterVitals>();var avatar=actor.GetComponent<PixelMotionAvatar>();
            var appearance=actor.GetComponent<CharacterAppearance>();var savedLook=appearance.Identity.Copy();var bridge=actor.GetComponent<WeaponAnimationBridge>();var sockets=actor.GetComponent<WeaponHandSockets>();
            var source=Instantiate(reader.RuntimeActions);reader.Initialize(source,actor.transform.Find("WeaponAimOrigin"),rig.Output,new InputDevice[]{keyboard,pad,mouse});Destroy(source);actor.BindInput(reader,rig.Output.transform);
            control.enabled=true;control.UseFreeMode(true);OrbitNeutral();yield return OrbitReady(control);
            Add("Native free orbit captures world cursor",rig.IsFreeOrbit&&control.CursorCaptured&&Application.isFocused&&actor.ContinuousCameraMovement,"Actual Unity focus/cursor state; no ApplyApplicationFocus simulation in the native journey.");
            CaptureScreen("orbit-room-default");
            var room=FindAnyObjectByType<PrototypeRoomView>();int submitted=0;UnityEngine.Events.UnityAction restWitness=()=>submitted++;room.RestButton.onClick.AddListener(restWitness);
            Inputs.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));yield return OrbitWait(.1f);OrbitNeutral();yield return OrbitWait(.1f);room.RestButton.onClick.RemoveListener(restWitness);
            Add("Native world input does not submit selected HUD",submitted==0&&!UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents,"Actual virtual pad South must not activate the rest button selected by PrototypeRoomView.");
            for(int i=0;i<4;i++){Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f),delta=new Vector2(90/control.Settings.MouseSensitivity.x,0)});yield return new WaitForEndOfFrame();OrbitNeutral();yield return OrbitWait(.55f);CaptureScreen("orbit-room-turn-"+i);}
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="NativeOrbitFixture_NoAI";floor.transform.position=new Vector3(300,-.5f,300);floor.transform.localScale=new Vector3(80,1,80);
            // A primitive's implicit built-in material is not a URP fixture material
            // in the player. Reuse the real room's already-built floor material;
            // do not create shaders, alter scene assets or change the room.
            var fixtureRenderer=floor.GetComponent<Renderer>();var implicitMaterial=fixtureRenderer.sharedMaterial;
            var roomFloor=GameObject.Find("Floor");var roomRenderer=roomFloor==null?null:roomFloor.GetComponent<Renderer>();
            if(roomRenderer==null||roomRenderer.sharedMaterial==null)throw new InvalidOperationException("PrototypeRoom floor material required for native visual fixture.");
            var roomMaterial=roomRenderer.sharedMaterial;
            File.WriteAllText(Path.Combine(directory,"diagnostic-floor-material.json"),JsonUtility.ToJson(new FloorMaterialWitness{utc=DateTime.UtcNow.ToString("O"),originalMaterial=implicitMaterial==null?"null":implicitMaterial.name,originalShader=implicitMaterial==null||implicitMaterial.shader==null?"null":implicitMaterial.shader.name,reusedMaterial=roomMaterial.name,reusedShader=roomMaterial.shader==null?"null":roomMaterial.shader.name,supported=roomMaterial.shader!=null&&roomMaterial.shader.isSupported,source="Existing PrototypeRoom/Floor sharedMaterial; assets unchanged"},true));
            fixtureRenderer.sharedMaterial=roomMaterial;
            Add("Native diagnostic floor uses supported room URP material",roomMaterial.shader!=null&&roomMaterial.shader.isSupported&&roomMaterial.shader.name=="Universal Render Pipeline/Lit"&&fixtureRenderer.sharedMaterial==roomMaterial,"No implicit primitive material or Shader.Find; original/reused shader recorded.");Physics.SyncTransforms();
            actor.Teleport(new Vector3(300,0,300),Quaternion.identity);rig.SnapToTarget();appearance.Apply(new CharacterIdentity());vitals.RestoreAtRest();vitals.enabled=false;combat.World.ClearTransients();
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))combat.UnlockForTraining(kind);
            var root=actor.transform.position;var facing=actor.transform.rotation;float previous=rig.RenderedYaw,turn=0;var views=new HashSet<int>();int count=combat.Activations;
            for(int i=0;i<8;i++){
                Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f),delta=new Vector2(45/control.Settings.MouseSensitivity.x,0)});yield return new WaitForEndOfFrame();OrbitNeutral();yield return OrbitWait(.55f);
                turn+=Mathf.DeltaAngle(previous,rig.RenderedYaw);previous=rig.RenderedYaw;views.Add(avatar.DirectionIndex);CaptureScreen("orbit-view-"+avatar.DirectionIndex);
            }
            Add("Native mouse completes 360 and all eight upright views",Mathf.Abs(turn-360)<1&&views.Count==8&&Vector3.Dot(avatar.Portrait.transform.up,Vector3.up)>.9999f,"turn="+turn+" views="+string.Join(",",views));
            Add("Native look does not move or attack",Vector3.Distance(root,actor.transform.position)<.01f&&Quaternion.Angle(facing,actor.transform.rotation)<.1f&&combat.Activations==count,"Independent rendered camera, actor transform and combat activation counters.");
            float yaw=rig.RenderedYaw;Inputs.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right});yield return OrbitWait(.6f);OrbitNeutral();yield return OrbitWait(.55f);
            Add("Native right stick controls camera without movement",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.RenderedYaw))>30&&Vector3.Distance(root,actor.transform.position)<.01f,"Actual virtual gamepad events; physical DS4 remains deferred.");
            Inputs.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return OrbitWait(.1f);OrbitNeutral();yield return OrbitWait(.1f);
            Add("Native Escape pauses and frees cursor",control.IsPaused&&Time.timeScale==0&&Cursor.visible&&Cursor.lockState==CursorLockMode.None&&FindAnyObjectByType<CameraPauseView>()!=null,"Actual InputAction Pause -> production control -> uGUI.");CaptureScreen("orbit-pause");
            yaw=rig.RenderedYaw;float mana=vitals.Mana.Value;count=combat.Activations;
            Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(-8,Screen.height*.5f),buttons=1,delta=new Vector2(2000,1000)});Inputs.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.one,rightTrigger=1,leftStick=Vector2.up});yield return OrbitWait(.15f);
            control.ResumeWorld();yield return OrbitReady(control);yield return OrbitWait(.15f);
            Add("Native resume rejects held buttons sticks and background delta",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.RenderedYaw))<.1f&&combat.Activations==count&&vitals.Mana.Value==mana&&actor.RequestedPlanarVelocity.sqrMagnitude<.0001f,"Held right stick, movement and mouse/trigger require neutral release.");OrbitNeutral();yield return OrbitWait(.1f);
            control.PauseWorld();control.OpenAppearance();yield return OrbitWait(.1f);var creator=FindAnyObjectByType<CharacterCreatorView>();Add("Native orbit reuses creator with paused world",creator!=null&&Time.timeScale==0&&Cursor.visible,"Existing UI, no alternate creator.");
            if(creator==null)throw new InvalidOperationException("Orbit creator missing.");yield return ClickAppearanceButton(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Cancel"));yield return OrbitReady(control);
            control.PauseWorld();control.OpenArsenal();yield return OrbitWait(.1f);var arsenal=FindAnyObjectByType<WeaponArsenalView>();Add("Native orbit reuses arsenal with paused world",arsenal!=null&&Time.timeScale==0&&Cursor.visible,"Existing equipment UI.");if(arsenal==null)throw new InvalidOperationException("Orbit arsenal missing.");yield return ClickAppearanceButton(arsenal.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="CloseArsenal"));yield return OrbitReady(control);
            appearance.Apply(new CharacterIdentity{HairStyle=6,HairColor=4,Upper=3,Lower=2,Footwear=2,Cape=2,Scarf=1,Belt=2,Gloves=2,Shoulders=2});var trace=new List<OrbitSample>();
            for(int equipment=-1;equipment<4;equipment++){
                combat.enabled=bridge.enabled=equipment>=0;if(equipment>=0&&!combat.TryEquip((WeaponKind)equipment))throw new InvalidOperationException(combat.LastMessage);
                string name=equipment<0?"Unarmed":((WeaponKind)equipment).ToString();bool valid=true;
                foreach(float magnitude in new[]{.5f,1f})for(int d=0;d<8;d++){
                    OrbitNeutral();yield return OrbitWait(.04f);actor.Teleport(new Vector3(300,0,300),Quaternion.identity);rig.SetOrbitAngles(d%2==0?0:90,d%2==0?10:30);
                    var direction=(Vector2)(Quaternion.Euler(0,0,-45*d)*Vector3.up);Inputs.QueueStateEvent(pad,new GamepadState{leftStick=direction*magnitude});yield return OrbitWait(.3f);
                    bool effects=FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy);valid&=avatar.Gait==(magnitude<1?PixelGait.Walk:PixelGait.Run)&&sockets.WeaponRenderer.enabled==(equipment>=0)&&!effects&&Vector3.Dot(avatar.Portrait.transform.up,Vector3.up)>.9999f;
                    trace.Add(new OrbitSample{equipment=name,sprite=avatar.Portrait.sprite.name,gait=avatar.Gait.ToString(),heading=d,view=avatar.DirectionIndex,pixelScale=avatar.LogicalPixelsPerTexel,yaw=rig.RenderedYaw,pitch=rig.RenderedPitch,position=actor.transform.position,held=sockets.WeaponRenderer.enabled,effects=effects});CaptureScreen("orbit-motion-"+name+"-"+avatar.Gait+"-"+d);
                }
                OrbitNeutral();yield return OrbitWait(.5f);Add("Native free camera "+name+" walk run eight headings",valid&&avatar.Gait==PixelGait.Idle,"16 actual samples with combined modules, pitch10/30 and yaw0/90, no movement-only combat effects.");
            }
            File.WriteAllLines(Path.Combine(directory,"orbit-motion.jsonl"),trace.Select(JsonUtility.ToJson));combat.enabled=bridge.enabled=true;
            yield return OrbitCombatJourney(actor,rig,reader,combat);
            foreach(WeaponKind weapon in Enum.GetValues(typeof(WeaponKind))){combat.TryEquip(weapon);rig.SetOrbitAngles(135,25);yield return OrbitWait(.15f);foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})CaptureOrbitWorld(rig,avatar,size,"orbit-"+weapon);}
            appearance.Apply(savedLook);OrbitNeutral();yield return OrbitPerformanceWindows(control,actor,rig);
            control.UsePreviousMode();yield return OrbitWait(.15f);Add("Native previous camera remains recoverable",!rig.IsFreeOrbit&&!actor.ContinuousCameraMovement&&!reader.CameraLookEnabled,"Original profile and pointer/gesture behavior.");control.UseFreeMode(true);yield return OrbitReady(control);
            Add("Native free orbit restores without duplicate controllers",FindObjectsByType<ThirdPersonOrbitControl>().Length==1&&FindObjectsByType<ThirdPersonCameraRig>().Length==1&&Time.timeScale==1,"No duplicated scene/controller/clock owner.");
            if(deferNativeFocus)File.WriteAllText(Path.Combine(directory,"focus-explicitly-deferred.txt"),"Not executed, not approved. User deferred Alt+Tab on2026-11-07; result.json separates executed checks from NativeWindowFocusJourney. No simulated callback.");
            else yield return NativeWindowFocusJourney(control,actor,reader,combat);
            Destroy(floor);
        }
        private void CaptureOrbitWorld(ThirdPersonCameraRig rig,PixelMotionAvatar avatar,Vector2Int size,string prefix)
        {
            var camera=rig.Output;var old=camera.targetTexture;var active=RenderTexture.active;float aspect=camera.aspect;var target=new RenderTexture(size.x,size.y,24){antiAliasing=1,filterMode=FilterMode.Point};Texture2D image=null;
            try{target.Create();camera.targetTexture=target;camera.aspect=(float)size.x/size.y;rig.Step(0);avatar.Present(0);avatar.GetComponent<CharacterAppearance>().Present();avatar.GetComponent<WeaponHandSockets>().Present();camera.Render();RenderTexture.active=target;image=new Texture2D(size.x,size.y,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();int magenta=0;foreach(var pixel in image.GetPixels32())if(pixel.r>=250&&pixel.g<=5&&pixel.b>=250)magenta++;File.WriteAllBytes(Path.Combine(directory,prefix+"-"+size.x+"x"+size.y+".png"),image.EncodeToPNG());Add("Native orbit render "+prefix+" "+size.x+"x"+size.y,image.width==size.x&&image.height==size.y&&avatar.LogicalPixelsPerTexel>=1&&magenta==0,"Offscreen real player camera; native UI screen recorded separately; error-magenta pixels="+magenta);}
            finally{camera.targetTexture=old;camera.aspect=aspect;RenderTexture.active=active;target.Release();Destroy(target);if(image!=null)Destroy(image);rig.Step(0);avatar.Present(0);avatar.GetComponent<CharacterAppearance>().Present();avatar.GetComponent<WeaponHandSockets>().Present();}
        }
        private IEnumerator NativeWindowFocusJourney(ThirdPersonOrbitControl control,ProtagonistController actor,GameplayInputReader reader,WeaponCombat combat)
        {
            var rows=new List<FocusSample>();void Record(bool value){rows.Add(new FocusSample{utc=DateTime.UtcNow.ToString("O"),focused=value,paused=control.IsPaused,blocked=reader.GameplayBlocked,cursorVisible=Cursor.visible,cursorLock=(int)Cursor.lockState,timeScale=Time.timeScale,yaw=control.Rig.RenderedYaw,position=actor.transform.position});}
            bool lost=false,gained=false;void Changed(bool value){Record(value);if(!value)lost=true;else if(lost)gained=true;}
            control.FocusChanged+=Changed;float yaw=control.Rig.RenderedYaw;int count=combat.Activations;var position=actor.transform.position;
            System.Diagnostics.Process peer=null;
            try{
                Record(Application.isFocused);if(!Application.isFocused)throw new InvalidOperationException("Foreground player required before launching focus peer.");
                string peerDirectory=Path.Combine(directory,"focus-peer");if(Directory.Exists(peerDirectory))throw new IOException("Fresh peer evidence required.");Directory.CreateDirectory(peerDirectory);
                string executable=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Edrath.exe"));string[] arguments={"-screen-fullscreen","0","-screen-width","640","-screen-height","480","-logFile",Path.Combine(peerDirectory,"Player.log"),"-edrath-focus-peer",peerDirectory};
                var start=new System.Diagnostics.ProcessStartInfo{FileName=executable,Arguments=string.Join(" ",arguments.Select(QuoteNativeArgument)),WorkingDirectory=Path.GetDirectoryName(executable),UseShellExecute=false,CreateNoWindow=true};
                // Launch from the actual game, rather than a background Node worker.
                // No SetForegroundWindow, injected keystrokes or simulated callbacks.
                peer=System.Diagnostics.Process.Start(start);if(peer==null)throw new InvalidOperationException("Focus peer did not start.");
                File.WriteAllText(Path.Combine(peerDirectory,"launch.json"),JsonUtility.ToJson(new PeerLaunch{utc=DateTime.UtcNow.ToString("O"),executable=executable,arguments=arguments,pid=peer.Id,method="System.Diagnostics.Process.Start from the foreground Unity player"},true));
                File.WriteAllText(Path.Combine(directory,"focus-peer-request.json"),"{\"utc\":\""+DateTime.UtcNow.ToString("O")+"\",\"request\":\"observe-player-launched-peer\",\"pid\":"+peer.Id+"}");
                // Bounded human-response window for the explicitly coordinated
                // physical Alt+Tab test. Still requires actual OS callbacks.
                float deadline=Time.realtimeSinceStartup+120;while(!gained||!peer.HasExited){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Real OS focus loss/gain cycle did not complete; not approved.");if(lost&&!gained)Inputs.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f),delta=new Vector2(1000,500),buttons=1});yield return new WaitForEndOfFrame();}
                File.WriteAllText(Path.Combine(peerDirectory,"exit.json"),JsonUtility.ToJson(new PeerExit{utc=DateTime.UtcNow.ToString("O"),pid=peer.Id,code=peer.ExitCode,method="Native Process.ExitCode, no shell wrapper"},true));
                Add("Native focus peer exits successfully",peer.ExitCode==0,"Independent player exit code read through Process.ExitCode.");
                Add("Native real window focus suspends and remains paused on return",lost&&gained&&control.IsPaused&&Time.timeScale==0&&reader.GameplayBlocked&&Vector3.Distance(position,actor.transform.position)<.01f,"Actual Unity OnApplicationFocus callbacks caused by a second native game process; no simulated callback.");CaptureScreen("orbit-real-focus-return-paused");OrbitNeutral();yield return OrbitWait(.1f);control.ResumeWorld();yield return OrbitReady(control);yield return OrbitWait(.15f);
                Add("Native real focus resume has no camera or combat jump",Mathf.Abs(Mathf.DeltaAngle(yaw,control.Rig.RenderedYaw))<.1f&&combat.Activations==count&&control.CursorCaptured,"OS focus regain plus explicit resume; held mouse and background deltas discarded.");Record(Application.isFocused);
            }finally{
                control.FocusChanged-=Changed;File.WriteAllLines(Path.Combine(directory,"orbit-real-focus.jsonl"),rows.Select(JsonUtility.ToJson));
                if(peer!=null){if(peer.HasExited&&!File.Exists(Path.Combine(directory,"focus-peer","exit.json")))File.WriteAllText(Path.Combine(directory,"focus-peer","exit.json"),JsonUtility.ToJson(new PeerExit{utc=DateTime.UtcNow.ToString("O"),pid=peer.Id,code=peer.ExitCode,method="Native Process.ExitCode; focus cycle may still have failed"},true));peer.Dispose();}
            }
        }
    }
}
