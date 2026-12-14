using UnityEngine;

namespace Edrath.Core
{
    // One physical calibration of the approved G2 coordinates. Not narrative kilometres.
    public static class VeldrathRegionalLocations
    {
        public static bool ValidDungeon(int index)=>index>=0&&index<4;
        public static Vector2 ApothecaryXZ=>new Vector2(244.6f,26.6f);
        public static Vector2 ApothecaryIngredientXZ(int index)=>index>=0&&index<3?ExteriorXZ(index)+new Vector2(8,-10):throw new System.ArgumentOutOfRangeException(nameof(index));
        public static Vector2 DungeonUV(int index)=>index==0?new Vector2(.13f,.27f):index==1?new Vector2(.20f,.65f):index==2?new Vector2(.87f,.48f):index==3?new Vector2(.79f,.84f):throw new System.ArgumentOutOfRangeException(nameof(index));
        public static Vector2 ExteriorXZ(int index)
        {var uv=DungeonUV(index);return new Vector2((uv.x-.24f)*960,44+(uv.y-.36f)*1120);}
        public static string SiteId(int index)=>ValidDungeon(index)?"veldrath.dungeon."+(index+1):null;
        public static string EntranceRestId(int index)=>ValidDungeon(index)?"veldrath-regional-entrance-"+(index+1):null;
        public static int EntranceRestIndex(string id)
        {for(int i=0;i<4;i++)if(id==EntranceRestId(i))return i;return -1;}
        public static string DungeonName(int index)=>index==0?"Raíces del Primer Lamento":index==1?"La Arboleda de los Susurros":index==2?"Catacumbas del Polen Negro":index==3?"Santuario de las Raíces":null;
        public static int DungeonIndexForScene(string path)=>path==PhaseSevenScenes.Sanctuary?3:PhaseSevenScenes.LocalDungeonIndex(path);
    }
}
