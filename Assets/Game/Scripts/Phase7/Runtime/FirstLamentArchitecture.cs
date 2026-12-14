using System.Collections;
using System.Linq;
using UnityEngine;

namespace Edrath.Veldrath
{
    // The new shell owns only environment geometry. Existing actors, mechanisms and camera remain owners.
    [DefaultExecutionOrder(150)]
    public sealed class FirstLamentArchitecture : MonoBehaviour
    {
        public Renderer[] SupersededRenderers;
        public Collider[] SupersededColliders;
        public GameObject Presentation,Collision;
        public int Triangles,RoofPanels;
        public int CollectionTriangles,CollectionPieces;
        public const float ClearCorridor=6,SpringHeight=7.4f,WallThickness=.55f;
        VeldrathWorldDirector world;
        Renderer portalLabel;
        bool labelWasEnabled;
        void Awake()=>EnforceShell();
        IEnumerator Start()
        {
            while(world==null||!world.Ready){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            var portal=gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="ReturnToVeldrath");portalLabel=portal!=null?portal.GetComponentInChildren<TextMesh>()?.GetComponent<Renderer>():null;if(portalLabel!=null)labelWasEnabled=portalLabel.enabled;
        }
        void LateUpdate()
        {
            EnforceShell();
            // The normal interaction prompt remains with the campaign owner. Avoid magnifying a world label through the near plane.
            if(portalLabel!=null&&world!=null&&world.Ready){var actor=world.Host.Arena.Player;var camera=world.Host.Arena.Binding.CameraRig.Output;portalLabel.enabled=labelWasEnabled&&Vector3.Distance(actor.transform.position,portalLabel.transform.parent.position)<4&&Vector3.Distance(camera.transform.position,portalLabel.transform.position)>2;}
        }
        void OnDisable(){if(portalLabel!=null)portalLabel.enabled=labelWasEnabled;}
        void EnforceShell()
        {
            if(SupersededRenderers!=null)foreach(var r in SupersededRenderers)if(r!=null)r.enabled=false;
            if(SupersededColliders!=null)foreach(var c in SupersededColliders)if(c!=null)c.enabled=false;
        }
    }
}
