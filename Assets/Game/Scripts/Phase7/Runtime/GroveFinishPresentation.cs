using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Edrath.UI;

namespace Edrath.Veldrath
{
    // Environment only: no input, encounters, navigation or progression ownership.
    [DefaultExecutionOrder(700)]
    public sealed class GroveFinishPresentation : MonoBehaviour
    {
        public Renderer[] HiddenBanks=Array.Empty<Renderer>();
        public Light[] CanopyLights=Array.Empty<Light>();
        public AudioSource[] LocalAudio=Array.Empty<AudioSource>();
        public ParticleSystem[] Effects=Array.Empty<ParticleSystem>();
        public Transform[] ZoneRoots=Array.Empty<Transform>();
        public Material GroundMaterial;
        public int AddedTriangles,ImportedTriangles,Leaves,Ferns,RockGroups,CanopyBoughs;
        public Renderer[] OpaqueEdgeRocks=Array.Empty<Renderer>();
        VeldrathWorldDirector world;
        public bool Ready{get;private set;}
        public float MotionClock{get;private set;}
        IEnumerator Start()
        {
            GroveGroundPresentation ground=null;
            while(ground==null||!ground.Ready)
            {
                ground=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GroveGroundPresentation>()).FirstOrDefault();
                yield return null;
            }
            world=gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<VeldrathWorldDirector>()).FirstOrDefault();
            foreach(var source in LocalAudio)if(source!=null&&source.clip!=null){EdrathAudioChannel.Register(source);source.Play();}
            Ready=true;
        }
        void Update(){if(Ready&&Time.timeScale>0)MotionClock+=Time.deltaTime;}
        void LateUpdate()
        {
            if(!Ready||world==null||world.Host==null)return;
            var camera=world.Host.Arena.Binding.CameraRig.Output;var delta=world.Host.Actor.transform.position+Vector3.up*.95f-camera.transform.position;var ray=new Ray(camera.transform.position,delta.normalized);
            foreach(var r in OpaqueEdgeRocks)if(r!=null){var bounds=r.bounds;bounds.Expand(.15f);r.forceRenderingOff=bounds.Contains(camera.transform.position)||(bounds.IntersectRay(ray,out float distance)&&distance<delta.magnitude-.3f);}
        }
        void OnEnable(){if(Ready)foreach(var source in LocalAudio)if(source!=null&&source.clip!=null)source.Play();}
        void OnDisable(){foreach(var source in LocalAudio)if(source!=null)source.Stop();foreach(var r in OpaqueEdgeRocks)if(r!=null)r.forceRenderingOff=false;}
    }
}
