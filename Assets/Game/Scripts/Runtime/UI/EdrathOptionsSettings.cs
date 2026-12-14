using System;
using UnityEngine;

namespace Edrath.UI
{
    // Preferences are independent of campaign saves and their migrations.
    public static class EdrathOptionsSettings
    {
        public static string KeyPrefix = "Edrath.Options.v1.";
        public static event Action Changed;
        public static int Choice(string key,int count,int fallback=0)=>Mathf.Clamp(PlayerPrefs.GetInt(KeyPrefix+key,fallback),0,count-1);
        public static void Cycle(string key,int count,int fallback=0)
        {
            PlayerPrefs.SetInt(KeyPrefix+key,(Choice(key,count,fallback)+1)%count);
            PlayerPrefs.Save();Changed?.Invoke();
        }
        public static int Guidance=>Choice("Guidance",3,1);
        public static Vector2 Stick(Vector2 value,bool look)
        {
            if(value==Vector2.zero)return value;
            // Input System already applies its own dead zone. Remap only the extra inner radius.
            float zone=.05f*Choice("ExtraZone",5);
            float m=value.magnitude;
            if(m<=zone)return Vector2.zero;
            value*=Mathf.Clamp01((m-zone)/(1-zone))/m;
            if(look)value=Vector2.Scale(value,new Vector2(.5f+.25f*Choice("LookX",5,2),.5f+.25f*Choice("LookY",5,2)));
            return value;
        }
        public static float Master => Read("Master");
        public static float Effects => Read("Effects");
        public static float Voices => Read("Voices");
        public static float Music => Read("Music");
        static float Read(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyPrefix+key,1));
        public static void SetVolume(string channel,float value)
        {
            if(channel!="Master"&&channel!="Effects"&&channel!="Voices"&&channel!="Music")throw new ArgumentException(nameof(channel));
            PlayerPrefs.SetFloat(KeyPrefix+channel,Mathf.Clamp01(value));PlayerPrefs.Save();Apply();
        }
        public static void Apply(){AudioListener.volume=Master;Changed?.Invoke();}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            // Unity remembers a previous windowed session independently of PlayerSettings.
            // Normal Windows launches always start borderless at the monitor's resolution.
            // Explicit command-line display settings remain available to verification tools.
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-batchmode") < 0 && Array.IndexOf(args, "-screen-fullscreen") < 0)
            {
                var desktop = Screen.currentResolution;
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            }
#endif
            Apply();
            if(PlayerPrefs.HasKey(KeyPrefix+"FrameRate"))Application.targetFrameRate=PlayerPrefs.GetInt(KeyPrefix+"FrameRate",60);
            if(PlayerPrefs.HasKey(KeyPrefix+"VSync"))QualitySettings.vSyncCount=PlayerPrefs.GetInt(KeyPrefix+"VSync",1)>0?1:0;
        }
    }

    [DisallowMultipleComponent]
    public sealed class EdrathAudioChannel : MonoBehaviour
    {
        AudioSource source;float baseVolume=1;bool voice,music;
        public static void Register(AudioSource source,bool isVoice=false)
        {
            var channel=source.GetComponent<EdrathAudioChannel>()??source.gameObject.AddComponent<EdrathAudioChannel>();
            if(channel.source!=null){channel.voice=isVoice;channel.Refresh();return;}
            channel.source=source;channel.baseVolume=source.volume;channel.voice=isVoice;channel.Subscribe();channel.Refresh();
        }
        public static void RegisterMusic(AudioSource source){Register(source);var channel=source.GetComponent<EdrathAudioChannel>();channel.music=true;channel.Refresh();}
        public static void SetBaseVolume(AudioSource source,float value)
        {
            var channel=source.GetComponent<EdrathAudioChannel>();
            if(channel==null){source.volume=value;Register(source);}else{channel.baseVolume=value;channel.Refresh();}
        }
        public static float BaseVolume(AudioSource source)=>source.GetComponent<EdrathAudioChannel>()?.baseVolume??source.volume;
        void Subscribe(){EdrathOptionsSettings.Changed-=Refresh;EdrathOptionsSettings.Changed+=Refresh;}
        void OnEnable()=>Subscribe();
        void OnDisable()=>EdrathOptionsSettings.Changed-=Refresh;
        void OnDestroy()=>EdrathOptionsSettings.Changed-=Refresh;
        void Refresh(){if(source!=null)source.volume=baseVolume*(music?EdrathOptionsSettings.Music:voice?EdrathOptionsSettings.Voices:EdrathOptionsSettings.Effects);}
    }
}
