using Edrath.UI;
using UnityEngine;

namespace Edrath.Prologue
{
    public sealed class PrologueSoundscape:MonoBehaviour
    {
        [SerializeField] PrologueContent content;
        [SerializeField] bool village;
        [SerializeField] PrologueDialogueView dialogue;
        [SerializeField] Edrath.Player.ProtagonistController actor;
        AudioSource voice,bed,music,effects,steps;Vector3 lastFoot;float stride,quiet;int step;bool paused;
        public PrologueContent Content=>content;
        public PrologueDialogueView Dialogue=>dialogue;
        public int SpokenLines {get;private set;}
        public bool VoicePlaying=>voice!=null&&voice.isPlaying;
        public bool AmbienceSilenced=>quiet>=.999f&&bed!=null&&bed.volume<.0001f&&music.volume<.0001f;
        public float Quiet {get=>quiet;set=>quiet=Mathf.Clamp01(value);}
        public void Configure(PrologueContent data,bool outside,PrologueDialogueView view,Edrath.Player.ProtagonistController player)
        {content=data;village=outside;dialogue=view;actor=player;}
        AudioSource Source(string name,bool isVoice=false,bool isMusic=false)
        {
            var node=new GameObject(name);node.transform.SetParent(transform,false);var source=node.AddComponent<AudioSource>();source.playOnAwake=false;source.volume=1;source.spatialBlend=0;
            if(isMusic)EdrathAudioChannel.RegisterMusic(source);else EdrathAudioChannel.Register(source,isVoice);return source;
        }
#if UNITY_EDITOR
        // Non-commercial listening copies only. The shipped content stays independent.
        void Awake()
        {
            if(content==null)return;
            var local=Instantiate(content);
            foreach(var line in local.lines)
            {
                var performance=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(
                    "Assets/Game/Editor/OvertureVoices/"+line.id+".wav");
                if(line.id.StartsWith("mandate",System.StringComparison.Ordinal))
                    performance=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(
                        "Assets/Game/Editor/MandatoContacto/"+line.id+".wav")??performance;
                if(performance!=null)line.clip=performance;
            }
            content=local;
            previewCopy=local;
        }
        PrologueContent previewCopy;
        void OnDestroy(){if(previewCopy!=null)Destroy(previewCopy);}
#endif
        void Start()
        {
            dialogue.SubtitlesAtTop=!village;voice=Source("Voces",true);bed=Source("Ambiente");music=Source("Música",false,true);effects=Source("Energía y mecanismos");steps=Source("Pasos");
            bed.clip=village?content.villageBed:content.ruinsBed;bed.loop=true;bed.Play();music.clip=village?content.villageScore:content.ruinsScore;music.loop=true;music.Play();lastFoot=actor.transform.position;
        }
        public float Speak(string id,bool mandate=false)
        {
            var line=content.Line(id);if(line==null)return 0;voice.Stop();voice.clip=line.clip;voice.Play();dialogue.Show(line,mandate);SpokenLines++;return PrologueDialogueView.Duration(line);
        }
        public void Effect(AudioClip clip,float gain=.65f){if(clip==null||effects==null)return;EdrathAudioChannel.SetBaseVolume(effects,gain);effects.PlayOneShot(clip);}
        void Update()
        {
            if(voice==null)return;
            if((Time.timeScale<=0)!=paused){paused=Time.timeScale<=0;foreach(var source in new[]{voice,bed,music,effects,steps}){if(paused)source.Pause();else source.UnPause();}}
            float duck=dialogue.HasLine?.32f:1;
            EdrathAudioChannel.SetBaseVolume(bed,(village?.12f:.16f)*duck*(1-quiet));EdrathAudioChannel.SetBaseVolume(music,(village?.15f:.17f)*duck*(1-quiet));EdrathAudioChannel.SetBaseVolume(voice,.78f);
            if(Time.deltaTime<=0)return;
            var foot=actor.transform.position;float distance=Vector3.ProjectOnPlane(foot-lastFoot,Vector3.up).magnitude;lastFoot=foot;
            if(distance<1)stride+=distance;
            if(stride>.85f){stride-=.85f;steps.pitch=1+(step++%3-1)*.025f;EdrathAudioChannel.SetBaseVolume(steps,(village?.17f:.22f)*(1-quiet));steps.PlayOneShot(village?content.earthStep:content.stoneStep);}
        }
    }
}
