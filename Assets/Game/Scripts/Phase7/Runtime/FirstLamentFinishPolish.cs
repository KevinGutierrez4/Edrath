using System;
using System.Linq;
using Edrath.Enemies;
using Edrath.Exploration;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Additional presentation of the existing FirstLamentFinish owner, not a second mechanism.
    public sealed partial class FirstLamentFinish
    {
        public int PolishRevision;
        public Renderer[] TotemResponses=Array.Empty<Renderer>(),GateResponses=Array.Empty<Renderer>(),SecretResponses=Array.Empty<Renderer>();
        public AudioSource MechanismAudio;
        public AudioClip CorrectCue,IncorrectCue,OpeningCue,SecretCue;
        public Mesh[] ReturnArchMeshes=Array.Empty<Mesh>();
        public Material ReturnArchMaterial;
        public float ActiveVisitSeconds{get;private set;}
        public float CombatVisitSeconds{get;private set;}
        public float PanelVisitSeconds{get;private set;}
        public float TraversalVisitSeconds{get;private set;}
        public float[] RoomVisitSeconds{get;private set;}=new float[4];
        public int TotemFeedbackEvents{get;private set;}
        public int IncorrectTotemAttempts{get;private set;}
        public int GateOpeningSignals{get;private set;}
        public int SecretGuideSignals{get;private set;}
        public float FeedbackRemaining{get;private set;}
        public bool SecretGuideAvailable{get;private set;}
        public bool FeedbackBound=>polishCanonical!=null;
        CanonicalVeldrathDirector polishCanonical;
        VeldrathDungeonDefinition polishDefinition;
        MaterialPropertyBlock polishBlock;
        int pulsedTotem=-1;
        bool pulseCorrect,polishPaused;
        float nextSecretCue;
        MeshFilter[] returnArchFilters;
        Mesh[] originalReturnArchMeshes;
        Material[] originalReturnArchMaterials;
        static readonly int BaseColorId=Shader.PropertyToID("_BaseColor"),EmissionId=Shader.PropertyToID("_EmissionColor");

        void InitializePolish()
        {
            if(PolishRevision<=0||world==null||world.Canonical==null||world.Canonical.LocalDungeonIndex!=0||polishCanonical!=null)return;
            polishDefinition=VeldrathDungeonDefinition.Load(0);
            polishBlock=new MaterialPropertyBlock();polishCanonical=world.Canonical;
            if(MechanismAudio!=null)Edrath.UI.EdrathAudioChannel.Register(MechanismAudio);
            polishCanonical.RootTotemResponded+=OnRootTotemResponded;
            var portal=gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="ReturnToVeldrath");
            if(portal!=null&&ReturnArchMeshes.Length==2)
            {
                returnArchFilters=portal.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="RootArchPillar").ToArray();
                originalReturnArchMeshes=returnArchFilters.Select(f=>f.sharedMesh).ToArray();originalReturnArchMaterials=returnArchFilters.Select(f=>f.GetComponent<Renderer>().sharedMaterial).ToArray();
                foreach(var f in returnArchFilters)
                {
                    // Only mesh/material references change; the exact original CapsuleCollider and transform remain owners.
                    int side=f.sharedMesh.vertices[0].x<0?0:1;f.sharedMesh=ReturnArchMeshes[side];
                    if(ReturnArchMaterial!=null)f.GetComponent<Renderer>().sharedMaterial=ReturnArchMaterial;
                }
            }
            polishPaused=false;nextSecretCue=Time.time+5;
            RefreshPolishMarkers();
        }
        void OnEnable()
        {
            if(!Ready||PolishRevision<=0)return;
            InitializePolish();
            if(Ambience!=null)foreach(var source in Ambience)if(source!=null&&source.clip!=null)source.Play();
        }
        void OnRootTotemResponded(int index,int progress,bool correct)
        {
            if(!Ready||!isActiveAndEnabled||Time.timeScale<=0||world==null||!world.Host.Arena.PlayerVitals.Alive)return;
            pulsedTotem=index;pulseCorrect=correct;FeedbackRemaining=.8f;TotemFeedbackEvents++;
            if(!correct)IncorrectTotemAttempts++;
            if(correct&&progress==3)GateOpeningSignals++;
            if(MechanismAudio!=null&&polishDefinition!=null&&index>=0&&index<polishDefinition.MechanismPositions.Length)
            {
                MechanismAudio.Stop();MechanismAudio.transform.position=polishDefinition.MechanismPositions[index]+Vector3.up*.8f;
                var clip=correct?(progress==3?OpeningCue:CorrectCue):IncorrectCue;
                if(clip!=null)MechanismAudio.PlayOneShot(clip,.7f);
            }
            RefreshPolishMarkers();
        }
        public static float PolishAmbienceFactor(bool fighting,bool panel,bool alive)
        {return !alive?.25f:fighting?.28f:panel?.48f:1f;}
        public static int RoomForVisit(Vector3 p)=>p.z<17?0:p.z<47?1:p.z<78?2:3;
        void TickPolish()
        {
            if(PolishRevision<=0||polishCanonical==null||world==null||world.Host==null)return;
            bool paused=Time.timeScale<=0;
            if(paused!=polishPaused)
            {
                if(Ambience!=null)foreach(var source in Ambience)if(source!=null){if(paused)source.Pause();else source.UnPause();}
                if(MechanismAudio!=null){if(paused)MechanismAudio.Pause();else MechanismAudio.UnPause();}
                polishPaused=paused;
            }
            if(paused)return;
            bool alive=world.Host.Arena.PlayerVitals.Alive;
            if(!alive){if(MechanismAudio!=null)MechanismAudio.Stop();FeedbackRemaining=0;RefreshPolishMarkers();return;}
            float dt=Time.deltaTime;ActiveVisitSeconds+=dt;
            bool fighting=world.Host.Arena.State==ArenaState.Fighting,panel=world.Host.Panel.IsOpen;
            if(fighting)CombatVisitSeconds+=dt;else if(panel)PanelVisitSeconds+=dt;else TraversalVisitSeconds+=dt;
            RoomVisitSeconds[RoomForVisit(world.Host.Actor.transform.position)]+=dt;
            FeedbackRemaining=Mathf.Max(0,FeedbackRemaining-dt);
            RefreshPolishMarkers();
            // A low, infrequent, positional clue only after the actual gate is solved. No cue in combat/read panels.
            if(SecretGuideAvailable&&!fighting&&!panel&&Time.time>=nextSecretCue&&polishDefinition!=null&&MechanismAudio!=null&&SecretCue!=null&&!MechanismAudio.isPlaying&&
                Vector3.Distance(world.Host.Actor.transform.position,polishDefinition.SecretPosition)<15)
            {
                MechanismAudio.transform.position=polishDefinition.SecretPosition+Vector3.up*.55f;
                MechanismAudio.PlayOneShot(SecretCue,.25f);SecretGuideSignals++;nextSecretCue=Time.time+8;
            }
        }
        void RefreshPolishMarkers()
        {
            if(polishCanonical==null||polishBlock==null)return;
            int progress=polishCanonical.Facts.Regional.mechanismProgress[0];
            float pulse=FeedbackRemaining>0?Mathf.Sin(Mathf.PI*(1-FeedbackRemaining/.8f)):0;
            for(int i=0;i<TotemResponses.Length;i++)
            {
                bool done=false;for(int step=0;step<progress;step++)if(VeldrathDungeonRules.MuralTotem(step)==i)done=true;
                var tint=done?new Color(.68f,.59f,.34f):new Color(.32f,.37f,.30f);
                if(i==pulsedTotem&&FeedbackRemaining>0)tint=Color.Lerp(tint,pulseCorrect?new Color(.94f,.77f,.40f):new Color(.66f,.32f,.20f),pulse);
                PaintPolish(TotemResponses[i],tint,done?.38f:FeedbackRemaining>0&&i==pulsedTotem?.28f:0);
            }
            foreach(var r in GateResponses)PaintPolish(r,progress==3?new Color(.48f,.62f,.41f):new Color(.23f,.28f,.22f),progress==3?.24f:0);
            SecretGuideAvailable=progress==3&&!polishCanonical.LocalSecretRecovered;
            foreach(var r in SecretResponses)PaintPolish(r,SecretGuideAvailable?new Color(.43f,.55f,.43f):new Color(.23f,.28f,.22f),SecretGuideAvailable?.13f:0);
        }
        void PaintPolish(Renderer renderer,Color tint,float emission)
        {
            if(renderer==null)return;
            polishBlock.Clear();polishBlock.SetColor(BaseColorId,tint);polishBlock.SetColor(EmissionId,tint*emission);renderer.SetPropertyBlock(polishBlock);
        }
        void StopPolish()
        {
            if(polishCanonical!=null)polishCanonical.RootTotemResponded-=OnRootTotemResponded;
            polishCanonical=null;if(MechanismAudio!=null)MechanismAudio.Stop();FeedbackRemaining=0;
            if(returnArchFilters!=null)for(int i=0;i<returnArchFilters.Length;i++)if(returnArchFilters[i]!=null)
            {returnArchFilters[i].sharedMesh=originalReturnArchMeshes[i];returnArchFilters[i].GetComponent<Renderer>().sharedMaterial=originalReturnArchMaterials[i];}
            returnArchFilters=null;
            foreach(var r in TotemResponses.Concat(GateResponses).Concat(SecretResponses))if(r!=null)r.SetPropertyBlock(null);
        }
    }
}
