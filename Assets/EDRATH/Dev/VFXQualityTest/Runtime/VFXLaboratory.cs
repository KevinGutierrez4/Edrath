using System;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Edrath.Dev.VFX
{
    public sealed class VFXLaboratory:MonoBehaviour
    {
        public Material EnergyMaterial,HazeMaterial;
        public Mesh FragmentMesh;
        public Camera DemonstrationCamera;
        public SpriteRenderer[] ReferenceSprites;
        public bool AutoRepeat=true,ManualSimulation;
        public bool Initialized{get;private set;}
        public bool Paused{get;private set;}
        public int SpawnRequests{get;private set;}
        public int PoolMisses{get;private set;}
        public int Selected{get;private set;}=-1;
        public float Clock{get;private set;}
        public int ActiveCount{get{int n=0;if(pool!=null)foreach(var f in pool)if(f.Active)n++;return n;}}
        public int ParticleCount{get{int n=0;if(pool!=null)foreach(var f in pool)n+=f.Particles;return n;}}
        public int VertexCount{get{int n=0;if(pool!=null)foreach(var f in pool)n+=f.Vertices;return n;}}
        LabEffect[] pool;Material energy,haze;uint sequence=71;float nextAuto;
        public static Vector3 Station(int i)=>new Vector3(i%2==0?-6:6,0,i<2?-5:7);
        void Start()=>Initialize();
        public void Initialize()
        {
            if(Initialized)return;if(EnergyMaterial==null||HazeMaterial==null||FragmentMesh==null)throw new InvalidOperationException("Lab resources missing");
            energy=new Material(EnergyMaterial){name="Lab shared energy runtime"};haze=new Material(HazeMaterial){name="Lab shared haze runtime"};pool=new LabEffect[16];
            for(int kind=0;kind<4;kind++)for(int copy=0;copy<4;copy++){var go=new GameObject(((LabEffectKind)kind)+" pooled "+copy);go.layer=30;go.transform.SetParent(transform,false);go.transform.localPosition=Station(kind);var f=go.AddComponent<LabEffect>();f.Initialize((LabEffectKind)kind,energy,haze,FragmentMesh);pool[kind*4+copy]=f;}
            Initialized=true;Overview();
        }
        public bool Trigger(int kind)
        {
            if(!Initialized||kind<0||kind>3)return false;SpawnRequests++;for(int i=kind*4;i<kind*4+4;i++)if(!pool[i].Active){pool[i].Play(++sequence);return true;}PoolMisses++;return false;
        }
        public void Clear(){if(pool!=null)foreach(var f in pool)f.Clear();}
        public void TogglePause()=>Paused=!Paused;
        public void Tick(float dt)
        {
            if(!Initialized||Paused)return;Clock+=dt;energy.SetFloat("_Clock",Clock);haze.SetFloat("_Clock",Clock);foreach(var f in pool)f.Tick(dt);
            if(AutoRepeat&&Clock>nextAuto){nextAuto=Clock+5.5f;if(Selected>=0)Trigger(Selected);else for(int i=0;i<4;i++)Trigger(i);}
            if(ReferenceSprites!=null)foreach(var sprite in ReferenceSprites)if(sprite!=null){var d=DemonstrationCamera.transform.position-sprite.transform.position;d.y=0;if(d.sqrMagnitude>0)sprite.transform.rotation=Quaternion.LookRotation(d);}
        }
        void Update()
        {
            if(!Initialized)return;if(!ManualSimulation)Tick(Time.deltaTime);
            var k=Keyboard.current;if(k==null)return;
            if(k.digit1Key.wasPressedThisFrame)Select(0);if(k.digit2Key.wasPressedThisFrame)Select(1);if(k.digit3Key.wasPressedThisFrame)Select(2);if(k.digit4Key.wasPressedThisFrame)Select(3);
            if(k.digit0Key.wasPressedThisFrame||k.escapeKey.wasPressedThisFrame)Overview();
            if(k.spaceKey.wasPressedThisFrame){Clear();for(int i=0;i<4;i++)Trigger(i);}if(k.rKey.wasPressedThisFrame){Clear();if(Selected>=0)Trigger(Selected);else for(int i=0;i<4;i++)Trigger(i);}
            if(k.pKey.wasPressedThisFrame)TogglePause();if(k.xKey.wasPressedThisFrame)Clear();if(k.lKey.wasPressedThisFrame)AutoRepeat=!AutoRepeat;
        }
        public void Select(int kind){Clear();Focus(kind);Trigger(kind);}
        public void Focus(int kind)
        {
            Selected=kind;var at=Station(kind)+new Vector3(0,1,0);DemonstrationCamera.orthographicSize=3.65f;DemonstrationCamera.transform.position=at+new Vector3(7,6,-11);DemonstrationCamera.transform.LookAt(at);
        }
        public void Overview(){Selected=-1;var at=new Vector3(0,0,1);DemonstrationCamera.orthographicSize=14.6f;DemonstrationCamera.transform.position=at+new Vector3(16,23,-28);DemonstrationCamera.transform.LookAt(at);}
        void OnDestroy(){if(energy!=null)Destroy(energy);if(haze!=null)Destroy(haze);}
    }
}
