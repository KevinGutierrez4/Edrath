using System.Collections.Generic;
using UnityEngine;
using Edrath.Weapons;
using Edrath.Character;
namespace Edrath.Enemies
{
    [DefaultExecutionOrder(330),DisallowMultipleComponent]
    public sealed class EnemyRepertoireDriver:MonoBehaviour
    {
        public const int ActiveLimit=8;
        static int active;
        EnemyActor actor;EnemyAttackController control;WeaponWorld world;
        RepertoireSubject subject;RepertoireMove move;
        readonly EnemyRepertoireChoreography shape=new EnemyRepertoireChoreography();
        readonly RepertoireMeshBuilder builder=new RepertoireMeshBuilder();
        readonly List<Vector2> beats=new List<Vector2>();
        readonly HashSet<IDamageReceiver>[] beatHits=new HashSet<IDamageReceiver>[16];
        readonly ulong[] beatIds=new ulong[16];
        readonly HashSet<IDamageReceiver> statusHits=new HashSet<IDamageReceiver>();
        readonly Collider[] pulseTargets=new Collider[128];
        readonly List<EnemyRepertoireChoreography.Volume> forecast=new List<EnemyRepertoireChoreography.Volume>();
        readonly EnemyRepertoireChoreography.Piece marker=new EnemyRepertoireChoreography.Piece();
        Vector3 origin;Quaternion rotation;float distance,lastAge;bool reserved;
        Mesh mesh;Material material;MeshRenderer renderer;
        System.Func<Vector3,Vector3,DamageHit> makeDamage;int activeBeat;
        public bool Running=>reserved;
        public float VisualHeight{get;private set;}
        public Color VisualTint=>reserved?shape.BodyColor:Color.white;
        public int Offers{get;private set;}
        public int BlockedMoves{get;private set;}
        public int MissedSamples{get;private set;}
        public int VertexCount=>mesh!=null?mesh.vertexCount:0;
        public int VisualAnchorCount=>shape.ShapeCount;
        public int VisualContactCount=>reserved?shape.Contacts.Count:0;
        public Vector3 VisualContact(int index)=>Frame.MultiplyPoint3x4(shape.Contacts[index].point);
        public float VisualContactRadius(int index)=>shape.Contacts[index].radius;
        public Vector3 VisualAnchor(int index)=>Frame.MultiplyPoint3x4(shape.Shape(index).transform.position);
        public bool GeometryOverflowed=>shape.Overflowed||builder.Overflowed;
        public static bool SlotAvailable=>active<ActiveLimit;
        public IReadOnlyList<Vector2> ImpactBeats=>beats;
        public Matrix4x4 Frame
        {
            get
            {
                // Aim uses the committed target height as well as its planar position.
                // This preserves attack reach on the region's ramps without retargeting.
                var elevation=Matrix4x4.identity;elevation.m10=(control.LockedPoint.y-origin.y)/Mathf.Max(1,distance);
                return Matrix4x4.TRS(origin,rotation,Vector3.one)*elevation*Matrix4x4.Translate(Vector3.right*3);
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetBudget()=>active=0;
        public void Configure(EnemyActor owner,WeaponWorld shared){actor=owner;control=owner.Attack;world=shared;makeDamage=MakeDamage;(GetComponent<RepertoireAccent3D>()??gameObject.AddComponent<RepertoireAccent3D>()).Configure(owner,shared);}
        DamageHit MakeDamage(Vector3 point,Vector3 direction)=>new DamageHit(control.Current.Damage/beats.Count,gameObject,actor.Vitals.Team,beatIds[activeBeat],direction.sqrMagnitude>.001f?direction:control.LockedDirection,point,control.Current.DefenseDamage/beats.Count,control.Current.Kind);
        public bool Begin()
        {
            if(!SlotAvailable||reserved)return false;move=EnemyRepertoireCatalogue.Move(actor.Definition.Id,control.Current.RepertoireId);subject=EnemyRepertoireCatalogue.Subject(actor.Definition.Id);if(move==null)return false;
            origin=transform.position;rotation=Quaternion.FromToRotation(Vector3.right,control.LockedDirection);distance=Vector3.ProjectOnPlane(control.LockedPoint-origin,Vector3.up).magnitude;
            beats.Clear();forecast.Clear();statusHits.Clear();bool previous=false;float begin=0;
            for(int i=0;i<=240;i++)
            {
                float p=i/240f;shape.Evaluate(subject,move,1,p,distance);bool contact=shape.Contacts.Count>0;
                if(contact&&!previous)begin=p;
                if(!contact&&previous)beats.Add(new Vector2(begin,(i-1)/240f));previous=contact;
                if(i%8==0)foreach(var v in shape.Contacts)
                {
                    if(forecast.Count>=12)break;bool near=false;foreach(var f in forecast)if(Vector3.Distance(v.point,f.point)<Mathf.Max(.6f,v.radius)){near=true;break;}
                    if(!near)forecast.Add(v);
                }
            }
            if(previous)beats.Add(new Vector2(begin,1));if(beats.Count==0||beats.Count>beatHits.Length)return false;
            for(int i=0;i<beats.Count;i++){if(beatHits[i]==null)beatHits[i]=new HashSet<IDamageReceiver>();else beatHits[i].Clear();beatIds[i]=control.NextRepertoireHitId();}
            Ensure();if(renderer==null)return false;reserved=true;active++;lastAge=0;VisualHeight=0;actor.Mover.Stop();Draw();return true;
        }
        void Ensure()
        {
            if(mesh!=null)return;var shader=Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus");if(shader==null||!shader.isSupported)return;
            mesh=new Mesh{name="Live reviewed attack geometry"};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.MarkDynamic();material=Edrath.Xalkora.XalkoraRepertoire.Owns(actor.Definition.Id)?new Material(Resources.Load<Shader>("Phase11/HyphaeAbility")):RepertoireSurface.Create(actor.Definition.Id);
            var go=new GameObject("Reviewed attack solids");go.layer=gameObject.layer;go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        public bool Advance(float age)
        {
            if(!reserved||Time.timeScale<=0)return true;
            Physics.SyncTransforms();
            float gap=age-lastAge;
            if(gap>.2f){MissedSamples++;lastAge=age;return true;}
            int steps=Mathf.Clamp(Mathf.CeilToInt(gap*120),1,24);
            for(int step=1;step<=steps;step++)
            {
                float at=Mathf.Lerp(lastAge,age,step/(float)steps);int stage=at<control.Current.Windup?0:at<control.Current.Windup+control.Current.ActiveSeconds?1:2;
                float p=stage==0?at/control.Current.Windup:stage==1?(at-control.Current.Windup)/control.Current.ActiveSeconds:(at-control.Current.Windup-control.Current.ActiveSeconds)/control.Current.Recovery;
                shape.Evaluate(subject,move,stage,Mathf.Clamp01(p),distance);
                var desired=Frame.MultiplyPoint3x4(shape.BodyPosition);if(stage==0)desired=Vector3.Lerp(origin,desired,Mathf.Clamp01(p));var delta=Vector3.ProjectOnPlane(desired-transform.position,Vector3.up);
                if(stage!=2&&delta.sqrMagnitude>.0001f)
                {
                    if(actor.Status.Rooted||!actor.Mover.AttackStep(desired,Mathf.Max(.12f,gap*80/steps))) {BlockedMoves++;Stop();return false;}
                }
                VisualHeight=Mathf.Clamp(shape.BodyPosition.y,-1.8f,3);
                if(stage==1&&control.Stage==EnemyAttackStage.Active)for(int beat=0;beat<beats.Count;beat++)if(p>=beats[beat].x-1f/240&&p<=beats[beat].y+1f/240)
                {
                    foreach(var volume in shape.Contacts)
                    {
                        var point=Frame.MultiplyPoint3x4(new Vector3(volume.point.x,Mathf.Max(.75f,volume.point.y),volume.point.z));
                        if(!WeaponCollisionQueries.ClearOfSolids(origin+Vector3.up,point,gameObject,world.CollisionMask))continue;
                        if(control.Current.RepertoireId=="new_auto_wolf_roar"){Pulse(point,volume.radius,beatHits[beat]);continue;}
                        activeBeat=beat;Offers+=world.SweepSpatial(point,volume.radius,actor.Vitals.Team,beatHits[beat],makeDamage,gameObject);
                        if(!reserved)return false;
                    }
                }
            }
            lastAge=age;return true;
        }
        void Pulse(Vector3 center,float radius,HashSet<IDamageReceiver> hitList)
        {
            // The reviewed roar is a radial pressure wave, never a damaging projectile.
            int n=Physics.OverlapSphereNonAlloc(transform.position,4,pulseTargets,world.CollisionMask,QueryTriggerInteraction.Collide);if(n==pulseTargets.Length)return;
            for(int i=0;i<n;i++){var receiver=WeaponCollisionQueries.Receiver(pulseTargets[i]);if(!WeaponCollisionQueries.Eligible(receiver,actor.Vitals.Team)||!(receiver is Component component)||!hitList.Add(receiver))continue;if(!WeaponCollisionQueries.ClearOfSolids(actor.Muzzle,component.transform.position+Vector3.up,gameObject,world.CollisionMask))continue;if(EnemyStatusCatalogue.Apply(component.GetComponent<CombatStatusReceiver>(),control.Current,gameObject,actor.Vitals.Team))Offers++;}
        }
        public bool Owns(ulong hitId){for(int i=0;i<beats.Count;i++)if(beatIds[i]==hitId)return true;return false;}
        public bool FirstStatus(IDamageReceiver receiver)=>statusHits.Add(receiver);
        void Draw()
        {
            if(!reserved||renderer==null)return;float age=control.Elapsed;int stage=control.Stage==EnemyAttackStage.Windup?0:control.Stage==EnemyAttackStage.Active?1:2;
            float p=stage==0?age/control.Current.Windup:stage==1?(age-control.Current.Windup)/control.Current.ActiveSeconds:(age-control.Current.Windup-control.Current.ActiveSeconds)/control.Current.Recovery;
            shape.Evaluate(subject,move,stage,Mathf.Clamp01(p),distance);builder.Clear();var frame=transform.worldToLocalMatrix*Frame;
            builder.Paint(shape,frame,move.pattern,stage,p);
            if(stage==0&&!Edrath.Xalkora.XalkoraRepertoire.Owns(actor.Definition.Id))foreach(var v in forecast)
            {
                for(int i=0;i<8;i++)
                {
                    var a=v.point+new Vector3(Mathf.Sin(i*Mathf.PI/4)*v.radius,.05f,Mathf.Cos(i*Mathf.PI/4)*v.radius);var b=v.point+new Vector3(Mathf.Sin((i+1)*Mathf.PI/4)*v.radius,.05f,Mathf.Cos((i+1)*Mathf.PI/4)*v.radius);
                    marker.kind=PrimitiveType.Cylinder;marker.color=new Color(1,.6f,.1f,.7f);marker.transform.position=(a+b)*.5f;marker.transform.rotation=Quaternion.FromToRotation(Vector3.up,b-a);marker.transform.localScale=new Vector3(.04f,Vector3.Distance(a,b)*.5f,.04f);builder.Add(marker,frame);
                }
            }
            builder.Apply(mesh);material.SetFloat("_Clock",Time.time);renderer.enabled=true;
        }
        void LateUpdate(){if(Time.timeScale<=0)return;if(reserved&&actor!=null&&actor.Vitals.Alive&&control.Stage!=EnemyAttackStage.Idle)Draw();else Stop();}
        public void Stop(){if(reserved){active=Mathf.Max(0,active-1);reserved=false;}if(renderer!=null)renderer.enabled=false;VisualHeight=0;}
        void OnDisable()=>Stop();
        void OnDestroy(){Stop();if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}

