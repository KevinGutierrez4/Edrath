using UnityEngine;
namespace Edrath.Prologue
{
    public sealed class PrologueOpeningNarration:MonoBehaviour
    {
        [SerializeField] PrologueOpeningPerformance opening;
        [SerializeField] PrologueSoundscape sound;
        int next;
        static readonly float[] times={1.5f,9,19,39,55,67};
        public void Configure(PrologueOpeningPerformance acting,PrologueSoundscape audio){opening=acting;sound=audio;}
        void Update(){if(next<times.Length&&opening.Timeline.time>=times[next]&&Time.timeScale>0){sound.Speak("opening"+next);next++;}}
    }
}
