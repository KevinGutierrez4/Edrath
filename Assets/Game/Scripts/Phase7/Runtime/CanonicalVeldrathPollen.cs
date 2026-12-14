using Edrath.Exploration;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        TextMesh[] pollenLabels;
        void InitializePollenMechanism()
        {
            localGate=CanonicalSanctuaryGeometry.RootBarrier("PollenVentilationGate",localDefinition.GatePosition,localDefinition.GateWidth,null);
            SceneManager.MoveGameObjectToScene(localGate,gameObject.scene);
            var gateObstacle=localGate.AddComponent<NavMeshObstacle>();gateObstacle.shape=NavMeshObstacleShape.Box;
            gateObstacle.center=Vector3.up*1.1f;gateObstacle.size=new Vector3(localDefinition.GateWidth,2.2f,.8f);gateObstacle.carving=true;
            pollenLabels=new TextMesh[3];
            for(int i=0;i<3;i++)
            {
                var valve=CanonicalSanctuaryGeometry.Totem("AirflowValve"+i,TotemPositions[i],null);SceneManager.MoveGameObjectToScene(valve,gameObject.scene);
                var obstacle=valve.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Capsule;obstacle.center=Vector3.up*.9f;obstacle.height=1.8f;obstacle.radius=.4f;obstacle.carving=true;
                pollenLabels[i]=LocalLabel(valve.transform,Vector3.up*2.1f,"");
                var room=new GameObject("PollenRoomExposure"+(i+1));SceneManager.MoveGameObjectToScene(room,gameObject.scene);
                room.AddComponent<PollenExposureVolume>().Bind(this,localDefinition.Pollen,BlackPollenLayout.Rooms[i],i+1);
            }
            var guide=new GameObject("PollenDuctGuide");SceneManager.MoveGameObjectToScene(guide,gameObject.scene);guide.transform.position=localDefinition.MuralPosition;
            LocalLabel(guide.transform,Vector3.up*1.6f,"I y III: extraer\nII: entrada de aire\nE · Examinar conductos");
        }
        bool InteractPollen()
        {
            if(Near(localDefinition.MuralPosition))
            {
                if(!Host.Panel.BeginContext("Conductos del vivero"))return false;
                dialogueText.text=localDefinition.DisplayName.ToUpperInvariant()+"\n\n"+localDefinition.MechanismClue;dialogue.gameObject.SetActive(true);return true;
            }
            for(int i=0;i<3;i++)if(Near(TotemPositions[i]))
            {
                if(Completed<(i==0?1:2)){World.SetNotice("Despeja la cámara antes de calibrar este conducto.");return false;}
                bool extraction=(Facts.Regional.airflowMask&(1<<i))==0;
                bool changed=VeldrathDungeonRules.RedirectAir(Facts.Regional,i,extraction);
                World.SetNotice(Facts.Regional.mechanismProgress[2]==3?"Las tres cámaras están ventiladas; el paso a la cripta se abre.":"Conducto "+(i+1)+": "+(extraction?"extracción":"entrada")+" · calibrados "+Facts.Regional.mechanismProgress[2]+"/3");
                UpdateLocalDungeonPresentation();return changed;
            }
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[2]==3)
            {
                bool claimed=Host.Actor.Session.Claim(LocalSecretId,localDefinition.SecretExperience,localDefinition.SecretReward);
                World.SetNotice(claimed?"Secreto de las catacumbas recuperado.":Host.Actor.Session.HasClaimed(LocalSecretId)?"Secreto ya recuperado.":"Libera espacio en la mochila; el cofre conserva su contenido.");return claimed;
            }
            return Near(PortalPosition,3)&&ReturnFromLocalDungeon();
        }
        string PollenInteractionLabel()
        {
            if(Near(localDefinition.MuralPosition))return "Examinar conductos · corrientes de aire";
            for(int i=0;i<3;i++)if(Near(TotemPositions[i]))return Facts.Regional.mechanismProgress[2]==3?"Aire estabilizado":"Redirigir conducto "+(i+1)+" · alternar extracción/entrada";
            if(Near(localDefinition.SecretPosition)&&Facts.Regional.mechanismProgress[2]==3)return Host.Actor.Session.HasClaimed(LocalSecretId)?"Secreto recuperado":"Abrir cofre de las catacumbas";
            return Near(PortalPosition,3)?"Volver a Veldrath":null;
        }
        void UpdatePollenPresentation()
        {
            if(pollenLabels!=null)for(int i=0;i<3;i++)
            {
                bool touched=(Facts.Regional.airflowTouchedMask&(1<<i))!=0;
                string label="Conducto "+(i+1)+"\n"+(!touched?"sin calibrar":(Facts.Regional.airflowMask&(1<<i))!=0?"extracción":"entrada");
                if(pollenLabels[i].text!=label)pollenLabels[i].text=label;
            }
            Objective=Completed==3?"Sepulturero vencido · vuelve a Veldrath":Completed==0?"Despeja la primera cripta · evita el polen":Completed==1?"Calibra el primer conducto y despeja la cámara central":Facts.Regional.mechanismProgress[2]<3?"Redirige los tres conductos · "+Facts.Regional.mechanismProgress[2]+"/3":"Enfrenta al Sepulturero · abandona los sectores anunciados";
        }
    }
}
