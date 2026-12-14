using Edrath.Character;
using Edrath.Inventory;
using Edrath.Weapons;
using UnityEngine;
namespace Edrath.Phase6
{
    public enum ResourceSourceKind{Chest,Mineral,Plant,Quest,Merchant,Workbench,Blacksmith,Sign}
    public sealed class InventoryWorldSource:MonoBehaviour
    {
        public string PersistentId,Label;
        public bool ShopClosed{get;set;}
        public string ReadText;
        public int ReadCount{get;private set;}
        public ResourceSourceKind Kind;
        public ItemStack[] Grants=System.Array.Empty<ItemStack>();
        public int Experience,Continent=1;
        public bool OneTime;
        public string RequiredQuest;
        bool QuestAvailable(InventoryRuntimeBinding actor)=>string.IsNullOrEmpty(RequiredQuest)||actor.Session.QuestAccepted(RequiredQuest)&&!actor.Session.QuestComplete(RequiredQuest);
        [Min(.1f)]public float RegenerationSeconds=30;
        public bool Exhausted(InventoryRuntimeBinding actor)=>!QuestAvailable(actor)||OneTime&&actor.Session.HasClaimed(PersistentId)||(Kind==ResourceSourceKind.Mineral||Kind==ResourceSourceKind.Plant)&&actor.Session.GatherRemaining(PersistentId)>0;
        readonly RaycastHit[] sight=new RaycastHit[32];
        readonly Collider[] origins=new Collider[16];
        public bool InReach(InventoryRuntimeBinding actor)
            =>isActiveAndEnabled&&actor!=null&&QuestAvailable(actor)&&(!OneTime||!actor.Session.HasClaimed(PersistentId))&&actor.Session.Continent==Continent&&Time.timeScale>0&&actor.GetComponent<CharacterVitals>().Alive&&(actor.transform.position-transform.position).sqrMagnitude<=2.4f*2.4f&&VisibleFrom(actor);
        bool VisibleFrom(InventoryRuntimeBinding actor)
        {
            Vector3 from=actor.transform.position+Vector3.up,delta=transform.position+Vector3.up*.6f-from;
            int overlapCount=Physics.OverlapSphereNonAlloc(from,.01f,origins,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);var overlaps=overlapCount==origins.Length?Physics.OverlapSphere(from,.01f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):origins;if(overlaps!=origins)overlapCount=overlaps.Length;for(int i=0;i<overlapCount;i++)if(Blocks(overlaps[i],actor))return false;
            int count=Physics.RaycastNonAlloc(from,delta.normalized,sight,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            var hits=count==sight.Length?Physics.RaycastAll(from,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore):sight;
            if(hits!=sight)count=hits.Length;
            for(int i=0;i<count;i++)if(Blocks(hits[i].collider,actor))return false;return true;
        }
        bool Blocks(Collider hit,InventoryRuntimeBinding actor)=>!hit.transform.IsChildOf(transform)&&!WeaponCollisionQueries.IsOwner(hit,actor.gameObject)&&WeaponCollisionQueries.Receiver(hit)==null;
        public bool TryCollect(InventoryRuntimeBinding actor)
        {
            if(!InReach(actor)||Kind>=ResourceSourceKind.Merchant||Kind==ResourceSourceKind.Chest)return false;
            foreach(var item in Grants)if(!ItemCatalogue.Exists(item.id)||ItemCatalogue.Get(item.id).Continent!=0&&ItemCatalogue.Get(item.id).Continent!=Continent)return false;
            if(Kind==ResourceSourceKind.Mineral||Kind==ResourceSourceKind.Plant)return OneTime?actor.Session.Claim(PersistentId,Experience,Grants):actor.Session.Gather(PersistentId,Experience,Grants,RegenerationSeconds);
            if(Kind==ResourceSourceKind.Quest&&!actor.Session.QuestAccepted("trial:legendary-certification"))return false;
            return actor.Session.Claim(PersistentId,Experience,Grants);
        }
        public bool TryRead(InventoryRuntimeBinding actor,out string text)
        {
            text=null;
            if(Kind!=ResourceSourceKind.Sign||string.IsNullOrWhiteSpace(ReadText)||!InReach(actor))return false;
            text=ReadText;ReadCount++;return true;
        }
    }
}
