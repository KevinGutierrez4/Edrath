using System;
using System.IO;
using UnityEngine;
namespace Edrath.Exploration
{
    [Serializable]public sealed class IgnarothState
    {
        public int version=2,discoveredMask;
        public bool visited,inside,checkpoint;
        public float heat;
        // Zero is the exterior, including saves written before interiors existed.
        public int interior,mechanisms;
        public bool carryingEnergy;
        public int Dungeon=>interior-1;
        public int MechanismMask(int id)=>(mechanisms>>(id*3))&7;
        public IgnarothState Copy()=>(IgnarothState)MemberwiseClone();
        public void Validate(bool earned)
        {
            if((version!=1&&version!=2)||!float.IsFinite(heat)||heat<0||heat>100||discoveredMask<0||discoveredMask>15||inside&&!visited||visited&&!earned||!visited&&(checkpoint||heat!=0||discoveredMask!=0))throw new InvalidDataException("Invalid or unearned Ignaroth exterior state");
            if(interior<0||interior>4||mechanisms<0||mechanisms>4095||interior>0&&!inside
                ||!visited&&(interior!=0||mechanisms!=0||carryingEnergy)||carryingEnergy&&interior!=3)
                throw new InvalidDataException("Invalid Ignaroth interior state");
            if(version==1&&(interior!=0||mechanisms!=0||carryingEnergy))
                throw new InvalidDataException("Interior progress requires Ignaroth state v2");
        }
    }
    public static class IgnarothRules
    {
        public const string RequiredClaim="campaign:f11:germination-core";
        public static bool Earned(Edrath.Persistence.SaveData data)=>data?.nivoria?.frostCoreClaimed==true&&data.inventory?.xalkora?.coreClaimed==true&&data.inventory.xalkora.bossMask==15&&data.inventory.xalkora.solvedMask==15
            &&Array.IndexOf(data.inventory.claimedRewards??Array.Empty<string>(),"campaign:f10:frost-core")>=0
            &&Array.IndexOf(data.inventory.claimedRewards??Array.Empty<string>(),RequiredClaim)>=0
            &&Array.Exists(data.inventory.items??Array.Empty<Edrath.Inventory.ItemStack>(),x=>x!=null&&x.id=="quest.nucleus_germination"&&x.count==1);
        public static float StepHeat(float heat,float dt,bool active,float exposure,bool shelter)
        {if(!active||dt<=0)return heat;return Mathf.Clamp(heat+dt*(shelter?-16:exposure>0?exposure:-5),0,100);}
    }
}
