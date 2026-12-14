using System;
using System.Collections;
using Edrath.Character;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Inventory
{
    public static class PhaseSixScenes { public const string Demo="Assets/Scenes/Phase6InventoryDemo.unity"; }
    [DisallowMultipleComponent,RequireComponent(typeof(WeaponCombat),typeof(CharacterVitals))]
    public sealed class InventoryRuntimeBinding:MonoBehaviour
    {
        CharacterVitals vitals;WeaponCombat combat;bool campaign,bound;
        public InventorySession Session{get;private set;}
        public InventoryUseController Use{get;private set;}
        public float StaminaCostMultiplier=>Session==null?1:1-.005f*Session.Attribute(1)-(Session.IsWorn("relic.ancient")?.04f:0);
        public float ManaCostMultiplier=>Session==null?1:1-.005f*Session.Attribute(3)-(Session.IsWorn("relic.bud")?.04f:0);
        public float DetectionMultiplier=>Session!=null&&Session.Hidden ? .5f : 1;
        public float DamageMultiplier(bool magic)=>1+(!magic&&Session!=null?.01f*Session.WornValue(GearSlot.Gloves):0)+.02f*(Session?.Attribute(magic?3:2)??0)+(!magic&&Session!=null&&Session.IsWorn("gear.gloves")?.03f:0);
        readonly Collider[] aimCandidates=new Collider[32];
        public Vector3 ResolveAim(Vector3 original,Vector3 origin,float range)
        {
            if(Session==null||!Session.Focused)return original;float best=Mathf.Cos(6*Mathf.Deg2Rad);Vector3 result=original;
            int count=Physics.OverlapSphereNonAlloc(origin,range,aimCandidates,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){var receiver=WeaponCollisionQueries.Receiver(aimCandidates[i]);if(receiver==null||!receiver.Alive||receiver.Team==vitals.Team)continue;Vector3 direction=Vector3.ProjectOnPlane(aimCandidates[i].bounds.center-origin,Vector3.up).normalized;float score=Vector3.Dot(original,direction);if(score>best&&WeaponCollisionQueries.ClearOfSolids(origin,aimCandidates[i].bounds.center,gameObject,Physics.DefaultRaycastLayers)){best=score;result=direction;}}return result;
        }
        public void Configure(InventorySaveState saved,bool isCampaign)
        {
            Release();vitals=GetComponent<CharacterVitals>();combat=GetComponent<WeaponCombat>();campaign=isCampaign;
            Session=new InventorySession(k=>combat.Progression.Material(k),d=>combat.Progression.TryExchangeMaterials(d),saved??new InventorySaveState());
            if(isCampaign && Bootstrap.Instance!=null)Session.BindCampaignCurve(Bootstrap.Instance.Difficulty);
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))if(combat.Known(kind)&&Session.Count(WeaponId(kind))==0)Session.Acquire(WeaponId(kind),1);
            Use=GetComponent<InventoryUseController>();if(Use==null)Use=gameObject.AddComponent<InventoryUseController>();Use.Configure(Session);Use.InCombat=()=>Time.time-lastCombat<6;
            Connect();(GetComponent<Edrath.UI.PlayerExperienceNotices>()??gameObject.AddComponent<Edrath.UI.PlayerExperienceNotices>()).Bind(this);
        }
        float lastCombat=float.NegativeInfinity;
        public void MarkCombat()=>lastCombat=Time.time;
        float veilUntil,rootUntil,nextRoot;
        void Veil(DamageHit hit,float now){if(Session.ForestSet>=4)veilUntil=Time.time+2;}
        void Damaged(DamageHit hit,float amount){
            MarkCombat();
            if(vitals.Health.Fraction<=.30f&&Time.time>=nextRoot&&Session.ForestSet>=5){
                rootUntil=Time.time+4;nextRoot=Time.time+40;
            }
        }
        void Released(WeaponCombat source)=>MarkCombat();
        public static string WeaponId(WeaponKind kind)=>"weapon."+kind.ToString().ToLowerInvariant();
        void OnEnable(){if(Session!=null)Connect();}
        void Connect(){if(bound)return;bound=true;vitals.Equipment=this;Session.Changed+=Refresh;vitals.Damaged+=Damaged;vitals.Avoided+=Veil;combat.AttackReleased+=Released;Refresh();}
        void Refresh()
        {
            GetComponent<Edrath.Character.CharacterAppearance>()?.Dress(Session.OutfitStyle);
            var sockets=GetComponentInChildren<Edrath.Weapons.WeaponHandSockets>(true);
            if(sockets!=null&&sockets.WeaponRenderer!=null)sockets.WeaponRenderer.color=Session.WeaponFinish switch{1=>new Color(.53f,1,.77f),2=>new Color(1,.69f,.47f),3=>new Color(.84f,.58f,1),_=>Color.white};
            // Equipment never modifies the appearance selected by the player.
            vitals.Health.SetMaximum((vitals.Profile.MaximumHealth+3*Session.Attribute(0)+Session.HealthBonus)*(Session.ForestSet>=2?1.1f:1));
            vitals.Stamina.SetMaximum(vitals.Profile.MaximumStamina+2*Session.Attribute(1)+Session.StaminaBonus);
            vitals.Mana.SetMaximum(vitals.Profile.MaximumMana+2*Session.Attribute(3)+Session.ManaBonus);
            if(campaign&&Bootstrap.Instance!=null&&!Bootstrap.Instance.InCombatDemo)Bootstrap.Instance.SetInventory(Session.Capture());
        }
        public float Incoming(DamageHit hit,float amount)
        {
            if(!isActiveAndEnabled||Session==null)return amount;
            if(Time.time<rootUntil&&Session.ForestSet>=5)amount*=.5f;else if(Time.time<veilUntil&&Session.ForestSet>=4)amount*=.75f;
            if((hit.Kind&DamageKind.Physical)!=0)amount*=1-.01f*Session.PhysicalGuard;
            if(Session.Thermal&&(hit.Kind&(DamageKind.Cold|DamageKind.Heat))!=0)amount*=.5f;
            return amount;
        }
        public bool EquipWeapon(WeaponKind kind)
        {
            if(Session.Count(WeaponId(kind))<=0||Time.timeScale<=0||!vitals.Alive)return false;
            combat.UnlockForTraining(kind);return combat.TryEquip(kind);
        }
        void Release()
        {
            if(!bound)return;Session.Changed-=Refresh;vitals.Damaged-=Damaged;vitals.Avoided-=Veil;combat.AttackReleased-=Released;
            if(vitals.Equipment==this){vitals.Equipment=null;vitals.Health.SetMaximum(vitals.Profile.MaximumHealth);vitals.Stamina.SetMaximum(vitals.Profile.MaximumStamina);vitals.Mana.SetMaximum(vitals.Profile.MaximumMana);}bound=false;
        }
        void OnDisable()=>Release();
    }
    public sealed class InventorySceneAdapter:MonoBehaviour
    {
        Bootstrap boot;
        public void Initialize(Bootstrap owner){boot=owner;boot.Scenes.ContentChanged+=Changed;}
        void Changed(){if(boot.Scenes.CurrentContentPath==Edrath.Core.PhaseOneScenes.PrototypeRoom)StartCoroutine(Bind());}
        IEnumerator Bind()
        {
            yield return null;if(boot==null||boot.Scenes.CurrentContentPath!=Edrath.Core.PhaseOneScenes.PrototypeRoom)yield break;
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(Edrath.Core.PhaseOneScenes.PrototypeRoom);
            ProtagonistController player=null;foreach(var root in scene.GetRootGameObjects()){player=root.GetComponentInChildren<ProtagonistController>();if(player!=null)break;}
            if(player==null)yield break;var binding=player.GetComponent<InventoryRuntimeBinding>();if(binding==null)binding=player.gameObject.AddComponent<InventoryRuntimeBinding>();binding.Configure(boot.InventoryState,true);
            InventoryPanel.Create(binding);
        }
        void OnDestroy(){if(boot!=null&&boot.Scenes!=null)boot.Scenes.ContentChanged-=Changed;}
    }
}
