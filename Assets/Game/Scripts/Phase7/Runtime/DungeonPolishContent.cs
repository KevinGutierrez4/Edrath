using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Serialized dressing and reversible bindings used by the existing composition owner.
    // No Update, input, rewards, AI, camera or save ownership.
    public sealed class DungeonPolishContent:MonoBehaviour
    {
        [Serializable]public sealed class SurfaceSwap{public Material Original,Replacement;}
        [Serializable]public sealed class ScaleFloor{public string Ancestor;public float HorizontalSpan;}
        public int Dungeon,AuthoredProps,SolidProps;
        public SurfaceSwap[] Surfaces=Array.Empty<SurfaceSwap>();
        public ScaleFloor[] ScaleFloors=Array.Empty<ScaleFloor>();
        public GameObject TabletPrefab,TotemPrefab;
        public Renderer[] AuthoredCutaway=Array.Empty<Renderer>();
        public bool Bound{get;private set;}
        public int ReplacedStoryProps{get;private set;}
        public int ImprovedTotems{get;private set;}
        public int EnlargedProps{get;private set;}
        public Renderer[] BoundCutaway=>cutaway.Where(r=>r!=null).ToArray();
        readonly List<Renderer> cutaway=new List<Renderer>();
        sealed class MaterialsBefore{public Renderer Target;public Material[] Before,After;}
        sealed class ScaleBefore{public Transform Target;public Vector3 Before,After;}
        sealed class VisibilityBefore{public Renderer Target;public bool Before;}
        readonly List<MaterialsBefore> materials=new List<MaterialsBefore>();
        readonly List<ScaleBefore> scales=new List<ScaleBefore>();
        readonly List<VisibilityBefore> hidden=new List<VisibilityBefore>();
        readonly List<GameObject> replacements=new List<GameObject>();
        readonly List<UnityEngine.AI.NavMeshObstacle> addedObstacles=new List<UnityEngine.AI.NavMeshObstacle>();

        public IEnumerator Bind(VeldrathWorldDirector world)
        {
            if(Bound||world==null||world.gameObject.scene!=gameObject.scene)yield break;
            cutaway.AddRange(AuthoredCutaway);
            var roots=gameObject.scene.GetRootGameObjects();
            var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>!t.IsChildOf(transform)).ToArray();
            foreach(var renderer in all.SelectMany(t=>t.GetComponents<MeshRenderer>()))
            {
                var before=renderer.sharedMaterials;var after=(Material[])before.Clone();bool changed=false;
                for(int i=0;i<before.Length;i++)foreach(var swap in Surfaces)
                    if(swap.Original!=null&&before[i]==swap.Original&&swap.Replacement!=null){after[i]=swap.Replacement;changed=true;break;}
                if(changed)materials.Add(new MaterialsBefore{Target=renderer,Before=before,After=after});
            }
            foreach(var rule in ScaleFloors)foreach(var target in all.Where(t=>t.name==rule.Ancestor))
            {
                var renderers=target.GetComponentsInChildren<MeshRenderer>(true);if(renderers.Length==0)continue;
                var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
                float span=Mathf.Max(bounds.size.x,bounds.size.z),factor=Mathf.Min(1.3f,rule.HorizontalSpan/Mathf.Max(.01f,span));
                if(factor<=1.025f)continue;
                scales.Add(new ScaleBefore{Target=target,Before=target.localScale,After=target.localScale*factor});
                target.localScale*=factor;Physics.SyncTransforms();
                // These props were dressing without their own collision. Retain any existing
                // proxy, and give only the newly enlarged solid a matching stationary obstacle.
                if(target.GetComponentsInChildren<Collider>().Length==0)
                {
                    var box=target.gameObject.AddComponent<BoxCollider>();FitBox(box,renderers);
                    var nav=target.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();nav.shape=UnityEngine.AI.NavMeshObstacleShape.Box;
                    nav.center=box.center;nav.size=box.size;nav.carving=true;nav.carveOnlyStationary=true;nav.carvingTimeToStationary=0;addedObstacles.Add(nav);
                }
                cutaway.AddRange(renderers);EnlargedProps++;
            }
            // Story locations are authored by the existing quest owner. Wait for that owner,
            // then dress its children; the interaction root, labels and facts never change.
            var quests=world.Host.Actor.GetComponent<VeldrathQuestWorld>();float until=Time.realtimeSinceStartup+20;
            while((quests==null||!quests.Ready)&&Time.realtimeSinceStartup<until){quests=world.Host.Actor.GetComponent<VeldrathQuestWorld>();yield return null;}
            var current=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Where(t=>!t.IsChildOf(transform)).ToArray();
            if(quests!=null&&quests.Ready&&TabletPrefab!=null)
            foreach(var marker in current.Where(t=>t.name=="InscribedQuestStone"||t.name=="WhisperMemorial"||t.name=="DryStoneLatch"))
            {
                Hide(marker.GetComponent<Renderer>());
                var seed=marker.parent.Find("QuestDiscoverySeed");if(seed!=null)Hide(seed.GetComponent<Renderer>());
                var art=Instantiate(TabletPrefab,marker.parent,false);art.name="GroundedNarrativeTablet";
                replacements.Add(art);cutaway.AddRange(art.GetComponentsInChildren<Renderer>(true));ReplacedStoryProps++;
            }
            if(TotemPrefab!=null)foreach(var totem in current.Where(t=>t.name.StartsWith("MuralTotem",StringComparison.Ordinal)||t.name.StartsWith("WhisperHint",StringComparison.Ordinal)||t.name.StartsWith("AirflowValve",StringComparison.Ordinal)||t.name.StartsWith("RootTotem",StringComparison.Ordinal)))
            {
                var stem=totem.Find("CarvedRootPillar");if(stem==null)continue;Hide(stem.GetComponent<Renderer>());
                foreach(var r in totem.GetComponentsInChildren<Renderer>(true).Where(r=>r.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name=="RootClueHousing")))Hide(r);
                var art=Instantiate(TotemPrefab,totem,false);art.name="AuthoredMechanismHousing";
                replacements.Add(art);cutaway.AddRange(art.GetComponentsInChildren<Renderer>(true));ImprovedTotems++;
            }
            Bound=true;Apply(true);
        }
        static void FitBox(BoxCollider box,MeshRenderer[] renderers)
        {
            bool first=true;Bounds bounds=default;
            foreach(var r in renderers){var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;var b=f.sharedMesh.bounds;var m=box.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                for(int i=0;i<8;i++){var p=m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}}
            box.center=bounds.center;box.size=bounds.size;
        }
        void Hide(Renderer r){if(r!=null&&!hidden.Any(h=>h.Target==r))hidden.Add(new VisibilityBefore{Target=r,Before=r.enabled});}
        void Apply(bool enabled)
        {
            foreach(var row in materials)if(row.Target!=null)row.Target.sharedMaterials=enabled?row.After:row.Before;
            foreach(var row in scales)if(row.Target!=null){row.Target.localScale=enabled?row.After:row.Before;var box=row.Target.GetComponent<BoxCollider>();if(box!=null&&addedObstacles.Any(n=>n!=null&&n.gameObject==row.Target.gameObject))box.enabled=enabled;}
            foreach(var n in addedObstacles)if(n!=null)n.enabled=enabled;
            foreach(var row in hidden)if(row.Target!=null)row.Target.enabled=enabled?false:row.Before;
            foreach(var g in replacements)if(g!=null)g.SetActive(enabled);
        }
        void OnEnable(){if(Application.isPlaying&&Bound)Apply(true);}
        void OnDisable(){if(Application.isPlaying&&Bound)Apply(false);}
        void OnDestroy()
        {
            if(!Application.isPlaying)return;Apply(false);
            foreach(var n in addedObstacles)if(n!=null){var box=n.GetComponent<BoxCollider>();if(box!=null)Destroy(box);Destroy(n);}
            foreach(var g in replacements)if(g!=null)Destroy(g);
        }
    }
}
