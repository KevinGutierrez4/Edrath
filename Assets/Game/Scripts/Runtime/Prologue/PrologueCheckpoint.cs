using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Prologue
{
    public sealed class PrologueCheckpoint:MonoBehaviour
    {
        [SerializeField] PrologueExplorationBinding binding;
        [SerializeField] PrologueInteractionDirector interactions;
        [SerializeField] PrologueSoundscape sound;
        int mask;bool mechanism;bool ready;
        public bool Ready=>ready;
        public PrologueSaveState Capture(int stage=0)
        {
            var facts=interactions.CaptureFacts();return new PrologueSaveState{stage=stage,examinedMask=facts.examinedMask,mechanismActivated=facts.mechanismActivated,hasPosition=true,position=binding.Player.transform.position};
        }
        public void Configure(PrologueExplorationBinding player,PrologueInteractionDirector director,PrologueSoundscape audio){binding=player;interactions=director;sound=audio;}
        void Update()
        {
            if(!ready)
            {
                if(!binding.Ready||PrologueTransitionHost.InProgress)return;ready=true;
                var restored=Bootstrap.Instance?.IsPrologue==true?Bootstrap.Instance.PrologueState:null;
                if(restored!=null)
                {
                    interactions.RestoreFacts(new PrologueExplorationFacts{examinedMask=restored.examinedMask,mechanismActivated=restored.mechanismActivated});
                    if(restored.hasPosition)binding.Player.Teleport(restored.position,binding.Player.transform.rotation);
                    binding.CameraRig.SnapToTarget();
                }
                mask=interactions.CaptureFacts().examinedMask;mechanism=interactions.MechanismActivated;if(restored==null||!restored.hasPosition){sound.Speak("ruins-entry");Commit();}
            }
            var current=interactions.CaptureFacts();
            if(current.examinedMask!=mask){mask=current.examinedMask;sound.Speak("inscription");binding.Player.GetComponent<PrologueStandingActing>()?.Observe();Commit();}
            if(current.mechanismActivated!=mechanism){mechanism=current.mechanismActivated;sound.Speak("mechanism");binding.Player.GetComponent<PrologueStandingActing>()?.Observe();sound.Effect(sound.Content.mechanism);Commit();}
        }
        public void Commit(){var boot=Bootstrap.Instance;if(boot!=null&&boot.IsPrologue&&!boot.SavePrologue(Capture()))Debug.LogError("Prologue checkpoint: "+boot.LastCampaignError);}
    }
}
