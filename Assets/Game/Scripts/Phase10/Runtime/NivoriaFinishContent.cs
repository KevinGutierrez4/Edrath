using System;
using System.Collections.Generic;
using Edrath.Enemies;
using Edrath.Inventory;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        readonly EnemyActor[] familyActors=new EnemyActor[5];readonly GameObject[] familyLoot=new GameObject[5],cacheViews=new GameObject[4],shortcutDoors=new GameObject[4];
        readonly List<EnemyActor> regionalRoster=new List<EnemyActor>();float nextRegionalAttack,priestCooldown,priestChannel;
        public IReadOnlyList<EnemyActor> RegionalEnemies=>regionalRoster;
        public EnemyActor FamilyEnemy(int kind)=>kind==5?wolf:familyActors[kind];
        public static Vector3 FamilyPoint(int kind)=>kind==1?GalleryOrigin+NivoriaSpatialPlans.Get(0).Room("hold1").position+new Vector3(9,.05f,0):Origin+Edrath.Exploration.NivoriaAtlasLayout.FromUV(new[]{new Vector2(.70f,.45f),Vector2.zero,new Vector2(.28f,.68f),new Vector2(.70f,.75f),new Vector2(.45f,.62f)}[kind],.05f);
        public static Vector3 SecondaryHearth(int checkpoint)=>Origin+Edrath.Exploration.NivoriaAtlasLayout.Hearth(checkpoint);
        Vector3 RestoredExterior=>state.checkpoint==2||state.checkpoint==3?SecondaryHearth(state.checkpoint):state.checkpoint==1?Shelter:Arrival;
        bool SecondaryWarmth=>Near(SecondaryHearth(2),5)||Near(SecondaryHearth(3),5);
        public static Vector3 CachePoint(int id)=>DungeonInteriorOrigin(id)+NivoriaSpatialPlans.CachePoint(id);
        int ActiveCache=>state.dungeon>0?state.dungeon:state.galleryInside?0:-1;
        public void RegisterRegionalEnemy(EnemyActor enemy)
        {
            if(regionalRoster.Contains(enemy))return;regionalRoster.Add(enemy);enemy.Attack.Permission=a=>CanRegionalBegin(enemy);enemy.Attack.Executed+=RegionalExecuted;
        }
        bool CanRegionalBegin(EnemyActor enemy)
        {
            if(Time.time<nextRegionalAttack)return false;
            foreach(var other in regionalRoster)if(other!=null&&other!=enemy&&other.isActiveAndEnabled&&other.Vitals.Alive&&Vector3.Distance(other.transform.position,enemy.transform.position)<18&&(other.Attack.Stage==EnemyAttackStage.Windup||other.Attack.Stage==EnemyAttackStage.Active||other.Brain.State==EnemyState.PhaseTransition))return false;return true;
        }
        EnemyActor NearestRegionalThreat(EnemyActor fallback){EnemyActor nearest=fallback!=null&&fallback.isActiveAndEnabled&&fallback.Vitals.Alive?fallback:null;float distance=nearest==null?16:Vector3.Distance(nearest.transform.position,transform.position);foreach(var candidate in regionalRoster)if(candidate!=null&&candidate.isActiveAndEnabled&&candidate.Vitals.Alive){float d=Vector3.Distance(candidate.transform.position,transform.position);if(d<distance){nearest=candidate;distance=d;}}return nearest;}
        void RegionalExecuted(EnemyAttackController attack)=>nextRegionalAttack=Time.time+.4f;
        void BuildFinishContent()
        {
            if(IncludeZone(-1)){landscape.FinishExterior();
            for(int checkpoint=2;checkpoint<=3;checkpoint++){landscape.Shelter(SecondaryHearth(checkpoint)-Origin);Sign("Refugio glacial · descansar y guardar",SecondaryHearth(checkpoint)-Origin+Vector3.up*2.8f);}
            }
            for(int i=0;i<5;i++){if(!(i==1?IncludeZone(0):IncludeZone(-1)))continue;var point=FamilyPoint(i)-Origin;point.y=NivoriaLandscape.Height(point.x,point.z);if(i==1)point.y=0;familyLoot[i]=landscape.Crystal("RegionalRemains_"+i,point+Vector3.up*.25f,.22f,landscape.Ice);if(i==1)familyLoot[i].transform.SetParent(gallery.transform,true);}
            for(int id=0;id<4;id++){
                if(!IncludeZone(id))continue;Transform parent=id==0?gallery.transform:regionalRooms[id-1].transform;int first=sector.transform.childCount;
                if(id>0)landscape.SpatialDressing(RegionalOrigin(id)-Origin,id);
                var p=CachePoint(id)-Origin;cacheViews[id]=landscape.Cache(p);landscape.Brazier(p+Vector3.forward*4);
                if(id==1||id==3)shortcutDoors[id]=landscape.SpatialReturnSeal(RegionalOrigin(id)-Origin,id);
                Sign("Depósito: suministros o calor · una elección",p+new Vector3(0,2.8f,2));
                for(int i=sector.transform.childCount-1;i>=first;i--)sector.transform.GetChild(i).SetParent(parent,true);
            }
        }
        string FinishPrompt
        {
            get{
                int id=ActiveCache;if(id>=0&&NivoriaFinishRules.Choice(state.cacheChoices,id)==0){if(Near(CachePoint(id),2.5f))return "Reclamar suministros del depósito (consume el hallazgo)";if(Near(CachePoint(id)+Vector3.forward*4,2.5f))return "Recuperar calor y 15 PV (consume el hallazgo)";}
                for(int i=0;i<5;i++)if((id==0?i==1:id<0&&i!=1)&&(state.familyDefeatedMask&(1<<i))!=0&&!World.Host.Actor.Session.HasClaimed("campaign:f10:family:"+i)&&Near(FamilyPoint(i)))return "Recoger restos de "+NivoriaFamilies.Names[i];
                return null;
            }
        }
        bool InteractFinish()
        {
            int id=ActiveCache;if(id>=0&&NivoriaFinishRules.Choice(state.cacheChoices,id)==0){bool loot=Near(CachePoint(id),2.5f),warm=Near(CachePoint(id)+Vector3.forward*4,2.5f);if(loot||warm){if(loot&&id==0&&(state.familyDefeatedMask&2)==0){World.SetNotice("El Espectro Glacial protege estos suministros. Puedes elegir el brasero sin combatir.");return true;}if(loot&&id==2&&state.anchorsMask!=7){World.SetNotice("Estabiliza los tres anclajes para liberar los suministros.");return true;}var bag=World.Host.Actor.Session;string key="campaign:f10:cache:"+id;if(!bag.HasClaimed(key)&&!bag.Claim(key,loot?250:0,loot?new[]{new ItemStack("material.region.2",2),new ItemStack("material.coins",35)}:Array.Empty<ItemStack>())){World.SetNotice("Libera espacio para los suministros.");return true;}state.cacheChoices=NivoriaFinishRules.Choose(state.cacheChoices,id,loot?1:2);if(warm){state.cold=0;vitals.Health.Restore(15);}World.SetNotice(loot?"Suministros recuperados. El depósito queda vacío.":"Calor recuperado. Has utilizado el hallazgo como combustible.");SynchronizeFinish();return true;}}
            for(int i=0;i<5;i++)if((id==0?i==1:id<0&&i!=1)&&(state.familyDefeatedMask&(1<<i))!=0&&Near(FamilyPoint(i))){ClaimFamily(i);return true;}return false;
        }
        void SynchronizeFinish()
        {
            if(landscape==null)return;
            for(int i=0;i<5;i++){
                bool here=state.dungeon==0&&(i==1?state.galleryInside:!state.galleryInside),dead=(state.familyDefeatedMask&(1<<i))!=0;
                if(here&&!dead&&familyActors[i]==null){var profile=NivoriaFamilies.Profile(i);additionalProfiles.Add(profile);familyActors[i]=NivoriaRegionalActors.Spawn(profile,i==1?gallery.transform:sector.transform,FamilyPoint(i),World.Host.Arena,(ulong)(120000+i));}
                if(familyActors[i]!=null)familyActors[i].gameObject.SetActive(here&&(!dead||Time.time-familyActors[i].DeathAt<.85f));
                if(familyLoot[i]!=null)familyLoot[i].SetActive(here&&dead&&!World.Host.Actor.Session.HasClaimed("campaign:f10:family:"+i));
            }
            for(int id=0;id<4;id++){if(cacheViews[id]!=null)cacheViews[id].GetComponent<NivoriaCacheView>().Open=NivoriaFinishRules.Choice(state.cacheChoices,id)!=0;if(shortcutDoors[id]!=null)shortcutDoors[id].SetActive((state.regionalSolvedMask&(1<<(id-1)))==0);}
        }
        void ClaimFamily(int kind)
        {
            var bag=World.Host.Actor.Session;string key="campaign:f10:family:"+kind;if(bag.HasClaimed(key))return;if(bag.Claim(key,NivoriaFinishRules.EarnedExperience(state,kind),new[]{new ItemStack("material.region.2",1),new ItemStack("material.coins",20)})){if(familyLoot[kind]!=null)familyLoot[kind].SetActive(false);World.SetNotice("Encuentro superado · "+NivoriaFamilies.Names[kind]);}else World.SetNotice("Los restos permanecen disponibles cuando liberes espacio.");
        }
        void TickFinish(bool active)
        {
            for(int i=0;i<5;i++){var enemy=familyActors[i];if(enemy==null)continue;if(!enemy.Vitals.Alive&&(state.familyDefeatedMask&(1<<i))==0){RecordDefeatLevel(i,enemy);state.familyDefeatedMask|=1<<i;ClaimFamily(i);SynchronizeFinish();}if(!enemy.Vitals.Alive&&Time.time-enemy.DeathAt>=.85f)enemy.gameObject.SetActive(false);enemy.Brain.enabled=active||(Time.timeScale<=0&&vitals.Alive);if(!active){enemy.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)enemy.Attack.Cancel();}}
            for(int i=0;i<3;i++)if(cryptGuards[i]!=null&&!cryptGuards[i].Vitals.Alive&&!World.Host.Actor.Session.HasClaimed("campaign:f10:crypt-guard:"+i))World.Host.Actor.Session.Claim("campaign:f10:crypt-guard:"+i,160,Array.Empty<ItemStack>());
            var priest=familyActors[4];if(priest!=null)priest.GetComponent<NivoriaRegionalPose>().SupportPreparing=priestChannel>0;if(!active)return;if(priest==null||!priest.isActiveAndEnabled||!priest.Vitals.Alive||priest.Status.Staggered){priestChannel=0;return;}priestCooldown=Mathf.Max(0,priestCooldown-Time.deltaTime);if(priestCooldown>0)return;EnemyActor ally=null;foreach(var candidate in regionalRoster)if(candidate!=null&&candidate!=priest&&candidate.isActiveAndEnabled&&candidate.Vitals.Alive&&candidate.Vitals.Health.Fraction<.8f&&Vector3.Distance(candidate.transform.position,priest.transform.position)<9){ally=candidate;break;}if(ally==null){priestChannel=0;return;}priestChannel+=Time.deltaTime;var look=priest.GetComponent<EnemyPresentation>();if(look!=null)look.BodyRenderer.color=new Color(.6f,1,.8f);if(priestChannel<1.2f)return;ally.Vitals.Health.Restore(8);EnemyVisualEffects.Get(priest,World.Host.Arena.TelegraphMaterial,Resources.Load<EnemyVisualLibrary>("EnemyVisualLibrary")).Burst(ally.Muzzle,new Color(.45f,.9f,.8f),8);priestChannel=0;priestCooldown=10;
        }
        void ResetFinishActors(){foreach(var enemy in familyActors)if(enemy!=null){enemy.gameObject.SetActive(false);Destroy(enemy.gameObject);}Array.Clear(familyActors,0,familyActors.Length);foreach(var enemy in regionalRoster)if(enemy!=null){enemy.Attack.Permission=null;enemy.Attack.Executed-=RegionalExecuted;}regionalRoster.Clear();priestChannel=priestCooldown=nextRegionalAttack=0;}
        void ApplyBalanceRevision()
        {
            if(state.balanceRevision==1)return;var bag=World.Host.Actor.Session;
            var ids=new[]{"gallery:captain","dungeon:1","dungeon:2","frost-core","quest:notes","quest:mirrors","notes:0","notes:1","notes:2","wolf"};var deltas=new[]{1420,1820,2220,2900,680,700,185,185,185,90};bool ok=true;
            for(int i=0;i<ids.Length;i++){string key="campaign:f10:"+ids[i],migration="campaign:f10:balance-revision1:"+ids[i];if(bag.HasClaimed(key)&&!bag.HasClaimed(migration)&&!bag.Claim(migration,deltas[i],Array.Empty<ItemStack>()))ok=false;}
            for(int i=0;i<3;i++)if((state.cryptSealMask&(1<<i))!=0&&!bag.HasClaimed("campaign:f10:crypt-guard:"+i))ok&=bag.Claim("campaign:f10:crypt-guard:"+i,160,Array.Empty<ItemStack>());
            if(ok)state.balanceRevision=1;
        }
    }
    public sealed class NivoriaCacheView:MonoBehaviour
    {
        public Transform Lid;public bool Open;float angle;
        void Update(){angle=Mathf.MoveTowards(angle,Open?-72:0,Time.deltaTime*120);if(Lid!=null)Lid.localRotation=Quaternion.Euler(angle,0,0);}
    }
}
