using UnityEngine;

namespace Edrath.Nivoria
{
    // Driven by the existing frontier billboard pass; no independent Update or gameplay ownership.
    public sealed class NivoriaRouteLabel : MonoBehaviour
    {
        readonly RaycastHit[] hits = new RaycastHit[24];
        Renderer view;
        TextMesh text;
        float nextSightCheck;
        Vector3 lastCamera, lastAnchor;
        bool clear;
        void Awake(){view=GetComponent<Renderer>();text=GetComponent<TextMesh>();}
        public void Tick(Camera camera,Transform player,bool active)
        {
            if(view==null||text==null||camera==null||player==null)return;
            var point=camera.WorldToViewportPoint(transform.position);
            bool near=active&&Vector3.Distance(transform.position,player.position)<14&&point.z>0;
            transform.rotation=camera.transform.rotation;
            if(!near){view.enabled=false;return;}
            var origin=camera.transform.position;
            if(Time.unscaledTime>=nextSightCheck||(origin-lastCamera).sqrMagnitude>.0625f||(transform.position-lastAnchor).sqrMagnitude>.01f)
            {
                lastCamera=origin;lastAnchor=transform.position;nextSightCheck=Time.unscaledTime+.15f;clear=true;
                var delta=transform.position-origin;float distance=delta.magnitude;
                int count=Physics.RaycastNonAlloc(origin,delta.normalized,hits,Mathf.Max(0,distance-.12f),~0,QueryTriggerInteraction.Ignore);
                if(count==hits.Length)clear=false; // A saturated query must not expose labels through a wall.
                for(int i=0;i<count&&clear;i++)
                {
                    var hit=hits[i].transform;
                    if(hit==player||hit.IsChildOf(player)||hit==transform||hit.IsChildOf(transform))continue;
                    clear=false;
                }
            }
            view.enabled=clear;
            if(!clear)return;
            float pixels=Mathf.Clamp(camera.pixelHeight*.032f,18,36);
            float unitsPerPixel=camera.orthographic?camera.orthographicSize*2/Mathf.Max(1,camera.pixelHeight)
                :2*point.z*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)/Mathf.Max(1,camera.pixelHeight);
            float scale=Mathf.Clamp(pixels*unitsPerPixel/Mathf.Max(.01f,view.localBounds.size.y),.12f,1);
            transform.localScale=Vector3.one*scale;
        }
    }
}
