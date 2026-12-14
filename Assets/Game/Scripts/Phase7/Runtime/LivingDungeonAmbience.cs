using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Edrath.UI;

namespace Edrath.Veldrath
{
    // Scene presentation/geometry adapter; it never advances mechanisms, input or damage clocks.
    public sealed class LivingDungeonAmbience : MonoBehaviour
    {
        [Serializable] public sealed class Sway { public Transform Target; public float Degrees=1; public float Phase; [NonSerialized] public Quaternion Rest; }
        public int Dungeon, ImportedInstances, AddedCollisionCount, PresentationRevision=1;
        public Transform CollisionRoot;
        public Collider[] OpenedBoundarySections=Array.Empty<Collider>();
        public Vector3[] JourneyWaypoints=Array.Empty<Vector3>();
        public Sway[] Motion=Array.Empty<Sway>();
        public AudioSource[] LocalAudio=Array.Empty<AudioSource>();
        public ParticleSystem[] Airflow=Array.Empty<ParticleSystem>();
        public Transform[] AirflowCloth=Array.Empty<Transform>();
        public GameObject BarrierPrefab, TotemPrefab;
        public bool Ready {get;private set;}
        public int HiddenPrototypeLabels {get;private set;}
        public int RenderedGateSegments {get;private set;}
        public float MotionClock {get;private set;}
        public Vector3[] AirflowDirections {get;private set;}=Array.Empty<Vector3>();
        VeldrathWorldDirector world;
        int lastMask=int.MinValue; float nextLabelScan;
        sealed class PollenArt {public PollenExposureVolume Owner;public ParticleSystem Particles;public bool? Toxic;}
        readonly List<PollenArt> pollenArt=new List<PollenArt>();float nextPollenScan;
        public int PollenMarkers=>pollenArt.Count;
        IEnumerator Start()
        {
            while(world==null||!world.Ready){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            var old=GetScene<DungeonInteriorPresentation>().FirstOrDefault();
            while(old!=null&&!old.GatesReady)yield return null;
            AlignSanctuaryAltarCollision();
            foreach(var motion in Motion)if(motion.Target!=null)motion.Rest=motion.Target.localRotation;
            string[] names=Dungeon==2?new[]{"WhisperCrossingGate0","WhisperCrossingGate1","WhisperCrossingGate2"}:Dungeon==3?new[]{"PollenVentilationGate"}:new[]{"RootGate0","RootGate1"};
            float[] widths=Dungeon==2?WhisperGroveLayout.GateWidths:Dungeon==3?new[]{VeldrathDungeonDefinition.Load(2).GateWidth}:new[]{22f,22f};
            for(int i=0;i<names.Length;i++)
            {
                var gate=gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name==names[i]);
                if(gate==null){Debug.LogError("Living dungeon gate owner missing: "+names[i]);continue;}
                foreach(var r in gate.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                int count=Mathf.CeilToInt(widths[i]/4f);float unit=widths[i]/count;
                for(int n=0;n<count;n++)
                {
                    var art=Instantiate(BarrierPrefab,gate.transform,false);art.name="IntertwinedRootArt";
                    art.transform.localPosition=new Vector3(-widths[i]*.5f+unit*(n+.5f),-.04f,(n%2)*.08f);
                    art.transform.localScale=Vector3.one*unit;
                    if(n%2==1)art.transform.localScale=new Vector3(-unit,unit,unit);
                    RenderedGateSegments++;
                }
            }
            // Keep the existing SapSeal meshes: their one/three marks carry the whisper clues.
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var pillar in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="CarvedRootPillar"))
            {
                // Keep the carved stem behind the original clue marks; add only its rooted base.
                if(TotemPrefab!=null){var art=Instantiate(TotemPrefab,pillar.parent,false);art.name="RootClueHousing";art.transform.localScale=Vector3.one*.66f;}
            }
            foreach(var source in LocalAudio)if(source!=null&&source.clip!=null){EdrathAudioChannel.Register(source);source.Play();}
            AirflowDirections=new Vector3[Airflow.Length];HideLabels();TickAirflow();Ready=true;
        }
        void AlignSanctuaryAltarCollision()
        {
            if(Dungeon!=4||CollisionRoot==null)return;
            var proxy=CollisionRoot.GetComponentsInChildren<BoxCollider>(true).FirstOrDefault(c=>c.name=="AltarProxy");
            var model=GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.sharedMesh!=null&&
                f.GetComponentsInParent<Transform>(true).Any(t=>t.name=="Env_15_RootAltar"));
            if(proxy==null||model==null)return;
            // The retained proxy used a 1.6m depth for a 3.7m altar. Match the actual
            // imported mesh in proxy-local space, without resizing or moving the art.
            var source=model.sharedMesh.bounds;var conversion=proxy.transform.worldToLocalMatrix*model.transform.localToWorldMatrix;
            var bounds=new Bounds(conversion.MultiplyPoint3x4(source.center),Vector3.zero);
            for(int i=0;i<8;i++)bounds.Encapsulate(conversion.MultiplyPoint3x4(source.center+
                Vector3.Scale(source.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            proxy.center=bounds.center;proxy.size=bounds.size;
            // Physics and pathfinding must agree. This one stationary carve belongs
            // to the same existing proxy and is destroyed with its scene, not per frame.
            var obstacle=proxy.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if(obstacle==null)obstacle=proxy.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.enabled=false;obstacle.shape=UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.center=proxy.center;obstacle.size=proxy.size;
            obstacle.carving=true;obstacle.carveOnlyStationary=true;obstacle.carvingTimeToStationary=0;obstacle.enabled=true;
            Physics.SyncTransforms();
        }
        T[] GetScene<T>()where T:Component=>gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
        void HideLabels()
        {
            int count=0;foreach(var label in GetScene<TextMesh>())
            {var r=label.GetComponent<Renderer>();if(r!=null){r.enabled=false;count++;}}
            HiddenPrototypeLabels=count;nextLabelScan=Time.unscaledTime+1;
        }
        void TickAirflow()
        {
            if(Dungeon!=3||world==null||world.Canonical==null)return;
            int mask=world.Canonical.Facts.Regional.airflowMask;if(mask==lastMask)return;lastMask=mask;
            for(int i=0;i<Airflow.Length;i++)
            {
                float side=Mathf.Sign(BlackPollenLayout.Valves[i].x);bool extraction=(mask&(1<<i))!=0;
                var direction=Vector3.right*side*(extraction?1:-1);AirflowDirections[i]=direction;
                if(Airflow[i]!=null){var velocity=Airflow[i].velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=direction.x*.55f;velocity.y=.025f;velocity.z=.08f;}
                if(i<AirflowCloth.Length&&AirflowCloth[i]!=null)AirflowCloth[i].localRotation=Quaternion.Euler(extraction?12:-12,side>0?90:-90,0);
            }
        }
        void TickPollen()
        {
            if(Dungeon!=3||Airflow.Length==0)return;
            if(Time.unscaledTime>=nextPollenScan)
            {
                pollenArt.RemoveAll(a=>a.Owner==null);nextPollenScan=Time.unscaledTime+.5f;
                foreach(var owner in GetScene<PollenExposureVolume>())
                {
                    if(owner.Area.size.sqrMagnitude<1||pollenArt.Any(a=>a.Owner==owner))continue;
                    var line=owner.GetComponent<LineRenderer>();if(line!=null)line.widthMultiplier=.022f;
                    var go=new GameObject("StateDrivenPollenMotes");go.transform.SetParent(owner.transform,false);go.transform.position=owner.Area.center;
                    var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main=ps.main;main.loop=true;main.duration=8;main.startLifetime=6;main.startSpeed=.015f;main.startSize=.04f;main.maxParticles=64;main.simulationSpace=ParticleSystemSimulationSpace.World;
                    var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(owner.Area.size.x,1.5f,owner.Area.size.z);
                    go.GetComponent<ParticleSystemRenderer>().sharedMaterial=Airflow[0].GetComponent<ParticleSystemRenderer>().sharedMaterial;
                    pollenArt.Add(new PollenArt{Owner=owner,Particles=ps});ps.Play();
                }
            }
            foreach(var art in pollenArt)
            {
                if(art.Owner==null)continue;bool toxic=art.Owner.Toxic;if(art.Toxic==toxic)continue;art.Toxic=toxic;
                var main=art.Particles.main;main.startColor=toxic?new Color(.62f,.56f,.25f,.33f):new Color(.30f,.55f,.46f,.15f);
                var emission=art.Particles.emission;emission.rateOverTime=toxic?7:2;
            }
        }
        Transform traveller;
        float nextLookup;
        float Breeze(Sway bend)
        {
            if(Edrath.UI.EdrathUiTheme.ReducedMotion)return 0;
            float gust=.8f+.24f*Mathf.Sin(MotionClock*.61f+bend.Phase);
            if(traveller!=null&&Dungeon==2)
                gust+=1.55f*Mathf.Clamp01(1-(bend.Target.position-traveller.position).sqrMagnitude/12);
            return gust*bend.Degrees;
        }
        void Update()
        {
            if(!Ready)return;
            if(Time.unscaledTime>=nextLabelScan)HideLabels();
            if(Time.timeScale<=0)return;
            MotionClock+=Time.deltaTime;
            if(traveller==null&&Time.time>=nextLookup)
            {
                nextLookup=Time.time+2;
                traveller=FindAnyObjectByType<Edrath.Player.ProtagonistController>()?.transform;
            }
            foreach(var motion in Motion)if(motion.Target!=null)motion.Target.localRotation=motion.Rest*Quaternion.Euler(Mathf.Sin(MotionClock*.7f+motion.Phase)*Breeze(motion),0,Mathf.Sin(MotionClock*.43f+motion.Phase)*Breeze(motion)*.6f);
            TickAirflow();
            TickPollen();
        }
        void OnDisable(){foreach(var source in LocalAudio)if(source!=null)source.Stop();}
    }
}
