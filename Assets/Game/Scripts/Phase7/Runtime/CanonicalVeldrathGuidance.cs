using Edrath.Inventory;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        public bool TryGetObjectiveAnchor(VeldrathQuestObjective objective,out Vector3 point)
        {
            point=Vector3.zero;int local=LocalDungeonIndex>=0?LocalDungeonIndex:InSanctuary?3:-1;if(local<0)return false;
            foreach(var id in objective.events)
            {
                string prefix="d"+local+".";if(!id.StartsWith(prefix,System.StringComparison.Ordinal))continue;
                string action=id.Substring(prefix.Length);int encounter=-1;
                if(action.StartsWith("cleared",System.StringComparison.Ordinal)&&int.TryParse(action.Substring(7),out int count))encounter=count-1;
                else if(action=="boss")encounter=World.EncounterTriggers.Length-1;
                if(encounter>=0&&encounter<World.EncounterTriggers.Length){point=World.EncounterTriggers[encounter];return true;}
                if(action=="mechanism")
                {
                    // Point to the clue, never disclose the puzzle's correct answer.
                    if(localDefinition!=null){point=localDefinition.MuralPosition;return true;}
                    if(InSanctuary&&TotemPositions!=null)for(int i=0;i<TotemPositions.Length;i++)if((Facts.totemMask&(1<<i))==0){point=TotemPositions[i];return true;}
                }
                if(action=="secret"&&localDefinition!=null&&Facts.Regional.mechanismProgress[local]==3){point=localDefinition.SecretPosition;return true;}
            }
            return false;
        }
        public bool TryGetInteractionAnchor(out Vector3 point)
        {
            point=Vector3.zero;if(InteractionLabel()==null)return false;
            if(LocalDungeonIndex>=0&&localDefinition!=null)
            {
                if(Near(localDefinition.MuralPosition))point=localDefinition.MuralPosition;
                else
                {
                    bool found=false;foreach(var totem in TotemPositions)if(Near(totem)){point=totem;found=true;break;}
                    if(!found)point=Near(PortalPosition,3)?PortalPosition:localDefinition.SecretPosition;
                }
            }
            else if(apothecary!=null&&Near(ApothecaryPosition))point=ApothecaryPosition;
            else if(NearbyRegionalEntrance()>=0)point=RegionalEntrancePosition(NearbyRegionalEntrance());
            else if(!InSanctuary&&Near(ExplorerPosition))point=ExplorerPosition;
            else if(InSanctuary&&Near(SanctuaryMemoryPosition))point=SanctuaryMemoryPosition;
            else
            {
                bool found=false;if(InSanctuary&&TotemPositions!=null)foreach(var totem in TotemPositions)if(Near(totem)){point=totem;found=true;break;}
                if(!found)point=Near(PortalPosition,3)?PortalPosition:At(0,63);
            }
            point+=Vector3.up*1.8f;return true;
        }
    }
}
