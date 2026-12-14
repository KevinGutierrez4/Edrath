using UnityEngine;
namespace Edrath.Phase6
{
    // Model is replaceable art. Identity, reach, save facts and rewards live on the source.
    public sealed class InventoryPropView:MonoBehaviour
    {
        public Transform Lid,Selection;
        public GameObject Gatherable;
        public Vector3 LidClosedEuler, LidOpenEuler=new Vector3(72,0,0);
        [Min(.01f)]public float OpenSeconds=.65f;
        public bool IsOpening{get;private set;}
        bool initialized,claimed;float elapsed;Quaternion from,target;
        Vector3 gatherScale;float gatherElapsed;bool gatheringEffect;
        void Awake(){foreach(var filter in GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh!=null&&filter.sharedMesh.isReadable)filter.sharedMesh.UploadMeshData(true);}
        // Reward ownership stays in InventorySession. Animation never grants loot.
        // Initial construction/load snaps to the saved fact; only a new live claim animates.
        public void SetClaimed(bool value,bool immediate=false)
        {
            if(Gatherable!=null)
            {
                if(!initialized)gatherScale=Gatherable.transform.localScale;
                if(value&&!claimed&&initialized&&!immediate&&Application.isPlaying&&isActiveAndEnabled){gatheringEffect=true;gatherElapsed=0;}
                else if(!gatheringEffect||!value||immediate){gatheringEffect=false;Gatherable.transform.localScale=gatherScale;Gatherable.SetActive(!value);}
            }
            if(initialized&&claimed==value&&!immediate)return;
            bool snap=!initialized||immediate||!Application.isPlaying||!isActiveAndEnabled;
            initialized=true;claimed=value;
            if(Lid==null){IsOpening=false;return;}
            target=Quaternion.Euler(value?LidOpenEuler:LidClosedEuler);
            if(snap){Lid.localRotation=target;IsOpening=false;return;}
            from=Lid.localRotation;elapsed=0;IsOpening=Quaternion.Angle(from,target)>.01f;
        }
        void Update()
        {
            if(gatheringEffect&&Gatherable!=null){gatherElapsed+=Time.deltaTime;float gatherT=Mathf.Clamp01(gatherElapsed/.22f);Gatherable.transform.localScale=gatherScale*Mathf.Lerp(1,.05f,gatherT);if(gatherT>=1){gatheringEffect=false;Gatherable.SetActive(false);Gatherable.transform.localScale=gatherScale;}}
            if(!IsOpening||Lid==null)return;
            elapsed+=Time.deltaTime;float duration=float.IsNaN(OpenSeconds)||float.IsInfinity(OpenSeconds)?.65f:Mathf.Max(.01f,OpenSeconds);
            float t=Mathf.Clamp01(elapsed/duration);Lid.localRotation=Quaternion.Slerp(from,target,t*t*(3-2*t));
            if(t>=1){Lid.localRotation=target;IsOpening=false;}
        }
        void OnDisable(){if(initialized&&Lid!=null)Lid.localRotation=target;IsOpening=false;if(Gatherable!=null&&initialized){gatheringEffect=false;Gatherable.transform.localScale=gatherScale;Gatherable.SetActive(!claimed);}}
        public void SetSelected(bool value){if(Selection!=null)Selection.gameObject.SetActive(value);}
    }
}
