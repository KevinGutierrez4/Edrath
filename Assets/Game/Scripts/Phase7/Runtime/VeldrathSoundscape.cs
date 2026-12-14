using UnityEngine;
using Edrath.UI;
namespace Edrath.Veldrath
{
    // Scene-owned layers reuse the approved music, foliage, wood, air and stone recordings.
    [DisallowMultipleComponent]
    public sealed class VeldrathSoundscape:MonoBehaviour
    {
        CanonicalVeldrathDirector owner;VeldrathSoundscapeBank bank;AudioSource score,combat,air,details,steps,ritual;float ritualMix,crescendo;int footfall;bool inRitual;
        GroveWhisperPlayback whisper;VeldrathCityArrival arrival;float mix,stride,detailAt,fade;Vector3 prior;bool paused;
        public AudioSource Score=>score;public AudioSource Ambience=>air;public AudioSource CombatLayer=>combat;
        public int DetailEvents{get;private set;}
        public int RegionStyle{get;private set;}=-1;
        public bool Arriving=>arrival!=null&&arrival.Running;
        VeldrathQuestWorld narrator;
        public bool VoiceDucked{get;private set;}
        public void Bind(CanonicalVeldrathDirector canonical)
        {
            if(owner!=null)return;owner=canonical;bank=Resources.Load<VeldrathSoundscapeBank>("VeldrathSoundscape");if(bank==null){Debug.LogError("Missing Veldrath soundscape bank");return;}
            if(owner.gameObject.scene.path==Edrath.Core.PhaseSevenScenes.Reference)
                gameObject.AddComponent<ForestDrizzle>().Bind(owner);
            RegionStyle=owner.InSanctuary?3:owner.LocalDungeonIndex;
            score=Source("Veldrath · cuerda y campanas",true,true);combat=Source("Veldrath · pulso de combate",true,true);air=Source("Veldrath · aire cercano",true,false);details=Source("Veldrath · acentos del lugar",false,false);steps=Source("Veldrath · pasos",false,false);
            string motif=RegionStyle==0?"Lamento":RegionStyle==1?"Susurros":RegionStyle==2?"Polen":RegionStyle==3?"Santuario":null;
            score.clip=(motif==null?null:Resources.Load<AudioClip>("ForestVoices/"+motif))??Resources.Load<AudioClip>("Overture/Hollow")??bank.Score;
            combat.clip=Resources.Load<AudioClip>("ForestVoices/Combate")??bank.Combat;
            ritual=Source("Veldrath · Rito de la savia",true,true);
            ritual.clip=Resources.Load<AudioClip>("Overture/Rite");
            EdrathAudioChannel.SetBaseVolume(ritual,0);
            air.clip=RegionStyle==1?bank.ForestBed:RegionStyle==2&&bank.AirBed!=null?bank.AirBed:RegionStyle>=0?bank.DungeonBed:bank.ForestBed;
            // Keep musical layers together; only the environmental bed is filtered.
            if(RegionStyle>=0){var filter=air.gameObject.AddComponent<AudioLowPassFilter>();filter.cutoffFrequency=RegionStyle==2?2100:RegionStyle==0?3700:RegionStyle==1?6500:4600;}
            details.spatialBlend=.75f;details.rolloffMode=AudioRolloffMode.Linear;details.minDistance=2;details.maxDistance=19;
            double start=AudioSettings.dspTime+.12;score.PlayScheduled(start);combat.PlayScheduled(start);air.PlayScheduled(start);
            prior=owner.Host.Actor.transform.position;detailAt=Time.time+3;arrival=FindAnyObjectByType<VeldrathCityArrival>();whisper=owner.GetComponentInChildren<GroveWhisperPlayback>();
        }
        AudioSource Source(string name,bool loop,bool music)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.loop=loop;s.spatialBlend=0;s.dopplerLevel=0;s.volume=0;s.priority=music?140:180;
            if(music)EdrathAudioChannel.RegisterMusic(s);else EdrathAudioChannel.Register(s);return s;
        }
        AudioSource bell;
        AudioClip tone;
        int bellIndex;
        float chimeAt;
        void Chimes(float gain)
        {
            if(RegionStyle>=0||narrator==null||!narrator.Ready)return;
            var p=owner.Host.Actor.transform.position;
            float dist=Vector2.Distance(new Vector2(p.x,p.z),new Vector2(250,32));
            if(bell)EdrathAudioChannel.SetBaseVolume(bell,gain*.23f*Mathf.InverseLerp(38,12,dist));
            if(Time.time<chimeAt||dist>34||gain<.65f)return;
            int count=narrator.Session.VeldrathFact("d3.boss")?4:narrator.Session.VeldrathFact("d2.boss")?3:narrator.Session.VeldrathFact("d1.boss")?2:narrator.Session.VeldrathFact("d0.boss")?1:0;
            if(count==0){chimeAt=Time.time+2;return;}
            if(!bell){
                bell=Source("Veldrath · campanas de regreso",false,true);
                const int rate=24000;
                var data=new float[rate*3];
                for(int i=0;i<data.Length;i++){
                    float t=i/(float)rate;
                    float w=t*2*Mathf.PI*293.665f;
                    float envelope=Mathf.Min(1,t*90)*Mathf.Exp(-1.92f*t)*Mathf.Clamp01(10*(3-t));
                    data[i]=envelope*(.45f*Mathf.Sin(w)+.21f*Mathf.Sin(w*2.004f)+.12f*Mathf.Sin(w*3.012f)*Mathf.Exp(-4*t));
                }
                tone=AudioClip.Create("Campana de plaza",data.Length,1,rate,false);tone.SetData(data,0);bell.clip=tone;
                EdrathAudioChannel.SetBaseVolume(bell,gain*.23f*Mathf.InverseLerp(38,12,dist));
            }
            bellIndex%=count;
            bell.pitch=bellIndex==0?1f:bellIndex==1?1.4983f:bellIndex==2?1.1892f:2f;
            bell.Play();bellIndex=(bellIndex+1)%count;chimeAt=Time.time+(bellIndex==0?52f:2.65f);
        }
        void OnDestroy(){if(tone)Destroy(tone);}
        AudioClip Accent()
        {
            if(RegionStyle==0)return DetailEvents%3==1?bank.StoneDrips??bank.Detail:bank.RootCreak??bank.Detail;
            if(RegionStyle==1)return DetailEvents%4==3?bank.RootCreak??bank.Detail:bank.Detail;
            if(RegionStyle==2)return DetailEvents%3==2?bank.RootCreak??bank.Detail:bank.StoneDrips??bank.Detail;
            if(RegionStyle==3)return DetailEvents%2==0?bank.BrazierCrackle??bank.Detail:bank.RootCreak??bank.Detail;
            return bank.Detail;
        }
        ForestDrizzle weather;float rain,lastLife=-1,burstAt=-10;
        ImpactPulse motor=new ImpactPulse();
        Edrath.Enemies.EnemyActor crowned;
        Light bloom;ParticleSystem flecks;int priorPhase;bool casting;
        void OnDisable()=>motor.Stop();
        void OnApplicationFocus(bool active){if(!active)motor.Stop();}
        void Respond(bool fighting)
        {
            if(RegionStyle<0&&weather==null)weather=GetComponent<ForestDrizzle>();
            rain=weather!=null?weather.Intensity:0;
            var arena=owner.Host.Arena;
            float life=arena.PlayerVitals.Health.Value;
            motor.Tick(life<lastLife);lastLife=life;
            Edrath.Enemies.EnemyActor leader=null;
            if(arena!=null)foreach(var unit in arena.Actors)
                if(unit!=null&&unit.Vitals.Alive&&unit.Category==Edrath.Enemies.EnemyCategory.Boss&&unit.Definition.Id.StartsWith("veldrath:")){leader=unit;break;}
            if(crowned!=leader||leader==null)
            {
                crowned=leader;priorPhase=1;casting=false;burstAt=-10;
                if(bloom!=null){bloom.intensity=0;flecks.Clear();}
            }
            if(leader==null)return;
            if(bloom==null)
            {
                var go=new GameObject("Pulso del guardián");go.transform.SetParent(transform,false);
                bloom=go.AddComponent<Light>();bloom.type=LightType.Point;bloom.range=10;
                flecks=go.AddComponent<ParticleSystem>();flecks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var m=flecks.main;m.startSpeed=0;m.maxParticles=220;m.simulationSpace=ParticleSystemSimulationSpace.World;
                var e=flecks.emission;e.enabled=false;var shape=flecks.shape;shape.enabled=false;
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial=arena.TelegraphMaterial;
                var size=flecks.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
                flecks.Play();
            }
            var fx=EdrathOptionsSettings.Choice("ForestEffects",3);
            float weight=EdrathUiTheme.ReducedMotion?0:fx==0?1:fx==1?.48f:.12f;
            string id=leader.Definition.Id;
            int style=id.Contains("vigia")?0:id.Contains("viuda")?1:id.Contains("sepulturero")?2:3;
            Color hue=style==0?new Color(1,.51f,.14f):style==1?new Color(.53f,1,.32f):style==2?new Color(.75f,.41f,1):new Color(.25f,1,.87f);
            var centre=leader.transform.position+Vector3.up*.68f;
            bloom.transform.position=centre+Vector3.up*1.4f;bloom.color=hue;
            bool phase=leader.Brain.Phase>priorPhase;
            bool unleash=leader.Brain.Phase>=2&&leader.Attack.Stage==Edrath.Enemies.EnemyAttackStage.Active;
            if((phase||unleash&&!casting)&&weight>0)
            {
                burstAt=Time.time;
                int n=Mathf.CeilToInt((phase?160:72)*weight);
                for(int i=0;i<n;i++)
                {
                    float angle=i*2.399963f,f=(i%13)/12f;
                    Vector3 d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    Vector3 tangent=new Vector3(-d.z,0,d.x);
                    var point=centre+d*(.28f+.4f*f);
                    Vector3 velocity;
                    if(style==0)velocity=d*(1.7f+.6f*Mathf.Cos(7*angle))+Vector3.up*(.45f+f*2);
                    else if(style==1){d=Quaternion.Euler(0,45*(i%8),0)*Vector3.forward;point=centre+d*(.45f+1.5f*f);velocity=-d*.58f+Vector3.up*(1.1f+f);}
                    else if(style==2)velocity=tangent*1.5f+Vector3.up*(1+f*2.1f)+d*f;
                    else velocity=new Vector3(Mathf.Sign(d.x)*(.6f+f*1.4f),1.6f+Mathf.Abs(d.z)*1.8f,.35f*d.z);
                    flecks.Emit(new ParticleSystem.EmitParams{position=point,velocity=velocity,startColor=Color.Lerp(hue,Color.white,.45f*f),startSize=.075f+.145f*f,startLifetime=.94f+f*.78f},1);
                }
            }
            priorPhase=leader.Brain.Phase;casting=unleash;
            bloom.intensity=weight*(priorPhase>=2?.95f:0)+weight*6*Mathf.Exp(-3*(Time.time-burstAt));
        }
        void Update()
        {
            if(owner==null||score==null)return;
            bool hold=Time.timeScale<=0;
            if(hold!=paused){paused=hold;if(!hold&&bell)bell.UnPause();foreach(var s in new[]{score,combat,air,details,steps,ritual}){if(hold)s.Pause();else s.UnPause();}}
            if(hold){if(bell&&bell.isPlaying)bell.Pause();motor.Stop();return;}
            
            bool cinematic=arrival!=null&&arrival.Running;
            fade=Mathf.MoveTowards(fade,cinematic?0:1,Time.deltaTime*.65f);
            bool fighting=owner.Host.Arena.State==Edrath.Enemies.ArenaState.Fighting;
            mix=Mathf.MoveTowards(mix,fighting?1:0,Time.deltaTime*(fighting?1.2f:.25f));
            VoiceDucked=whisper!=null&&whisper.IsPlaying;
            if(narrator==null)narrator=owner.Host.Actor.GetComponent<VeldrathQuestWorld>();
            float duck=VoiceDucked?.30f:owner.Host.Panel.IsOpen?.48f:narrator!=null&&narrator.MandateSpeaking?.72f:1;
            Chimes(fade*duck*(1-mix));
            bool boss=false,second=false;
            if(fighting && RegionStyle>=0 && ritual.clip!=null)
                foreach(var actor in owner.Host.Arena.Actors)
                    if(actor!=null && actor.Vitals.Alive && actor.Category==Edrath.Enemies.EnemyCategory.Boss){boss=true;second=actor.Brain.Phase>=2;break;}
            Respond(fighting);
            if(boss&&!inRitual){ritual.Stop();ritual.Play();}
            inRitual=boss;
            ritualMix=Mathf.MoveTowards(ritualMix,boss?1:0,Time.deltaTime*(boss?2.4f:.58f));
            if(!boss&&ritualMix==0&&ritual.isPlaying)ritual.Stop();
            crescendo=Mathf.MoveTowards(crescendo,second?1:0,Time.deltaTime*.65f);
            EdrathAudioChannel.SetBaseVolume(ritual,fade*duck*(.63f-.11f*crescendo)*ritualMix);
            float musicLevel=RegionStyle==2?.30f:RegionStyle==3?.40f:.38f;
            EdrathAudioChannel.SetBaseVolume(score,fade*duck*(1-ritualMix)*Mathf.Lerp(musicLevel*(1-.23f*rain),.06f,mix));
            EdrathAudioChannel.SetBaseVolume(combat,fade*duck*mix*(1-ritualMix+.52f*crescendo*ritualMix)*(RegionStyle==3?.38f:.32f));
            // Leave foreground attacks, impacts, mechanisms and voices room during combat.
            EdrathAudioChannel.SetBaseVolume(air,fade*duck*(RegionStyle==2?.32f:.30f+.11f*rain)*Mathf.Lerp(1,.66f,mix));
            EdrathAudioChannel.SetBaseVolume(details,fade*duck*.31f*Mathf.Lerp(1,.55f,mix));EdrathAudioChannel.SetBaseVolume(steps,fade*.34f);
            var foot=owner.Host.Actor.transform.position;float travelled=Vector3.ProjectOnPlane(foot-prior,Vector3.up).magnitude;prior=foot;
            if(travelled<1.5f&&!owner.Host.Arena.Player.InputSuspended)stride+=travelled;
            if(stride>.95f){stride%=.95f;steps.pitch=1+.043f*Mathf.Sin(++footfall*2.39996f);
                bool stone=RegionStyle==2||RegionStyle==3;
                bool wood=false;
                if(Physics.Raycast(foot+Vector3.up*.5f,Vector3.down,out var floor,1.6f,owner.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))
                {
                    string surface=floor.collider.name;
                    bool Named(string word)=>surface.IndexOf(word,System.StringComparison.OrdinalIgnoreCase)>=0;
                    wood=Named("bridge")||Named("puente")||Named("plank")||Named("deck")||Named("wood");
                    if(Named("stone")||Named("stair")||Named("slab")||Named("piedra")||Named("ruin"))stone=true;
                    if(Named("terrain")||Named("grass")||Named("earth"))stone=false;
                }
                if(wood){steps.pitch*=.76f;steps.PlayOneShot(bank.EarthStep,.78f);steps.PlayOneShot(bank.StoneStep,.27f);}
                else steps.PlayOneShot(stone?bank.StoneStep:bank.EarthStep);}
            if(Time.time>=detailAt&&!cinematic&&!VoiceDucked)
            {
                detailAt=Time.time+(RegionStyle==2?8:6)+(DetailEvents%4)*1.35f;
                details.pitch=.95f+(DetailEvents%4)*.027f;
                float angle=DetailEvents*2.39996f;details.transform.position=foot+new Vector3(Mathf.Cos(angle)*5,RegionStyle==1?3:1,Mathf.Sin(angle)*5);
                var clip=Accent();if(clip!=null){details.PlayOneShot(clip);DetailEvents++;}
            }
        }
    }
}

