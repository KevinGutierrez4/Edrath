using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Enemies
{
    [DisallowMultipleComponent]
    public sealed class AttackStatusIdentityVfx:MonoBehaviour
    {
        public const int ActiveLimit=12;
        static int activeCount;
        EnemyActor actor;CombatStatusReceiver status;Mesh mesh;MeshRenderer view;Material material;
        readonly EnemyAbilityGeometry3D builder=new EnemyAbilityGeometry3D();
        float until=float.NegativeInfinity,began;int identity;bool reserved;
        public bool Visible=>view!=null&&view.enabled;
        public int VertexCount=>mesh!=null?mesh.vertexCount:0;
        public float ShaderClock=>material!=null?material.GetFloat("_Clock"):0;
        public Mesh SpatialMesh=>mesh;
        public static int ActiveCount=>activeCount;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetBudget()=>activeCount=0;
        public void Configure(EnemyActor owner)
        {actor=owner;owner.Attack.Executed+=Attack;}
        public void Configure(CombatStatusReceiver receiver)
        {if(status==receiver)return;if(status!=null){status.StatusApplied-=Applied;status.StatusCleared-=Stop;}status=receiver;receiver.StatusApplied+=Applied;receiver.StatusCleared+=Stop;}
        void Ensure()
        {
            if(mesh!=null)return;
            var shader=Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus");if(shader==null)return;
            var library=Resources.Load<AttackIdentityLibrary>("AttackIdentity_v001/Library");
            mesh=library!=null&&identity<library.Models.Length&&library.Models[identity]!=null?Instantiate(library.Models[identity]):new Mesh();mesh.name="Live status solid";mesh.MarkDynamic();material=RepertoireSurface.Create(EnemyAbilityCatalogue.Ids[Mathf.Clamp(identity,0,EnemyAbilityCatalogue.Ids.Length-1)]);
            var go=new GameObject("Spatial status geometry - no billboard");go.layer=gameObject.layer;go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;view=go.AddComponent<MeshRenderer>();view.sharedMaterials=new[]{material,material};view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;view.enabled=false;
        }
        void Attack(EnemyAttackController attack)
        {if(attack.Current==null||attack.Current.Affliction==EnemyAffliction.None||attack.Current.Delivery==EnemyDelivery.StatusPulse)return;Play(actor.Definition.Id,attack.Current.Delivery==EnemyDelivery.Choreography?attack.Current.ActiveSeconds:1.1f);}
        void Applied(CombatStatusReceiver receiver)
        {if(EnemyAbilityCatalogue.Supported(receiver.LastIdentity))Play(receiver.LastIdentity,receiver.Frozen?1.2f:1.6f);}
        public void Play(string id,float seconds)
        {
            if(Time.timeScale<=0||!isActiveAndEnabled)return;
            int index=System.Array.IndexOf(EnemyAbilityCatalogue.Ids,id);if(index<0||(!reserved&&activeCount>=ActiveLimit))return;
            identity=index;Ensure();if(view==null)return;
            if(!reserved){reserved=true;activeCount++;}began=Time.time;until=began+seconds;
            if(actor!=null){view.transform.localPosition=Vector3.zero;var forward=actor.Attack.LockedDirection;view.transform.rotation=Quaternion.LookRotation(forward.sqrMagnitude>.001f?forward:actor.transform.forward);view.transform.localScale=Vector3.one;}
            else {view.transform.localPosition=Vector3.zero;view.transform.localRotation=Quaternion.identity;view.transform.localScale=Vector3.one*.65f;}
            view.enabled=true;Draw(0);
        }
        void Draw(float p)
        {var color=ColorFor(identity);EnemyStatusGeometry3D.Build(builder,identity,p,color);builder.Apply(mesh);material.SetFloat("_Clock",Time.time);material.SetFloat("_Pattern",identity);}
        public void Preview(string id,float phase,Vector3 at,Vector3 forward,float scale=1)
        {Ensure();if(view==null)return;identity=System.Array.IndexOf(EnemyAbilityCatalogue.Ids,id);if(identity<0)return;view.transform.SetPositionAndRotation(at,Quaternion.LookRotation(forward));view.transform.localScale=Vector3.one*scale;view.enabled=true;Draw(Mathf.Clamp01(phase));}
        public void HidePreview(){if(!reserved&&view!=null)view.enabled=false;}
        public static Color ColorFor(int i)
        {return i>=10?Color.Lerp(new Color(.35f,.8f,1,.9f),new Color(.65f,.5f,1,.9f),(i%4)/5f):i==2||i==8?new Color(.65f,.4f,.8f,.8f):i==5?new Color(1,.65f,.15f,.9f):i==7?new Color(.85f,.7f,.95f,.85f):new Color(.7f,.65f,.3f,.9f);}
        void LateUpdate()
        {
            if(!reserved)return;
            if(Time.time>=until||(actor!=null&&!actor.Vitals.Alive)||(status!=null&&!status.GetComponent<Edrath.Character.CharacterVitals>().Alive)){Stop();return;}
            if(Time.timeScale<=0)return;Draw(Mathf.Clamp01((Time.time-began)/(until-began)));
        }
        public void Stop(){if(view!=null)view.enabled=false;if(reserved){reserved=false;activeCount=Mathf.Max(0,activeCount-1);}until=float.NegativeInfinity;}
        void OnDisable()=>Stop();
        void OnDestroy()
        {Stop();if(actor!=null&&actor.Attack!=null)actor.Attack.Executed-=Attack;if(status!=null){status.StatusApplied-=Applied;status.StatusCleared-=Stop;}if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
