using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Atlas
{
    [DefaultExecutionOrder(int.MaxValue)]
    public sealed class AtlasFrameSampler:MonoBehaviour
    {
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();public readonly List<double> Samples=new List<double>();int warm;double last;bool running;
        public bool Complete=>!running&&Samples.Count==90;
        public void BeginWindow(){Samples.Clear();warm=30;last=clock.Elapsed.TotalMilliseconds;running=true;}
        void LateUpdate(){if(!running)return;double now=clock.Elapsed.TotalMilliseconds,delta=now-last;last=now;if(warm>0){warm--;return;}Samples.Add(delta);if(Samples.Count==90)running=false;}
    }
}
