using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed class XalkoraSporeTrap:MonoBehaviour
    {
        public enum Phase{Dormant,Warning,Release,Recovery}
        public Phase Stage{get;private set;}public int Releases{get;private set;}
        XalkoraFrontier actor;ParticleSystem dust;float timer;Material material;Mesh particle;
        public void Initialize(Material spores)
        {
            material=new Material(spores){name="LocalizedSporeTrap"};material.SetColor("_BaseColor",new Color(.43f,.2f,.49f));material.SetFloat("_Emission",.3f);
            var go=new GameObject("VolumetricSporePuffs");go.transform.SetParent(transform,false);go.transform.localPosition=Vector3.up*.3f;dust=go.AddComponent<ParticleSystem>();dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=dust.main;main.startLifetime=2;main.startSpeed=.45f;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.10f);main.maxParticles=450;main.simulationSpace=ParticleSystemSimulationSpace.Local;var shape=dust.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=65;shape.radius=1.2f;var emission=dust.emission;emission.enabled=false;var renderer=dust.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;particle=Resources.Load<Mesh>("EnemyAbilities/Debris3D");renderer.mesh=particle;renderer.sharedMaterial=material;dust.Play();
        }
        void Update()
        {
            if(Time.timeScale<=0)return;if(actor==null)actor=FindAnyObjectByType<XalkoraFrontier>();if(actor==null||!actor.Inside||actor.CaptureState().dungeon!=2){Stage=Phase.Dormant;timer=0;return;}if(!actor.CombatActive)return;float distance=Vector3.Distance(actor.transform.position,transform.position);
            timer+=Time.deltaTime;if(Stage==Phase.Dormant&&distance<5){Stage=Phase.Warning;timer=0;dust.Emit(14);}else if(Stage==Phase.Warning&&timer>1.5f){Stage=Phase.Release;timer=0;Releases++;dust.Emit(180);if(distance<2.8f)actor.GetComponent<CombatStatusReceiver>()?.ApplyPoison(gameObject,2,3,3);}else if(Stage==Phase.Release&&timer>1.1f){Stage=Phase.Recovery;timer=0;}else if(Stage==Phase.Recovery&&timer>5){Stage=Phase.Dormant;timer=0;}
        }
        void OnDestroy(){if(material!=null)Destroy(material);}
    }
}
