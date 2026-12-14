using Edrath.ArtTests;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    // Reads AI/attack clocks. It never schedules an impact, moves the actor or changes the camera.
    [DefaultExecutionOrder(320)] public sealed class EnemyPresentation:MonoBehaviour
    {
        private EnemyActor actor;private Camera view;private Transform plane,body,shadow;private SpriteRenderer renderer;
        private LineRenderer telegraph;private int direction=4;
        private CapsuleCollider hurtVolume;private EnemySpriteMotion motion;private readonly RaycastHit[] groundHits=new RaycastHit[16];private Vector3 cachedGround,cachedNormal=Vector3.up;private float nextGround;private bool hasGround;
        bool repertoireTinted;Color preRepertoireTint;
        public EnemySpriteMotion Motion=>motion;
        public SpriteRenderer BodyRenderer=>renderer;
        public int Direction=>direction;
        public Camera View=>view;
        public Vector3 GroundPoint=>cachedGround;
        public void Configure(EnemyActor subject,Camera camera,Material spriteMaterial,Material lineMaterial,Material shadowMaterial)
        {
            actor=subject;view=camera;hurtVolume=actor.transform.Find("CombatHurtbox")?.GetComponent<CapsuleCollider>();
            var facing=new GameObject("EnemyBillboardY");plane=facing.transform;plane.SetParent(transform,false);
            facing.AddComponent<SpriteRenderer>();var billboard=facing.AddComponent<SpriteYBillboard>();billboard.Bind(camera);
            var visual=new GameObject("EnemyPixels");body=visual.transform;body.SetParent(plane,false);renderer=visual.AddComponent<SpriteRenderer>();renderer.sharedMaterial=spriteMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            body.localScale=Vector3.one*GuardianHeraldry.Scale(subject.Definition.Id);
            var ring=new GameObject("AttackTelegraph");ring.transform.SetParent(transform,false);telegraph=ring.AddComponent<LineRenderer>();telegraph.useWorldSpace=true;telegraph.loop=false;telegraph.widthMultiplier=.045f;telegraph.sharedMaterial=lineMaterial;telegraph.numCapVertices=0;telegraph.enabled=false;
            if(actor.Definition.DirectionalArt==null){motion=visual.AddComponent<EnemySpriteMotion>();motion.Configure(actor,renderer,spriteMaterial,lineMaterial);}
            if(shadowMaterial!=null)
            {
                var marker=GameObject.CreatePrimitive(PrimitiveType.Quad);marker.name="EnemyContactShadow";marker.transform.SetParent(transform,false);Destroy(marker.GetComponent<Collider>());shadow=marker.transform;marker.GetComponent<Renderer>().sharedMaterial=shadowMaterial;
            }
        }
        private Vector3 Ground()
        {
            if(hasGround&&Time.time<nextGround&&Vector3.ProjectOnPlane(transform.position-cachedGround,Vector3.up).sqrMagnitude<.0025f)return new Vector3(transform.position.x,cachedGround.y,transform.position.z);
            nextGround=Time.time+.2f;float nearest=float.PositiveInfinity;cachedGround=transform.position-Vector3.up*actor.Definition.HoverHeight;cachedNormal=Vector3.up;
            int count=Physics.RaycastNonAlloc(transform.position+Vector3.up*1.5f,Vector3.down,groundHits,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var hit=groundHits[i];if(hit.normal.y>.5f&&WeaponCollisionQueries.Receiver(hit.collider)==null&&hit.distance<nearest){nearest=hit.distance;cachedGround=hit.point;cachedNormal=hit.normal;}}
            hasGround=nearest<float.PositiveInfinity;
            return cachedGround;
        }
        private void LateUpdate()
        {
            if(actor==null||view==null||renderer==null)return;
            var toward=Vector3.ProjectOnPlane(view.transform.position-transform.position,Vector3.up);
            if(actor.Vitals.Alive&&toward.sqrMagnitude>.001f)direction=PixelMotionAvatar.ResolveDirectionIndex(Vector3.SignedAngle(transform.forward,toward,Vector3.up),direction,4);
            // NavMesh is an approximate navigation surface, not the rendered floor.
            // Correct only the visual child; the agent/collider and combat remain owned by their existing systems.
            var ground=Ground();plane.position=new Vector3(transform.position.x,ground.y+actor.Definition.HoverHeight+(actor.Attack.Repertoire?.VisualHeight??0),transform.position.z);
            // Match the visible feet/hover/hop without enlarging the physical body.
            if(hurtVolume!=null)hurtVolume.transform.position=plane.position;
            var art=actor.Definition.DirectionalArt;
            if(art!=null)
            {
                int pose=!actor.Vitals.Alive?7:actor.Attack.Current?.Vocal==true&&actor.Attack.Stage!=EnemyAttackStage.Idle?6:Time.time-actor.LastDamageAt<.12f?6:actor.Attack.Stage==EnemyAttackStage.Windup?4:actor.Attack.Stage==EnemyAttackStage.Active?5:actor.Mover.Velocity.sqrMagnitude>.05f?2+(int)(Time.time*7)%2:(int)(Time.time*2)%2;
                renderer.sprite=art.Frame(pose,direction);
            }
            else{var frames=actor.Definition.Views;if(frames!=null&&frames.Length==8)renderer.sprite=frames[direction];if(renderer.sprite!=null&&motion!=null)motion.Render(renderer.sprite,direction);}
            if(actor.Attack.Repertoire?.Running==true){if(!repertoireTinted){preRepertoireTint=renderer.color;repertoireTinted=true;}renderer.color=preRepertoireTint*actor.Attack.Repertoire.VisualTint;}
            else if(repertoireTinted){renderer.color=preRepertoireTint;repertoireTinted=false;}
            if(shadow!=null){shadow.position=ground+cachedNormal*.014f;shadow.rotation=Quaternion.FromToRotation(Vector3.forward,cachedNormal);shadow.localScale=body.localScale.x*new Vector3(actor.Definition.Radius*2.1f,actor.Definition.Radius*1.3f,1);}
            telegraph.enabled=actor.Vitals.Alive&&actor.Attack.Current?.Delivery!=EnemyDelivery.StatusPulse&&(actor.Attack.Stage==EnemyAttackStage.Windup||actor.Attack.Stage==EnemyAttackStage.Active||actor.Brain.State==EnemyState.PhaseTransition);
            if(!telegraph.enabled)return;
            if(actor.Brain.State==EnemyState.PhaseTransition)
            {
                telegraph.startColor=telegraph.endColor=new Color(.7f,.4f,1);telegraph.positionCount=33;
                for(int i=0;i<33;i++)telegraph.SetPosition(i,ground+Quaternion.Euler(0,i*360f/32,0)*Vector3.forward*1.2f+Vector3.up*.04f);
                return;
            }
            var attack=actor.Attack.Current;
            if(GetComponent<EnemyAbilityVfx>()?.Ready==true){telegraph.enabled=false;return;}
            float preparation=Mathf.Clamp01(actor.Attack.Elapsed/attack.Windup);
            Color signal=attack.Telegraph;signal.a=actor.Attack.Stage==EnemyAttackStage.Active?.45f:Mathf.Lerp(.55f,1,preparation);
            telegraph.startColor=telegraph.endColor=signal;telegraph.widthMultiplier=actor.Attack.Stage==EnemyAttackStage.Active?.08f:Mathf.Lerp(.035f,.075f,preparation);
            if(attack.Delivery==EnemyDelivery.Projectile||attack.Delivery==EnemyDelivery.Radial)
            {
                int rays=attack.ProjectileCount;telegraph.positionCount=rays*3;
                for(int i=0;i<rays;i++)
                {
                    float angle=attack.Delivery==EnemyDelivery.Radial?360f*i/rays:(i-(rays-1)*.5f)*9;
                    var origin=ground+Vector3.up*.04f;
                    telegraph.SetPosition(i*3,origin);
                    telegraph.SetPosition(i*3+1,origin+Quaternion.Euler(0,angle,0)*actor.Attack.LockedDirection*Mathf.Min(attack.ProjectileRange,8));
                    telegraph.SetPosition(i*3+2,origin);
                }
                return;
            }
            int count=35;telegraph.positionCount=count;float arc=attack.Delivery==EnemyDelivery.Melee?attack.ArcDegrees:360,radius=attack.Range;
            telegraph.SetPosition(0,ground+Vector3.up*.04f);
            for(int i=0;i<33;i++){float angle=-arc*.5f+arc*i/32;var point=ground+Quaternion.Euler(0,angle,0)*actor.Attack.LockedDirection*radius+Vector3.up*.04f;telegraph.SetPosition(i+1,point);}
            telegraph.SetPosition(34,ground+Vector3.up*.04f);
        }
    }
}
