using System;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        WorldMarkerView objectiveGuide;
        UnityEngine.UI.Text bearing;
        static readonly string[] Rose={"N","NE","E","SE","S","SO","O","NO"};
        public WorldMarkerView ObjectiveGuide=>objectiveGuide;
        public bool TryGetPromptAnchor(out Vector3 point)
        {
            var node=Ready?NearestNode():null;point=node!=null?positions[node.id]+Vector3.up*1.9f:Vector3.zero;return node!=null;
        }
        public bool TryGetTrackedDestination(out Vector3 point,out string label)
        {
            point=Vector3.zero;label=null;if(!Ready||Canonical.RegionalContext)return false;
            var quest=EffectiveTrackedQuest();if(quest==null)return false;
            var status=Session.VeldrathQuestStatus(quest);VeldrathQuestObjective pending=null;
            foreach(var objective in quest.objectives)if(!objective.optional&&!Session.VeldrathObjectiveComplete(objective)){pending=objective;break;}
            if(pending==null)return false; // Do not reveal optional secrets or invent a reward location.
            bool Matches(VeldrathQuestNode node)
            {
                if(status==CampaignQuestStatus.Available)return Array.IndexOf(node.accepts,quest.id)>=0;
                if(Array.IndexOf(pending.events,node.eventId)>=0)return true;
                foreach(var choice in node.choices){if(Array.IndexOf(pending.events,choice.eventId)>=0)return true;foreach(var fact in choice.facts)if(Array.IndexOf(pending.events,fact)>=0)return true;}
                return false;
            }
            // Prep objectives point to the actual existing encounter/resource, including altitude.
            int[] prepZones={1,2,4,6},prepResources={1,2,4,6};
            if(SceneCode=="outside"&&Canonical.ExteriorContent!=null)
            {
                foreach(string fact in pending.events)
                {
                    if(fact=="prep"+quest.chain+".clear"){point=Canonical.ExteriorContent.Zones[prepZones[quest.chain]].Centre+Vector3.up*2;label=pending.text;return true;}
                    if(fact=="prep"+quest.chain+".resource"){point=Canonical.ExteriorContent.Resources[prepResources[quest.chain]].Position+Vector3.up*1.5f;label=pending.text;return true;}
                }
            }
            VeldrathQuestNode destination=null;float nearest=float.MaxValue;bool otherScene=false;
            foreach(var node in Catalogue.nodes)
            {
                if(node.chain!=quest.chain||!Matches(node))continue;
                if(node.hiddenUntilPrerequisite&&!RequirementsMet(node.requires))continue;
                if(node.scene!=SceneCode){otherScene=true;continue;}
                if(!NodeAvailable(node))continue;
                float distance=(positions[node.id]-Canonical.Host.Actor.transform.position).sqrMagnitude;
                if(distance<nearest){nearest=distance;destination=node;}
            }
            if(destination!=null){point=positions[destination.id]+Vector3.up*2.5f;label=status==CampaignQuestStatus.Available?destination.label:pending.text;return true;}
            if(SceneCode=="outside")
            {point=Canonical.RegionalEntrancePosition(quest.chain)+Vector3.up*2;label="Acceso · "+VeldrathRegionalLocations.DungeonName(quest.chain);return true;}
            int local=Canonical.LocalDungeonIndex>=0?Canonical.LocalDungeonIndex:3;
            if(otherScene||local!=quest.chain){point=Canonical.PortalPosition+Vector3.up*2;label="Regresa al exterior · "+pending.text;return true;}
            if(Canonical.TryGetObjectiveAnchor(pending,out point)){point+=Vector3.up*2;label=pending.text;return true;}
            return false;
        }
        void RefreshObjectiveGuide()
        {
            if(objectiveGuide==null)objectiveGuide=WorldMarkerView.Create(questCanvas,"Misión seguida",true,true);
            bool target=TryGetTrackedDestination(out var point,out var label);
            var actor=Canonical.Host.Arena.Player;
            bool reached=TryGetPromptAnchor(out var anchor)&&Vector3.Distance(point,anchor)<3&&Vector3.Distance(actor.transform.position,anchor)<4;
            var arena=Canonical.Host.Arena;
            var eye=arena.Binding.CameraRig.Output;
            int mode=EdrathOptionsSettings.Guidance;
            bool active=mode!=0&&!QuestContextOpen&&!Canonical.Host.Panel.IsOpen&&!actor.InputSuspended&&arena.PlayerVitals.Alive&&Time.timeScale>0;
            if(bearing==null)
            {
                var rect=EdrathUiTheme.Rect(questCanvas.transform,"Rosa",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(-180,-49),new Vector2(180,-9));
                bearing=rect.gameObject.AddComponent<UnityEngine.UI.Text>();
                bearing.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");bearing.fontSize=16;
                bearing.alignment=TextAnchor.MiddleCenter;bearing.raycastTarget=false;bearing.color=new Color32(241,225,187,255);
                rect.gameObject.AddComponent<UnityEngine.UI.Outline>().effectColor=Color.black;
            }
            bool boss=false;
            foreach(var enemy in arena.Actors)if(enemy!=null&&enemy.Vitals.Alive&&enemy.Category==Edrath.Enemies.EnemyCategory.Boss){boss=true;break;}
            bearing.enabled=active&&!boss&&eye!=null;
            if(bearing.enabled)
            {
                int dir=Mathf.RoundToInt(eye.transform.eulerAngles.y/45f)%8;
                string text=Rose[(dir+7)%8]+"     ·     <b>"+Rose[dir]+"</b>     ·     "+Rose[(dir+1)%8];
                if(target&&!reached)
                {
                    var delta=point-actor.transform.position;
                    float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(eye.transform.forward,Vector3.up),Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up);
                    text+="    |    "+(Mathf.Abs(angle)<12?"Frente":Mathf.Abs(angle)>150?"Detrás":angle>0?"Derecha":"Izquierda");
                    if(mode==2)text+=delta.y>5?" · Arriba":delta.y< -2?" · Abajo":"";
                }
                bearing.text=text;
            }
            objectiveGuide.Present(eye,point,actor.transform,label,"",active&&target&&!reached);
        }
    }
}
