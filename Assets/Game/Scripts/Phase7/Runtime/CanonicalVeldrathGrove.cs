using Edrath.Exploration;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        GameObject[] groveGates;
        GroveHiddenPath[] grovePaths;
        GroveWhisperPlayback groveVoice;
        GroveWhisperLibrary groveLibrary;
        Button groveFollowButton;
        int groveHint=-1;
        public GroveWhisperLibrary.Hint CurrentWhisper=>groveHint<0||groveLibrary==null?null:groveLibrary.Find(groveHint/2,groveHint%2);

        void InitializeGroveMechanism()
        {
            groveLibrary=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers");
            if(groveLibrary==null)throw new System.InvalidOperationException("Local Grove clue bank is missing.");groveLibrary.Validate();
            var voiceOwner=new GameObject("ArboledaWhisperVoice");voiceOwner.transform.SetParent(transform,false);
            groveVoice=voiceOwner.AddComponent<GroveWhisperPlayback>();groveVoice.Bind(groveLibrary);
            var guide=new GameObject("GroveMarkedRootsGuide");SceneManager.MoveGameObjectToScene(guide,gameObject.scene);guide.transform.position=localDefinition.MuralPosition;
            LocalLabel(guide.transform,Vector3.up*1.6f,"Tres marcas · voz verdadera\nUna marca · eco falso\nE · Examinar");
            groveGates=new GameObject[3];
            for(int i=0;i<3;i++)
            {
                var gate=CanonicalSanctuaryGeometry.RootBarrier("WhisperCrossingGate"+i,WhisperGroveLayout.Gates[i],WhisperGroveLayout.GateWidths[i],null);
                SceneManager.MoveGameObjectToScene(gate,gameObject.scene);groveGates[i]=gate;
                var obstacle=gate.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
                obstacle.center=Vector3.up*1.1f;obstacle.size=new Vector3(WhisperGroveLayout.GateWidths[i],2.2f,.8f);obstacle.carving=true;
            }
            for(int i=0;i<TotemPositions.Length;i++)
            {
                var hint=groveLibrary.Find(i/2,i%2);var marker=CanonicalSanctuaryGeometry.Totem("WhisperHint"+i,TotemPositions[i],null);
                SceneManager.MoveGameObjectToScene(marker,gameObject.scene);
                var obstacle=marker.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Capsule;obstacle.center=Vector3.up*.9f;obstacle.radius=.4f;obstacle.height=1.8f;obstacle.carving=true;
                if(!hint.TrueHint)foreach(var renderer in marker.GetComponentsInChildren<MeshRenderer>())
                    if(renderer.name=="SapSeal1"||renderer.name=="SapSeal2")renderer.enabled=false;
                LocalLabel(marker.transform,Vector3.up*2.1f,"Cruce "+(i/2+1)+" · "+(i%2==0?"izquierda":"derecha"));
            }
            grovePaths=System.Array.FindAll(FindObjectsByType<GroveHiddenPath>(FindObjectsSortMode.None),p=>p.gameObject.scene==gameObject.scene);
            dialogue.offsetMin=new Vector2(-310,-200);dialogue.offsetMax=new Vector2(310,200);
            ((RectTransform)dialogueText.transform.parent).offsetMin=new Vector2(24,142);
            dialogueText.fontSize=18;
        }

        bool InteractGrove()
        {
            if(Near(localDefinition.MuralPosition))
            {
                if(!Host.Panel.BeginContext("Raíces marcadas"))return false;
                groveHint=-1;groveFollowButton.gameObject.SetActive(false);
                dialogueText.text=localDefinition.DisplayName.ToUpperInvariant()+"\n\n"+localDefinition.MechanismClue;
                dialogue.gameObject.SetActive(true);return true;
            }
            for(int i=0;i<TotemPositions.Length;i++)if(Near(TotemPositions[i]))
            {
                if(Completed<1){World.SetNotice("Despeja el claro antes de seguir los susurros.");return false;}
                int current=Facts.Regional.mechanismProgress[1];
                if(i/2!=current){World.SetNotice(i/2<current?"Este cruce ya está revelado.":"Sigue primero las raíces del cruce anterior.");return false;}
                if(!Host.Panel.BeginContext("Escuchar susurro"))return false;
                groveHint=i;var hint=groveVoice.Play(i/2,i%2);
                dialogueText.text="SUSURRO · CRUCE "+(i/2+1)+"\n\n"+hint.Text+"\n\n"+hint.VisualAlternative;
                groveFollowButton.gameObject.SetActive(true);dialogue.gameObject.SetActive(true);return true;
            }
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[1]==3)
            {
                bool claimed=Host.Actor.Session.Claim(LocalSecretId,localDefinition.SecretExperience,localDefinition.SecretReward);
                World.SetNotice(claimed?"Secreto del sendero recuperado.":Host.Actor.Session.HasClaimed(LocalSecretId)?"Secreto ya recuperado.":"Libera espacio en la mochila; el secreto permanece aquí.");return claimed;
            }
            return Near(PortalPosition,3)&&ReturnFromLocalDungeon();
        }

        public bool FollowCurrentWhisper()
        {
            if(LocalDungeonIndex!=1||!DialogueOpen||groveHint<0||Time.timeScale<=0||!Host.Arena.PlayerVitals.Alive||
                Host.Arena.State==Edrath.Enemies.ArenaState.Fighting||!Near(TotemPositions[groveHint]))return false;
            bool followed=VeldrathDungeonRules.FollowWhisper(Facts.Regional,groveHint/2,groveHint%2);
            Host.Panel.Close();
            World.SetNotice(followed?"Las tres marcas revelan el sendero · "+Facts.Regional.mechanismProgress[1]+"/3":"El eco no coincide con las raíces. Puedes escuchar la otra pista.");
            UpdateLocalDungeonPresentation();return followed;
        }

        bool GroveDialogueInRange()=>groveHint>=0?Near(TotemPositions[groveHint]):Near(localDefinition.MuralPosition);
        void CloseGroveWhisper(){groveVoice?.Stop();groveHint=-1;if(groveFollowButton!=null)groveFollowButton.gameObject.SetActive(false);}
        string GroveInteractionLabel()
        {
            if(Near(localDefinition.MuralPosition))return "Examinar raíces marcadas";
            for(int i=0;i<TotemPositions.Length;i++)if(Near(TotemPositions[i]))return "Escuchar susurro · cruce "+(i/2+1);
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[1]==3)return Host.Actor.Session.HasClaimed(LocalSecretId)?"Secreto recuperado":"Abrir cofre del sendero";
            return Near(PortalPosition,3)?"Volver a Veldrath":null;
        }
        void UpdateGrovePresentation()
        {
            int progress=Facts.Regional.mechanismProgress[1];
            if(groveGates!=null)for(int i=0;i<groveGates.Length;i++)groveGates[i].SetActive(progress<=i);
            if(grovePaths!=null)foreach(var path in grovePaths)path.SetRevealed(progress>path.Crossing);
            Objective=Completed==3?"Viuda vencida · vuelve a Veldrath":Completed==0?"Despeja el claro de los susurros":progress==0?"Compara las dos voces y las marcas del primer cruce":Completed==1?"Cruza el sendero revelado y despeja el siguiente claro":progress<3?"Busca las tres marcas · cruces "+progress+"/3":"Enfrenta a la Viuda Musgosa · distingue sus ilusiones";
        }
    }
}
