using Edrath.Enemies;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        VeldrathOverture overture;
        void EnterChamber(int next)
        {
            var arena=Host.Arena;
            if(next==2 && (InSanctuary||LocalDungeonIndex>=0) && next<arena.Waves.Length)
            {
                if(overture==null)overture=gameObject.AddComponent<VeldrathOverture>();
                if(!overture.Advance(arena,InSanctuary?3:LocalDungeonIndex))return;
            }
            arena.StartNextWave();
        }
    }

    // A visual stand-in at the authored spawn. No colliders or AI until the arena takes over.
    public sealed class VeldrathOverture:MonoBehaviour
    {
        public const float Duration=3.25f;
        public bool Finished {get;private set;}
        public bool Showing=>stage!=null&&stage.activeSelf;
        GameObject stage;
        SpriteRenderer body;
        Light pulse;
        AudioSource sting;
        EnemyDefinition boss;
        Vector3 focus;
        float elapsed,initialYaw,initialPitch;
        int seen,region;
        LineRenderer[] strands;
        LineRenderer ring;
        Mesh ritual;
        Material surface;
        Transform carving;
        readonly RepertoireMeshBuilder geometry=new RepertoireMeshBuilder();
        void Release(){
            if(ritual!=null)Destroy(ritual);
            if(surface!=null)Destroy(surface);
            ritual=null;surface=null;
        }
        void OnDestroy(){Release();}
        LineRenderer[] motes;
        static readonly Color[] Tints={new Color(1,.54f,.14f),new Color(.31f,1,.64f),new Color(.84f,.35f,1),new Color(.32f,.87f,1)};
        LineRenderer Trace(Material material,int count)
        {
            var line=new GameObject("Savia").AddComponent<LineRenderer>();
            line.transform.SetParent(stage.transform,false);line.useWorldSpace=false;
            line.positionCount=count;line.sharedMaterial=material;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        bool Begin(ArenaDirector arena,int index)
        {
            var wave=arena.Waves[2];
            if(wave.Enemies.Length==0)return false;
            var spawn=wave.Enemies[0];
            boss=EnemySpawnResolver.Resolve(arena.Profiles,spawn);
            if(boss==null||boss.DirectionalArt==null||!boss.DirectionalArt.Complete||
               !NavMesh.SamplePosition(spawn.Position,out var floor,2,NavMesh.AllAreas))return false;
            region=index;focus=floor.position;
            var rig=arena.Binding.CameraRig;
            initialYaw=rig.RenderedYaw;initialPitch=rig.RenderedPitch;
            stage=new GameObject("Despertar en la sala");
            stage.transform.SetParent(transform,true);stage.transform.position=focus;
            body=new GameObject("Guardián").AddComponent<SpriteRenderer>();
            body.transform.SetParent(stage.transform,false);body.sharedMaterial=arena.SpriteMaterial;
            body.transform.localScale=Vector3.one*GuardianHeraldry.Scale(boss.Id);
            pulse=new GameObject("Resplandor").AddComponent<Light>();pulse.transform.SetParent(stage.transform,false);pulse.type=LightType.Point;pulse.range=8;pulse.color=Tints[index];
            pulse.transform.position=focus+Vector3.up*1.5f;
            carving=new GameObject("Vestigios").transform;
            carving.SetParent(stage.transform,false);
            ritual=new Mesh{name="Vestigios de Veldrath"};ritual.MarkDynamic();
            carving.gameObject.AddComponent<MeshFilter>().sharedMesh=ritual;
            surface=RepertoireSurface.Create(boss.Id);
            carving.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
            ring=Trace(arena.TelegraphMaterial,65);
            strands=new LineRenderer[18];
            for(int i=0;i<strands.Length;i++)strands[i]=Trace(arena.TelegraphMaterial,9);
            motes=new LineRenderer[50];
            for(int i=0;i<motes.Length;i++)motes[i]=Trace(arena.TelegraphMaterial,2);
            sting=new GameObject("Despertar").AddComponent<AudioSource>();sting.transform.SetParent(transform,false);
            sting.playOnAwake=false;sting.clip=Resources.Load<AudioClip>("Overture/Herald"+index)??Resources.Load<AudioClip>("Overture/Awakening");
            EdrathAudioChannel.RegisterMusic(sting);EdrathAudioChannel.SetBaseVolume(sting,.64f);
            if(sting.clip!=null)sting.Play();
            return true;
        }
        public bool Advance(ArenaDirector arena,int index)
        {
            if(Finished||index<0||index>3)return true;
            if(stage==null&&!Begin(arena,index))return true;
            if(seen>0&&seen<Time.frameCount-1)sting.UnPause();seen=Time.frameCount;
            if(!Showing){stage.SetActive(true);sting.UnPause();}
            elapsed+=Time.deltaTime;
            float t=elapsed;
            var rig=arena.Binding.CameraRig;
            Vector3 offset=focus-arena.Player.transform.position;
            if(rig.IsFreeOrbit&&t<.8f&&offset.sqrMagnitude>1)
            {
                float k=Mathf.SmoothStep(0,1,t/.8f);
                rig.SetOrbitAngles(Mathf.LerpAngle(initialYaw,Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg-24f,k),Mathf.Lerp(initialPitch,17,k));
            }
            var toward=Vector3.ProjectOnPlane(rig.Output.transform.position-focus,Vector3.up).normalized;
            if(toward.sqrMagnitude>.01f)body.transform.rotation=Quaternion.LookRotation(-toward);
            float emerge=Mathf.SmoothStep(0,1,(t-.32f)/1.05f);
            float flash=Mathf.Exp(-Mathf.Abs(t-1.37f)*5);
            float fade=Mathf.Clamp01((Duration-t)/.68f);
            carving.rotation=body.transform.rotation;
            carving.localScale=Vector3.one*Mathf.Lerp(1,body.transform.localScale.x,.58f);
            geometry.Arrival(region,t,fade);
            geometry.Apply(ritual);
            surface.SetFloat("_Clock",t);
            float h=boss.Height*body.transform.localScale.x;
            Vector3 pos=focus+Vector3.up*boss.HoverHeight;
            if(region==1)pos+=Vector3.up*(1-emerge*emerge)*4;
            else if(region==3)pos+=Vector3.forward*(1-emerge)*2.2f;
            else pos-=Vector3.up*h*(region==2?1.25f:.14f)*(1-emerge);
            body.transform.position=pos;
            body.sprite=boss.DirectionalArt.Frame(t<.8f?1:t<1.37f?4:t<1.76f?5:t<2.2f?4:t<2.71f?1:0,0);
            body.color=Color.Lerp(new Color(.56f,.53f,.62f,1),Color.white,Mathf.SmoothStep(0,1,(t-.35f)/1.08f));
            pulse.transform.position=focus+toward*1.3f+Vector3.up*1.6f;
            pulse.intensity=(2.65f*emerge+7*flash)*fade;
            float wave=Mathf.Clamp01((t-1.37f)/1.1f);
            ring.enabled=wave>0&&wave<1;
            ring.startWidth=ring.endWidth=.12f*(1-wave);
            ring.startColor=ring.endColor=Tints[region]*(1-wave);
            for(int i=0;i<=64;i++){
                float a=i*Mathf.PI/32;
                ring.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(.45f+wave*4)+Vector3.up*.08f);
            }
            for(int i=0;i<strands.Length;i++)
            {
                var line=strands[i];float a=i*2.39996f,phase=i*.235f;
                float k=Mathf.SmoothStep(0,1,(t-.025f*i)/.9f)*fade;
                float spread=1.2f+.9f*Mathf.Sin(i*43)*.55f;
                line.startWidth=k*(region==1?.023f:.09f);line.endWidth=.003f;
                line.startColor=Tints[region]*(.5f+flash);line.endColor=new Color(1,1,1,0);
                for(int j=0;j<=8;j++)
                {
                    float u=j/8f,angle=a+u*(region==3?1.6f:.24f);
                    float r=spread*(1+.16f*Mathf.Sin(j*4+i))*(1+.5f*wave);
                    var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    float y=.05f+k*u*(1.1f+.55f*Mathf.Sin(phase+t)+flash);
                    if(region==1){y=pos.y-focus.y+.6f+u*5;r*=.25f+u;}
                    if(region==2){y+=Mathf.Repeat(t*.8f+phase,1)*1.7f;r+=.35f*Mathf.Sin(t+i);line.startWidth=.042f*k;y-=u*.96f*k;}
                    line.SetPosition(j,radial*r+Vector3.up*y);
                }
            }
            for(int i=0;i<motes.Length;i++)
            {
                float a=i*2.4f,u=(t-1.31f-(i%8)*.033f)/(1.04f+.1f*(i%9));
                var spark=motes[i];
                spark.enabled=u>0&&u<1;
                if(!spark.enabled)continue;
                var ray=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float height=(1.5f+(i%7)*.46f)*u;
                var p=ray*(.35f+u*(1.2f+.24f*(i%6)))+Vector3.up*(height*(region==2?1:1-u*.87f)+.15f);
                spark.startWidth=.065f*(1-u);spark.endWidth=.006f;
                spark.startColor=Color.Lerp(Tints[region],Color.white,.6f);spark.endColor=Tints[region];
                spark.SetPosition(0,p);spark.SetPosition(1,p-(Vector3.up*(1.1f-u)+ray*.6f)*.16f);
            }
            if(t<Duration)return false;
            Finished=true;Destroy(stage);return true;
        }
        void LateUpdate()
        {
            if(!Finished&&Showing&&seen!=Time.frameCount&&Time.timeScale<=0&&sting.isPlaying)sting.Pause();
        }
        void OnDisable(){if(stage!=null)stage.SetActive(false);if(sting!=null)sting.Stop();}
    }
}


