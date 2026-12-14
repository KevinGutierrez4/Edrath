using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Authored scenery/route evidence only. Existing campaign owns interaction and rewards.
    public sealed class VeldrathLandscapeFinish:MonoBehaviour
    {
        [Serializable]public sealed class WalkLoop{public int Dungeon;public string Name;public Vector3[] Points;}
        public WalkLoop[] Loops;
        public Vector3[] Vistas;
        public int RegionalRoutes,GroundcoverInstances,BillboardTreeInstances,NewArchitectureInstances;
        public bool LabelsBound{get;private set;}
        [Min(60)]public float MaximumGuideGap=125;
        public VeldrathNaturalWayfinding Wayfinding{get;private set;}
        public VeldrathRouteSigns Signs{get;private set;}
        public VeldrathRouteContinuity Continuity{get;private set;}
        TextMesh[] labels;float[] sizes;bool initialized;
        IEnumerator Start()
        {
            VeldrathWorldDirector world=null;
            while(world==null||!world.Ready||world.Canonical==null||!world.Canonical.RegionalEntrancesReady)
            {world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            labels=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TextMesh>()).Where(t=>t.transform.parent!=null&&t.transform.parent.name.StartsWith("RegionalDungeonEntrance_")).ToArray();
            sizes=labels.Select(t=>t.characterSize).ToArray();Wayfinding=new VeldrathNaturalWayfinding();
            try{Wayfinding.Build(this,world);Signs=new VeldrathRouteSigns();Signs.Build(this,world);Continuity=new VeldrathRouteContinuity();Continuity.Build(this,world);}finally{initialized=true;Apply();}
        }
        void Apply(){if(!isActiveAndEnabled||labels==null)return;foreach(var t in labels)if(t!=null)t.characterSize=.095f;LabelsBound=labels.Length==4;Wayfinding?.SetActive(true);Signs?.SetActive(true);Continuity?.SetActive(true);}
        void OnEnable(){if(initialized)Apply();}
        void OnDisable(){if(labels!=null)for(int i=0;i<labels.Length;i++)if(labels[i]!=null)labels[i].characterSize=sizes[i];LabelsBound=false;Wayfinding?.SetActive(false);Signs?.SetActive(false);Continuity?.SetActive(false);}
        void OnDestroy(){Signs?.Dispose();Wayfinding?.Dispose();Continuity?.Dispose();}
    }
}
