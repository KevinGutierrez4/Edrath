using System;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace Edrath.Prologue
{
    [Serializable] public sealed class PrologueSpeechCue {public float time;public string id;public bool mandate;}
    [DefaultExecutionOrder(220)]
    public sealed class PrologueContactDirector:MonoBehaviour,IPixelActionPresenter
    {
        [SerializeField] PrologueExplorationBinding binding;
        [SerializeField] PrologueInteractionDirector interactions;
        [SerializeField] PrologueCheckpoint checkpoint;
        [SerializeField] PrologueSoundscape sound;
        [SerializeField] PrologueFragmentPresentation fragment;
        [SerializeField] PlayableDirector timeline;
        [SerializeField] Transform approach;
        [SerializeField] Transform[] shotCameras;
        [SerializeField] PrologueSpeechCue[] cues;
        [SerializeField] float finishAt;
        ThirdPersonCameraRig rig;PixelMotionAvatar avatar;PrologueMarkPresentation mark;PrologueContactVfx vfx;
        Vector3 contactFoot,artifactCenter,recoilDirection;float delivered;Light fill;
        int nextCue;float clock,vertical;bool started,acquired,finished,charged;
        public bool Started=>started;
        public bool Acquired=>acquired;
        public bool Finished=>finished;
        public float Clock=>clock;
        public PlayableDirector Timeline=>timeline;
        public Transform Approach=>approach;
        public Vector3 ContactFoot=>contactFoot;
        public PrologueDialogueView Dialogue=>sound.Dialogue;
        public void Configure(PrologueExplorationBinding explorer,PrologueInteractionDirector director,PrologueCheckpoint progress,PrologueSoundscape audio,PrologueFragmentPresentation artifact,PlayableDirector sequence,Transform at,Transform[] shots,PrologueSpeechCue[] speech,float end)
        {binding=explorer;interactions=director;checkpoint=progress;sound=audio;fragment=artifact;timeline=sequence;approach=at;shotCameras=shots;cues=speech;finishAt=end;}
        void Start(){foreach(var shot in shotCameras)if(shot!=null)shot.GetComponent<CinemachineCamera>().Priority.Value=-100;timeline.playOnAwake=false;timeline.stopped+=Stopped;avatar=binding.Player.GetComponent<PixelMotionAvatar>();rig=binding.View.GetComponent<ThirdPersonCameraRig>();if(rig==null)rig=FindAnyObjectByType<ThirdPersonCameraRig>();}
        public bool Begin()
        {
            if(started||!binding.Ready||!interactions.MechanismActivated||Time.timeScale<=0||Vector3.Distance(binding.Player.transform.position,approach.position)>1.3f)return false;
            checkpoint.Commit();started=true;binding.Player.InputSuspended=true;binding.Input.SetGameplayBlocked(true);binding.Player.ResetIntent();binding.Player.enabled=false;
            if(rig!=null){rig.enabled=false;rig.VirtualCamera.enabled=false;}
            avatar.ConfigureAdditionalController(sound.Content.actingController);avatar.ActionPresenter=this;
            var parts=fragment.Body.GetComponentsInChildren<MeshRenderer>();var bounds=parts[0].bounds;foreach(var part in parts)bounds.Encapsulate(part.bounds);var outward=Vector3.ProjectOnPlane(approach.position-bounds.center,Vector3.up).normalized;float radius=Vector3.Dot(bounds.extents,new Vector3(Mathf.Abs(outward.x),0,Mathf.Abs(outward.z)));artifactCenter=bounds.center;contactFoot=bounds.center+outward*Mathf.Max(1.6f,radius+.8f);contactFoot.y=approach.position.y;
            fill=new GameObject("Luz de lectura del protagonista").AddComponent<Light>();fill.transform.SetParent(transform,false);fill.color=new Color(.74f,.72f,.8f);fill.intensity=1.5f;fill.range=5;fill.shadows=LightShadows.None;fill.cullingMask=1<<avatar.Portrait.gameObject.layer;
            timeline.time=0;timeline.Play();return true;
        }
        void Update()
        {
            if(!started){if(binding.Ready&&!PrologueTransitionHost.InProgress)Begin();return;}
            if(finished||Time.deltaTime<=0)return;clock=(float)timeline.time;
            while(nextCue<cues.Length&&clock>=cues[nextCue].time){sound.Speak(cues[nextCue].id,cues[nextCue].mandate);if(cues[nextCue].id=="mandate3")sound.Effect(sound.Content.pulse,.35f);nextCue++;}
            // The original motor remains the sole owner of rotation and grounding.
            var face=Vector3.ProjectOnPlane(fragment.transform.position-binding.Player.transform.position,Vector3.up).normalized;
            var motor=binding.Player.Motor;motor.ProbeGround(motor.Grounded);if(motor.Grounded&&vertical<0)vertical=0;float previous=vertical;if(!motor.Grounded)vertical=Mathf.Max(-binding.Player.Settings.MaximumFallSpeed,vertical-binding.Player.Settings.Gravity*Time.deltaTime);
            var delta=Vector3.ProjectOnPlane(contactFoot-binding.Player.transform.position,Vector3.up);var movement=clock<4.8f&&delta.magnitude>.06f?delta.normalized*Mathf.Min(1.2f,delta.magnitude*3):Vector3.zero;
            // An eased distance budget keeps the impulse independent of the frame rate.
            if(acquired && clock>7.65f && Time.deltaTime>0)
            {
                float u=Mathf.InverseLerp(7.65f,8.36f,clock);
                float target=(Edrath.UI.EdrathUiTheme.ReducedMotion?.38f:1.42f)*(1-Mathf.Pow(1-u,3));
                float step=Mathf.Clamp(target-delivered,0,5.9f*Time.deltaTime);
                delivered+=step;
                movement=recoilDirection*(step/Time.deltaTime);
            }
            motor.Move(movement,(previous+vertical)*.5f*Time.deltaTime,face,90,Time.deltaTime);if(motor.Grounded)vertical=0;
            if(clock>=4.4f&&!charged){charged=true;sound.Effect(sound.Content.swell,.35f);}
            if(clock>=7.5f&&!acquired)
            {
                acquired=true;recoilDirection=-face;vfx=new GameObject("Contacto · Ecos de la Primera Voluntad").AddComponent<PrologueContactVfx>();vfx.Release(fragment.OfferedPoint,binding.Player.transform.position.y);
                mark=PrologueMarkPresentation.Attach(binding.Player.gameObject);mark.BindPoses(sound.Content.contactFrames,sound.Content.markPoints);sound.Effect(sound.Content.impact);
                fragment.Motes.Emit(55);
            }
            var source=avatar.Portrait.sprite;int pose=System.Array.FindIndex(sound.Content.contactFrames,p=>p!=null&&p.name==source.name);if(pose<0)pose=6;var pixel=sound.Content.touchPoints[pose]-source.pivot;fragment.OfferedPoint=avatar.Portrait.transform.TransformPoint(new Vector3(pixel.x/source.pixelsPerUnit,pixel.y/source.pixelsPerUnit,0));fragment.OfferAmount=clock<7.53f?Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.55f,7.32f,clock)):1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.53f,7.97f,clock));
            fragment.Awakening=acquired?Mathf.Clamp01(1-(clock-7.5f)/7):Mathf.InverseLerp(4.8f,7.5f,clock)*.5f;
            if(acquired&&mark!=null)mark.Strength=clock<10.2f?Mathf.InverseLerp(7.5f,9.5f,clock):1;
            float shade=Mathf.SmoothStep(0,.24f,Mathf.InverseLerp(12,15,clock));
            sound.Dialogue.BlackOpacity=Mathf.Lerp(shade,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(finishAt-1.25f,finishAt-.18f,clock)));sound.Quiet=Mathf.InverseLerp(11.5f,14.5f,clock);
            if(clock>=finishAt-.12f)finished=true;
        }
        void LateUpdate()
        {
            if(!started||finished)return;
            var hero=binding.Player.transform.position;float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.5f,9.2f,clock));
            var focus=Vector3.Lerp(hero+Vector3.up*Mathf.Lerp(.9f,1.05f,pull),artifactCenter,.42f*(1-pull));
            if(fill!=null&&clock>11){
                float pulse=sound.VoicePlaying?.5f+.5f*Mathf.Sin(clock*4):0;
                fill.color=Color.Lerp(new Color(.74f,.72f,.8f),new Color(.74f,.35f,1),.45f+.3f*pulse);
                fill.intensity=2.1f+.55f*pulse;
            }
            // Keep the recoil readable in the frame. The last shot holds for the
            // dialogue, so draw attention back to the mark as the voice subsides.
            float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.35f,10.3f,clock));
            var offset=hero-approach.position-recoilDirection*delivered*(1-settle)*.55f;
            if(!Edrath.UI.EdrathUiTheme.ReducedMotion&&clock>11)
            {
                float arc=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(11,finishAt,clock));
                offset+=Vector3.Cross(Vector3.up,recoilDirection)*(.45f*arc)+Vector3.up*(.18f*arc);
            }
            foreach(var camera in shotCameras)if(camera!=null){
                camera.parent.position=offset;
                camera.rotation=Quaternion.LookRotation(focus-camera.position);
            }
            if(fill!=null)fill.transform.position=hero+Vector3.up*1.5f+(binding.View.transform.position-hero).normalized*1.6f;
            binding.View.GetComponent<CinemachineBrain>()?.ManualUpdate();
        }
        public bool TryPresent(int direction,out PixelActionPresentation presentation)
        {
            float frame=clock<5?0:clock<6.8f?Mathf.Lerp(0,6,(clock-5)/1.8f):clock<7.58f?6:clock<8.6f?Mathf.Lerp(6,12,(clock-7.58f)/1.02f):Mathf.Lerp(12,15.95f,Mathf.Clamp01((clock-8.6f)/2));
            presentation=new PixelActionPresentation("PrologueContact_FrontLeft",Mathf.Clamp01(frame/16));return started&&clock>=5;
        }
        void Stopped(PlayableDirector director)
        {
            if(!started||binding==null||binding.Player==null||avatar==null)return;
            if(acquired&&(finished||clock>=finishAt-.3f))
            {finished=true;PrologueTransitionHost.BeginCampaign(gameObject.scene,checkpoint.Capture(2));}
            else
            {
                started=false;avatar.ActionPresenter=null;binding.Player.enabled=true;binding.Player.InputSuspended=false;binding.Input.SetGameplayBlocked(false);
                if(rig!=null&&rig.VirtualCamera!=null&&binding.View!=null){rig.VirtualCamera.enabled=true;rig.enabled=true;rig.SnapToTarget();}
            }
        }
        void OnDestroy(){if(timeline!=null)timeline.stopped-=Stopped;if(avatar!=null&&ReferenceEquals(avatar.ActionPresenter,this))avatar.ActionPresenter=null;if(vfx!=null)Destroy(vfx.gameObject);}
    }
}
