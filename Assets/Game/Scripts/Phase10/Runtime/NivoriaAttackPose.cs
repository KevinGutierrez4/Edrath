using Edrath.Enemies;
using UnityEngine;

namespace Edrath.Nivoria
{
    // Presentation follows the authoritative attack clock. Never moves the collider or schedules damage.
    public static class NivoriaAttackPose
    {
        public static int ArtPose(EnemyAttackStage stage,float elapsed,EnemyAttackDefinition attack)
        {
            if(attack==null||stage==EnemyAttackStage.Idle)return -1;
            if(stage==EnemyAttackStage.Windup)return 4;
            if(stage==EnemyAttackStage.Active)return 5;
            return elapsed-attack.Windup-attack.ActiveSeconds<Mathf.Min(.22f,attack.Recovery*.25f)?5:-1;
        }
        // Continuous at both impact/recovery boundaries, zero when the attack finishes.
        public static Vector2 Offset(float elapsed,EnemyAttackDefinition attack,bool heavy)
        {
            float preparation=Mathf.Clamp01(elapsed/attack.Windup),reach=heavy?.19f:.12f;
            if(elapsed<attack.Windup){float t=Mathf.SmoothStep(0,1,preparation);return new Vector2(-.07f*t,-.045f*t);}
            float active=Mathf.Clamp01((elapsed-attack.Windup)/attack.ActiveSeconds);
            if(elapsed<attack.Windup+attack.ActiveSeconds){float t=Mathf.SmoothStep(0,1,active);return new Vector2(Mathf.Lerp(-.07f,reach,t),Mathf.Lerp(-.045f,-.025f,t));}
            float recovery=Mathf.Clamp01((elapsed-attack.Windup-attack.ActiveSeconds)/attack.Recovery);
            float settle=1-Mathf.SmoothStep(0,1,recovery);return new Vector2(reach*settle,-.025f*settle);
        }
        public static void Apply(EnemyActor actor, SpriteRenderer body, bool heavy)
        {
            var attack = actor.Attack.Current;
            if (!actor.Vitals.Alive || attack == null || actor.Attack.Stage == EnemyAttackStage.Idle) return;
            bool melee = attack.Delivery == EnemyDelivery.Melee;
            var offset=Offset(actor.Attack.Elapsed,attack,heavy);
            var local = body.transform.parent.InverseTransformDirection(actor.Attack.LockedDirection);
            // A camera-aligned sprite cannot lean along its own Z: convey depth as a small crouch.
            body.transform.localPosition += new Vector3(melee ? local.x * offset.x : 0, offset.y, 0);
            body.transform.localRotation = Quaternion.Euler(0, 0, melee ? -local.x * offset.x * 25 : 0);
        }
    }
}
