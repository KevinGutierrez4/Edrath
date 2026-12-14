using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    // One externally advanced clock: pause, menus and death stop all expedition presentation.
    public sealed class NivoriaDungeonPresentation:MonoBehaviour
    {
        readonly List<Renderer> volumes=new List<Renderer>();readonly List<Transform> instruments=new List<Transform>();
        readonly List<Light> lamps=new List<Light>();readonly List<Vector3> baseAngles=new List<Vector3>();
        MaterialPropertyBlock block;public float Clock{get;private set;}public int Steps{get;private set;}public GameObject Reward;
        public void Volume(Renderer r){volumes.Add(r);}public void Instrument(Transform t){instruments.Add(t);baseAngles.Add(t.localEulerAngles);}public void Lamp(Light l){lamps.Add(l);}
        public void Tick(bool active,int steps,bool rewardClaimed,float delta)
        {
            Steps=steps;if(active)Clock+=delta;if(block==null)block=new MaterialPropertyBlock();
            foreach(var r in volumes)if(r!=null){r.GetPropertyBlock(block);block.SetFloat("_Clock",Clock);block.SetFloat("_Progress",steps==7?1:0);r.SetPropertyBlock(block);}
            for(int i=0;i<instruments.Count;i++)if(instruments[i]!=null)instruments[i].localRotation=Quaternion.Euler(baseAngles[i]+new Vector3(0,Clock*(i%2==0?5:-8),0));
            for(int i=0;i<lamps.Count;i++)if(lamps[i]!=null)lamps[i].color=(steps&(1<<(i%3)))!=0?new Color(.25f,1,.85f):new Color(.35f,.55f,1);
            if(Reward!=null)Reward.GetComponent<NivoriaCacheView>().Open=rewardClaimed;
        }
    }
}
