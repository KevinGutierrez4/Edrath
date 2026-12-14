using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Enemies
{
    // Owns presentation only. Manual scaled simulation matches the approved gallery and gives
    // pause, emission cutoff, capacity and pool reuse one deterministic owner.
    [DefaultExecutionOrder(500)] public sealed class CombatFxPool:MonoBehaviour
    {
        sealed class Slot
        {
            public GameObject Root,Owner;public CombatFxLibrary.Entry Entry;public ParticleSystem[] Systems;
            public bool[] Emission;public bool Active,Detached,AttackOwned,FollowOwner;public Vector3 OwnerOffset;public float Age;public int Priority,Reservation;
        }
        readonly List<Slot> slots=new List<Slot>();
        CombatFxLibrary library;int frame=-1,startedThisFrame;
        readonly Dictionary<string,CombatFxLibrary.Entry> presentationEntries=new Dictionary<string,CombatFxLibrary.Entry>();
        public int Played{get;private set;}public int Dropped{get;private set;}public int Created=>slots.Count;
        public int CacheRecycles{get;private set;}
        public int PeakParticles{get;private set;}public int PeakInstances{get;private set;}
        public int LiveParticles{get;private set;}public float SimulationClock{get;private set;}
        public int Active{get{int n=0;foreach(var s in slots)if(s.Active)n++;return n;}}
        public int Reserved{get{int n=0;foreach(var s in slots)if(s.Active)n+=s.Reservation;return n;}}
        public int Limit=>library.ParticleLimit;
        public void Configure(CombatFxLibrary data){data.Validate();library=data;foreach(var e in library.Entries)Create(e);}
        // Separate authored presentation collection; the approved asset remains the immutable
        // policy source. No replacement of an approved id, prefab or approval contract.
        public void ConfigurePresentation(CombatFxLibrary policy,CombatFxLibrary.Entry[] entries)
        {
            if(library!=null||slots.Count!=0)throw new System.InvalidOperationException("Pool already configured.");
            policy.Validate();library=policy;RegisterPresentationEntries(entries);
        }
        public void RegisterPresentationEntries(CombatFxLibrary.Entry[] entries,bool prewarm=true)
        {
            if(library==null||entries==null||entries.Length==0)throw new System.ArgumentException("Configured policy and presentation entries required.");
            var ids=new HashSet<string>();int added=0;
            foreach(var e in entries)
            {
                if(e==null||string.IsNullOrWhiteSpace(e.Id)||e.Prefab==null||e.EmissionSeconds<=0||string.IsNullOrEmpty(e.PrefabSha256)||!ids.Add(e.Id)||library.Find(e.Id)!=null)
                    throw new System.ArgumentException("Distinct authored presentation entries required.");
                if(presentationEntries.TryGetValue(e.Id,out var prior))
                {if(prior.Prefab!=e.Prefab||prior.PrefabSha256!=e.PrefabSha256||prior.EmissionSeconds!=e.EmissionSeconds)throw new System.ArgumentException("Cannot replace a registered entry.");}
                else added++;
            }
            if(library.Entries.Length+presentationEntries.Count+added>library.Entries.Length*2||prewarm&&slots.Count+added>library.Entries.Length*2)throw new System.InvalidOperationException("Existing cache budget exceeded.");
            foreach(var e in entries)if(!presentationEntries.ContainsKey(e.Id)){presentationEntries.Add(e.Id,e);if(prewarm)Create(e);}
        }
        Slot Create(CombatFxLibrary.Entry entry)
        {
            // Staging remains inactive until lifecycle scripts and automatic simulation are disabled.
            var gate=new GameObject("CombatFX_"+entry.Title);gate.SetActive(false);gate.transform.SetParent(transform,false);
            var root=Instantiate(entry.Prefab,gate.transform);var systems=root.GetComponentsInChildren<ParticleSystem>(true);
            var s=new Slot{Root=gate,Entry=entry,Systems=systems,Emission=new bool[systems.Length]};
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            foreach(var script in root.GetComponentsInChildren<MonoBehaviour>(true))if(script!=null&&script.GetType().FullName=="CartoonFX.CFXR_Effect")script.enabled=false;
            foreach(var light in root.GetComponentsInChildren<Light>(true))light.enabled=false;
            for(int i=0;i<systems.Length;i++)
            {
                var p=systems[i];var main=p.main;main.playOnAwake=false;main.stopAction=ParticleSystemStopAction.None;main.useUnscaledTime=false;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
                s.Emission[i]=p.emission.enabled;if(s.Emission[i]&&p.gameObject.activeSelf)s.Reservation+=main.maxParticles;
                p.useAutoRandomSeed=false;p.randomSeed=(uint)(1729+i*73);p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);p.Pause(false);
            }
            slots.Add(s);return s;
        }
        public bool Play(string id,Vector3 position,GameObject owner=null,int priority=1,bool detached=false,Quaternion? rotation=null,bool attackCue=false,float visualScale=1f)
            =>PlayInternal(id,position,owner,priority,detached,rotation,attackCue,false,visualScale);
        public bool PlayFollowing(string id,Vector3 position,GameObject owner,int priority=1)
            =>owner!=null&&PlayInternal(id,position,owner,priority,false,null,false,true,1f);
        bool PlayInternal(string id,Vector3 position,GameObject owner,int priority,bool detached,Quaternion? rotation,bool attackCue,bool followOwner,float visualScale)
        {
            if(library==null||Time.timeScale<=0||!float.IsFinite(position.x)||!float.IsFinite(position.y)||!float.IsFinite(position.z))return false;
            var entry=id!=null&&presentationEntries.TryGetValue(id,out var authored)?authored:library.Find(id);if(entry==null){Dropped++;return false;}
            if(frame!=Time.frameCount){frame=Time.frameCount;startedThisFrame=0;}
            if(startedThisFrame>=library.PerFrameLimit){Dropped++;return false;}
            if(Active>=library.InstanceLimit){Dropped++;return false;}
            Slot slot=null;foreach(var s in slots)if(!s.Active&&s.Entry==entry){slot=s;break;}
            if(slot==null)
            {
                if(slots.Count>=library.Entries.Length*2)
                {
                    // Preserve one cached hierarchy per entry. An inactive duplicate can
                    // give its slot to a first request without raising the cache budget.
                    Slot spare=null;foreach(var candidate in slots)
                    {
                        if(candidate.Active)continue;int copies=0;foreach(var other in slots)if(other.Entry==candidate.Entry)copies++;
                        if(copies>1&&(spare==null||candidate.Age>spare.Age))spare=candidate;
                    }
                    if(spare==null){Dropped++;return false;}
                    slots.Remove(spare);Destroy(spare.Root);CacheRecycles++;
                }
                slot=Create(entry);
            }
            if(slot.Reservation>library.ParticleLimit){Dropped++;return false;}
            while(Reserved+slot.Reservation>library.ParticleLimit)
            {
                Slot victim=null;foreach(var s in slots)if(s.Active&&s.Priority<priority&&(victim==null||s.Priority<victim.Priority||s.Age>victim.Age))victim=s;
                if(victim==null){Dropped++;return false;}Release(victim);Dropped++;
            }
            slot.Owner=owner;slot.Detached=detached;slot.AttackOwned=attackCue;slot.Priority=priority;slot.Age=0;slot.Active=true;
            slot.FollowOwner=followOwner;slot.OwnerOffset=owner!=null?position-owner.transform.position:Vector3.zero;
            slot.Root.transform.localScale=Vector3.one*visualScale;
            slot.Root.transform.SetPositionAndRotation(position,rotation??Quaternion.identity);slot.Root.SetActive(true);
            for(int i=0;i<slot.Systems.Length;i++)
            {
                var p=slot.Systems[i];var emission=p.emission;emission.enabled=slot.Emission[i];
                p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);p.Simulate(0,false,true,false);p.Pause(false);
            }
            startedThisFrame++;Played++;PeakInstances=Mathf.Max(PeakInstances,Active);return true;
        }
        public void Tick(float delta)
        {
            if(delta<=0||Time.timeScale<=0)return;SimulationClock+=delta;int live=0;
            foreach(var s in slots)
            {
                if(!s.Active)continue;
                if(!s.Detached&&(s.Owner==null||!s.Owner.activeInHierarchy)){Release(s);continue;}
                if(s.FollowOwner&&s.Owner!=null)s.Root.transform.position=s.Owner.transform.position+s.OwnerOffset;
                float remaining=delta;
                while(remaining>0)
                {
                    float dt=Mathf.Min(1f/60,remaining);
                    // Cut exactly on the approved emission boundary rather than a long-frame timer.
                    if(s.Age<s.Entry.EmissionSeconds)dt=Mathf.Min(dt,s.Entry.EmissionSeconds-s.Age);
                    foreach(var p in s.Systems)
                    {
                        if(s.Age>=s.Entry.EmissionSeconds){var emission=p.emission;emission.enabled=false;}
                        p.Simulate(dt,false,false,false);p.Pause(false);
                    }
                    s.Age+=dt;remaining-=dt;
                }
                int count=0;foreach(var p in s.Systems)count+=p.particleCount;
                if(s.Age>s.Entry.EmissionSeconds&&count==0||s.Age>6){Release(s);continue;}live+=count;
            }
            LiveParticles=live;PeakParticles=Mathf.Max(PeakParticles,live);
        }
        void LateUpdate()=>Tick(Time.deltaTime);
        static void Release(Slot s){foreach(var p in s.Systems)if(p!=null)p.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);if(s.Root!=null)s.Root.SetActive(false);s.Active=false;s.Owner=null;}
        public void CancelOwner(GameObject owner){foreach(var s in slots)if(s.Active&&!s.Detached&&s.Owner==owner)Release(s);Recount();}
        public void CancelAttack(GameObject owner){foreach(var s in slots)if(s.Active&&!s.Detached&&s.AttackOwned&&s.Owner==owner)Release(s);Recount();}
        public void Clear(){foreach(var s in slots)if(s.Active)Release(s);LiveParticles=0;}
        void Recount(){int n=0;foreach(var s in slots)if(s.Active)foreach(var p in s.Systems)n+=p.particleCount;LiveParticles=n;}
        void OnDisable()=>Clear();
    }
}
