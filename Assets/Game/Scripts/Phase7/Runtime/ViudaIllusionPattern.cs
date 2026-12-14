using Edrath.ArtTests;
using Edrath.Enemies;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Intentionally no actor, collider, hurtbox, reward or damage delivery on a copy.
    [DefaultExecutionOrder(330)]
    public sealed class ViudaIllusionPattern:MonoBehaviour
    {
        public const string AttackLabel="Espejismo de musgo";
        public int CompletedPatterns{get;private set;}
        public int ActiveCopies{get{int count=0;foreach(var copy in copies)if(copy!=null)count++;return count;}}
        EnemyActor actor;EnemyPresentation presentation;
        readonly SpriteRenderer[] copies=new SpriteRenderer[2];float expires;
        public void Bind(EnemyActor owner)
        {
            if(actor!=null)throw new System.InvalidOperationException("Illusions bind once per enemy life.");
            actor=owner;actor.Attack.OpeningPattern=AttackLabel;presentation=owner.GetComponent<EnemyPresentation>();actor.Attack.Executed+=Executed;actor.Vitals.Died+=Clear;
        }
        void Executed(EnemyAttackController attack)
        {
            if(actor==null||!actor.Vitals.Alive||attack.Current?.Label!=AttackLabel||attack.Stage!=EnemyAttackStage.Active)return;
            Clear();var source=presentation.BodyRenderer;
            var billboard=source.GetComponentInParent<SpriteYBillboard>();
            var side=Vector3.Cross(Vector3.up,attack.LockedDirection).normalized;
            for(int i=0;i<2;i++)
            {
                var candidate=transform.position+side*(i==0?-3:3);
                if(!NavMesh.SamplePosition(candidate,out var hit,1,NavMesh.AllAreas)||Physics.Linecast(transform.position+Vector3.up,hit.position+Vector3.up,actor.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
                var go=new GameObject("ViudaVisualIllusion"+i);SceneManager.MoveGameObjectToScene(go,gameObject.scene);go.transform.position=hit.position;
                var copy=go.AddComponent<SpriteRenderer>();copy.sharedMaterial=source.sharedMaterial;copy.sprite=source.sprite;
                // URP Lit uses _BaseColor rather than SpriteRenderer vertex tint.
                // A renderer-local block preserves the shared material and original guardian.
                var tint=new MaterialPropertyBlock();copy.GetPropertyBlock(tint);tint.SetColor("_BaseColor",new Color(.20f,.70f,.88f,1));copy.SetPropertyBlock(tint);
                copy.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.localScale=source.transform.lossyScale*.85f;go.AddComponent<SpriteYBillboard>().Bind(billboard!=null?billboard.TargetCamera:null);copies[i]=copy;
            }
            expires=Time.time+4.5f;CompletedPatterns++;
        }
        void LateUpdate()
        {
            if(actor==null||!actor.Vitals.Alive||Time.time>=expires){Clear();return;}
            foreach(var copy in copies)if(copy!=null)copy.sprite=presentation.BodyRenderer.sprite;
        }
        void Clear(){for(int i=0;i<2;i++)if(copies[i]!=null){Destroy(copies[i].gameObject);copies[i]=null;}}
        void OnDisable()=>Clear();
        void OnDestroy(){if(actor!=null){actor.Attack.Executed-=Executed;actor.Vitals.Died-=Clear;}Clear();}
    }
}
