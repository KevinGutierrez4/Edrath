using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using Edrath.UI;

namespace Edrath.Veldrath
{
    [DefaultExecutionOrder(950)]public sealed class ExteriorIntegrationPresentation:MonoBehaviour
    {
        [Serializable]public sealed class SurfaceChange{public Renderer Target;public Material[] Before,After;}
        [Serializable]public sealed class Site
        {
            public int Index;public Transform Root,Visual;public Vector3 Portal,Outward;public MeshCollider[] Banks;public Vector3[] BankTops;
            public Renderer[] Replaced;public GameObject[] OldSigns;public Collider OldSignProxy;public Renderer[] Wind;
            public SurfaceChange[] Surfaces;public ParticleSystem[] Effects;public AudioSource[] Audio;public Light[] Lights;public Vector3 LabelPosition;public Quaternion LabelRotation;public float LabelSize;public int Triangles;
            [NonSerialized]public TextMesh Label;[NonSerialized]public Vector3 OldLabelPosition;[NonSerialized]public Quaternion OldLabelRotation;[NonSerialized]public float OldLabelSize;[NonSerialized]public Color OldLabelColor;
            [NonSerialized]public bool Visible,Ambient;[NonSerialized]public bool[] PreviousRender,PreviousSigns;
        }
        public Site[] Sites=Array.Empty<Site>();public Transform Collision;public bool Detailed=true;public bool Ready{get;private set;}public float MotionClock{get;private set;}
        public int ActiveSites{get;private set;}public int ActiveAmbientSites{get;private set;}
        VeldrathWorldDirector world;float nextTick;bool lastReduced;MaterialPropertyBlock block;
        IEnumerator Start()
        {
            DungeonExteriorPlacePresentation place=null;
            while(place==null||!place.Ready){place=FindObjectsByType<DungeonExteriorPlacePresentation>().FirstOrDefault(p=>p.gameObject.scene==gameObject.scene);yield return null;}
            world=FindObjectsByType<VeldrathWorldDirector>().First(w=>w.gameObject.scene==gameObject.scene);block=new MaterialPropertyBlock();
            foreach(var s in Sites)
            {
                var portal=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).First(t=>t.name=="RegionalDungeonEntrance_"+(s.Index+1));s.Label=portal.GetComponentInChildren<TextMesh>();s.OldLabelPosition=s.Label.transform.position;s.OldLabelRotation=s.Label.transform.rotation;s.OldLabelSize=s.Label.characterSize;s.OldLabelColor=s.Label.color;
                s.LabelSize=Mathf.Clamp(s.OldLabelSize*2.15f/Mathf.Max(.1f,s.Label.GetComponent<Renderer>().bounds.size.magnitude),.025f,.09f);
                s.PreviousRender=s.Replaced.Select(r=>r.enabled).ToArray();s.PreviousSigns=s.OldSigns.Select(g=>g.activeSelf).ToArray();
                s.Wind=s.Wind.Concat(s.Surfaces.Where(c=>c.After.Any(m=>m.HasProperty("_Wind")&&m.GetFloat("_Wind")>0)).Select(c=>c.Target)).Distinct().ToArray();
                foreach(var source in s.Audio)EdrathAudioChannel.Register(source);
            }
            Ready=true;Refresh(true);
        }
        void Update(){if(!Ready)return;if(Detailed&&!EdrathUiTheme.ReducedMotion&&Time.timeScale>0)MotionClock+=Time.deltaTime;if(Time.unscaledTime>=nextTick){nextTick=Time.unscaledTime+.1f;Refresh(false);}}
        public void SetDetailed(bool detailed){Detailed=detailed;if(Ready)Refresh(true);}
        void Refresh(bool force)
        {
            if(world==null||world.Host==null||world.Host.Actor==null)return;bool reduced=EdrathUiTheme.ReducedMotion;ActiveSites=ActiveAmbientSites=0;
            foreach(var s in Sites)
            {
                float d=(world.Host.Actor.transform.position-s.Portal).sqrMagnitude;bool visible=Detailed&&isActiveAndEnabled&&d<130*130;bool ambient=visible&&d<28*28&&Time.timeScale>0;
                if(visible)ActiveSites++;if(ambient)ActiveAmbientSites++;
                if(force||s.Visible!=visible)
                {
                    if(s.Visual!=null)s.Visual.gameObject.SetActive(visible);for(int n=0;n<s.Replaced.Length;n++)if(s.Replaced[n]!=null)s.Replaced[n].enabled=visible?false:s.PreviousRender[n];
                    foreach(var change in s.Surfaces)if(change.Target!=null)change.Target.sharedMaterials=visible?change.After:change.Before;
                    for(int n=0;n<s.OldSigns.Length;n++)if(s.OldSigns[n]!=null)s.OldSigns[n].SetActive(visible?false:s.PreviousSigns[n]);if(s.OldSignProxy!=null){s.OldSignProxy.enabled=!visible;var obstacle=s.OldSignProxy.GetComponent<UnityEngine.AI.NavMeshObstacle>();if(obstacle!=null)obstacle.enabled=!visible;}
                    if(s.Label!=null){s.Label.transform.SetPositionAndRotation(visible?s.LabelPosition:s.OldLabelPosition,visible?s.LabelRotation:s.OldLabelRotation);s.Label.characterSize=visible?s.LabelSize:s.OldLabelSize;s.Label.color=visible?new Color(.9f,.85f,.66f):s.OldLabelColor;}
                    s.Visible=visible;
                }
                if(force||ambient!=s.Ambient||reduced!=lastReduced)
                {
                    foreach(var fx in s.Effects){if(fx==null)continue;if(ambient&&!reduced)fx.Play();else fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
                    foreach(var light in s.Lights)if(light!=null)light.enabled=ambient;s.Ambient=ambient;
                }
                foreach(var source in s.Audio){if(source==null)continue;if(ambient&&d<22*22){if(!source.isPlaying)source.Play();}else if(source.isPlaying)source.Stop();}
                if(visible&&s.Label!=null)s.Label.transform.SetPositionAndRotation(s.LabelPosition,s.LabelRotation);
                if(force||reduced!=lastReduced){block.Clear();block.SetFloat("_MotionScale",reduced?0:1);foreach(var r in s.Wind)if(r!=null)r.SetPropertyBlock(block);}
            }
            lastReduced=reduced;
        }
        void OnDisable(){if(Ready)Refresh(true);}
        void OnEnable(){if(Ready)Refresh(true);}
        void OnDestroy(){if(!Ready)return;foreach(var s in Sites)foreach(var change in s.Surfaces)if(change.Target!=null)change.Target.sharedMaterials=change.Before;}
    }
}
