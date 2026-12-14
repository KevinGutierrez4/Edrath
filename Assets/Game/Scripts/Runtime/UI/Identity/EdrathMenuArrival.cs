using System.Collections.Generic;
using UnityEngine;

namespace Edrath.UI
{
    public sealed class EdrathMenuArrival : MonoBehaviour
    {
        sealed class Entry { public RectTransform Rect;public CanvasGroup Group;public Vector2 Origin;public float Delay; }
        readonly List<Entry> entries=new List<Entry>();
        float elapsed;
        public bool Complete { get; private set; }
        public void Add(RectTransform rect,float delay)
        {
            var group=rect.GetComponent<CanvasGroup>();if(group==null)group=rect.gameObject.AddComponent<CanvasGroup>();
            entries.Add(new Entry{Rect=rect,Group=group,Origin=rect.anchoredPosition,Delay=delay});
        }
        public void CaptureLayout(){foreach(var entry in entries)entry.Origin=entry.Rect.anchoredPosition;}
        public void Step(float unscaledDelta,bool reduced,bool skip)
        {
            elapsed+=Mathf.Max(0,unscaledDelta);Complete=true;
            foreach(var entry in entries)
            {
                float t=reduced||skip?1:Mathf.Clamp01((elapsed-entry.Delay)/.55f);
                float eased=1-Mathf.Pow(1-t,3);
                entry.Group.alpha=eased;entry.Rect.anchoredPosition=entry.Origin+Vector2.down*(12*(1-eased));
                if(t<1)Complete=false;
            }
            if(reduced||skip)elapsed=10;
        }
    }
}
