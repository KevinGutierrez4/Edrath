using System;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        void EHeroEntrance(Transform root)
        {
            string key;Vector3 offset;
            switch(root.name)
            {
                case "NaufragosFrozenShipEntrance":key="Ship";offset=new Vector3(0,0,3);break;
                case "QuietSkyObservatoryEntrance":key="Observatory";offset=Vector3.zero;break;
                // The old single-piece bridge has a winch across the walkway. Keep the open gate.
                case "PermafrostExpeditionThreshold":return;
                case "AncientBearerCryptEntrance":key="Crypt";offset=new Vector3(0,0,4);break;
                default:return;
            }
            var source=Resources.Load<GameObject>("Nivoria/Entrances/Models/"+key);if(source==null)throw new InvalidOperationException("Nivoria entrance model missing: "+key);
            // The verified route owns collision; replacing the visible kit does not replace its proxies.
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n=renderer.name;bool inheritedProp=n.Contains("Sarcophagus")||n.Contains("Brazier")||n.Contains("Telescope")||n.StartsWith("ArmillaryInstrument",StringComparison.Ordinal)||n.StartsWith("Drain",StringComparison.Ordinal)||n=="PortadorIceSeal"||n=="NaufragosCaveDarkClosure";if(inheritedProp||n.StartsWith("EntranceStair",StringComparison.Ordinal)||n.StartsWith("WornSnowboundStair",StringComparison.Ordinal)||n.Contains("Lantern")||n.StartsWith("NaufragosDryLanding",StringComparison.Ordinal))continue;
                renderer.enabled=false;
            }
            var model=Instantiate(source,root,false);model.name="Model_"+key;model.transform.localPosition=offset;model.transform.localRotation=Quaternion.Euler(0,180,0);
        }
        void EHeroBridge(Vector3 offset)
        {
            BuildTraversableBridgeModel(offset);
            AscentRearScenery(offset);
        }
    }
}
