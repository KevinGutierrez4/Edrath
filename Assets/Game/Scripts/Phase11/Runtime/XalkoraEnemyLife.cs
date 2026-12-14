using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Xalkora
{
    // Presentation/encounter adapter. Decisions, movement and damage retain their established owners.
    [DefaultExecutionOrder(-120)]public sealed class XalkoraEnemyLife:MonoBehaviour
    {
        EnemyDefinition authoredSource;EnemyActor actor;XalkoraFrontier frontier;Material material;EnemyPresentation look;float nextHeal;SpriteRenderer[] illusions;
        public int Shell{get;private set;}public int Heals{get;private set;}
        public void Initialize(EnemyActor owner,Material owned,EnemyDefinition source=null){authoredSource=source;actor=owner;material=owned;frontier=FindAnyObjectByType<XalkoraFrontier>();look=GetComponent<EnemyPresentation>();actor.Vitals.Died+=Died;}
        void Died(){frontier?.World?.Host?.Arena?.HostileWorld.CancelSource(gameObject);}
        void Update()
        {
            if(actor==null||frontier==null)return;
            bool active=frontier.CombatActive&&actor.Vitals.Alive;
            actor.Brain.enabled=active;
            if(!active){actor.Attack.Cancel();actor.Mover.Stop();return;}
            if(actor.Definition.Id.EndsWith("matriarca-prismatica"))
            {
                Shell=(int)(Time.time/8)%3;bool recovery=actor.Attack.Stage==EnemyAttackStage.Recovery;
                actor.Definition.PhysicalMultiplier=recovery?1:Shell==0?.5f:1;
                actor.Definition.MagicMultiplier=recovery?1:Shell==1?.5f:1;
                look.BodyRenderer.color=Shell==0?new Color(.76f,1,.76f):Shell==1?new Color(.85f,.75f,1):new Color(1,.92f,.72f);
            }
            if(actor.Definition.Id.EndsWith("sacerdote-esporas")&&Time.time>nextHeal&&actor.Attack.Stage==EnemyAttackStage.Recovery)
            {
                nextHeal=Time.time+9;
                foreach(var other in frontier.Content.Enemies)if(other!=null&&other!=actor&&other.isActiveAndEnabled&&other.Vitals.Alive&&Vector3.Distance(other.transform.position,transform.position)<7&&other.Vitals.Health.Fraction<1){other.Vitals.Health.Restore(12);Heals++;}
            }
        }
        void LateUpdate()
        {
            if(actor==null||look==null)return;
            if(actor.Definition.Id.EndsWith("mimico-vegetal"))look.BodyRenderer.color=actor.Brain.State==EnemyState.Patrol?new Color(.65f,.8f,.57f):Color.white;
            RefreshIllusions();
        }
        // Production presentation path, also exercised by the opt-in visual verifier.
        public void RefreshIllusions()
        {
            if(actor==null||look==null)return;
            if(!actor.Definition.Id.EndsWith("oraculo-esporal"))return;
            if(illusions==null){illusions=new SpriteRenderer[2];for(int i=0;i<2;i++){var go=new GameObject("PerceptionEcho_NoCollider_"+i);go.layer=look.BodyRenderer.gameObject.layer;go.transform.SetParent(look.BodyRenderer.transform.parent,false);illusions[i]=go.AddComponent<SpriteRenderer>();illusions[i].sharedMaterial=material;}}
            bool visible=actor.Vitals.Alive&&actor.Brain.Phase==2&&actor.Attack.Stage!=EnemyAttackStage.Recovery;
            for(int i=0;i<2;i++){var copy=illusions[i];copy.enabled=visible;copy.sprite=look.BodyRenderer.sprite;copy.color=new Color(.72f,.44f,1,.25f);copy.transform.localPosition=new Vector3((i==0?-1:1)*(2.6f+.3f*Mathf.Sin(Time.time*1.3f)),.15f,.2f);}
        }
        void OnDisable(){if(actor!=null){actor.Attack.Cancel();actor.Mover.Stop();frontier?.World?.Host?.Arena?.HostileWorld.CancelSource(gameObject);}}
        void OnDestroy()
        {
            if(actor!=null){actor.Vitals.Died-=Died;var p=authoredSource!=null?authoredSource:actor.Definition;if(p!=null){if(p.DirectionalArt!=null){foreach(var frame in p.DirectionalArt.Frames)if(frame!=null)Destroy(frame);Destroy(p.DirectionalArt);}if(p.Vitals!=null)Destroy(p.Vitals);Destroy(p);}}
            if(material!=null)Destroy(material);
        }
    }
}
