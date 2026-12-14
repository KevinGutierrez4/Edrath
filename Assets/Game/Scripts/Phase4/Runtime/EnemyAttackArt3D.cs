using UnityEngine;
using UnityEngine.Rendering;
using Edrath.Character;
using Edrath.Weapons;
namespace Edrath.Enemies
{
    // Persistent per-life geometry buffers: observes existing attacks, never emits damage.
    [DefaultExecutionOrder(345),DisallowMultipleComponent]
    public sealed partial class EnemyAttackArt3D:MonoBehaviour
    {
        const int ContactSlots=8,History=9,BurstSlots=8,ShotSlots=16;
        struct Burst {public Vector3 point,normal,ground;public bool hasGround,terrainOnly;public float began,scale;public EnemyAttackVfxProfile profile;public ulong id;public bool used,guard;}
        sealed class Shot {public GameObject view;public ulong id;public EnemyAttackVfxProfile profile;public readonly Vector3[] path=new Vector3[History];public int count;public float sampled,ended;public Vector3 head;}
        readonly Burst[] bursts=new Burst[BurstSlots];readonly Shot[] shots=new Shot[ShotSlots];
        readonly Vector3[,] trails=new Vector3[ContactSlots,History];readonly int[] trailCount=new int[ContactSlots];
        readonly float[] lastContact=new float[ContactSlots],traceWidth=new float[ContactSlots];
        readonly RaycastHit[] groundHits=new RaycastHit[12];
        EnemyActor actor;WeaponWorld world;EnemyAbilityGeometry3D geo;Mesh mesh;MeshRenderer view;MaterialPropertyBlock properties;
        Transform clarityPlayer; Material creatureMaterial;
        Material material;EnemyAttackVfxProfile profile;ulong observed;bool attacking;float sampled,nextGround;int cursor;
        public int VertexCount=>mesh!=null?mesh.vertexCount:0;
        public bool Overflowed=>geo!=null&&geo.Overflowed;
        public int AcceptedContacts{get;private set;}
        public int GroundReactions{get;private set;}
        public bool Visible=>view!=null&&view.enabled;
        public EnemyAttackVfxProfile Profile=>profile;
        public void Configure(EnemyActor owner,WeaponWorld shared)
        {
            actor=owner;world=shared;ForestIdentity(owner.Definition.Id);var arena=owner.Arena!=null?owner.Arena:shared.GetComponent<ArenaDirector>();clarityPlayer=arena!=null?arena.Player.transform:null;world.Offered+=Offered;world.SurfaceImpacted+=Surface;world.SourceCancelled+=Cancelled;world.TransientsCleared+=Clear;world.ProjectileVisualChanged+=Projectile;
            actor.Vitals.Died+=Clear;actor.Attack.Executed+=Executed;for(int i=0;i<ShotSlots;i++)shots[i]=new Shot();
        }
        readonly System.Collections.Generic.Dictionary<EnemyAttackDefinition,EnemyAttackVfxProfile> profiles=
            new System.Collections.Generic.Dictionary<EnemyAttackDefinition,EnemyAttackVfxProfile>();
        EnemyAttackVfxProfile ReadProfile(EnemyAttackDefinition attack)
        {
            if(attack==null) return profile;
            if(!profiles.TryGetValue(attack,out var value))
            {
                value=EnemyAttackVfxProfile.For(actor.Definition.Id,attack);
                profiles.Add(attack,value);
            }
            return value;
        }
        void Executed(EnemyAttackController a)
        {
            profile=ReadProfile(a.Current);ReleaseForest(a);
            if(!isActiveAndEnabled || !actor.Vitals.Alive || a.Current==null || a.Current.Delivery!=EnemyDelivery.GroundBurst)return;
            for(int i=0;i<a.Current.GroundZones;i++)if((a.GroundZoneMask&(1<<i))!=0)
            {SpawnBurst(EnemyAbilityGeometry.Center(a.Current,a.LockedPoint,a.LockedDirection,i),Vector3.up,profile,Mathf.Min(.95f,a.Current.BurstRadius*.5f),a.AttackId,false,true);}
        }
        void Ensure()
        {
            if(mesh!=null)return;material=Resources.Load<Material>("EnemyAttackArt_v001/Filament");
            if(material==null)throw new System.InvalidOperationException("Enemy attack art material missing");
            mesh=new Mesh{name="Enemy semantic trails and contacts / pooled"};mesh.MarkDynamic();geo=new EnemyAbilityGeometry3D(transform);properties=new MaterialPropertyBlock();
            var root=new GameObject("Attack material response 3D");root.layer=gameObject.layer;root.transform.SetParent(transform,false);root.AddComponent<MeshFilter>().sharedMesh=mesh;view=root.AddComponent<MeshRenderer>();view.sharedMaterials=new[]{material,material};view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;
        }
        void Projectile(GameObject visual,DamageHit hit,WeaponKind kind,bool active)
        {
            if(!isActiveAndEnabled||actor==null||!actor.Vitals.Alive||hit.Source!=gameObject||visual==null)return;
            for(int i=0;i<ShotSlots;i++)if(shots[i].view==visual&&shots[i].id==hit.AttackId)
            {if(!active){shots[i].ended=Time.time;shots[i].view=null;}return;}
            if(!active||!isActiveAndEnabled||actor==null||!actor.Vitals.Alive)return;
            foreach(var shot in shots)if(shot.view==null){shot.view=visual;shot.id=hit.AttackId;shot.profile=ReadProfile(actor.Attack.Current);shot.count=0;shot.sampled=Time.time;shot.head=visual.transform.position;return;}
        }
        void Cancelled(GameObject source){if(source==gameObject)Clear();}
        void Surface(DamageHit hit,WeaponKind weapon)
        {
            if(!isActiveAndEnabled||actor==null||!actor.Vitals.Alive||hit.Source!=gameObject)return;
            foreach(var shot in shots)
                if(shot.view!=null&&shot.id==hit.AttackId){SpawnBurst(hit.Point,-hit.Direction,shot.profile,.55f,hit.AttackId,false);break;}
        }
        void Offered(IDamageReceiver receiver,DamageHit hit,bool accepted)
        {
            if(!isActiveAndEnabled||actor==null||hit.Source!=gameObject||!actor.Vitals.Alive||Time.timeScale<=0)return;
            var p=actor.Attack.Current!=null&&actor.Attack.AttackId==hit.AttackId?ReadProfile(actor.Attack.Current):profile;foreach(var s in shots)if(s.view!=null&&s.id==hit.AttackId){p=s.profile;break;}
            if(accepted)AcceptedContacts++;
            SpawnBurst(hit.Point,-hit.Direction,p,Mathf.Clamp(actor.Definition.Height*.38f,.65f,1.6f),hit.AttackId,!accepted);
        }
        void SpawnBurst(Vector3 point,Vector3 normal,EnemyAttackVfxProfile p,float scale,ulong id,bool guard,bool terrainOnly=false)
        {
            // Multiple colliders/overlapping contact volumes must not multiply an impact flash.
            for(int i=0;i<BurstSlots;i++)if(bursts[i].used&&bursts[i].id==id&&bursts[i].guard==guard&&bursts[i].terrainOnly==terrainOnly&&Time.time-bursts[i].began<.11f&&Vector3.SqrMagnitude(point-bursts[i].point)<.6f)return;
            var burst=new Burst{terrainOnly=terrainOnly,point=point,normal=normal.sqrMagnitude>.01f?normal.normalized:Vector3.up,began=Time.time,scale=scale,profile=p,id=id,used=true,guard=guard};
            if(terrainOnly||!guard&&(p.gesture==AttackVfxGesture.Slam||p.gesture==AttackVfxGesture.Charge||p.gesture==AttackVfxGesture.Bloom))
            {
                int count=Physics.RaycastNonAlloc(point+Vector3.up*1.8f,Vector3.down,groundHits,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float nearest=float.PositiveInfinity;
                for(int i=0;i<count;i++)
                {
                    var h=groundHits[i];
                    if(h.distance>=nearest||h.normal.y<.55f||Edrath.Weapons.WeaponCollisionQueries.Receiver(h.collider)!=null)continue;
                    nearest=h.distance;burst.hasGround=true;burst.ground=h.point+h.normal*.045f;
                }
            }
            if(terrainOnly){if(!burst.hasGround){return;}burst.point=burst.ground;GroundReactions++;}
            Scatter(burst.point,burst.normal*1.25f,guard?10:terrainOnly?20:32,guard?1.35f:2.4f,guard);
            bursts[cursor]=burst;cursor=(cursor+1)%BurstSlots;
        }
        void LateUpdate()
        {
            if(actor==null||!actor.Vitals.Alive){Clear();return;}if(Time.timeScale<=0)return;
            if(clarityPlayer!=null&&actor.Definition.Id.StartsWith("xalkora:"))
            {
                if(creatureMaterial==null)
                {
                    var presentation=GetComponent<EnemyPresentation>();
                    if(presentation!=null&&presentation.BodyRenderer!=null)creatureMaterial=presentation.BodyRenderer.sharedMaterial;
                }
                if(creatureMaterial!=null&&creatureMaterial.HasProperty("_ClarityFocus"))
                {
                    var bodyFocus=clarityPlayer.position+Vector3.up*.95f;
                    creatureMaterial.SetVector("_ClarityFocus",new Vector4(bodyFocus.x,bodyFocus.y,bodyFocus.z,1));
                }
            }
            var attack=actor.Attack;bool running=attack.Current!=null&&attack.Stage!=EnemyAttackStage.Idle;
            if(running&&attack.AttackId!=observed){observed=attack.AttackId;profile=ReadProfile(attack.Current);ResetTrails();nextGround=0;}
            if(attacking&&!running&&attack.Current!=null&&attack.Elapsed<attack.Current.Windup+attack.Current.ActiveSeconds+attack.Current.Recovery-.025f){Clear();return;}
            attacking=running;
            bool remains=running||ForestParticles>0;foreach(var b in bursts)remains|=b.used;foreach(var s in shots)remains|=s.view!=null||s.count>0;
            if(!remains){if(veil!=null)veil.enabled=false;if(view!=null)view.enabled=false;return;}Ensure();geo.Clear();
            if(running)
            {
                float p=attack.Stage==EnemyAttackStage.Windup?Mathf.Clamp01(attack.Elapsed/attack.Current.Windup):1;
                if(attack.Stage==EnemyAttackStage.Windup)Prepare(p);
                if(attack.Stage==EnemyAttackStage.Active)Active();
                
            }
            for(int i=0;i<ContactSlots;i++)if(trailCount[i]>0)
            {
                float opacity=1-(Time.time-lastContact[i])/.21f;
                if(opacity<=0)trailCount[i]=0;
                else DrawTrace(i,traceWidth[i],opacity);
            }
            foreach(var s in shots)if(s.view!=null||s.count>0)DrawShot(s);
            for(int k=0;k<BurstSlots;k++){int i=(cursor+BurstSlots-1-k)%BurstSlots;if(!bursts[i].used)continue;float age=Time.time-bursts[i].began;if(age>1.15f)bursts[i].used=false;else DrawBurst(bursts[i],age);}
            geo.Apply(mesh);properties.SetFloat("_Clock",Time.time);
            Vector3 focus=clarityPlayer!=null?clarityPlayer.position+Vector3.up*.95f:Vector3.zero;
            properties.SetVector("_ClarityFocus",new Vector4(focus.x,focus.y,focus.z,clarityPlayer!=null?1:0));view.SetPropertyBlock(properties);view.enabled=geo.VertexCount>0;ForestFrame(attack,running);
        }
        void ResetTrails(){for(int i=0;i<ContactSlots;i++)trailCount[i]=0;sampled=-1;}
        public void Clear(){ResetForest();ResetTrails();for(int i=0;i<BurstSlots;i++)bursts[i].used=false;foreach(var s in shots)if(s!=null){s.view=null;s.count=0;}if(view!=null)view.enabled=false;attacking=false;}
        void OnDisable()=>Clear();
        void OnDestroy(){Clear();if(world!=null){world.Offered-=Offered;world.SurfaceImpacted-=Surface;world.SourceCancelled-=Cancelled;world.TransientsCleared-=Clear;world.ProjectileVisualChanged-=Projectile;}if(actor!=null&&actor.Vitals!=null){actor.Vitals.Died-=Clear;actor.Attack.Executed-=Executed;}if(grains!=null)Destroy(grains);if(mesh!=null)Destroy(mesh);}
    }
}
