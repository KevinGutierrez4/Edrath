namespace Edrath.Core
{
    public static class PhaseSevenScenes
    {
        public const string Reference="Assets/Scenes/VeldrathReference.unity";
        public const string ReferenceId="veldrath-reference-v001";
        public const string Sanctuary="Assets/Scenes/VeldrathSanctuary.unity";
        public const string SanctuaryId="veldrath-sanctuary-f7-v001";
        public const string FirstLament="Assets/Scenes/VeldrathFirstLament.unity";
        public const string WhisperGrove="Assets/Scenes/VeldrathWhisperGrove.unity";
        public const string BlackPollen="Assets/Scenes/VeldrathBlackPollen.unity";
        public static string LocalDungeonPath(int index)=>index==0?FirstLament:index==1?WhisperGrove:index==2?BlackPollen:null;
        public static string LocalDungeonId(int index)=>index>=0&&index<3?"veldrath-local-dungeon-"+(index+1)+"-f9-v001":null;
        public static int LocalDungeonIndex(string value)
        {
            for(int i=0;i<3;i++)if(value==LocalDungeonPath(i)||value==LocalDungeonId(i))return i;
            return -1;
        }
        public static string LocalRestId(int index,bool threshold=false)=>index>=0&&index<3?"veldrath-dungeon-"+(index+1)+(threshold?"-threshold":"-entry"):null;
        public static bool IsCampaignPath(string path)=>CampaignRegions.Region(path)>0||path==Reference||path==Sanctuary||path!=null&&LocalDungeonPath(LocalDungeonIndex(path))==path;
        public static string CampaignPath(string id)
        {
            if(id==ReferenceId)return Reference;if(id==SanctuaryId)return Sanctuary;
            int index=LocalDungeonIndex(id);return index>=0&&id==LocalDungeonId(index)?LocalDungeonPath(index):null;
        }
    }
}
