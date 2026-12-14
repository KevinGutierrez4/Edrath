using Edrath.Persistence;

namespace Edrath.Core
{
    // Physical destinations are derived from the existing v3 save facts. Old saves
    // require no rewrite, and stable quest/checkpoint ids keep their meaning.
    public static class CampaignRegions
    {
        static readonly string[] Names={"Nivoria", "Xalkora", "Ignaroth"};
        static readonly string[][] Dungeons={
            new[]{"NivoriaGallery","NivoriaObservatory","NivoriaPermafrost","NivoriaCrypt"},
            new[]{"XalkoraDungeon1","XalkoraDungeon2","XalkoraDungeon3","XalkoraDungeon4"},
            new[]{"IgnarothDungeon1","IgnarothDungeon2","IgnarothDungeon3","IgnarothDungeon4"}};
        public static string Path(int region,int dungeon=-1)
        {
            if(region<2||region>4||dungeon< -1||dungeon>3)return null;
            return "Assets/Scenes/"+(dungeon<0?Names[region-2]+"Frontier":Dungeons[region-2][dungeon])+".unity";
        }
        public static int Region(string path)
        {
            for(int r=2;r<=4;r++)for(int d=-1;d<4;d++)if(path==Path(r,d))return r;
            return 0;
        }
        public static int Dungeon(string path)
        {
            int r=Region(path);if(r==0)return -1;
            for(int d=0;d<4;d++)if(path==Path(r,d))return d;
            return -1;
        }
        public static string Resolve(SaveData save)
        {
            if(save==null)return null;
            if(save.sceneId!=PhaseSevenScenes.ReferenceId)return PhaseSevenScenes.CampaignPath(save.sceneId);
            if(save.ignaroth?.inside==true)return Path(4,save.ignaroth.Dungeon);
            if(save.inventory?.xalkora?.inside==true)return Path(3,save.inventory.xalkora.dungeon);
            if(save.nivoria?.inside==true)return Path(2,save.nivoria.galleryInside?0:save.nivoria.dungeon>0?save.nivoria.dungeon:-1);
            return PhaseSevenScenes.Reference;
        }
        public static bool Includes(string path,int region,int dungeon)
            =>Region(path)==0||Region(path)==region&&Dungeon(path)==dungeon;
    }
}
