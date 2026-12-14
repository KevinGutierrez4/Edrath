using System;
namespace Edrath.Nivoria
{
    public static class NivoriaFinishRules
    {
        public const int HalfWidth=Edrath.Exploration.NivoriaAtlasLayout.HalfWidth,MinZ=Edrath.Exploration.NivoriaAtlasLayout.MinZ,MaxZ=Edrath.Exploration.NivoriaAtlasLayout.MaxZ;
        public static int BossExperience(int id)=>new[]{1600,2000,2400,3200}[id];
        public static int FamilyExperience(int id)=>new[]{160,220,180,350,180,120}[id];
        public static int EarnedExperience(Edrath.Exploration.NivoriaState state,int slot)
        {
            if(slot<0||slot>=10)throw new ArgumentOutOfRangeException(nameof(slot));
            int basis=slot<6?FamilyExperience(slot):BossExperience(slot-6);
            return Edrath.Enemies.EnemyProgression.ScaleBaseExperience(basis,state.RewardOffset(slot));
        }
        public static int Choice(int encoded,int index){if(encoded<0||encoded>80||index<0||index>3)throw new ArgumentOutOfRangeException();int divisor=index==0?1:index==1?3:index==2?9:27;return encoded/divisor%3;}
        public static int Choose(int encoded,int index,int choice){if(choice<1||choice>2||Choice(encoded,index)!=0)throw new InvalidOperationException("One mutually exclusive cache choice");return encoded+choice*(index==0?1:index==1?3:index==2?9:27);}
    }
}
