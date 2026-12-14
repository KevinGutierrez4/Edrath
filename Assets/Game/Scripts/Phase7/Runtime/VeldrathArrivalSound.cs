using System;
using UnityEngine;
using UnityEngine.UI;
using Edrath.UI;
using UnityEngine.Playables;
namespace Edrath.Veldrath
{
    // Scene-owned presentation audio, never a second campaign or persistence service.
    public sealed class VeldrathArrivalSound:MonoBehaviour
    {
        VeldrathCityArrival owner;VeldrathArrivalSequence data;AudioSource voice,score,steps;Text caption;CanvasGroup panel;readonly System.Collections.Generic.Dictionary<AudioSource,float> ambience=new System.Collections.Generic.Dictionary<AudioSource,float>();int next;float stride;Vector3 prior;bool paused;
        // Internal listening edition. Never modify the shared sequence or ship preview audio.
        readonly AudioClip[] arrivalVoice=new AudioClip[5];

        public bool VoicePlaying=>voice!=null&&voice.isPlaying;
        public int SpokenLines{get;private set;}
        public void Configure(VeldrathCityArrival host,Canvas canvas)
        {
            #if UNITY_EDITOR
            for(int i=0;i<arrivalVoice.Length;i++)
                arrivalVoice[i]=UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Editor/Juramento/arrival"+i+".wav");
            if(Array.Exists(arrivalVoice,c=>c==null))Array.Clear(arrivalVoice,0,arrivalVoice.Length);
            #endif
            owner=host;data=host.Sequence;voice=Source("Narrador",true,false);score=Source("Llegada · música original",false,true);steps=Source("Pasos de llegada",false,false);score.clip=data.Score;
            var go=new GameObject("Narración · marco de latón",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));go.transform.SetParent(canvas.transform,false);var r=go.GetComponent<RectTransform>();r.anchorMin=new Vector2(.19f,.095f);r.anchorMax=new Vector2(.81f,.21f);r.offsetMin=r.offsetMax=Vector2.zero;go.GetComponent<Image>().color=new Color(.025f,.045f,.04f,.86f);go.GetComponent<Image>().raycastTarget=false;panel=go.GetComponent<CanvasGroup>();panel.alpha=0;
            var text=new GameObject("Subtítulos",typeof(RectTransform),typeof(Text));text.transform.SetParent(r,false);var t=text.GetComponent<RectTransform>();t.anchorMin=Vector2.zero;t.anchorMax=Vector2.one;t.offsetMin=new Vector2(24,10);t.offsetMax=new Vector2(-24,-10);caption=text.GetComponent<Text>();caption.font=data.TitleFont;caption.fontSize=25;caption.alignment=TextAnchor.MiddleCenter;caption.color=new Color(.91f,.88f,.79f);caption.raycastTarget=false;
        }
        AudioSource Source(string name,bool isVoice,bool music){var g=new GameObject(name);g.transform.SetParent(transform,false);var s=g.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;if(music)EdrathAudioChannel.RegisterMusic(s);else EdrathAudioChannel.Register(s,isVoice);return s;}
        public void Begin(){foreach(var s in FindObjectsByType<AudioSource>())if(s.isPlaying&&s!=score&&s!=voice&&s.name!="Rodadura y madera"&&s.gameObject.scene==gameObject.scene)ambience[s]=EdrathAudioChannel.BaseVolume(s);prior=owner.transform.position;if(score.clip!=null)score.Play();}
        public void Tick(float clock,Transform actor,float distance)
        {
            if(next<data.Narration.Length&&clock>=data.VoiceTimes[next]){voice.clip=next<arrivalVoice.Length&&arrivalVoice[next]!=null?arrivalVoice[next]:data.Narration[next];
                caption.text=data.Subtitles[next];
                voice.Play();SpokenLines++;next++;}
            // The director is the timing owner, including capture mode, pauses and slow frames.
            if(next>0){float offset=clock-data.VoiceTimes[next-1];if(offset>=0&&offset<voice.clip.length-.03f){if(!voice.isPlaying)voice.Play();if(Mathf.Abs(voice.time-offset)>.15f)voice.time=offset;}else if(voice.isPlaying)voice.Stop();}
            if(score.clip!=null&&clock<score.clip.length-.05f){if(!score.isPlaying)score.Play();if(Mathf.Abs(score.time-clock)>.18f)score.time=clock;}
            bool speaking=voice.isPlaying;foreach(var item in ambience)if(item.Key!=null)EdrathAudioChannel.SetBaseVolume(item.Key,item.Value*Mathf.Lerp(speaking?.38f:.7f,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(39,42,clock))));panel.alpha=Mathf.MoveTowards(panel.alpha,speaking?1:0,Time.deltaTime*4);float fade=Mathf.SmoothStep(0,1,clock/5)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(38,42,clock)));EdrathAudioChannel.SetBaseVolume(score,.20f*fade*(speaking?.36f:1));EdrathAudioChannel.SetBaseVolume(voice,.86f);
            stride+=distance;if(clock>=data.WalkAt&&stride>.8f){stride=0;if(data.Step!=null){EdrathAudioChannel.SetBaseVolume(steps,.18f);steps.PlayOneShot(data.Step);}}
        }
        void Update(){if(owner==null||owner.Timeline==null)return;bool hold=Time.timeScale<=0||owner.Timeline.state!=PlayState.Playing;if(paused==hold)return;paused=hold;foreach(var s in new[]{voice,score,steps}){if(hold)s.Pause();else s.UnPause();}}
        public void Release(){foreach(var s in new[]{voice,score,steps})if(s!=null){s.Stop();Destroy(s.gameObject);}foreach(var item in ambience)if(item.Key!=null)EdrathAudioChannel.SetBaseVolume(item.Key,item.Value);ambience.Clear();enabled=false;}
    }
}
