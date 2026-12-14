using System;
using System.Collections;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(90)]
    public sealed class VeldrathCityArrival:MonoBehaviour,IPrologueArrivalPresentation,IPixelActionPresenter
    {
        public VeldrathArrivalSequence Sequence;
        public bool Ready=>Sequence!=null&&world!=null&&world.Ready&&world.Host.Ready;
        public bool Completed{get;private set;}
        public bool Running{get;private set;}
        public bool Prepared{get;private set;}
        public bool Skipped{get;private set;}
        public int WalkingFallbacks{get;private set;}
        public float Clock{get;private set;}
        public float CartTravelled{get;private set;}
        public float WalkTravelled{get;private set;}
        public float WheelDegrees{get;private set;}
        public PlayableDirector Timeline=>timeline;
        public UnityEngine.UI.Button SkipButton=>skip;
        VeldrathWorldDirector world;ProtagonistController actor;PixelMotionAvatar avatar;
        ThirdPersonCameraRig rig;ThirdPersonOrbitControl orbit;GameplayInputReader input;
        CinemachineCamera cinematic;CinemachineBrain brain;PlayableDirector timeline;
        VeldrathArrivalSound sound; public bool NarrationVoicePlaying=>sound!=null&&sound.VoicePlaying; public int NarrationLinesPlayed=>sound!=null?sound.SpokenLines:spoken; int spoken;float lastWalkAudio;
        Transform cart,ramp;Transform[] wheels;Vector3 forward,right,previousCart;
        bool oldActor,oldBlock,oldRig,oldOrbit,oldWorldScale,oldGameplayBlock,holding,focusPaused,cleaning;
        bool oldNavigation;GameObject oldSelection;float vertical,heldAt;
        CursorLockMode oldLock;bool oldCursor;
        IPixelActionPresenter oldPresenter;readonly List<Canvas> hidden=new List<Canvas>();
        Canvas overlay;CanvasGroup title;UnityEngine.UI.Button skip;AudioSource rolling,brake;
        Vector3[] walk;int waypoint;readonly List<Porter> porters=new List<Porter>();
        sealed class Porter{public Transform Root;public SpriteRenderer Body;public int Direction;}
        void Awake(){world=GetComponent<VeldrathWorldDirector>();}
        public bool Prepare()
        {
            if(Prepared||!Ready||Sequence.CartPrefab==null||Sequence.PorterWalk==null)return false;
            actor=world.Host.Arena.Player;avatar=actor.GetComponent<PixelMotionAvatar>();rig=world.Host.Arena.Binding.CameraRig;orbit=world.Host.Arena.Binding.OrbitControl;input=actor.InputSource as GameplayInputReader;
            forward=Vector3.ProjectOnPlane(Sequence.Stop-Sequence.Start,Vector3.up).normalized;right=Vector3.Cross(Vector3.up,forward);
            oldActor=actor.enabled;oldRig=rig.enabled;oldOrbit=orbit!=null&&orbit.enabled;oldWorldScale=avatar.PreserveWorldScale;oldPresenter=avatar.ActionPresenter;oldLock=Cursor.lockState;oldCursor=Cursor.visible;
            // Disabling orbit releases its own pause/input lease. Capture the remaining
            // foreign block only afterwards; restoring a released camera block deadlocked control.
            if(orbit!=null)orbit.enabled=false;oldBlock=actor.InputSuspended;oldGameplayBlock=input!=null&&input.GameplayBlocked;actor.ResetIntent();actor.GetComponent<CharacterActions>()?.ResetActions();actor.enabled=false;actor.InputSuspended=true;if(input!=null){input.DiscardPendingGameplay();input.SetGameplayBlocked(true);input.SetCameraLookEnabled(false);}
            rig.enabled=false;brain=rig.Output.GetComponent<CinemachineBrain>();
            var cameraObject=new GameObject("Llegada · cámara cinematográfica");SceneManager.MoveGameObjectToScene(cameraObject,gameObject.scene);cameraObject.transform.SetParent(transform,false);cinematic=cameraObject.AddComponent<CinemachineCamera>();cinematic.Priority.Value=200;cinematic.Lens.FieldOfView=48;cinematic.Lens.NearClipPlane=.06f;cinematic.Lens.FarClipPlane=rig.Output.farClipPlane;
            cart=Instantiate(Sequence.CartPrefab,Sequence.Start,Quaternion.LookRotation(forward),transform).transform;cart.name="Carreta de llegada";wheels=new Transform[4];for(int i=0;i<4;i++)wheels[i]=cart.Find("Wheel"+i);ramp=cart.Find("Tailboard");previousCart=cart.position;
            int groundLayer=0;while(groundLayer<31&&(actor.Settings.GroundLayers.value&(1<<groundLayer))==0)groundLayer++;foreach(var c in cart.GetComponentsInChildren<Collider>())c.gameObject.layer=groundLayer;
            avatar.SetPreserveWorldScale(true);avatar.ActionPresenter=this;Physics.SyncTransforms();actor.Teleport(cart.TransformPoint(new Vector3(0,.94f,-.5f)),Quaternion.LookRotation(forward));
            for(int i=0;i<2;i++)CreatePorter(i);
            // Keep the world canvas visible over the black display camera.
            var pixels=rig.Output.GetComponent<IntegerPixelPresentation>();
            var display=pixels!=null?pixels.PresentationCanvas:null;
            foreach(var canvas in FindObjectsByType<Canvas>())if(canvas!=display&&canvas.enabled&&canvas.gameObject.scene==gameObject.scene){hidden.Add(canvas);canvas.enabled=false;}
            CreateOverlay();
            rolling=Source("Rodadura y madera",Sequence.Rolling,true);brake=Source("Freno de madera",Sequence.Brake,false);
            timeline=gameObject.AddComponent<PlayableDirector>();timeline.playOnAwake=false;timeline.playableAsset=Sequence.AuthoredTimeline!=null?(PlayableAsset)Sequence.AuthoredTimeline:Sequence;timeline.extrapolationMode=DirectorWrapMode.None;timeline.timeUpdateMode=DirectorUpdateMode.GameTime;timeline.stopped+=Stopped;
            sound=gameObject.AddComponent<VeldrathArrivalSound>();sound.Configure(this,overlay);
            Prepared=true;CameraPose(0);
            rig.Output.enabled=true;
            rig.Output.targetDisplay=0;
            rig.Output.rect=new Rect(0,0,1,1);
            if(display!=null&&pixels.Buffer!=null){
                rig.Output.targetTexture=pixels.Buffer;
                display.enabled=true;
            }
            brain.enabled=true;
            brain.ManualUpdate();return true;
        }
        AudioSource Source(string label,AudioClip clip,bool loop)
        {var go=new GameObject(label);go.transform.SetParent(cart,false);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.clip=clip;s.loop=loop;s.spatialBlend=.35f;s.minDistance=5;s.maxDistance=28;s.rolloffMode=AudioRolloffMode.Linear;EdrathAudioChannel.Register(s);EdrathAudioChannel.SetBaseVolume(s,loop?.22f:.30f);return s;}
        public IEnumerator PlayArrival()
        {
            if(!Prepared||Completed||cleaning)yield break;Running=true;skip.interactable=true;rolling.Play();sound.Begin();timeline.time=0;timeline.Play();
            while(Running)yield return null;
        }
        public void RequestSkip(){if(Prepared&&!Completed){Skipped=true;if(timeline!=null&&Running)timeline.Stop();else Finish(true);}}
        void Stopped(PlayableDirector source){if(Running)Finish(true);}
        public void Sample(float time,float dt)
        {
            if(!Running||dt<=0||focusPaused)return;Clock=time;
            float u=Mathf.Clamp01(time/Sequence.TravelSeconds);float eased=u<.15f?u*u/.30f:u>.85f?.85f-(1-u)*(1-u)/.30f:u-.075f;eased/=.85f;eased=Mathf.Clamp01(eased);
            // Symmetric velocity ramps; position and wheel rotation are derived from actual displacement.
            if(u>=1)eased=1;var p=Vector3.Lerp(Sequence.Start,Sequence.Stop,eased);var ground=FindAnyObjectByType<VeldrathGround>();p=ground.At(new Vector2(p.x,p.z));cart.position=p;
            var delta=cart.position-previousCart;float travelled=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude;CartTravelled+=travelled;WheelDegrees+=travelled/.66f*Mathf.Rad2Deg;foreach(var wheel in wheels)if(wheel!=null)wheel.localRotation=Quaternion.AngleAxis(WheelDegrees,Vector3.right);previousCart=cart.position;
            float opening=Mathf.SmoothStep(0,1,Mathf.InverseLerp(21.6f,23,time));ramp.localRotation=Quaternion.Euler(Mathf.Lerp(90,-27,opening),0,0);var fold=ramp.Find("FoldedLeaf");if(fold!=null){fold.localRotation=Quaternion.Euler(Mathf.Lerp(180,0,opening),0,0);fold.localPosition=new Vector3(0,Mathf.Lerp(.14f,0,opening),-.95f);}ramp.GetComponent<BoxCollider>().enabled=opening>.99f;Physics.SyncTransforms();
            if(time<Sequence.WalkAt)MoveActor(delta/Mathf.Max(.0001f,dt),forward,dt);else DriveWalking(dt);
            float speed=travelled/Mathf.Max(.0001f,dt);EdrathAudioChannel.SetBaseVolume(rolling,.22f*Mathf.Clamp01(speed));rolling.pitch=.88f+Mathf.Clamp01(speed/2.4f)*.12f;if(time>=22&&rolling.isPlaying){rolling.Stop();brake.Play();}
            sound.Tick(time,actor.transform,Clock>=Sequence.WalkAt?Mathf.Max(0,WalkTravelled-lastWalkAudio):0);lastWalkAudio=WalkTravelled;
            if(time>=Sequence.Duration-.2f&&waypoint<(walk?.Length??1)&&!holding){holding=true;heldAt=Time.time;timeline.Pause();}
        }
        void MoveActor(Vector3 velocity,Vector3 facing,float dt)
        {
            var motor=actor.Motor;motor.ProbeGround(motor.Grounded);if(motor.Grounded&&vertical<0)vertical=0;float prior=vertical;if(!motor.Grounded)vertical=Mathf.Max(-actor.Settings.MaximumFallSpeed,vertical-actor.Settings.Gravity*dt);var before=actor.transform.position;motor.Move(velocity,(prior+vertical)*.5f*dt,facing,180,dt);if(motor.Grounded)vertical=0;if(Clock>=Sequence.WalkAt)WalkTravelled+=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
        }
        void DriveWalking(float dt)
        {
            if(walk==null){walk=new[]{cart.TransformPoint(new Vector3(0,.9f,-1.6f)),cart.TransformPoint(new Vector3(0,.44f,-2.7f)),cart.TransformPoint(new Vector3(0,.03f,-3.9f)),cart.TransformPoint(new Vector3(2.25f,.03f,-3.9f)),cart.TransformPoint(new Vector3(2.25f,.03f,2.8f)),Sequence.Landing};for(int i=2;i<walk.Length;i++){var ground=FindAnyObjectByType<VeldrathGround>();walk[i]=ground.At(new Vector2(walk[i].x,walk[i].z))+Vector3.up*.035f;}}
            if(waypoint>=walk.Length){MoveActor(Vector3.zero,forward,dt);return;}
            var delta=Vector3.ProjectOnPlane(walk[waypoint]-actor.transform.position,Vector3.up);if(delta.magnitude<.14f){waypoint++;MoveActor(Vector3.zero,forward,dt);return;}var facing=delta.normalized;var speed=Vector3.Angle(actor.transform.forward,facing)>55?0:Mathf.Min(1.8f,delta.magnitude*3);MoveActor(facing*speed,facing,dt);
        }
        void Update()
        {
            if(!Running||!holding||focusPaused||Time.deltaTime<=0)return;DriveWalking(Time.deltaTime);if(waypoint>=walk.Length){holding=false;timeline.Resume();}else if(Time.time-heldAt>12){WalkingFallbacks++;Skipped=true;timeline.Stop();}
        }
        void LateUpdate()
        {
            if(!Prepared||!Running||cinematic==null)return;
            if(!rig.Output.enabled)rig.Output.enabled=true;
            CameraPose(Clock);foreach(var p in porters){var local=p.Root.localPosition;var ground=FindAnyObjectByType<VeldrathGround>();var position=cart.TransformPoint(new Vector3(local.x,0,3.75f));position=ground.At(new Vector2(position.x,position.z));p.Root.position=position;p.Root.rotation=Quaternion.LookRotation(forward);var toward=Vector3.ProjectOnPlane(rig.Output.transform.position-p.Root.position,Vector3.up);p.Direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(forward,toward,Vector3.up),p.Direction,4);bool moving=Clock<22;p.Body.sprite=moving?Sequence.PorterWalk.Frame((int)(CartTravelled*7)%8,p.Direction):Sequence.PorterIdle.Frame((int)(Time.time*1.2f)%2,p.Direction);}
            if(title!=null)title.alpha=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,10,Clock))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,15,Clock)));
            if(brain!=null)brain.ManualUpdate();
        }
        void CameraPose(float t)
        {
            Vector3 focus,position;float fov;
            if(t<4){focus=cart.position+Vector3.up*1.3f;position=cart.position-forward*9-right*4.4f+Vector3.up*3.8f;fov=54;}
            else if(t<8){float q=Mathf.SmoothStep(0,1,(t-4)/4);focus=cart.position+Vector3.up*.65f;position=cart.position-forward*2.8f-right*3.4f+Vector3.up*(1.1f+q*.25f);fov=48;}
            else if(t<15){focus=cart.position+Vector3.up*1.5f;position=cart.position+forward*7.5f-right*4.5f+Vector3.up*5.2f;fov=48;}
            else if(t<24){focus=cart.position+forward*6+Vector3.up*2;position=cart.position-forward*6-right*4+Vector3.up*4;fov=55;}
            else{focus=actor.transform.position+Vector3.up*1.12f;position=actor.transform.position-forward*6.2f+right*4.2f+Vector3.up*3.2f;fov=48;}
            if(t>39){rig.SnapToTarget();rig.VirtualCamera.UpdateCameraState(Vector3.up,-1);float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(39,42,t));var state=rig.VirtualCamera.State;position=Vector3.Lerp(position,state.GetFinalPosition(),blend);var look=Quaternion.Slerp(Quaternion.LookRotation(focus-position),state.GetFinalOrientation(),blend);focus=position+look*Vector3.forward*10;fov=Mathf.Lerp(fov,state.Lens.FieldOfView,blend);}
            cinematic.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position));cinematic.Lens.FieldOfView=fov;
        }
        void CreatePorter(int i)
        {var go=new GameObject("Porteador de suministros "+(i+1));go.transform.SetParent(cart,false);go.transform.localPosition=new Vector3(i==0?-.78f:.78f,0,3.75f);var plane=new GameObject("PixelArt existente");plane.transform.SetParent(go.transform,false);plane.transform.localScale=Vector3.one*Sequence.PorterScale;var body=plane.AddComponent<SpriteRenderer>();body.sharedMaterial=world.Host.Arena.SpriteMaterial;body.sprite=Sequence.PorterIdle.Frame(0,0);plane.AddComponent<SpriteYBillboard>().Bind(rig.Output);go.AddComponent<HumanoidVisualGrounding>().Bind(body,Sequence.PorterIdle.Frame(0,0),go.transform);porters.Add(new Porter{Root=go.transform,Body=body});}
        public bool TryPresent(int direction,out PixelActionPresentation presentation)
        {presentation=new PixelActionPresentation(PixelMotionSet.State(PixelGait.Idle,direction),Mathf.Repeat(Clock*.08f,1));return Running&&Clock<Sequence.WalkAt;}
        public void StampArrival(SaveData snapshot)
        {if(!Completed||snapshot?.prologue==null)return;snapshot.prologue.cityArrivalSeen=true;snapshot.prologue.cityArrivalCheckpoint=true;if(Bootstrap.Instance?.PrologueState!=null)Bootstrap.Instance.PrologueState.cityArrivalSeen=true;}
        void Finish(bool success)
        {
            if(cleaning||!Prepared)return;cleaning=true;Running=false;holding=false;Completed=success;
            if(sound!=null){spoken=sound.SpokenLines;sound.Release();Destroy(sound);}
            if(actor!=null){if(success&&(Skipped||Vector3.Distance(actor.transform.position,Sequence.Landing)>.8f))actor.Teleport(Sequence.Landing,Quaternion.LookRotation(forward));actor.ResetIntent();actor.enabled=oldActor;actor.InputSuspended=oldBlock;}
            if(avatar!=null){if(ReferenceEquals(avatar.ActionPresenter,this))avatar.ActionPresenter=oldPresenter;avatar.SetPreserveWorldScale(oldWorldScale);}
            if(cinematic!=null){cinematic.Priority.Value=-100;cinematic.enabled=false;Destroy(cinematic.gameObject);}if(rig!=null){rig.enabled=oldRig;rig.SnapToTarget();}
            foreach(var c in hidden)if(c!=null)c.enabled=true;hidden.Clear();if(overlay!=null)Destroy(overlay.gameObject);if(rolling!=null)rolling.Stop();if(brake!=null)brake.Stop();if(cart!=null)Destroy(cart.gameObject);
            if(input!=null){input.DiscardPendingGameplay();input.SetGameplayBlocked(oldGameplayBlock);}Cursor.lockState=oldLock;Cursor.visible=oldCursor;
            if(EventSystem.current!=null){EventSystem.current.sendNavigationEvents=oldNavigation;EventSystem.current.SetSelectedGameObject(oldSelection);}
            if(orbit!=null){orbit.enabled=oldOrbit;if(oldOrbit)orbit.ResumeWorld();}if(success)world.SetNotice("Veldrath · Bosque Marchito");
        }
        void OnApplicationFocus(bool focused)
        {if(!Running||timeline==null)return;if(!focused){focusPaused=true;timeline.Pause();if(rolling!=null)rolling.Pause();}else if(focusPaused){focusPaused=false;if(!holding)timeline.Resume();if(rolling!=null&&Clock<22)rolling.UnPause();}}
        void OnDisable(){if(Prepared&&!cleaning)Finish(false);}
        void OnDestroy(){if(timeline!=null)timeline.stopped-=Stopped;}
        RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 a,Vector2 b)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=min;r.anchorMax=max;r.offsetMin=a;r.offsetMax=b;return r;}
        void CreateOverlay()
        {
            var go=new GameObject("Llegada · títulos y omitir",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));SceneManager.MoveGameObjectToScene(go,gameObject.scene);overlay=go.GetComponent<Canvas>();overlay.renderMode=RenderMode.ScreenSpaceOverlay;overlay.sortingOrder=32001;var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            foreach(bool top in new[]{false,true}){var r=Rect(top?"Banda superior":"Banda inferior",go.transform,new Vector2(0,top?.915f:0),new Vector2(1,top?1:.085f),Vector2.zero,Vector2.zero);r.gameObject.AddComponent<UnityEngine.UI.Image>().color=Color.black;}
            var card=Rect("Nombre de región",go.transform,new Vector2(0,.65f),new Vector2(0,.65f),new Vector2(110,0),new Vector2(850,155));title=card.gameObject.AddComponent<CanvasGroup>();title.alpha=0;Text(card,"VELDRATH",48,new Vector2(0,64),new Vector2(740,140),new Color(.87f,.82f,.67f));Text(card,"B O S Q U E   M A R C H I T O",20,new Vector2(2,20),new Vector2(740,65),new Color(.82f,.83f,.73f));
            var line=Rect("Trazo de latón",card,Vector2.zero,Vector2.zero,new Vector2(2,5),new Vector2(330,7));line.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(.55f,.48f,.30f);
            var button=Rect("Omitir llegada",go.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-330,21),new Vector2(-90,76));var image=button.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=new Color(.10f,.13f,.12f,.9f);skip=button.gameObject.AddComponent<UnityEngine.UI.Button>();skip.targetGraphic=image;var colours=skip.colors;colours.normalColor=Color.white;colours.highlightedColor=new Color(1,.91f,.65f);colours.selectedColor=colours.highlightedColor;skip.colors=colours;var text=Text(button,"Omitir  ·  Enter / A",21,Vector2.zero,new Vector2(240,55),new Color(.87f,.84f,.72f));text.alignment=TextAnchor.MiddleCenter;skip.onClick.AddListener(RequestSkip);
            skip.interactable=false;if(EventSystem.current!=null){oldNavigation=EventSystem.current.sendNavigationEvents;oldSelection=EventSystem.current.currentSelectedGameObject;EventSystem.current.sendNavigationEvents=true;EventSystem.current.SetSelectedGameObject(skip.gameObject);}Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        UnityEngine.UI.Text Text(Transform parent,string value,int size,Vector2 a,Vector2 b,Color colour)
        {var r=Rect(value,parent,Vector2.zero,Vector2.zero,a,b);var t=r.gameObject.AddComponent<UnityEngine.UI.Text>();t.font=Sequence.TitleFont!=null?Sequence.TitleFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;t.fontSize=size;t.color=colour;t.raycastTarget=false;return t;}
    }
}
