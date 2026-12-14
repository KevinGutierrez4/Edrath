using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Mandate;
using Edrath.Player;
using UnityEngine;

namespace Edrath.Phase5
{
    [DefaultExecutionOrder(480),DisallowMultipleComponent]
    public sealed class MandateCueBinding : MonoBehaviour
    {
        const int QueueCapacity=16;
        readonly Queue<CurseTransition> pending=new Queue<CurseTransition>(QueueCapacity);
        MandateActorBinding actor;
        MandateSession session;
        CharacterVitals vitals;
        bool subscribed;
        long lastSequence;
        float height=1;
        public CombatFxPool Pool { get; private set; }
        public int Observed { get; private set; }
        public int Requested { get; private set; }
        public int Accepted { get; private set; }
        public int ActivationAccepted { get; private set; }
        public int ExpiryAccepted { get; private set; }
        public int MitigationAccepted { get; private set; }
        public int Rejected { get; private set; }
        public int Suppressed { get; private set; }
        public int ClearedPending { get; private set; }
        public int PendingCount=>pending.Count;
        public string LastCueId { get; private set; }
        public CurseTransition LastTransition { get; private set; }
        public double LastDispatchCpuMilliseconds { get; private set; }
        public float LastAcceptedPoolClock { get; private set; }
        public bool Ready=>subscribed&&Pool!=null;
        public static string EffectId(CurseTransitionKind kind)
            =>CurseParticleLibrary.Id(kind);
        public void Configure(MandateActorBinding binding)
        {
            if(subscribed&&actor==binding&&ReferenceEquals(session,binding.Session))return;
            Release();
            if(binding==null||binding.Session==null||!binding.isActiveAndEnabled||!isActiveAndEnabled)return;
            actor=binding;session=binding.Session;vitals=binding.Vitals;
            var controller=GetComponent<ProtagonistController>();if(controller!=null)height=controller.Settings.Height;
            Pool=MandateCueContext.ForScene(gameObject.scene).Pool;
            lastSequence=0;session.TransitionCommitted+=Observe;session.PresentationReset+=Clear;
            vitals.Died+=Clear;vitals.Restored+=Clear;subscribed=true;
        }
        void Observe(CurseTransition transition)
        {
            if(transition.Sequence<=lastSequence)return;
            lastSequence=transition.Sequence;Observed++;
            if(actor==null||!actor.CanAct){Suppressed++;return;}
            Requested++;
            if(pending.Count==QueueCapacity){Rejected++;return;}
            pending.Enqueue(transition);
        }
        void LateUpdate()
        {
            if(!subscribed)return;
            if(actor==null||!actor.isActiveAndEnabled){Release();return;}
            if(!vitals.Alive){Clear();return;}
            if(Time.timeScale<=0||pending.Count==0)return;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            while(pending.Count>0)
            {
                var transition=pending.Dequeue();
                string id=EffectId(transition.Kind);
                var at=transform.position+Vector3.up*(transition.Kind==CurseTransitionKind.Activated?height*.45f:transition.Kind==CurseTransitionKind.Mitigated?height*.32f:.05f);
                if(Pool!=null&&Pool.PlayFollowing(id,at,gameObject))
                {
                    if(transition.Kind==CurseTransitionKind.Activated)
                        foreach(var body in Pool.GetComponentsInChildren<CurseBodySilhouette>())if(!body.Bound)body.Bind(gameObject);
                    Accepted++;LastCueId=id;LastTransition=transition;
                    LastAcceptedPoolClock=Pool.SimulationClock;
                    if(transition.Kind==CurseTransitionKind.Activated)ActivationAccepted++;
                    else if(transition.Kind==CurseTransitionKind.Expired)ExpiryAccepted++;
                    else MitigationAccepted++;
                }
                else Rejected++; // No retry loop; the HUD/state remain authoritative.
            }
            timer.Stop();LastDispatchCpuMilliseconds=timer.Elapsed.TotalMilliseconds;
        }
        public void Clear()
        {
            ClearedPending+=pending.Count;pending.Clear();
            if(Pool!=null)Pool.CancelOwner(gameObject);
        }
        public void Release()
        {
            Clear();if(!subscribed)return;
            session.TransitionCommitted-=Observe;session.PresentationReset-=Clear;
            if(vitals!=null){vitals.Died-=Clear;vitals.Restored-=Clear;}
            subscribed=false;session=null;
        }
        void OnEnable()
        {
            var binding=GetComponent<MandateActorBinding>();if(binding!=null&&binding.Session!=null)Configure(binding);
        }
        void OnDisable()=>Release();
        void OnDestroy()=>Release();
    }
    public static class MandateCueInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            MandateActorBinding.PresentationConnected-=Connected;MandateActorBinding.PresentationConnected+=Connected;
            MandateActorBinding.PresentationDisconnected-=Disconnected;MandateActorBinding.PresentationDisconnected+=Disconnected;
        }
        static void Connected(MandateActorBinding actor)
        {
            string scene=actor.gameObject.scene.path;
            if(scene!=PhaseFiveScenes.Demo&&scene!=PhaseOneScenes.PrototypeRoom)return;
            var cues=actor.GetComponent<MandateCueBinding>()??actor.gameObject.AddComponent<MandateCueBinding>();cues.Configure(actor);
        }
        static void Disconnected(MandateActorBinding actor)
        {var cues=actor.GetComponent<MandateCueBinding>();if(cues!=null)cues.Release();}
    }
}
