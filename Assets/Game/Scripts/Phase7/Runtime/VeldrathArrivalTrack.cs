using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
namespace Edrath.Veldrath
{
    [TrackClipType(typeof(VeldrathArrivalClip))]
    [TrackColor(.32f,.42f,.32f)] public sealed class VeldrathArrivalTrack:TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph,GameObject go,int inputCount)
        {var p=ScriptPlayable<ArrivalTimelinePlayback>.Create(graph,inputCount);p.GetBehaviour().Owner=go.GetComponent<VeldrathCityArrival>();return p;}
    }

    public sealed class ArrivalTimelinePlayback:PlayableBehaviour
    {
        public VeldrathCityArrival Owner;
        public override void PrepareFrame(Playable playable,FrameData info)
        {if(Owner!=null&&info.effectivePlayState==PlayState.Playing)Owner.Sample((float)Owner.Timeline.time,info.deltaTime);}
    }
}
