using System;
using System.IO;
namespace Edrath.Exploration
{
    [Serializable]public sealed class XalkoraState
    {
        public int version=1;
        public int dock;
        public bool visited,inside,coreClaimed;
        public int dungeon=-1,checkpoint,solvedMask,bossMask,baitMask,acidMask,dreamMask,templeMask;
        public float spores;
        // Additive scalar facts: older saves default to zero; Copy remains detached.
        public int encounterMask,physicalClues,dreamClues,acidOutlets,secretMask;
        public bool villageQuestAccepted,villageQuestCompleted;
        public XalkoraState Copy()=>(XalkoraState)MemberwiseClone();
        public void Validate(bool frostCoreEarned)
        {
            if(dock<0||dock>4||!visited&&dock!=0||version!=1||dungeon< -1||dungeon>3||checkpoint<0||checkpoint>4||dungeon>=0&&checkpoint!=dungeon+1||!float.IsFinite(spores)||spores<0||spores>100||inside&&!visited||visited&&!frostCoreEarned||!inside&&dungeon!=-1)throw new InvalidDataException("Invalid or unearned Xal'Kora arrival");
            if(encounterMask<0||encounterMask>4095||physicalClues<0||physicalClues>7||dreamClues<0||dreamClues>7||acidOutlets<0||acidOutlets>63||secretMask<0||secretMask>15)throw new InvalidDataException("Invalid jungle encounter or clue facts");
            for(int i=0;i<3;i++)if(((acidOutlets>>(i*2))&3)>2)throw new InvalidDataException("Invalid acid outlet");
            if(villageQuestCompleted&&(!villageQuestAccepted||dreamMask!=7))throw new InvalidDataException("Village investigation requires three contrasted clues");
            if(!visited&&(encounterMask!=0||physicalClues!=0||dreamClues!=0||acidOutlets!=0||secretMask!=0||villageQuestAccepted||villageQuestCompleted))throw new InvalidDataException("Unvisited jungle cannot contain investigation progress");
            foreach(int mask in new[]{baitMask,acidMask,dreamMask,templeMask})if(mask<0||mask>7)throw new InvalidDataException("Invalid jungle mechanism state");
            if(solvedMask<0||solvedMask>15||bossMask<0||bossMask>15||(bossMask&~solvedMask)!=0)throw new InvalidDataException("Guardian defeat requires its actual mechanism");
            if(!visited&&(checkpoint!=0||solvedMask!=0||bossMask!=0||baitMask!=0||acidMask!=0||dreamMask!=0||templeMask!=0||coreClaimed))throw new InvalidDataException("Unvisited jungle cannot contain progress");
            int[] mechanisms={baitMask,acidMask,dreamMask,templeMask};for(int i=0;i<4;i++)if((solvedMask&(1<<i))!=0&&mechanisms[i]!=7)throw new InvalidDataException("Solved mechanism facts missing");
            if((solvedMask&8)!=0&&(bossMask&7)!=7||coreClaimed&&bossMask!=15||dungeon==3&&(bossMask&7)!=7)throw new InvalidDataException("Temple and Germination core require the three local guardians");
        }
    }
    public static class XalkoraProgression
    {
        public static int EncounterBit(int dungeon,int group){Check(dungeon,group);return 1<<(dungeon*3+group);}
        public static bool EncounterCleared(XalkoraState s,int dungeon,int group)=>(s.encounterMask&EncounterBit(dungeon,group))!=0;
        public static bool AllEncountersCleared(XalkoraState s,int dungeon){Check(dungeon,0);int mask=7<<(dungeon*3);return (s.encounterMask&mask)==mask;}
        public static int EncounterExperience(int dungeon){Check(dungeon,0);return 650+50*dungeon;}
        public static int MechanismExperience(int dungeon){Check(dungeon,0);return 400+50*dungeon;}
        public static int GuardianExperience(int dungeon){Check(dungeon,0);return new[]{1800,2000,2200,3000}[dungeon];}
        public const int CoreExperience=1100;
        public static string RewardId(string category,int dungeon,int group=-1){Check(dungeon,group<0?0:group);return "campaign:f11:"+category+":"+dungeon+(group<0?"":":"+group);}
        public static int Outlet(XalkoraState s,int index){Check(1,index);return (s.acidOutlets>>(index*2))&3;}
        public static int RotateOutlet(XalkoraState s,int index){int next=(Outlet(s,index)+1)%3;s.acidOutlets=(s.acidOutlets&~(3<<(index*2)))|(next<<(index*2));return next;}
        public static bool CluesRead(XalkoraState s,int index){Check(2,index);int bit=1<<index;return (s.physicalClues&bit)!=0&&(s.dreamClues&bit)!=0;}
        static void Check(int dungeon,int group){if(dungeon<0||dungeon>3||group<0||group>2)throw new ArgumentOutOfRangeException();}
    }
    public static class XalkoraRules
    {
        public static readonly string[] Dungeons={"Sendero de las Mandíbulas","Colmenar de Cristal Verde","Jardines del Sueño Podrido","Templo de la Carne Verde"};
        public static readonly string[] Guardians={"Devorarramas","Matriarca Prismática","Oráculo Esporal","Madre de las Esporas"};
        public static readonly string[] Families={"Cazador de Lianas","Insecto de Ácido","Sacerdote de Esporas","Mímico Vegetal","Quimera de la Jungla","Heraldo Micótico"};
        public static bool CanEnter(XalkoraState s,int dungeon)=>s!=null&&s.visited&&dungeon>=0&&dungeon<4&&(dungeon<3||(s.bossMask&7)==7);
        public static int MechanismMask(XalkoraState s,int dungeon)=>dungeon==0?s.baitMask:dungeon==1?s.acidMask:dungeon==2?s.dreamMask:dungeon==3?s.templeMask:throw new ArgumentOutOfRangeException(nameof(dungeon));
        // Each mechanism has distinct evidence, supplied by its world interaction, never a global "solve" button.
        public static bool OfferBait(XalkoraState s,int plant,bool hasBait,bool jawsOpen){if(plant<0||plant>2||!hasBait||!jawsOpen||(s.baitMask&(1<<plant))!=0)return false;s.baitMask|=1<<plant;Mark(s,0,s.baitMask);return true;}
        public static bool RedirectAcid(XalkoraState s,int deposit,int selectedOutlet){if(deposit<0||deposit>2||selectedOutlet!=(deposit+1)%3)return false;s.acidMask|=1<<deposit;Mark(s,1,s.acidMask);return true;}
        public static bool CompareDream(XalkoraState s,int marker,int perceived,int physical){if(marker<0||marker>2||perceived!=physical)return false;s.dreamMask|=1<<marker;Mark(s,2,s.dreamMask);return true;}
        public static bool BindTemple(XalkoraState s,int seal,bool passageClear){if((s.bossMask&7)!=7||seal<0||seal>2||!passageClear)return false;s.templeMask|=1<<seal;Mark(s,3,s.templeMask);return true;}
        static void Mark(XalkoraState s,int dungeon,int mask){if(mask==7)s.solvedMask|=1<<dungeon;}
        public static bool DefeatGuardian(XalkoraState s,int dungeon){if(!CanEnter(s,dungeon)||(s.solvedMask&(1<<dungeon))==0||(s.bossMask&(1<<dungeon))!=0)return false;s.bossMask|=1<<dungeon;return true;}
        public static bool CanClaimCore(XalkoraState s)=>s!=null&&s.bossMask==15&&!s.coreClaimed;
        public static float Exposure(float current,float dt,bool exposed,bool active,bool antidote)
        {if(!active||dt<=0)return current;return UnityEngine.Mathf.Clamp(current+dt*(exposed?(antidote?1:6):-12),0,100);}
    }
}
namespace Edrath.Inventory
{
    public sealed partial class InventorySaveState
    {
        // Optional envelope: legacy inventory saves deserialize with no region progress.
        public Edrath.Exploration.XalkoraState[] xalkoraStates;
        public Edrath.Exploration.XalkoraState xalkora {get=>xalkoraStates!=null&&xalkoraStates.Length==1?xalkoraStates[0]:null;set=>xalkoraStates=value==null?Array.Empty<Edrath.Exploration.XalkoraState>():new[]{value};}
    }
}
