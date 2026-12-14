using UnityEngine;
namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(250)]
    public sealed class CanonicalWorldLabel:MonoBehaviour
    {
        public bool KeepInGameplayFrame;
        public float MaximumCameraDistance=18;
        Renderer labelRenderer;bool initialVisibility,ownsVisibility;
        void LateUpdate()=>Refresh(Camera.main);
        public void Refresh(Camera camera)
        {
            if(Edrath.Core.VeldrathRegionalLocations.DungeonIndexForScene(gameObject.scene.path)>=0)
            {if(labelRenderer==null)labelRenderer=GetComponent<Renderer>();if(labelRenderer!=null)labelRenderer.enabled=false;return;}
            if(camera==null)return;transform.rotation=Quaternion.LookRotation(transform.position-camera.transform.position);
            if(!KeepInGameplayFrame)return;
            if(labelRenderer==null){labelRenderer=GetComponent<Renderer>();if(labelRenderer==null)return;initialVisibility=labelRenderer.enabled;ownsVisibility=true;}
            labelRenderer.enabled=initialVisibility&&FitsGameplayFrame(camera,labelRenderer.bounds,MaximumCameraDistance);
        }
        public static bool FitsGameplayFrame(Camera camera,Bounds bounds,float range)
        {
            if(camera==null||Vector3.Distance(camera.transform.position,bounds.center)>range)return false;
            // Central world area avoids the existing corner HUDs. The interaction prompt keeps its existing owner.
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
            {var p=camera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3(x,y,z)));if(p.z<=camera.nearClipPlane||p.x<.28f||p.x>.72f||p.y<.17f||p.y>.73f)return false;}
            return true;
        }
        void OnDisable(){if(ownsVisibility&&labelRenderer!=null)labelRenderer.enabled=initialVisibility;}
    }
}
