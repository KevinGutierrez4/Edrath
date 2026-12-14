using System.Collections.Generic;
using System.Linq;
using Edrath.Phase6;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Registers information with the existing nearest-target owner; no input polling or physics owner.
    public sealed class VeldrathRouteSigns
    {
        public sealed class Binding
        {
            public TextMesh Label;
            public InventoryWorldSource Source;
            public bool OriginalActive;
        }
        readonly List<Binding> bindings=new List<Binding>();
        InventoryDemoHost host;
        public IReadOnlyList<Binding> Bindings=>bindings;
        public void Build(VeldrathLandscapeFinish owner,VeldrathWorldDirector world)
        {
            if(host!=null)return;host=world.Host;
            var labels=owner.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TextMesh>(true))
                .Where(t=>t.transform.parent!=null&&(t.transform.parent.name.StartsWith("Wayfinding_")||t.transform.parent.name.StartsWith("Direction_")||t.transform.parent.name=="FirstLamentRouteGuide"))
                .OrderBy(t=>t.transform.parent.name).ThenBy(t=>t.transform.position.x).ThenBy(t=>t.transform.position.z);
            foreach(var label in labels)
            {
                var source=label.transform.parent.gameObject.AddComponent<InventoryWorldSource>();
                source.Kind=ResourceSourceKind.Sign;source.PersistentId="campaign:route-sign:"+bindings.Count;
                source.Label="cartel de ruta";source.ReadText=label.text.Replace("\n"," · ");source.Experience=0;source.OneTime=false;
                host.Sources.Add(source);bindings.Add(new Binding{Label=label,Source=source,OriginalActive=label.gameObject.activeSelf});
            }
            SetActive(owner.isActiveAndEnabled);
        }
        public void SetActive(bool active)
        {
            foreach(var b in bindings){if(b.Source!=null)b.Source.enabled=active;if(b.Label!=null)b.Label.gameObject.SetActive(active?false:b.OriginalActive);}
        }
        public void Dispose()
        {
            SetActive(false);
            foreach(var b in bindings){if(host!=null)host.Sources.Remove(b.Source);if(b.Source!=null)Object.Destroy(b.Source);}
            bindings.Clear();host=null;
        }
    }
}
