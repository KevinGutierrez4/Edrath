using UnityEngine;

namespace Edrath.Prologue
{
    // Local presentation only: it cannot acquire the Fragment, mark the player or advance a save.
    public sealed class PrologueFragmentPresentation:MonoBehaviour
    {
        [SerializeField] Transform body;
        [SerializeField] Transform[] slivers;
        [SerializeField] Renderer[] veins;
        [SerializeField] LineRenderer[] currents;
        [SerializeField] ParticleSystem motes;
        [SerializeField] Light glow;
        [SerializeField] PrologueExplorationBinding explorer;
        Vector3 bodyRest;Quaternion bodyRotation;
        Vector3[] rests;Quaternion[] rotations;
        readonly Vector3[] points=new Vector3[48];
        MaterialPropertyBlock block;
        float clock;
        public float Proximity{get;private set;}
        public float SceneTime=>clock;
        public ParticleSystem Motes=>motes;
        public Transform Body=>body;
        public float Awakening {get;set;}
        public float OfferAmount {get;set;}
        public Vector3 OfferedPoint {get;set;}
        public void Configure(Transform artifact,Transform[] pieces,Renderer[] seams,LineRenderer[] ribbons,ParticleSystem particles,Light light,PrologueExplorationBinding player)
        {body=artifact;slivers=pieces;veins=seams;currents=ribbons;motes=particles;glow=light;explorer=player;}
        void Awake()
        {
            if(glow!=null)glowRest=glow.transform.position;
            moteRest=motes.transform.position;
            bodyRest=body.localPosition;bodyRotation=body.localRotation;
            rests=new Vector3[slivers.Length];rotations=new Quaternion[slivers.Length];block=new MaterialPropertyBlock();
            for(int i=0;i<slivers.Length;i++){rests[i]=slivers[i].localPosition;rotations[i]=slivers[i].localRotation;}
        }
        Vector3 coreOffset,glowRest,moteRest;
        bool measured;
        void LateUpdate()
        {
            if(Time.deltaTime<=0)return;clock+=Time.deltaTime;
            float distance=explorer!=null&&explorer.Ready?Vector3.Distance(explorer.Player.transform.position,transform.position):20;
            Proximity=Mathf.MoveTowards(Proximity,1-Mathf.InverseLerp(2,11,distance),Time.deltaTime*.65f);
            float breathing=.5f+.5f*Mathf.Sin(clock*1.1f);float intensity=.55f+Proximity*.8f+breathing*.12f+Awakening*2.5f;
            body.localPosition=bodyRest+Vector3.up*(Mathf.Sin(clock*.73f)*.027f);
            body.localRotation=bodyRotation*Quaternion.Euler(0,Mathf.Sin(clock*.37f)*3,0);
            if(OfferAmount>0){
                // The main stone leans toward the hand. Its splinter bridges the final gap.
                if(!measured){
                    var pieces=body.GetComponentsInChildren<MeshRenderer>();
                    if(pieces.Length>0){
                        var bounds=pieces[0].bounds;
                        foreach(var piece in pieces)bounds.Encapsulate(piece.bounds);
                        coreOffset=bounds.center-body.position;
                    }
                    measured=true;
                }
                Vector3 toward=OfferedPoint-(body.position+coreOffset);
                var horizontal=Vector3.ProjectOnPlane(toward,Vector3.up);
                var reach=Vector3.ClampMagnitude(horizontal,.66f)+Vector3.up*Mathf.Clamp(toward.y,-.56f,.25f);
                body.position+=reach*OfferAmount;
                body.rotation=Quaternion.FromToRotation(Vector3.up,
                    Vector3.up+Vector3.ProjectOnPlane(toward,Vector3.up).normalized*(.38f*OfferAmount))*body.rotation;
            }
            for(int i=0;i<slivers.Length;i++)
            {
                float phase=clock*.55f+i*1.7f;
                var meters=new Vector3(Mathf.Sin(phase)*.027f,Mathf.Cos(phase*.8f)*.035f,Mathf.Cos(phase)*.016f);
                slivers[i].localPosition=rests[i]+slivers[i].parent.InverseTransformVector(meters);
                if(i==0&&OfferAmount>0)slivers[i].localPosition=Vector3.Lerp(slivers[i].localPosition,slivers[i].parent.InverseTransformPoint(OfferedPoint),OfferAmount);
                slivers[i].localRotation=rotations[i]*Quaternion.Euler(Mathf.Sin(phase)*3,Mathf.Sin(phase*.7f)*4,Mathf.Cos(phase)*2);
            }
            foreach(var seam in veins){seam.GetPropertyBlock(block);block.SetFloat("_Intensity",intensity);block.SetFloat("_FlowTime",clock);seam.SetPropertyBlock(block);}
            // Keep the orbit, motes and light with the stone as it leaves the pedestal.
            Vector3 shift=body.position-body.parent.TransformPoint(bodyRest);
            motes.transform.position=moteRest+shift;
            if(glow!=null)glow.transform.position=Vector3.Lerp(glowRest+shift,OfferedPoint,OfferAmount*.68f);
            for(int k=0;k<currents.Length;k++)
            {
                var line=currents[k];float start=clock*(k%2==0?.25f:-.21f)+k*2.1f;
                for(int i=0;i<points.Length;i++)
                {
                    float t=i/(float)(points.Length-1),a=start+t*Mathf.PI*1.3f;float r=.54f+.08f*Mathf.Sin(t*Mathf.PI);
                    var v=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r*.65f,Mathf.Sin(a*1.3f+k)*.16f);
                    points[i]=new Vector3(v.x,v.y+.7f,v.z)+line.transform.InverseTransformVector(shift);
                    if(OfferAmount>0){
                        float converge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.98f,OfferAmount));
                        var edge=body.position+coreOffset;
                        var braid=Vector3.Lerp(edge,OfferedPoint,t)+v*(.26f*Mathf.Sin(t*Mathf.PI));
                        points[i]=Vector3.Lerp(points[i],line.transform.InverseTransformPoint(braid),converge);
                    }
                }
                line.widthMultiplier=.012f+.036f*OfferAmount;line.SetPositions(points);line.GetPropertyBlock(block);block.SetFloat("_Intensity",intensity*(.55f+OfferAmount*1.7f));block.SetFloat("_FlowTime",clock+k);line.SetPropertyBlock(block);
            }
            if(glow!=null)glow.intensity=.6f+Proximity*.7f+breathing*.08f+Awakening*2.5f;
            var emission=motes.emission;emission.rateOverTime=8+Proximity*18;
        }
        void OnDestroy(){if(motes!=null)motes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
    }
}
