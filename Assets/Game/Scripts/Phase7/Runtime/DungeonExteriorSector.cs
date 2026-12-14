using System.Collections;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored scenery only; canonical entrances retain interaction, travel and persistence.
    public sealed class DungeonExteriorSector : MonoBehaviour
    {
        public int DungeonIndex;
        public float ApproachLength, Width;
        public Vector3[] WalkPoints;
        public int SourceTriangles, NewModelInstances, BillboardTrees;
        public bool Bound { get; private set; }
        Renderer[] original;
        bool[] visibility;
        IEnumerator Start()
        {
            VeldrathWorldDirector world=null;
            while(world==null||!world.Ready||world.Canonical==null||!world.Canonical.RegionalEntrancesReady)
            {world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            // D1 already has an approved-context presentation owner; do not compete with it.
            if(DungeonIndex>0)
            {
                var portal=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).FirstOrDefault(t=>t.name=="RegionalDungeonEntrance_"+(DungeonIndex+1));
                if(portal==null)yield break;
                original=portal.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").ToArray();
                visibility=original.Select(r=>r.enabled).ToArray();foreach(var r in original)r.enabled=false;
            }
            Bound=true;
        }
        void OnDisable()
        {
            if(original!=null)for(int i=0;i<original.Length;i++)if(original[i]!=null)original[i].enabled=visibility[i];
            Bound=false;
        }
        void OnEnable(){if(original!=null){foreach(var r in original)if(r!=null)r.enabled=false;Bound=true;}}
    }
}
