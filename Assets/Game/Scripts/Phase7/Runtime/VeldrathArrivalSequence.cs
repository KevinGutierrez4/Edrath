using Edrath.Character;
using UnityEngine;
using UnityEngine.Playables;
namespace Edrath.Veldrath
{
    // An authored Playable: the director clock owns the presentation; gameplay owns completion.
    [CreateAssetMenu(menuName="Edrath/Veldrath/City arrival sequence")]
    public sealed class VeldrathArrivalSequence : PlayableAsset
    {
        public GameObject CartPrefab;
        public ActorDirectionalArt PorterIdle,PorterWalk;
        public float PorterScale=1;
        public AudioClip Rolling,Brake,Score,Step;
        public UnityEngine.Timeline.TimelineAsset AuthoredTimeline;
        public AudioClip[] Narration=new AudioClip[0];
        public string[] Subtitles=new string[0];
        public float[] VoiceTimes={.5f,8,16,25,34};
        public Font TitleFont;
        public Vector3 Start,Stop,Landing;
        public float Duration=42,TravelSeconds=22,WalkAt=24;
        public override double duration=>Duration;
        public override Playable CreatePlayable(PlayableGraph graph,GameObject owner)
        {
            var playable=UnityEngine.Playables.ScriptPlayable<ArrivalPlayback>.Create(graph);
            playable.GetBehaviour().Owner=owner.GetComponent<VeldrathCityArrival>();return playable;
        }
    }
    public sealed class ArrivalPlayback:PlayableBehaviour
    {
        public VeldrathCityArrival Owner;
        public override void PrepareFrame(Playable playable,FrameData info)
        {if(Owner!=null&&info.effectivePlayState==PlayState.Playing)Owner.Sample((float)playable.GetTime(),info.deltaTime);}
    }
}
