using System;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Local-dungeon half of the same canonical adapter/contributor, not another campaign service.
    public sealed partial class CanonicalVeldrathDirector
    {
        VeldrathDungeonDefinition localDefinition;
        GameObject localGate, localSecret;
        TextMesh[] localTotemLabels;
        bool muralReadHere;
        string LocalSecretId=>"campaign:f9:dungeon:"+(LocalDungeonIndex+1)+":secret";
        // Read-only presentation view and notification; existing rules remain the sole state writer.
        public bool LocalSecretRecovered=>localDefinition!=null&&Host!=null&&Host.Actor!=null&&Host.Actor.Session.HasClaimed(LocalSecretId);
        public event Action<int,int,bool> RootTotemResponded;

        IEnumerator InitializeLocalDungeon()
        {
            localDefinition=VeldrathDungeonDefinition.Load(LocalDungeonIndex);
            if(localDefinition==null)throw new InvalidOperationException("Regional dungeon data is not authored yet.");
            localDefinition.Validate();
            Facts.EnableRegionalCampaign();
            PortalPosition=new Vector3(0,0,1);
            TotemPositions=localDefinition.MechanismPositions;
            Host.Arena.AutoStartAtDemoThreshold=false;
            Host.Arena.Profiles=localDefinition.Profiles;
            Host.Arena.Waves=localDefinition.Encounters;
            World.EncounterTriggers=localDefinition.EncounterTriggers;
            World.AutomaticEncounters=false;
            canvas=PrototypeUiFactory.Overlay("RegionalDungeonJournal",112);
            SceneManager.MoveGameObjectToScene(canvas.gameObject,gameObject.scene);
            journal=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Quest",canvas.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(18,-315),new Vector2(318,-178)),"Objective","",16);
            journal.alignment=TextAnchor.UpperLeft;
            CreateLocalMessagePanel();
            Host.Panel.ContextClosed+=Closed;
            var passage=CanonicalSanctuaryGeometry.Portal("ReturnToVeldrath",PortalPosition,null,"Volver a Veldrath");
            SceneManager.MoveGameObjectToScene(passage,gameObject.scene);
            if(LocalDungeonIndex==1)InitializeGroveMechanism();
            else if(LocalDungeonIndex==2)InitializePollenMechanism();
            else
            {
            localGate=CanonicalSanctuaryGeometry.RootBarrier("MuralSequenceGate",localDefinition.GatePosition,localDefinition.GateWidth,null);
            SceneManager.MoveGameObjectToScene(localGate,gameObject.scene);
            var obstacle=localGate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.center=Vector3.up*1.1f;obstacle.size=new Vector3(localDefinition.GateWidth,2.2f,.8f);obstacle.carving=true;
            localTotemLabels=new TextMesh[3];
            for(int i=0;i<3;i++)
            {
                var marker=CanonicalSanctuaryGeometry.Totem("MuralTotem"+(i+1),TotemPositions[i],null);
                SceneManager.MoveGameObjectToScene(marker,gameObject.scene);
                var totemObstacle=marker.AddComponent<NavMeshObstacle>();totemObstacle.shape=NavMeshObstacleShape.Capsule;
                totemObstacle.center=Vector3.up*.9f;totemObstacle.height=1.8f;totemObstacle.radius=.4f;totemObstacle.carving=true;
                localTotemLabels[i]=LocalLabel(marker.transform,new Vector3(0,2,0),"Tótem "+(i+1));
                if(LocalDungeonIndex==0&&FindAnyObjectByType<FirstLamentAtmosphere>()!=null)localTotemLabels[i].GetComponent<CanonicalWorldLabel>().KeepInGameplayFrame=true;
            }
            var mural=new GameObject("FirstLamentMural");SceneManager.MoveGameObjectToScene(mural,gameObject.scene);
            mural.transform.position=localDefinition.MuralPosition;
            LocalLabel(mural.transform,Vector3.up*1.5f,"I  →  III  →  II\nE · Examinar mural");
            }
            var chest=Resources.Load<GameObject>("InventoryProps/Chest");
            if(chest==null)throw new InvalidOperationException("Preserved chest prop is missing.");
            localSecret=Instantiate(chest);localSecret.name=LocalDungeonIndex==0?"FirstLamentSecret":LocalDungeonIndex==1?"GroveSecret":"PollenSecret";
            SceneManager.MoveGameObjectToScene(localSecret,gameObject.scene);localSecret.transform.position=localDefinition.SecretPosition;
            // Preserve the authored local obstacle. Collider.bounds can still report the old
            // physics pose immediately after Instantiate/SetPosition and must not redefine it.
            if(localSecret.GetComponent<NavMeshObstacle>()==null)throw new InvalidOperationException("Chest prefab requires its authored navigation obstacle.");
            Host.SetWorldMessage(localDefinition.DisplayName);World.SetNotice(localDefinition.DisplayName);
            Host.Actor.Session.AcceptQuest("campaign:f9:dungeon:"+(LocalDungeonIndex+1));
            Host.Arena.RestoreEncounterCheckpoint(0);
            var pending=Bootstrap.Instance.TakeCampaignSnapshot();
            if(pending!=null)
            {
                pending.inventory=Host.Actor.Session.Capture();
                pending.weapons=pending.weapons??Host.Arena.PlayerCombat.CaptureState(Time.time);
                pending.mandate=pending.mandate??Host.Mandate.Session.Capture();
                pending.mandateResources=pending.mandateResources??Host.Arena.PlayerVitals.CaptureResources(Time.time);
                if(!RestoreSnapshot(pending))throw new System.IO.InvalidDataException("Regional dungeon checkpoint cannot be restored.");
                Bootstrap.Instance.PendingMandateResources=null;
            }
            else Host.CheckpointId=PhaseSevenScenes.LocalRestId(LocalDungeonIndex);
            UpdateLocalDungeonPresentation();yield return null;
        }

        static TextMesh LocalLabel(Transform parent,Vector3 offset,string value)
        {
            var go=new GameObject("FunctionalMarkerLabel");go.transform.SetParent(parent,false);go.transform.localPosition=offset;
            var text=go.AddComponent<TextMesh>();text.text=value;text.fontSize=40;text.characterSize=.055f;
            text.anchor=TextAnchor.MiddleCenter;text.color=new Color32(204,214,172,255);go.AddComponent<CanonicalWorldLabel>();return text;
        }

        void CreateLocalMessagePanel()
        {
            dialogue=PrototypeUiFactory.Rect("DungeonClue",canvas.transform,Vector2.one*.5f,Vector2.one*.5f,new Vector2(-310,-170),new Vector2(310,170));
            dialogue.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color32(15,24,26,252);
            dialogueText=PrototypeUiFactory.Label(PrototypeUiFactory.Rect("Speech",dialogue,Vector2.zero,Vector2.one,new Vector2(24,90),new Vector2(-24,-24)),"Text","",20);
            dialogueText.alignment=TextAnchor.UpperLeft;
            if(LocalDungeonIndex==1)
            {
                groveFollowButton=PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Follow",dialogue,Vector2.zero,Vector2.zero,new Vector2(24,74),new Vector2(596,122)),"FollowWhisper","Seguir esta pista",()=>FollowCurrentWhisper());
                groveFollowButton.gameObject.SetActive(false);
            }
            PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Close",dialogue,Vector2.zero,Vector2.zero,new Vector2(24,24),new Vector2(596,72)),"CloseDungeonClue","Volver",()=>Host.Panel.Close());
            dialogue.gameObject.SetActive(false);
        }

        bool CanRestoreLocalDungeon(SaveData saved)
        {
            if(saved==null||saved.sceneId!=SceneId||saved.canonicalVeldrath?.Regional==null||saved.referenceWorld==null||
                saved.referenceWorld.sceneId!=SceneId||Array.Find(World.RestPoints,p=>p.Id==saved.restPointId)==null)return false;
            try{saved.canonicalVeldrath.Validate();}catch(Exception e)when(e is ArgumentException||e is System.IO.InvalidDataException){return false;}
            return saved.referenceWorld.completedEncounters==saved.canonicalVeldrath.Regional.clearedEncounters[LocalDungeonIndex];
        }

        bool InteractLocalDungeon()
        {
            if(LocalDungeonIndex==1)return InteractGrove();
            if(LocalDungeonIndex==2)return InteractPollen();
            if(Near(localDefinition.MuralPosition))
            {
                if(muralReadHere||Facts.Regional.mechanismProgress[0]>=3||!Host.Panel.BeginContext("Mural"))return false;
                muralReadHere=true;
                dialogueText.text=localDefinition.DisplayName.ToUpperInvariant()+"\n\n"+localDefinition.MechanismClue;
                dialogue.gameObject.SetActive(true);return true;
            }
            for(int i=0;i<3;i++)if(Near(TotemPositions[i]))
            {
                if(Completed<1){World.SetNotice("Despeja la cámara antes de activar los tótems.");return false;}
                int previousProgress=Facts.Regional.mechanismProgress[0];
                bool ok=VeldrathDungeonRules.ActivateRootTotem(Facts.Regional,i);
                World.SetNotice(Facts.Regional.mechanismProgress[0]==3?"El mural y los tótems responden. Las raíces se abren.":ok?"Tótem correcto · "+Facts.Regional.mechanismProgress[0]+"/3":"El orden no coincide con el mural. Puedes reintentar.");
                UpdateLocalDungeonPresentation();
                if(previousProgress<3)RootTotemResponded?.Invoke(i,Facts.Regional.mechanismProgress[0],ok);
                return ok;
            }
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[0]==3)
            {
                bool claimed=Host.Actor.Session.Claim(LocalSecretId,localDefinition.SecretExperience,localDefinition.SecretReward);
                World.SetNotice(claimed?"Secreto del mural recuperado.":Host.Actor.Session.HasClaimed(LocalSecretId)?"Secreto ya recuperado.":"Libera espacio en la mochila; la recompensa permanece aquí.");
                UpdateLocalDungeonPresentation();return claimed;
            }
            if(Near(PortalPosition,3))return ReturnFromLocalDungeon();
            return false;
        }

        string LocalDungeonInteractionLabel()
        {
            if(localDefinition==null)return null;
            if(LocalDungeonIndex==1)return GroveInteractionLabel();
            if(LocalDungeonIndex==2)return PollenInteractionLabel();
            if(Near(localDefinition.MuralPosition))return muralReadHere||Facts.Regional.mechanismProgress[0]>=3?null:"Examinar mural · orden de los tótems";
            for(int i=0;i<3;i++)if(Near(TotemPositions[i]))return Facts.Regional.mechanismProgress[0]==3?null:Completed<1?"Despeja la cámara":"Activar tótem "+(i+1);
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[0]==3)return Host.Actor.Session.HasClaimed(LocalSecretId)?null:"Abrir cofre del mural";
            return Near(PortalPosition,3)?"Volver a Veldrath":null;
        }

        bool ReturnFromLocalDungeon()
        {
            var snapshot=Host.CaptureSnapshot();snapshot.sceneId=PhaseSevenScenes.ReferenceId;snapshot.restPointId=VeldrathRegionalLocations.EntranceRestId(LocalDungeonIndex);
            snapshot.referenceWorld=new ReferenceWorldState{sceneId=snapshot.sceneId,completedEncounters=Facts.exteriorCleared};
            return Bootstrap.Instance.TravelCampaign(snapshot);
        }

        void UpdateLocalDungeonPresentation()
        {
            if(localDefinition==null||Facts.Regional==null)return;
            bool solved=Facts.Regional.mechanismProgress[LocalDungeonIndex]==3;
            if(localGate!=null)localGate.SetActive(!solved);
            if(localSecret!=null)
            {
                localSecret.SetActive(solved);
                localSecret.GetComponent<Edrath.Phase6.InventoryPropView>()?.SetClaimed(Host.Actor.Session.HasClaimed(LocalSecretId),true);
            }
            if(LocalDungeonIndex==1)UpdateGrovePresentation();
            else if(LocalDungeonIndex==2)UpdatePollenPresentation();
            else Objective=Completed==3?"Guardián vencido · vuelve a Veldrath":Completed==0?"Despeja la cámara del mural":!solved?"Lee el mural y activa los tótems · "+Facts.Regional.mechanismProgress[0]+"/3":Completed==1?"Avanza por la cámara de savia":"Enfrenta al Vigía de Corteza";
            if(journal!=null&&!NarrativeJournalOwned)journal.text=localDefinition.DisplayName.ToUpperInvariant()+"\n"+Objective+"\nMazmorras previas: "+Facts.PreviousDungeonsCompleted+"/3";
        }

        void TickLocalDungeon()
        {
            string guardianClaim="campaign:enemy:"+SceneId+":2:0";
            if(Completed==3&&Host.Actor.Session.HasClaimed(guardianClaim))
                Host.Actor.Session.CompleteObjectiveQuest("campaign:f9:dungeon:"+(LocalDungeonIndex+1),guardianClaim);
            foreach(var enemy in Host.Arena.Actors)
                if(enemy!=null&&!enemy.Definition.PrototypeOnly)
                {
                    if(enemy.GetComponent<Edrath.Mandate.CursedDamageSource>()==null)enemy.gameObject.AddComponent<Edrath.Mandate.CursedDamageSource>();
                    if(enemy.Definition.Id=="veldrath:vigia-corteza"&&enemy.GetComponent<VigiaRootWallPattern>()==null)enemy.gameObject.AddComponent<VigiaRootWallPattern>().Bind(enemy);
                    if(enemy.Definition.Id=="veldrath:viuda-musgosa"&&enemy.GetComponent<ViudaIllusionPattern>()==null)enemy.gameObject.AddComponent<ViudaIllusionPattern>().Bind(enemy);
                    if(enemy.Definition.Id=="veldrath:sepulturero-micelar"&&enemy.GetComponent<SepultureroSectorPattern>()==null)enemy.gameObject.AddComponent<SepultureroSectorPattern>().Bind(enemy,this,localDefinition.Pollen);
                }
            if(LocalDungeonIndex==0&&!Near(localDefinition.MuralPosition))muralReadHere=false;
            if(DialogueOpen&&(!(LocalDungeonIndex==1?GroveDialogueInRange():Near(localDefinition.MuralPosition))||!Host.Arena.PlayerVitals.Alive))Host.Panel.Close();
            int next=Host.Arena.WaveIndex+1;
            if(AutomaticEncounters&&(Usable||overture!=null&&overture.Showing&&Host.Arena.PlayerVitals.Alive&&Time.timeScale>0)&&(Host.Arena.State==ArenaState.Ready||Host.Arena.State==ArenaState.Intermission)&&next<3&&
                Facts.Regional.mechanismProgress[LocalDungeonIndex]>=localDefinition.RequiredMechanismForEncounter[next]&&
                (next==2&&overture!=null&&overture.Showing||Vector3.ProjectOnPlane(Host.Actor.transform.position-World.EncounterTriggers[next],Vector3.up).sqrMagnitude<=(next==2?49:81)))
                EnterChamber(next);
            if(dialogue!=null){var size=((RectTransform)canvas.transform).rect.size;dialogue.localScale=Vector3.one*Mathf.Max(.1f,Mathf.Min(1,(size.x-24)/620,(size.y-24)/(LocalDungeonIndex==1?400:340)));}
        }
    }
}
