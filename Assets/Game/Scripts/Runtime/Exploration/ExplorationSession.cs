using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Exploration
{
    // Cartographic knowledge, physical visits and access are distinct. Viewing the atlas writes no facts.
    public sealed class ExplorationSession
    {
        readonly AtlasCatalogue catalogue;ExplorationSaveState state=new ExplorationSaveState();public event Action Changed;
        public ExplorationSession(AtlasCatalogue value=null){catalogue=value??AtlasCatalogue.Load();}
        public bool Available(string region){int i=catalogue.Index(region);return i==0||i>0&&Has(state.regionalCores,catalogue.regions[i-1].coreId);}
        public bool Discovered(string id)=>Has(state.discoveredSites,id);
        public bool Visited(string id)=>Has(state.visitedRegions,id);
        public bool Explored(string region,int x,int y)=>Has(state.exploredCells,catalogue.Cell(region,x,y));
        public bool Completed(string id)=>Has(state.completedDungeons,id);
        public bool SiteAvailable(string id)
        {
            var site=catalogue.Site(id);if(site==null||!Available(site.regionId))return false;
            if(site.kind==AtlasSiteKind.Dungeon&&site.principal)foreach(var other in catalogue.Region(site.regionId).sites)if(other.kind==AtlasSiteKind.Dungeon&&!other.principal&&!Completed(other.id))return false;return true;
        }
        public int DiscoveredCount=>state.discoveredSites.Length;
        readonly HashSet<int> trail=new HashSet<int>();
        public IReadOnlyCollection<int> Trail=>trail;
        public IReadOnlyList<int> Pins=>state.pins;
        public static int CellKey(int zone,Vector3 p)
        {
            int Axis(float x)=>Mathf.Clamp(Mathf.RoundToInt(x/2)+1024,0,2047);
            return (zone<<29)|(Mathf.Clamp(Mathf.RoundToInt(p.y)+64,0,127)<<22)|(Axis(p.x)<<11)|Axis(p.z);
        }
        public static Vector3 CellPoint(int code)=>new Vector3(((code>>11&2047)-1024)*2,(code>>22&127)-64,((code&2047)-1024)*2);
        public static int Zone(int code)=>(int)((uint)code>>29);
        public void Survey(int zone,Vector3 p)
        {
            if(zone>=0&&zone<=4&&trail.Count<16384)trail.Add(CellKey(zone,p));
        }
        public int PinStyle(int key){
            int i=Array.IndexOf(state.pins,key);
            return i>=0&&i<(state.pinStyles?.Length??0)?Mathf.Clamp(state.pinStyles[i],0,3):0;
        }
        public bool TogglePin(int key)=>TogglePin(key,0);
        public bool TogglePin(int key,int style)
        {
            if(!trail.Contains(key))return false;
            var pins=new List<int>(state.pins);
            if(!pins.Remove(key)){if(pins.Count>=64)return false;pins.Add(key);}
            var styles=new int[pins.Count];
            for(int i=0;i<pins.Count;i++)styles[i]=pins[i]==key?Mathf.Clamp(style,0,3):PinStyle(pins[i]);
            state.pinStyles=styles;state.pins=pins.ToArray();return true;
        }
        public ExplorationSaveState Capture()
        {
            var copy=state.Copy();copy.tracks=new int[trail.Count];trail.CopyTo(copy.tracks);Array.Sort(copy.tracks);return copy;
        }
        public void Restore(ExplorationSaveState value){value=value??new ExplorationSaveState();value.Validate();state=value.Copy();trail.Clear();trail.UnionWith(state.tracks);Changed?.Invoke();}
        public bool Observe(string sceneId,Vector2 position)
            =>Observe(sceneId,position,false);
        // The scene adapter calls this only when the authored regional physical surface is present.
        // Cartographic-only sites keep their original unbound state until an actual entrance/settlement is connected.
        public bool ObserveRegionalExterior(Vector2 position)=>Observe(Edrath.Core.PhaseSevenScenes.ReferenceId,position,true);
        // Invoked only by an installed physical entrance adapter, never by selecting an atlas icon.
        public bool ObserveRegionalEntrance(int index,Vector2 position)
        {
            if(!Edrath.Core.VeldrathRegionalLocations.ValidDungeon(index)||!float.IsFinite(position.x)||!float.IsFinite(position.y)||
                Vector2.Distance(position,Edrath.Core.VeldrathRegionalLocations.ExteriorXZ(index))>12)return false;
            bool changed=Add(ref state.discoveredSites,Edrath.Core.VeldrathRegionalLocations.SiteId(index));if(changed)Changed?.Invoke();return changed;
        }
        bool Observe(string sceneId,Vector2 position,bool regional)
        {
            if(sceneId!=Edrath.Core.PhaseSevenScenes.ReferenceId||!float.IsFinite(position.x)||!float.IsFinite(position.y))return false;
            var uv=AtlasCatalogue.ReferenceToUV(position);
            bool InRegionalCoast()
            {
                var coast=catalogue.Region("veldrath").coast;bool inside=false;
                for(int a=0,b=coast.Length-1;a<coast.Length;b=a++)if((coast[a].y>uv.y)!=(coast[b].y>uv.y)&&uv.x<(coast[b].x-coast[a].x)*(uv.y-coast[a].y)/(coast[b].y-coast[a].y)+coast[a].x)inside=!inside;
                return inside;
            }
            if(!AtlasCatalogue.InReference(position)&&(!regional||!InRegionalCoast()))return false;
            bool changed=Add(ref state.visitedRegions,"veldrath");int x=Mathf.Clamp((int)(uv.x*8),0,7),y=Mathf.Clamp((int)(uv.y*8),0,7);changed|=Add(ref state.exploredCells,catalogue.Cell("veldrath",x,y));
            foreach(var r in catalogue.regions)foreach(var s in r.sites)if(s.sceneId==sceneId&&Vector2.Distance(s.worldXZ,position)<=s.discoveryRadius)changed|=Add(ref state.discoveredSites,s.id);
            if(changed)Changed?.Invoke();return changed;
        }
        // Only a physically installed region provider calls this; atlas selection never does.
        public bool ObserveConnectedRegion(string regionId,Vector2 uv,float proximity)
        {
            var region=catalogue.Region(regionId);if(region==null||!Available(regionId)||!float.IsFinite(uv.x)||!float.IsFinite(uv.y)||uv.x<0||uv.x>1||uv.y<0||uv.y>1||!float.IsFinite(proximity)||proximity<0||proximity>.08f)return false;
            bool changed=Add(ref state.visitedRegions,regionId);changed|=Add(ref state.exploredCells,catalogue.Cell(regionId,Mathf.Min(7,(int)(uv.x*8)),Mathf.Min(7,(int)(uv.y*8))));
            foreach(var site in region.sites)if(Vector2.Distance(site.uv,uv)<=proximity)changed|=Add(ref state.discoveredSites,site.id);
            if(changed)Changed?.Invoke();return changed;
        }
        // Future real dungeon/quest adapter only. Arena P0 kills and material.core never call this.
        public bool RecordDungeonCompletion(string siteId,bool coreReceived)
        {
            var s=catalogue.Site(siteId);if(s==null||s.kind!=AtlasSiteKind.Dungeon||!Available(s.regionId)||coreReceived&&!s.principal)return false;
            if(s.principal)foreach(var prerequisite in catalogue.Region(s.regionId).sites)if(prerequisite.kind==AtlasSiteKind.Dungeon&&!prerequisite.principal&&!Completed(prerequisite.id))return false;
            bool changed=Add(ref state.completedDungeons,siteId);if(coreReceived)changed|=Add(ref state.regionalCores,catalogue.Region(s.regionId).coreId);if(changed)Changed?.Invoke();return changed;
        }
        static bool Has(string[] list,string id)=>Array.IndexOf(list,id)>=0;
        static bool Add(ref string[] list,string id){if(Has(list,id))return false;var next=new string[list.Length+1];Array.Copy(list,next,list.Length);next[list.Length]=id;list=next;return true;}
    }
}
