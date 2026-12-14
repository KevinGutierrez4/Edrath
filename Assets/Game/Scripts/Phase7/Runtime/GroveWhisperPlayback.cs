using System;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Presentation only. Listening never advances a route or stalls input/damage clocks.
    [DisallowMultipleComponent]
    public sealed class GroveWhisperPlayback : MonoBehaviour
    {
        GroveWhisperLibrary library;
        AudioSource voice;
        public GroveWhisperLibrary.Hint CurrentHint {get;private set;}
        public bool IsPlaying=>voice!=null&&voice.isPlaying;
        public void Bind(GroveWhisperLibrary value)
        {
            if(value==null)throw new ArgumentNullException(nameof(value));
            value.Validate();Stop();library=value;
            if(voice==null)
            {
                // Dedicated source on this component's owner; no takeover of another audio owner.
                voice=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;voice.loop=false;voice.spatialBlend=0;
                voice.dopplerLevel=0;voice.volume=.62f;voice.priority=96;
                Edrath.UI.EdrathAudioChannel.Register(voice,true);
            }
        }
        public GroveWhisperLibrary.Hint Play(int crossing,int route)
        {
            if(library==null||!isActiveAndEnabled)return null;
            var hint=library.Find(crossing,route);if(hint==null)return null;
            voice.Stop();voice.clip=hint.Clip;CurrentHint=hint;voice.Play();return hint;
        }
        public void Stop()
        {
            if(voice!=null){voice.Stop();voice.clip=null;}
            CurrentHint=null;
        }
        void OnDisable()=>Stop();
    }
}
