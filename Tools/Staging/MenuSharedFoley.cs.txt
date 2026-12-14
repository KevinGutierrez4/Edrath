using UnityEngine;
namespace Edrath.UI
{
    public sealed class CinematicMenuAudio : MonoBehaviour
    {
        CinematicBackdrop owner;AudioSource source,music,resonance,feedback;AudioLowPassFilter lowpass;int region=-1;bool audible;
        static CinematicMenuAudio front;static AudioSource menuFoley;static double lastSelection=-10,lastConfirm=-10;
        static readonly AudioClip[] clips=new AudioClip[4];static AudioClip theme,drone,select,confirm;
        public float AmbienceDuck {get;private set;}=1;
        public void Bind(CinematicBackdrop stage)
        {
            owner=stage;source=Channel("RegionalAir",true);music=Channel("MenuMusic",true,true);resonance=Channel("MandateResonance",true);feedback=SharedFeedback();
            lowpass=source.gameObject.AddComponent<AudioLowPassFilter>();lowpass.cutoffFrequency=14000;
            if(theme==null)theme=Clip("Edrath_Original_Menu_Motif",SynthesizeMotif());
            if(drone==null)drone=Clip("Mandate_Low_Resonance",SynthesizeTone(4,55,true));
            if(select==null)select=Clip("Brass_Selection",SynthesizeTone(.14f,660,false));
            if(confirm==null)confirm=Clip("Brass_Confirmation",SynthesizeTone(.36f,440,false));
            music.clip=theme;resonance.clip=drone;
        }
        AudioSource SharedFeedback()
        {
            if(menuFoley!=null)return menuFoley;
            var menu=FindAnyObjectByType<MainMenuView>();
            if(menu==null)return Channel("MenuFoley",false);
            var child=new GameObject("MenuFoley");child.transform.SetParent(menu.transform,false);menuFoley=child.AddComponent<AudioSource>();menuFoley.playOnAwake=false;menuFoley.spatialBlend=0;menuFoley.volume=0;menuFoley.priority=150;EdrathAudioChannel.Register(menuFoley);return menuFoley;
        }
        AudioSource Channel(string name,bool loop,bool isMusic=false)
        {
            var child=new GameObject(name);child.transform.SetParent(transform,false);var audio=child.AddComponent<AudioSource>();audio.playOnAwake=false;audio.loop=loop;audio.spatialBlend=0;audio.volume=0;audio.priority=220;
            if(isMusic)EdrathAudioChannel.RegisterMusic(audio);else EdrathAudioChannel.Register(audio);return audio;
        }
        void Update()
        {
            bool active=owner!=null&&owner.Ready&&owner.IsFrontmost&&FindAnyObjectByType<MainMenuView>()!=null;
            if(!active){if(audible){source.Pause();music.Pause();resonance.Pause();}audible=false;if(front==this)front=null;return;}
            front=this;int next=owner.Frame.Region;
            if(region!=next){region=next;if(clips[next]==null)clips[next]=Clip("Regional_Air_"+next,SynthesizeBed(next));source.clip=clips[next];source.Play();Seek(source);}
            if(!audible){source.Play();music.Play();resonance.Play();Seek(source);Seek(music);Seek(resonance);audible=true;}
            float vision=owner.Frame.Vision,curtain=1-owner.Frame.Curtain;
            AmbienceDuck=Mathf.Pow(10,-12*vision/20);
            EdrathAudioChannel.SetBaseVolume(source,(region==1?.12f:region==3?.18f:.15f)*curtain*AmbienceDuck);
            EdrathAudioChannel.SetBaseVolume(music,.10f*curtain*Mathf.Pow(10,-9*vision/20));
            EdrathAudioChannel.SetBaseVolume(resonance,.075f*vision*curtain);
            lowpass.cutoffFrequency=Mathf.Lerp(14000,1400,vision);
        }
        void Seek(AudioSource audio){audio.timeSamples=(int)(owner.PlaybackSeconds*audio.clip.frequency%audio.clip.samples);}
        public static void PlayFeedback(bool accepted)
        {
            if(front==null||front.feedback==null||!front.feedback.isActiveAndEnabled||!front.audible)return;double now=Time.realtimeSinceStartupAsDouble;
            if(accepted){if(now-lastConfirm<.10)return;lastConfirm=now;}else{if(now-lastSelection<.09||now-lastConfirm<.12)return;lastSelection=now;}
            EdrathAudioChannel.SetBaseVolume(front.feedback,accepted?.20f:.14f);front.feedback.PlayOneShot(accepted?confirm:select);
        }
        void OnDestroy(){if(front==this)front=null;}
        static AudioClip Clip(string name,float[] data){var clip=AudioClip.Create(name,data.Length,1,22050,false);clip.SetData(data,0);return clip;}
        // Original six-note D-minor motif, with shaped attacks and no external recording.
        public static float[] SynthesizeMotif()
        {
            const int rate=22050;var data=new float[rate*16];float[] notes={146.832f,220,261.626f,195.998f,164.814f,146.832f};
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,sum=0;
                for(int j=0;j<notes.Length;j++)
                {
                    float local=t-(.6f+j*1.45f);if(local<0||local>4)continue;
                    float env=Mathf.SmoothStep(0,1,local/.09f)*Mathf.Exp(-local*1.1f)*Mathf.SmoothStep(1,0,(local-2.7f)/1.3f);
                    sum+=(Mathf.Sin(2*Mathf.PI*notes[j]*local)+.24f*Mathf.Sin(2*Mathf.PI*notes[j]*2*local)+.08f*Mathf.Sin(2*Mathf.PI*notes[j]*3*local))*env*.20f;
                }
                data[i]=sum;
            }
            return data;
        }
        public static float[] SynthesizeTone(float seconds,float hz,bool sustained)
        {
            const int rate=22050;var data=new float[Mathf.RoundToInt(rate*seconds)];
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate,edge=Mathf.SmoothStep(0,1,t/.012f)*Mathf.SmoothStep(0,1,(seconds-t)/.035f);
                float tone=sustained?(Mathf.Sin(2*Mathf.PI*hz*t)+Mathf.Sin(2*Mathf.PI*(hz+1.5f)*t))*.18f:(Mathf.Sin(2*Mathf.PI*hz*t)+.22f*Mathf.Sin(2*Mathf.PI*hz*2*t))*Mathf.Exp(-t*12)*.35f;
                data[i]=tone*edge;
            }
            data[data.Length-1]=0;return data;
        }
        public static float[] SynthesizeBed(int biome)
        {
            const int rate=22050,seconds=8;var data=new float[rate*seconds];uint seed=(uint)(1937+biome*997);float low=0,soft=0;
            for(int i=0;i<data.Length;i++)
            {
                seed=seed*1664525+1013904223;float noise=(seed>>8)/8388608f-1;low=Mathf.Lerp(low,noise,.025f);soft=Mathf.Lerp(soft,low,.035f);
                float t=i/(float)rate,bed=soft*(biome==1?1.2f:.9f);
                if(biome==0||biome==2)
                {
                    float call=Mathf.Repeat(t+(biome==2?1.8f:0),4),env=call>.32f?0:Mathf.Sin(Mathf.Clamp01(call/.32f)*Mathf.PI);
                    bed+=Mathf.Sin(2*Mathf.PI*(1800*t+40*Mathf.Sin(t*12)))*env*.035f;
                    bed+=Mathf.Sin(2*Mathf.PI*93*t)*Mathf.Sin(Mathf.PI*.25f*t)*.012f;
                }
                if(biome==3)bed+=Mathf.Sin(2*Mathf.PI*34*t)*.075f;
                float edge=Mathf.SmoothStep(0,1,Mathf.Min(t,seconds-t)/.18f);data[i]=bed*edge;
            }
            data[data.Length-1]=0;return data;
        }
    }
}
