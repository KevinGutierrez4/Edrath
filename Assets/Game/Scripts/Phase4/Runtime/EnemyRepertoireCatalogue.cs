using System;
using System.Collections.Generic;
using UnityEngine;
using Edrath.Character;
namespace Edrath.Enemies
{
    public static class EnemyRepertoireCatalogue
    {
        static RepertoireBoard board;
        public static RepertoireBoard Board=>board??(board=JsonUtility.FromJson<RepertoireBoard>(Resources.Load<TextAsset>("EnemyRepertoires_v001").text));
        public static RepertoireSubject Subject(string id)=>Edrath.Xalkora.XalkoraRepertoire.Owns(id)?Edrath.Xalkora.XalkoraRepertoire.Subject(id):Array.Find(Board.items,s=>s.id==id);
        public static RepertoireMove Move(string enemy,string pattern)=>Array.Find(Subject(enemy).actions,a=>a.pattern==pattern);
        public static EnemyAttackDefinition[] Create(EnemyDefinition profile)
        {
            if(Edrath.Xalkora.XalkoraRepertoire.Owns(profile.Id))return Edrath.Xalkora.XalkoraRepertoire.Create(profile);
            var s=Subject(profile.Id);if(s==null)return Array.Empty<EnemyAttackDefinition>();
            var list=new List<EnemyAttackDefinition>();
            foreach(var m in s.actions)
            {
                var signature=EnemyAbilityCatalogue.Signature(profile.Id);
                var a=new EnemyAttackDefinition{Label=m.name,RepertoireId=m.pattern,Delivery=EnemyDelivery.Choreography,Range=9,MinimumRange=0,
                    Windup=Mathf.Max(s.boss?1.25f:1,m.windup*.8f),ActiveSeconds=m.execution>0?Mathf.Clamp(m.execution*.4f,1.4f,3.2f):1.6f,Recovery=Mathf.Max(s.boss&&m.phase==2?1.65f:.9f,m.recovery*.7f),Cooldown=s.boss?7:5,
                    MinimumPhase=s.boss?m.phase:1,MaximumPhase=s.boss?m.phase:2,SelectionWeight=.55f,Damage=Mathf.Clamp(signature.Damage>0?signature.Damage:12,9,28),
                    DefenseDamage=signature.DefenseDamage,Kind=profile.Id.StartsWith("nivoria:")?DamageKind.Magic|DamageKind.Cold:signature.Kind,
                    Telegraph=EnemyAbilityCatalogue.ColorFor(profile.Id)};
                if(!string.IsNullOrEmpty(m.debuff)){a.Affliction=signature.Affliction;a.StatusDuration=signature.StatusDuration;a.StatusStrength=signature.StatusStrength;a.StatusDamage=signature.StatusDamage;}
                if(m.pattern=="new_auto_wolf_roar"){a.Damage=0;a.Kind=DamageKind.Magic;a.Affliction=EnemyAffliction.Exposed;a.Range=4;a.MinimumRange=0;a.StatusStrength=.3f;a.StatusDuration=6;a.Cooldown=9;}
                a.Validate();list.Add(a);
            }
            return list.ToArray();
        }
    }
}
