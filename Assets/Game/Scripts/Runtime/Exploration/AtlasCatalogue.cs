using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Exploration
{
    public enum AtlasSiteKind{Dungeon,City,Rest,Resource,Landmark}
    [Serializable] public sealed class AtlasSite
    {
        public string id,name,regionId,sceneId; public AtlasSiteKind kind;public bool principal;
        public Vector2 uv,worldXZ;public float discoveryRadius=3;
    }
    [Serializable] public sealed class AtlasRegion
    {
        public string id,name,biome,boss,coreId,coreName;public int minimumLevel,maximumLevel;
        public Vector2 worldCentre;public Vector2[] coast;public AtlasSite[] sites;
    }
    [Serializable] public sealed class AtlasCatalogue
    {
        public int version;public string approval;public AtlasRegion[] regions;
        static AtlasCatalogue cached;
        public static AtlasCatalogue Load()
        {
            if(cached==null){var file=Resources.Load<TextAsset>("WorldAtlasG2");if(file==null)throw new InvalidOperationException("WorldAtlasG2 is missing");var candidate=JsonUtility.FromJson<AtlasCatalogue>(file.text);candidate.Validate();cached=candidate;}
            return cached;
        }
        public AtlasRegion Region(string id){foreach(var r in regions)if(r.id==id)return r;return null;}
        public AtlasSite Site(string id){foreach(var r in regions)foreach(var s in r.sites)if(s.id==id)return s;return null;}
        public int Index(string id){for(int i=0;i<regions.Length;i++)if(regions[i].id==id)return i;return -1;}
        public string Cell(string region,int x,int y)=>region+"/cell/"+x+"/"+y;
        public bool IsCell(string id){foreach(var r in regions)for(int y=0;y<8;y++)for(int x=0;x<8;x++)if(Cell(r.id,x,y)==id)return true;return false;}
        public void Validate()
        {
            if(version!=1||regions==null||regions.Length!=4||string.IsNullOrWhiteSpace(approval))throw new ArgumentException("Atlas requires approved G2 and four regions");
            string[] ids={"veldrath","nivoria","xalkora","ignaroth"};var seen=new HashSet<string>();
            for(int i=0;i<4;i++){
                var r=regions[i];if(r==null||r.id!=ids[i]||r.minimumLevel!=1+i*10||r.maximumLevel!=10+i*10||r.coast==null||r.coast.Length<12||r.sites==null||string.IsNullOrWhiteSpace(r.coreId))throw new ArgumentException("Invalid regional atlas");
                int dungeons=0,principal=0,cities=0;
                foreach(var s in r.sites){if(s==null||string.IsNullOrWhiteSpace(s.id)||!seen.Add(s.id)||s.regionId!=r.id||string.IsNullOrWhiteSpace(s.name)||!Finite(s.uv)||s.uv.x<0||s.uv.x>1||s.uv.y<0||s.uv.y>1||s.discoveryRadius<0)throw new ArgumentException("Invalid or duplicate atlas site");if(s.kind==AtlasSiteKind.Dungeon){dungeons++;if(s.principal)principal++;}if(s.kind==AtlasSiteKind.City)cities++;}
                if(dungeons!=4||principal!=1||cities!=2)throw new ArgumentException("Atlas must preserve 16 dungeons and separate settlements");
            }
        }
        static bool Finite(Vector2 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y);
        // Local F7 metres are calibrated only to this small inset; no continent km are invented.
        public static Vector2 ReferenceToUV(Vector2 p)=>new Vector2(.24f,.36f)+new Vector2(p.x/96f,(p.y-44f)/112f)*.10f;
        public static bool InReference(Vector2 p)=>p.x>=-48&&p.x<=48&&p.y>=-12&&p.y<=100;
    }
}
