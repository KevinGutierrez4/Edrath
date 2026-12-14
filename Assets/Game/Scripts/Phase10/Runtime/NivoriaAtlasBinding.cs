using System;
using Edrath.Exploration;
using Edrath.Veldrath;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier:IRegionalAtlasLocation
    {
        bool RoadWarmth
        {
            get{if(!Inside||InGallery||state.dungeon>0)return false;foreach(var p in NivoriaAtlasLayout.RoadsideWarmth)if(Near(Origin+p,6))return true;return false;}
        }
        public bool TryGetAtlasLocation(out RegionalAtlasLocation location)
        {
            location=default;if(!Ready||!Inside||vitals==null||!vitals.Alive||World==null||!World.Ready)return false;
            bool interior=InGallery||state.dungeon>0;int dungeon=InGallery?0:state.dungeon;
            var local=interior?RouteMarker(dungeon)-Origin:transform.position-Origin;
            location=new RegionalAtlasLocation{RegionId="nivoria",UV=NivoriaAtlasLayout.ToUV(local),Interior=interior,Label=interior?(InPermafrostAscent?"Ascenso de Permafrost":"Interior · "+AtlasCatalogue.Load().Region("nivoria").sites[dungeon].name)+" · acceso exterior":"Nivoria · posición física"};return true;
        }
        public bool AtlasSiteConnected(string id)=>Ready&&Inside&&landscape!=null&&id!=null&&id.StartsWith("nivoria.",StringComparison.Ordinal)&&AtlasCatalogue.Load().Site(id)!=null;
        public void ObserveAtlas(ExplorationSession knowledge)
        {
            if(knowledge==null||!TryGetAtlasLocation(out var location))return;
            ApplyAtlasProgress(knowledge);
            knowledge.ObserveConnectedRegion(location.RegionId,location.UV,.035f);
        }
        public void ApplyAtlasProgress(ExplorationSession knowledge)
        {
            if(knowledge==null)return;VeldrathAtlasProgress.Apply(World?.Canonical?.Facts,knowledge);
            if(state.captainDefeated)knowledge.RecordDungeonCompletion("nivoria.dungeon.1",false);
            for(int id=1;id<=2;id++)if((state.regionalBossMask&(1<<(id-1)))!=0)knowledge.RecordDungeonCompletion("nivoria.dungeon."+(id+1),false);
            if((state.regionalBossMask&4)!=0)knowledge.RecordDungeonCompletion("nivoria.dungeon.4",state.frostCoreClaimed);
        }
    }
}
