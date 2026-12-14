using System;
using UnityEngine;
namespace Edrath.Core
{
    // Explicit app argument, not an invented Unity switch. Never saves or lowers user preferences.
    public static class QuietVerificationAudio
    {
        public static bool Requested=>Array.IndexOf(Environment.GetCommandLineArgs(),"--edrath-quiet")>=0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Initialize()
        {if(!Requested)return;Edrath.UI.EdrathOptionsSettings.Changed-=Mute;Edrath.UI.EdrathOptionsSettings.Changed+=Mute;Mute();}
        static void Mute(){if(Requested)AudioListener.volume=0;}
    }
}
