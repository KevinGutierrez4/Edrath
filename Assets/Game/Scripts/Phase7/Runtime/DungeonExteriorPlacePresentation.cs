using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Presentation and physical approach navigation. Canonical doors, campaign state and travel remain existing owners.
    public sealed class DungeonExteriorPlacePresentation:MonoBehaviour
    {
        [Serializable]public sealed class Site
        {
            public int Index;public Transform Root;public MeshRenderer Roof,BackWall;public Vector3 Portal,Outward;public int Triangles,Props;public Bounds StructureBounds;
        }
        public Site[] Sites=Array.Empty<Site>();public Transform Collision;public MeshCollider EntranceRamp;public bool SupportsGrounded;public bool Ready{get;private set;}
        readonly List<(Transform t,Vector3 p)> signs=new List<(Transform,Vector3)>();
        DungeonThresholdPresentation threshold;Vector3[] oldSignPositions;
        IEnumerator Start()
        {
            while(threshold==null||!threshold.Ready){threshold=FindObjectsByType<DungeonThresholdPresentation>().FirstOrDefault(t=>t.gameObject.scene==gameObject.scene);yield return null;}
            oldSignPositions=threshold.Entries.Select(e=>e.SignPosition).ToArray();
            foreach(var e in threshold.Entries)
            {
                foreach(var suffix in new[]{"_NameStone","_NameBrass"}){var t=e.Root.Find("D"+(e.Index+1)+suffix);if(t!=null){signs.Add((t,t.position));t.position+=e.Outward*2;}}
                var proxy=threshold.CollisionRoot.Find("D"+(e.Index+1)+"_SignProxy");if(proxy!=null){signs.Add((proxy,proxy.position));proxy.position+=e.Outward*2;}
                e.SignPosition+=e.Outward*2;
                var portal=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).First(t=>t.name=="RegionalDungeonEntrance_"+(e.Index+1));var text=portal.GetComponentInChildren<TextMesh>();signs.Add((text.transform,text.transform.position));text.transform.position=e.SignPosition;
            }
            GuardRampSideApproaches();Physics.SyncTransforms();yield return null;Ready=true;
        }
        readonly List<GameObject> rampNavigation=new List<GameObject>();
        void GuardRampSideApproaches()
        {
            if(EntranceRamp==null||EntranceRamp.sharedMesh==null)return;
            // The support strip is walkable along its stairs, but its raised side
            // edges are not steps. Keep the older query mesh from routing across
            // those edges. End approaches and the physical ramp stay unchanged.
            var bounds=EntranceRamp.sharedMesh.bounds;
            foreach(float x in new[]{bounds.min.x,bounds.max.x}){
                var go=new GameObject("RampSideNavigationClearance");go.transform.SetParent(EntranceRamp.transform,false);go.transform.localPosition=new Vector3(x,bounds.center.y,bounds.center.z);
                var obstacle=go.AddComponent<UnityEngine.AI.NavMeshObstacle>();obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;obstacle.center=Vector3.zero;obstacle.size=new Vector3(.75f,bounds.size.y+2,bounds.size.z);obstacle.carving=true;obstacle.carveOnlyStationary=true;rampNavigation.Add(go);
            }
        }

        void OnDestroy()
        {
            foreach(var guard in rampNavigation)if(guard!=null)Destroy(guard);
            foreach(var s in signs)if(s.t!=null)s.t.position=s.p;
            if(threshold!=null&&oldSignPositions!=null)for(int i=0;i<oldSignPositions.Length;i++)threshold.Entries[i].SignPosition=oldSignPositions[i];
        }
    }
}
