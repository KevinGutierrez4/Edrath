using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    // Authored presentation and explicit comparison switch; never owns gameplay or input.
    public sealed class WorldPolishPresentation:MonoBehaviour
    {
        [Serializable]public sealed class Materials{public Renderer target;public Material[] before,after;}
        [Serializable]public sealed class Instances{public VeldrathGrassBatch target;public VeldrathGrassBatch.Batch[] before,after;}
        [Serializable]public sealed class Shift{public Transform target;public Vector3 before,after;}
        public GameObject DetailRoot;public Materials[] MaterialBindings=Array.Empty<Materials>();public Instances[] InstanceBindings=Array.Empty<Instances>();public Shift[] TreeShifts=Array.Empty<Shift>();
        public Light Fill;public float FillBefore,FillAfter;public Color SkyBefore,EquatorBefore,GroundBefore;public float ReflectionBefore;
        public int RoadStrips,BankStrips,DetailTriangles,GardenInstances,AccentInstances,WearStrips;public bool Detailed=true;
        void Start()=>SetDetailed(true);
        public void SetDetailed(bool value)
        {
            Detailed=value;if(DetailRoot!=null)DetailRoot.SetActive(value);
            foreach(var b in MaterialBindings)if(b.target!=null)b.target.sharedMaterials=value?b.after:b.before;
            foreach(var b in InstanceBindings)if(b.target!=null)b.target.Batches=value?b.after:b.before;
            foreach(var s in TreeShifts)if(s.target!=null)s.target.position=value?s.after:s.before;
            if(Fill!=null)Fill.intensity=value?FillAfter:FillBefore;
            RenderSettings.ambientSkyColor=value?SkyBefore*1.10f:SkyBefore;RenderSettings.ambientEquatorColor=value?EquatorBefore*1.12f:EquatorBefore;RenderSettings.ambientGroundColor=value?GroundBefore*1.08f:GroundBefore;RenderSettings.reflectionIntensity=value?ReflectionBefore*.75f:ReflectionBefore;
        }
    }
}
