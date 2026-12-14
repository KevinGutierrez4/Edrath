using System;
using System.Collections.Generic;
using Edrath.Weapons;

namespace Edrath.Enemies
{
    // The encounter owns death consequences. Event re-subscription cannot mint rewards.
    public sealed class EncounterRewards
    {
        private readonly HashSet<ulong> claimed=new HashSet<ulong>();
        public int Claims=>claimed.Count;
        public int Coins{get;private set;}
        public int Basic{get;private set;}
        public int Elite{get;private set;}
        public int Boss{get;private set;}
        public bool TryClaim(ulong spawnId,int killerTeam,EnemyDefinition profile,WeaponProgression recipient)
        {
            if(spawnId==0||killerTeam!=1||recipient==null||!claimed.Add(spawnId))return false;
            Coins+=Grant(recipient,UpgradeMaterial.Coins,profile.Coins);Basic+=Grant(recipient,UpgradeMaterial.Basic,profile.BasicMaterials);
            Elite+=Grant(recipient,UpgradeMaterial.Elite,profile.EliteMaterials);Boss+=Grant(recipient,UpgradeMaterial.Boss,profile.BossMaterials);return true;
        }
        private static int Grant(WeaponProgression recipient,UpgradeMaterial kind,int requested)
        {int count=Math.Min(requested,1000000-recipient.Material(kind));recipient.GrantFixtureMaterial(kind,count);return count;}
    }
}
