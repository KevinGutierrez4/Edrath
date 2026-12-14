using System;
using System.Collections.Generic;
namespace Edrath.Exploration
{
    [Serializable] public sealed class ExplorationSaveState
    {
        public const int CurrentVersion=1;public int version=CurrentVersion;
        public string[] visitedRegions=Array.Empty<string>(),discoveredSites=Array.Empty<string>(),exploredCells=Array.Empty<string>(),completedDungeons=Array.Empty<string>(),regionalCores=Array.Empty<string>();
        // Optional additive fields for historical saves. Quantized physical XZ and elevation.
        public int[] pinStyles=Array.Empty<int>();
        public int[] tracks=Array.Empty<int>(),pins=Array.Empty<int>();
        public void Validate()
        {
            if((tracks?.Length??0)>16384||(pins?.Length??0)>64)throw new ArgumentException("Local atlas capacity");
            if(version!=CurrentVersion)throw new ArgumentException("Unsupported exploration version");var c=AtlasCatalogue.Load();
            Check(visitedRegions,4,id=>c.Region(id)!=null);Check(discoveredSites,128,id=>c.Site(id)!=null);Check(exploredCells,256,c.IsCell);
            Check(completedDungeons,16,id=>c.Site(id)?.kind==AtlasSiteKind.Dungeon);Check(regionalCores,4,id=>Array.Exists(c.regions,r=>r.coreId==id));
            for(int i=0;i<4;i++){
                var r=c.regions[i];AtlasSite principal=null;foreach(var s in r.sites)if(s.principal)principal=s;
                if(Array.IndexOf(regionalCores,r.coreId)>=0&&Array.IndexOf(completedDungeons,principal.id)<0)throw new ArgumentException("Core without its principal dungeon");
                if(Array.IndexOf(completedDungeons,principal.id)>=0)foreach(var s in r.sites)if(s.kind==AtlasSiteKind.Dungeon&&!s.principal&&Array.IndexOf(completedDungeons,s.id)<0)throw new ArgumentException("Principal dungeon without its three prerequisites");
                if(i>0&&Array.Exists(r.sites,s=>Array.IndexOf(completedDungeons,s.id)>=0)&&Array.IndexOf(regionalCores,c.regions[i-1].coreId)<0)throw new ArgumentException("Dungeon completed in a locked region");
            }
        }
        static void Check(string[] entries,int maximum,Func<string,bool> accepts)
        {if(entries==null||entries.Length>maximum)throw new ArgumentException("Exploration list bounds");var seen=new HashSet<string>();foreach(var id in entries)if(string.IsNullOrWhiteSpace(id)||!seen.Add(id)||!accepts(id))throw new ArgumentException("Unknown/duplicate exploration fact: "+id);}
        public ExplorationSaveState Copy()=>new ExplorationSaveState{pinStyles=(int[])(pinStyles??Array.Empty<int>()).Clone(),tracks=(int[])(tracks??Array.Empty<int>()).Clone(),pins=(int[])(pins??Array.Empty<int>()).Clone(),version=version,visitedRegions=(string[])visitedRegions.Clone(),discoveredSites=(string[])discoveredSites.Clone(),exploredCells=(string[])exploredCells.Clone(),completedDungeons=(string[])completedDungeons.Clone(),regionalCores=(string[])regionalCores.Clone()};
    }
}
