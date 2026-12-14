using System;
using System.IO;
using Edrath.Persistence;
namespace Edrath.Exploration
{
    [Serializable] public sealed class NivoriaState
    {
        public int version=1;
        public bool permafrostAscent;
        public int ascentDefeatedMask;
        public bool visited,inside;
        public int checkpoint;
        public float cold;
        // Additive optional fields: old version-one frontier saves remain valid.
        public bool galleryInside,wolfDefeated,captainDefeated;
        public int meltedMask,drainMask;
        public float water;
        public int dungeon,mirrors,anchorsMask,cryptSealMask,regionalSolvedMask,regionalBossMask,notesMask;
        public float freezeRemaining;
        public bool explorerAccepted,explorerCompleted,scholarAccepted,scholarCompleted,frostCoreClaimed;
        public int familyDefeatedMask,cacheChoices,balanceRevision;
        // Three expedition stations and two encounters per dungeon; additive to version-one saves.
        public int dungeonWingMask,dungeonWingDefeatedMask,dungeonWingRewardMask;
        // Families 0..5 and bosses 6..9. Keep the defeat-time delta until loot
        // is collected. Absent on older saves, where the authored price applies.
        public int[] rewardLevelOffsets;
        public int RewardOffset(int slot)=>rewardLevelOffsets==null || rewardLevelOffsets.Length==0 ? 0 : rewardLevelOffsets[slot];
        public void RecordRewardOffset(int slot,int offset)
        {
            if(slot<0 || slot>=10 || offset < -9 || offset>9)throw new ArgumentOutOfRangeException();
            if(rewardLevelOffsets==null || rewardLevelOffsets.Length==0)rewardLevelOffsets=new int[10];
            rewardLevelOffsets[slot]=offset;
        }
        public NivoriaState Copy()
        {
            var copy=(NivoriaState)MemberwiseClone();
            if(rewardLevelOffsets!=null)copy.rewardLevelOffsets=(int[])rewardLevelOffsets.Clone();
            return copy;
        }
        public void Validate(CanonicalVeldrathState veldrath)
        {
            if(rewardLevelOffsets!=null && rewardLevelOffsets.Length!=0 &&
               (rewardLevelOffsets.Length!=10 || Array.Exists(rewardLevelOffsets,x=>x < -9 || x>9)))
                throw new InvalidDataException("Invalid regional reward offsets");
            if(dungeonWingMask<0||dungeonWingMask>4095||dungeonWingDefeatedMask<0||dungeonWingDefeatedMask>255||dungeonWingRewardMask<0||dungeonWingRewardMask>15||!visited&&(dungeonWingMask!=0||dungeonWingDefeatedMask!=0||dungeonWingRewardMask!=0))throw new InvalidDataException("Invalid dungeon expedition progress");
            for(int id=0;id<4;id++){int steps=(dungeonWingMask>>(id*3))&7;if(steps!=0&&steps!=1&&steps!=3&&steps!=7||(dungeonWingRewardMask&(1<<id))!=0&&steps!=7)throw new InvalidDataException("Invalid dungeon expedition sequence");}
            if(version!=1||checkpoint<0||checkpoint>3||!float.IsFinite(cold)||cold<0||cold>100||inside&&!visited||visited&&!(veldrath?.NivoriaUnlocked??false))throw new InvalidDataException("Invalid Nivoria frontier checkpoint or unearned access.");
            if(ascentDefeatedMask<0||ascentDefeatedMask>7||permafrostAscent&&(!inside||dungeon!=2||galleryInside)||!visited&&(permafrostAscent||ascentDefeatedMask!=0))throw new InvalidDataException("Invalid Permafrost ascent state");
            if(familyDefeatedMask<0||familyDefeatedMask>31||cacheChoices<0||cacheChoices>80||!visited&&(familyDefeatedMask!=0||cacheChoices!=0))throw new InvalidDataException("Invalid Nivoria encounters or cache choices");
            if(balanceRevision<0||balanceRevision>1||!visited&&balanceRevision!=0)throw new InvalidDataException("Invalid regional balance revision");
            if(meltedMask<0||meltedMask>7||drainMask<0||drainMask>7||!float.IsFinite(water)||water<0||water>1||galleryInside&&!inside||captainDefeated&&meltedMask!=7||meltedMask!=0&&meltedMask!=1&&meltedMask!=3&&meltedMask!=7)
                throw new InvalidDataException("Invalid ship gallery progression or flood state.");
            if(!visited&&(wolfDefeated||captainDefeated||meltedMask!=0||drainMask!=0||water!=0))throw new InvalidDataException("Unvisited Nivoria cannot contain regional progress.");
            if(dungeon<0||dungeon>3||dungeon>0&&(!inside||galleryInside)||mirrors<0||mirrors>26||anchorsMask<0||anchorsMask>7||cryptSealMask<0||cryptSealMask>7||regionalSolvedMask<0||regionalSolvedMask>7||regionalBossMask<0||regionalBossMask>7||notesMask<0||notesMask>7||!float.IsFinite(freezeRemaining)||freezeRemaining<0||freezeRemaining>40||(regionalBossMask&~regionalSolvedMask)!=0||frostCoreClaimed&&(regionalBossMask!=7||!captainDefeated)||explorerCompleted&&(!explorerAccepted||notesMask!=7)||scholarCompleted&&(!scholarAccepted||(regionalSolvedMask&1)==0))throw new InvalidDataException("Invalid regional dungeon/quest state");
            if(!visited&&(dungeon!=0||mirrors!=0||anchorsMask!=0||cryptSealMask!=0||regionalSolvedMask!=0||regionalBossMask!=0||notesMask!=0||explorerAccepted||scholarAccepted||freezeRemaining>0))throw new InvalidDataException("Unearned regional progression");
            if((regionalSolvedMask&1)!=0&&!NivoriaRegionalRules.MirrorsAligned(mirrors)||(regionalSolvedMask&2)!=0&&anchorsMask!=7||(regionalSolvedMask&4)!=0&&cryptSealMask!=7||(dungeon==3||cryptSealMask!=0||(regionalSolvedMask&4)!=0)&&!NivoriaRegionalRules.CanEnterCrypt(this))throw new InvalidDataException("Regional mechanism prerequisites are not earned");
        }
    }
    public static class NivoriaRegionalRules
    {
        public static int MirrorOrientation(int encoded,int index){if(index<0||index>2||encoded<0||encoded>26)throw new ArgumentException("Invalid mirror");int divisor=index==0?1:index==1?3:9;return encoded/divisor%3;}
        public static int RotateMirror(int encoded,int index){int old=MirrorOrientation(encoded,index),divisor=index==0?1:index==1?3:9;return encoded+(old==2?-2:1)*divisor;}
        public static bool MirrorsAligned(int encoded)=>encoded==16;
        public static bool CanEnterCrypt(NivoriaState s)=>s!=null&&s.captainDefeated&&(s.regionalBossMask&3)==3;
        public static bool CanClaimCore(NivoriaState s)=>s!=null&&s.captainDefeated&&s.regionalBossMask==7&&!s.frostCoreClaimed;
    }
    // Environmental exposure, not a second combat/affliction manager. No movement ownership.
    public static class NivoriaCold
    {
        public static float ProtectedRate(float zoneRate,float equipment,bool thermal)
        {
            if(!float.IsFinite(zoneRate)||zoneRate<0||!float.IsFinite(equipment)||equipment<0||equipment>1)throw new ArgumentException("Invalid cold protection");
            return zoneRate*(1-equipment)*(thermal?.35f:1);
        }
        public static int Warning(float exposure)=>exposure>=100?3:exposure>=70?2:exposure>=35?1:0;
        public static float Step(float value,float seconds,bool exposed,bool active,float gain=2,float recovery=10)
        {
            if(!float.IsFinite(value)||!float.IsFinite(seconds)||seconds<0||!float.IsFinite(gain)||!float.IsFinite(recovery)||gain<0||recovery<0)throw new ArgumentException("Invalid cold integration");
            if(!active)return value;
            return UnityEngine.Mathf.Clamp(value+seconds*(exposed?gain:-recovery),0,100);
        }
    }
    public static class NivoriaGalleryRules
    {
        public static bool CanMelt(int mask,int index)=>index>=0&&index<3&&(mask&(1<<index))==0&&(mask&((1<<index)-1))==((1<<index)-1);
        public static void Melt(NivoriaState state,int index)
        {
            if(state==null||!CanMelt(state.meltedMask,index))throw new InvalidOperationException("Melt chambers in route order, once each.");
            state.meltedMask|=1<<index;state.water=UnityEngine.Mathf.Min(1,state.water+((state.drainMask&(1<<index))==0?.42f:.08f));
        }
        public static void Drain(NivoriaState state,int index)
        {
            if(state==null||index<0||index>2)throw new ArgumentException("Invalid gallery drain");
            state.drainMask|=1<<index;state.water=UnityEngine.Mathf.Max(0,state.water-.5f);
        }
    }
    public interface ICampaignInteraction
    {
        string Prompt {get;}
        string RegionHeading {get;}
        bool TryInteract();
    }
}
