using UnityEngine;
namespace Edrath.Nivoria
{
    // Scene-owned mesh VFX. Every particle has volume; no billboard, audio, damage or time-scale writer.
    [DisallowMultipleComponent]public sealed class NivoriaEntranceVolume:MonoBehaviour
    {
        MeshRenderer target;MaterialPropertyBlock properties;
        public float Clock{get;private set;}
        public void Configure(MeshRenderer renderer){target=renderer;properties=new MaterialPropertyBlock();Apply();}
        void Apply(){if(target==null||properties==null)return;properties.Clear();properties.SetFloat("_Clock",Clock);target.SetPropertyBlock(properties);}
        void Update(){if(Time.deltaTime<=0||target==null||!target.enabled)return;Clock+=Time.deltaTime;Apply();}
        void OnDisable(){Clock=0;if(target!=null)target.SetPropertyBlock(null);}
    }
}
