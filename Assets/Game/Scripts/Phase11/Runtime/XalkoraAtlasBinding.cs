using System;
using Edrath.Exploration;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraFrontier:IRegionalAtlasLocation
    {
        public bool TryGetAtlasLocation(out RegionalAtlasLocation location)
        {
            location=default;if(!Ready||!Inside||vitals==null||!vitals.Alive)return false;
            // The illustrated atlas and archipelago have different projections.
            // Show the current island's named anchor, never claim a metric GPS fix.
            string site=state.dungeon>=0?"xalkora.dungeon."+(state.dungeon+1):state.dock>0?"xalkora.dungeon."+state.dock:"xalkora.proposal.settlement.1";
            var anchor=AtlasCatalogue.Load().Site(site);if(anchor==null)return false;
            location=new RegionalAtlasLocation{RegionId="xalkora",UV=anchor.uv,Interior=state.dungeon>=0,
                Label=state.dungeon>=0?"Interior · "+XalkoraRules.Dungeons[state.dungeon]+" · acceso exterior":boat!=null&&boat.Sailing?"Xal’Kora · navegando hacia "+DockName(boat.Destination):"Xal’Kora · "+DockName(state.dock)+" · referencia de isla"};
            return true;
        }
        public bool AtlasSiteConnected(string id)=>Ready&&Inside&&region!=null&&id!=null&&id.StartsWith("xalkora.dungeon.",StringComparison.Ordinal)&&AtlasCatalogue.Load().Site(id)!=null;
        public void ApplyAtlasProgress(ExplorationSession knowledge)
        {
            if(knowledge==null)return;north?.ApplyAtlasProgress(knowledge);
            for(int d=0;d<4;d++)if((state.bossMask&(1<<d))!=0)knowledge.RecordDungeonCompletion("xalkora.dungeon."+(d+1),d==3&&state.coreClaimed);
        }
        public void ObserveAtlas(ExplorationSession knowledge)
        {
            if(knowledge==null||!TryGetAtlasLocation(out var location))return;
            ApplyAtlasProgress(knowledge);knowledge.ObserveConnectedRegion(location.RegionId,location.UV,.035f);
        }
    }
}
