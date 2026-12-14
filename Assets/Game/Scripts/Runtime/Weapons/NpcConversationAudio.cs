using System;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Audio
{
    [DisallowMultipleComponent]
    public sealed class NpcConversationAudio:MonoBehaviour
    {
        private AudioSource source;
        private Func<bool> conversationOpen;
        private int remaining,speaker;
        private float nextAt;
        private bool active,paused;
        public int SyllablesPlayed{get;private set;}
        public bool IsSpeaking=>active&&(remaining>0||(source!=null&&(source.isPlaying||paused)));
        public int Speaker=>speaker;
        public static NpcConversationAudio For(GameObject owner)=>owner.GetComponent<NpcConversationAudio>()??owner.AddComponent<NpcConversationAudio>();
        private void Awake()
        {
            var child=new GameObject("NpcConversationVoice");child.transform.SetParent(transform,false);
            source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=.2f;source.dopplerLevel=0;
            source.minDistance=3;source.maxDistance=22;source.volume=.32f;EdrathAudioChannel.Register(source,true);
        }
        public void Speak(int timbre,string text,Vector3 point,Func<bool> isOpen)
        {
            Stop();if(string.IsNullOrWhiteSpace(text)||isOpen==null||!isOpen())return;
            speaker=Mathf.Clamp(timbre,0,3);remaining=Mathf.Clamp(text.Length/70,1,3);
            conversationOpen=isOpen;source.transform.position=point;nextAt=Time.time;active=true;
        }
        private void Update()=>Tick();
        public void Tick()
        {
            if(!active)return;
            if(conversationOpen==null||!conversationOpen()){Stop();return;}
            if(Time.timeScale<=0){if(source.isPlaying){source.Pause();paused=true;}return;}
            if(paused){source.UnPause();paused=false;}
            if(remaining<=0||Time.time<nextAt||source.isPlaying)return;
            var clip=GameAudioBank.Conversation(speaker);
            if(clip==null){Stop();return;}
            source.clip=clip;source.pitch=1;source.Play();SyllablesPlayed++;remaining--;
            // The recording already contains its articulation; leave a breath between gestures.
            nextAt=Time.time+clip.length+.4f;
        }
        public void Stop(){active=false;remaining=0;paused=false;conversationOpen=null;if(source!=null)source.Stop();}
        private void OnDisable()=>Stop();
    }
}
