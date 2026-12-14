using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    // Presentation consumes existing campaign facts; it never advances puzzles, damage or saving.
    public sealed class NivoriaGalleryPresentation:MonoBehaviour
    {
        readonly List<MeshRenderer> surfaces=new List<MeshRenderer>();
        readonly List<MeshRenderer> particles=new List<MeshRenderer>();
        readonly List<int> channels=new List<int>();
        readonly float[] drainPulse=new float[3];MaterialPropertyBlock block;
        void Awake(){block=new MaterialPropertyBlock();}
        public readonly List<GameObject> ShortcutLocks=new List<GameObject>();
        int previousDrain=-1;public GameObject ShortcutGate;public float Clock{get;private set;}
        public bool ShortcutOpen{get;private set;}public float Water{get;private set;}public bool Danger=>Water>.7f;
        public void Surface(MeshRenderer renderer){if(renderer!=null)surfaces.Add(renderer);}
        public void Particle(MeshRenderer renderer,int channel){if(renderer==null)return;particles.Add(renderer);channels.Add(channel);}
        public void Tick(bool active,float water,int melted,int drains,int melting,bool captainCleared,float delta)
        {
            Water=Mathf.Clamp01(water);ShortcutOpen=captainCleared;if(ShortcutGate!=null)ShortcutGate.SetActive(!ShortcutOpen);foreach(var gate in ShortcutLocks)if(gate!=null)gate.SetActive(!ShortcutOpen);
            if(previousDrain>=0)for(int i=0;i<3;i++)if((drains&(1<<i))!=0&&(previousDrain&(1<<i))==0)drainPulse[i]=2;
            previousDrain=drains;if(active){Clock+=delta;for(int i=0;i<3;i++)drainPulse[i]=Mathf.Max(0,drainPulse[i]-delta);}
            foreach(var renderer in surfaces){if(renderer==null)continue;renderer.GetPropertyBlock(block);block.SetFloat("_Clock",Clock);block.SetFloat("_Danger",Danger?1:0);block.SetFloat("_WaterLevel",Water);renderer.SetPropertyBlock(block);}
            for(int i=0;i<particles.Count;i++)
            {
                var renderer=particles[i];if(renderer==null)continue;int channel=channels[i];
                renderer.enabled=channel<0||channel<3&&melting==channel||channel>=3&&(drainPulse[channel-3]>0||Water>.03f&&(drains&(1<<(channel-3)))!=0);
                renderer.GetPropertyBlock(block);block.SetFloat("_Clock",Clock);renderer.SetPropertyBlock(block);
            }
        }
    }
}
