using UnityEngine;
using UnityEngine.EventSystems;
namespace Edrath.Atlas
{
    public sealed class AtlasViewport:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler,IScrollHandler,IPointerClickHandler
    {
        public AtlasPanel Owner;bool dragged;
        public void OnBeginDrag(PointerEventData e){dragged=true;}
        public void OnDrag(PointerEventData e){var r=(RectTransform)transform;float h=Mathf.Max(1,r.rect.height*Owner.Canvas.scaleFactor);Owner.Rig.Pan(new Vector2(-e.delta.x,-e.delta.y/Mathf.Sin(55.713f*Mathf.Deg2Rad))*Owner.Rig.Zoom*2/h);}
        public void OnEndDrag(PointerEventData e){}
        public void OnScroll(PointerEventData e){Owner.Rig.ZoomAt(Mathf.Exp(-e.scrollDelta.y*.12f),Local(e.position));}
        public void OnPointerClick(PointerEventData e){if(dragged){dragged=false;return;}if(Owner.Rig.RegionIndex<0){int i=Owner.Rig.RegionAt(Local(e.position));if(i>=0)Owner.ShowRegion(i);}}
        Vector2 Local(Vector2 point){var r=(RectTransform)transform;RectTransformUtility.ScreenPointToLocalPointInRectangle(r,point,null,out var p);return new Vector2((p.x-r.rect.xMin)/r.rect.width,(p.y-r.rect.yMin)/r.rect.height);}
    }
}
