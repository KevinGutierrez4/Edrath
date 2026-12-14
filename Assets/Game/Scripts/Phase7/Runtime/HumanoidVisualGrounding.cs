using UnityEngine;
namespace Edrath.Veldrath
{
    // Presentation offset only. The existing NavMeshAgent/controller still owns the actor root.
    [DefaultExecutionOrder(600)]public sealed class HumanoidVisualGrounding:MonoBehaviour
    {
        SpriteRenderer body;Transform actor;float referenceFoot;
        public void Bind(SpriteRenderer renderer,Sprite reference,Transform root)
        {
            body=renderer;actor=root;var r=reference.rect;var pixels=reference.texture.GetPixels32();int low=(int)r.height;
            for(int y=0;y<(int)r.height;y++){bool found=false;for(int x=0;x<(int)r.width;x++)if(pixels[((int)r.y+y)*reference.texture.width+(int)r.x+x].a>=128){found=true;break;}if(found){low=y;break;}}
            referenceFoot=(low-reference.pivot.y)/reference.pixelsPerUnit;
        }
        void LateUpdate()
        {
            if(body==null||actor==null||Time.timeScale<=0)return;
            float highest=float.NegativeInfinity;
            foreach(var hit in Physics.RaycastAll(actor.position+Vector3.up*.25f,Vector3.down,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(hit.normal.y>.6f&&!hit.collider.transform.IsChildOf(actor))highest=Mathf.Max(highest,hit.point.y);
            if(!float.IsFinite(highest))return;
            var p=body.transform.position;p.y=highest+.014f-referenceFoot*body.transform.lossyScale.y;
            var local=body.transform.parent.InverseTransformPoint(p);var current=body.transform.localPosition;current.y=local.y;body.transform.localPosition=current;
        }
    }
}
