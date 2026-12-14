using System.Collections;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Presents the frame and aligns its retained posts. Canonical interaction/travel remain owners.
    [DefaultExecutionOrder(500)]
    public sealed class FirstLamentEntrancePresentation : MonoBehaviour
    {
        public GameObject Architecture;
        public int Triangles;
        public bool Exterior;
        public bool Bound => originalRenderers != null;
        Renderer[] originalRenderers;
        bool[] originalVisibility;
        VeldrathWorldDirector world;
        bool initialized;
        Transform originalLabel;
        Vector3 originalLabelPosition;
        Transform originalPortal;
        Quaternion originalPortalRotation;
        IEnumerator Start()
        {
            while (world == null || !world.Ready || world.Canonical == null ||
                   (Exterior ? !world.Canonical.RegionalEntrancesReady :
                   !gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FirstLamentFinish>()).Any(f=>f.Ready)))
            {
                world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);
                yield return null;
            }
            initialized=true;
            if(!OwnsContext()){enabled=false;yield break;}
            Bind();
        }
        void OnEnable(){if(initialized)Bind();}
        void Bind()
        {
            if(Bound||Architecture==null||world==null||world.Canonical==null||!OwnsContext())return;
            string name=Exterior?"RegionalDungeonEntrance_1":"ReturnToVeldrath";
            var portal=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t=>t.name==name);
            if(portal==null)return;
            originalRenderers=portal.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="RootArchPillar").Cast<Renderer>().ToArray();
            originalVisibility=originalRenderers.Select(r=>r.enabled).ToArray();
            foreach(var renderer in originalRenderers)renderer.enabled=false;
            if(Exterior)
            {
                // Align the retained physical posts with this facade instance, not a global axis.
                originalPortal=portal;originalPortalRotation=portal.rotation;portal.rotation=transform.rotation;
                var text=portal.GetComponentInChildren<TextMesh>();
                if(text!=null){originalLabel=text.transform;originalLabelPosition=originalLabel.localPosition;originalLabel.localPosition=new Vector3(3.6f,1.65f,.9f);}
            }
            Architecture.SetActive(true);
        }
        bool OwnsContext()=>world!=null&&world.Canonical!=null&&(Exterior?
            gameObject.scene.path==Edrath.Core.PhaseSevenScenes.Reference&&world.Canonical.LocalDungeonIndex<0:
            world.Canonical.LocalDungeonIndex==0);
        void OnDisable()
        {
            if(originalRenderers!=null)for(int i=0;i<originalRenderers.Length;i++)if(originalRenderers[i]!=null)originalRenderers[i].enabled=originalVisibility[i];
            originalRenderers=null;originalVisibility=null;
            if(originalLabel!=null)originalLabel.localPosition=originalLabelPosition;
            originalLabel=null;
            if(originalPortal!=null)originalPortal.rotation=originalPortalRotation;
            originalPortal=null;
            if(Architecture!=null)Architecture.SetActive(false);
        }
    }
}
