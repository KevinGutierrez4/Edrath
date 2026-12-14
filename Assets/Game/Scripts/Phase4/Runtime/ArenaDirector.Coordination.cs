using System.Collections.Generic;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    public sealed partial class ArenaDirector
    {
        sealed class AttackIntent{public EnemyActor Owner;public EnemyAttackDefinition Attack;public Vector3 Point;public float WaitingSince,Updated,Priority;}
        readonly Dictionary<EnemyActor,AttackIntent> attackIntents=new Dictionary<EnemyActor,AttackIntent>();
        readonly List<EnemyActor> staleIntents=new List<EnemyActor>();
        EnemyActor lastOpportunity;int consecutiveOpportunities;
        public int OpportunitiesGranted{get;private set;}
        public int WaitingAttackers=>attackIntents.Count;
        public EnemyActor LastOpportunity=>lastOpportunity;
        public void UpdateIntent(EnemyActor owner,EnemyAttackDefinition attack,Vector3 point,float priority)
        {
            if(owner==null||attack==null||attack.Delivery==EnemyDelivery.HealAllies)return;
            if(owner.Arena!=this||!owner.isActiveAndEnabled||owner.Vitals==null||!owner.Vitals.Alive){ReleaseIntent(owner);return;}
            if(!float.IsFinite(priority)||!float.IsFinite(point.x)||!float.IsFinite(point.y)||!float.IsFinite(point.z)){ReleaseIntent(owner);return;}
            if(!attackIntents.TryGetValue(owner,out var intent)){intent=new AttackIntent{Owner=owner,WaitingSince=Time.time};attackIntents.Add(owner,intent);}
            intent.Attack=attack;intent.Point=point;intent.Updated=Time.time;intent.Priority=Mathf.Clamp(priority,0,5);
        }
        void RegisterIntent(EnemyActor owner,EnemyAttackDefinition attack,Vector3 point)
        {
            if(!attackIntents.TryGetValue(owner,out var intent)||intent.Attack!=attack)
                UpdateIntent(owner,attack,point,1);
            else{intent.Updated=Time.time;intent.Point=point;}
        }
        public void ReleaseIntent(EnemyActor owner){if(owner!=null)attackIntents.Remove(owner);}
        void ResetCoordination(){attackIntents.Clear();lastOpportunity=null;consecutiveOpportunities=0;OpportunitiesGranted=0;}
        bool Valid(AttackIntent intent)
        {
            var owner=intent.Owner;
            return owner!=null&&owner.isActiveAndEnabled&&owner.Vitals.Alive&&!owner.Status.Staggered&&owner.Attack.Ready&&
                Time.time-intent.Updated<=(Balance!=null?Balance.IntentLifetime:.4f)&&owner.Attack.CanUse(intent.Attack,intent.Point)&&!AllyBlocksShot(owner,intent.Point,intent.Attack)&&
                (!ReadableVeldrathPack(owner)||PackProjectileLaneOpen(owner,intent.Attack));
        }
        bool OwnsNextOpportunity(EnemyActor owner)
        {
            staleIntents.Clear();foreach(var entry in attackIntents)if(!Valid(entry.Value))staleIntents.Add(entry.Key);
            foreach(var stale in staleIntents)attackIntents.Remove(stale);
            bool otherWaiting=false;foreach(var entry in attackIntents)if(entry.Key!=lastOpportunity)otherWaiting=true;
            AttackIntent best=null;float bestScore=float.NegativeInfinity;
            foreach(var intent in attackIntents.Values)
            {
                if(otherWaiting&&consecutiveOpportunities>=2&&intent.Owner==lastOpportunity)continue;
                float score=intent.Priority+(Time.time-intent.WaitingSince)*(Balance!=null?Balance.WaitingPriority:.75f);
                if(best==null||score>bestScore+.001f||(Mathf.Abs(score-bestScore)<=.001f&&intent.Owner.SpawnId<best.Owner.SpawnId)){best=intent;bestScore=score;}
            }
            return best!=null&&best.Owner==owner;
        }
        void GrantOpportunity(EnemyActor owner)
        {consecutiveOpportunities=lastOpportunity==owner?consecutiveOpportunities+1:1;lastOpportunity=owner;attackIntents.Remove(owner);OpportunitiesGranted++;}
        public bool AllyBlocksShot(EnemyActor owner,Vector3 point,EnemyAttackDefinition attack)
        {
            if(attack.Delivery!=EnemyDelivery.Projectile)return false;
            var start=owner.Muzzle;var end=point+Vector3.up;var line=end-start;float length=line.sqrMagnitude;if(length<.01f)return false;
            foreach(var ally in actors)
            {
                if(ally==null||ally==owner||!ally.isActiveAndEnabled||!ally.Vitals.Alive)continue;
                float t=Vector3.Dot(ally.Muzzle-start,line)/length;if(t<=.05f||t>=.95f)continue;
                float radius=ally.Definition.Radius+attack.ProjectileRadius+.15f;
                if((ally.Muzzle-(start+line*t)).sqrMagnitude<radius*radius)return true;
            }
            return false;
        }
        public EnemyActor SelectSupportAlly(EnemyActor owner,EnemyActor previous,float range)
        {
            EnemyActor best=null;float score=float.NegativeInfinity;
            foreach(var ally in actors)
            {
                if(ally==null||ally==owner||!ally.isActiveAndEnabled||!ally.Vitals.Alive||ally.Vitals.Health.Fraction>=.98f)continue;
                float distance=Vector3.Distance(owner.transform.position,ally.transform.position);
                if(distance>range||!WeaponCollisionQueries.ClearOfSolids(owner.Muzzle,ally.Muzzle,owner.gameObject,Physics.DefaultRaycastLayers))continue;
                float value=1-ally.Vitals.Health.Fraction-distance/range*.1f+(ally==previous ? .15f : 0);
                if(value>score){best=ally;score=value;}
            }
            return best;
        }
        public Vector3 StandbyPoint(EnemyActor owner,Vector3 observedPoint,bool retreat)
        {
            var away=Vector3.ProjectOnPlane(owner.transform.position-observedPoint,Vector3.up);if(away.sqrMagnitude<.01f)away=-owner.transform.forward;away.Normalize();
            var side=Vector3.Cross(Vector3.up,away)*((owner.SpawnId&1)==0?1:-1);float step=Balance!=null?Balance.RepositionDistance:1.3f;
            if(retreat)return owner.transform.position+away*step+side*step*.4f;
            float radius=owner.Definition.PreferredDistance>0?owner.Definition.PreferredDistance:2;
            return observedPoint+away*radius+side*step;
        }
    }
}
