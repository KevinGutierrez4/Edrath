using System;
using UnityEngine;

namespace Edrath.CartoonFXGallery
{
    [CreateAssetMenu(menuName="Edrath/Cartoon FX selection")]
    public sealed class CartoonFXCatalogue : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string id, title, category, use, sourcePath, reason;
            public GameObject original, adaptation;
            public Color tint = Color.white;
            public float scale = 1, duration = 1, opacity = 0.8f;
            public bool selected;
            public string decision="REFERENCIA", weapon="Referencia", artisticReason="", changes="";
            public bool recommended, adjustmentApplied;
            public float previewHeight=.25f;
        }
        public string edition = "Cartoon FX Remaster Free R 1.5.1";
        public string humanArtisticApproval="PENDIENTE";
        public Entry[] entries = Array.Empty<Entry>();
    }
}
