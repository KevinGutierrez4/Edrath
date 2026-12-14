using System;
using Edrath.Enemies;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.Xalkora
{
    // Visual child only. Never writes the actor transform, NavMesh, damage or attack clocks.
    [DefaultExecutionOrder(520)] public sealed class XalkoraCreatureMotion:MonoBehaviour
    {
        public enum Anatomy { Upright, SixLegged, Quadruped, Rooted }
        public enum MotionState { Idle, Walk, Anticipation, Attack, Recovery, Hurt, PhaseChange, Falling, Dead }
        const int Columns=40,Rows=40;
        EnemyActor actor;EnemyPresentation look;SpriteRenderer source;XalkoraFrontier frontier;
        Mesh mesh;MeshRenderer skin;Transform visual;MaterialPropertyBlock block;
        Vector3[] rest,vertices;Vector2[] uv;Color[] colors;Sprite bound;Color lastColor;SupportData support;float[] supportPoints;
        readonly System.Collections.Generic.Dictionary<string,SupportData> supportByTexture=new System.Collections.Generic.Dictionary<string,SupportData>();
        [Serializable]public sealed class SupportData{public int columns=40,rows=40;public SupportFrame[] frames;}
        [Serializable]public sealed class SupportFrame{public float[] points;}
        readonly Vector3[] anchors=new Vector3[6],offsets=new Vector3[6];readonly bool[] planted=new bool[6];
        Vector3 previousPosition;float cycle,clock,blendSpeed,lean,leanVelocity,deathClock;int direction,legs;
        bool initialized,feetReady;SpriteRenderer[] echoes;MeshRenderer[] echoSkins;Material echoMaterial;
        public int EchoMeshCount=>echoSkins==null?0:echoSkins.Length;
        public int VisibleEchoCount{get{int n=0;if(echoSkins!=null)foreach(var r in echoSkins)if(r!=null&&r.enabled)n++;return n;}}
        public Anatomy BodyType{get;private set;}
        public MotionState State{get;private set;}
        public Mesh RenderMesh=>mesh;public MeshRenderer Skin=>skin;
        public float AnimationClock=>clock;public float GaitCycle=>cycle;public float DeathProgress=>Mathf.Clamp01(deathClock/.95f);
        public int Evaluations{get;private set;}public int WalkEvaluations{get;private set;}public int RecoveryEvaluations{get;private set;}
        public float MaximumVertexTravel{get;private set;}
        public int GroundPenetrationFrames{get;private set;}
        public float MinimumVisibleHeight
        {
            get{if(vertices==null||supportPoints==null)return 0;float min=float.PositiveInfinity;for(int i=0;i<supportPoints.Length;i+=2){float gx=supportPoints[i],gy=supportPoints[i+1];int x=Mathf.Clamp(Mathf.FloorToInt(gx),0,Columns-1),y=Mathf.Clamp(Mathf.FloorToInt(gy),0,Rows-1),k=y*(Columns+1)+x;float fx=gx-x,fy=gy-y;float h=fx+fy<=1?vertices[k].y+(vertices[k+1].y-vertices[k].y)*fx+(vertices[k+Columns+1].y-vertices[k].y)*fy:vertices[k+Columns+2].y+(vertices[k+Columns+1].y-vertices[k+Columns+2].y)*(1-fx)+(vertices[k+1].y-vertices[k+Columns+2].y)*(1-fy);min=Mathf.Min(min,h);}return min;}
        }
        public void Initialize(EnemyActor owner)
        {
            actor=owner;look=GetComponent<EnemyPresentation>();source=look.BodyRenderer;frontier=FindAnyObjectByType<XalkoraFrontier>();
            var mask=Resources.Load<TextAsset>("Phase11/CreatureSupport/"+actor.Definition.DirectionalArt.Frames[0].texture.name);if(mask==null)throw new InvalidOperationException("Authored creature support data missing");support=JsonUtility.FromJson<SupportData>(mask.text);if(support.columns!=Columns||support.rows!=Rows||support.frames.Length!=64)throw new InvalidOperationException("Creature support topology mismatch");
            string id=actor.Definition.Id;BodyType=id.EndsWith("insecto-acido")||id.EndsWith("matriarca-prismatica")?Anatomy.SixLegged:id.EndsWith("quimera-jungla")||id.EndsWith("devorarramas")?Anatomy.Quadruped:id.EndsWith("mimico-vegetal")?Anatomy.Rooted:Anatomy.Upright;
            legs=BodyType==Anatomy.SixLegged?6:BodyType==Anatomy.Upright?2:4;
            visual=new GameObject("XalkoraArticulatedBody").transform;visual.SetParent(source.transform,false);
            mesh=new Mesh{name="XalkoraContinuousMotion_"+id};mesh.MarkDynamic();visual.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            skin=visual.gameObject.AddComponent<MeshRenderer>();skin.sharedMaterial=source.sharedMaterial;skin.shadowCastingMode=ShadowCastingMode.Off;
            block=new MaterialPropertyBlock();previousPosition=actor.transform.position;initialized=true;
        }
        static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        void Bind(Sprite sprite,int pose,int viewDirection)
        {
            if(bound==sprite)return;bound=sprite;if(!supportByTexture.TryGetValue(sprite.texture.name,out support)){var data=Resources.Load<TextAsset>("Phase11/CreatureSupport/"+sprite.texture.name);if(data==null)throw new InvalidOperationException("Missing per-texture opaque support");support=JsonUtility.FromJson<SupportData>(data.text);supportByTexture.Add(sprite.texture.name,support);}supportPoints=support.frames[pose*8+viewDirection].points;if(supportPoints==null||supportPoints.Length<4)throw new InvalidOperationException("Empty opaque support contour");
            int count=(Columns+1)*(Rows+1);rest=new Vector3[count];vertices=new Vector3[count];uv=new Vector2[count];colors=new Color[count];
            var rect=sprite.rect;float ppu=sprite.pixelsPerUnit;var triangles=new int[Columns*Rows*6];
            for(int y=0;y<=Rows;y++)for(int x=0;x<=Columns;x++)
            {
                int k=y*(Columns+1)+x;float px=rect.width*x/Columns,py=rect.height*y/Rows;
                rest[k]=new Vector3((px-sprite.pivot.x)/ppu,(py-sprite.pivot.y)/ppu,0);
                // A sample on the exact cell edge can read its neighbour. Stay inside the
                // first/last texel centres without trimming any source pixels.
                uv[k]=new Vector2((rect.x+Mathf.Lerp(.5f,rect.width-.5f,x/(float)Columns))/sprite.texture.width,(rect.y+Mathf.Lerp(.5f,rect.height-.5f,y/(float)Rows))/sprite.texture.height);
                if(x==Columns||y==Rows)continue;int t=(y*Columns+x)*6;triangles[t]=k;triangles[t+1]=k+Columns+1;triangles[t+2]=k+1;triangles[t+3]=k+1;triangles[t+4]=k+Columns+1;triangles[t+5]=k+Columns+2;
            }
            mesh.Clear();mesh.vertices=rest;mesh.uv=uv;mesh.triangles=triangles;lastColor=new Color(-1,-1,-1,-1);
            block.SetTexture("_MainTex",sprite.texture);block.SetColor("_TintColor",Color.white);skin.SetPropertyBlock(block);
        }
        void Feet(float h,float distance)
        {
            float width=BodyType==Anatomy.Upright?.20f:BodyType==Anatomy.SixLegged?.72f:.58f;
            cycle+=distance/Mathf.Max(.25f,h*(BodyType==Anatomy.Upright?.48f:.38f))*Mathf.PI*2;
            for(int i=0;i<legs;i++)
            {
                float x=Mathf.Lerp(-width,width,(i+.5f)/legs)*h;
                float phase=Mathf.Repeat(cycle/(Mathf.PI*2)+(i%2)*.5f+(BodyType==Anatomy.SixLegged?(i/2)*.12f:0),1);
                bool plant=phase<.62f;Vector3 foot=new Vector3(x,0,0);
                if(!feetReady||plant&&!planted[i])anchors[i]=visual.TransformPoint(foot);
                if(blendSpeed<.05f){offsets[i]=Vector3.Lerp(offsets[i],Vector3.zero,Mathf.Clamp01(Time.deltaTime*9));planted[i]=false;continue;}
                if(plant)offsets[i]=Vector3.ClampMagnitude(visual.InverseTransformPoint(anchors[i])-foot,h*.18f);
                else
                {
                    float swing=(phase-.62f)/.38f;Vector3 along=visual.InverseTransformVector(actor.Mover.Velocity.normalized);
                    offsets[i]=along*(Mathf.Lerp(-.08f,.08f,Smooth(0,1,swing))*h)+Vector3.up*(Mathf.Sin(swing*Mathf.PI)*h*(BodyType==Anatomy.SixLegged?.065f:.095f));
                }
                planted[i]=plant;
            }
            feetReady=true;
        }
        void LateUpdate()
        {
            if(!initialized||actor==null||source==null)return;
            bool active=frontier==null||frontier.CombatActive;
            if(Time.timeScale<=0||Time.deltaTime<=0||actor.Vitals.Alive&&!active){source.enabled=false;previousPosition=actor.transform.position;return;}
            float dt=Time.deltaTime;clock+=dt;
            float h=actor.Definition.Height;Vector3 delta=Vector3.ProjectOnPlane(actor.transform.position-previousPosition,Vector3.up);previousPosition=actor.transform.position;
            float distance=delta.magnitude;if(distance>h*1.5f){distance=0;feetReady=false;}
            float speed=actor.Vitals.Alive?actor.Mover.Velocity.magnitude:0;blendSpeed=Mathf.MoveTowards(blendSpeed,speed,dt*8);
            if(direction!=look.Direction){feetReady=false;direction=look.Direction;}
            State=!actor.Vitals.Alive?(deathClock<.95f?MotionState.Falling:MotionState.Dead):Time.time-actor.LastDamageAt<.24f?MotionState.Hurt:actor.Brain.State==EnemyState.PhaseTransition?MotionState.PhaseChange:actor.Attack.Stage==EnemyAttackStage.Windup?MotionState.Anticipation:actor.Attack.Stage==EnemyAttackStage.Active?MotionState.Attack:actor.Attack.Stage==EnemyAttackStage.Recovery?MotionState.Recovery:blendSpeed>.12f?MotionState.Walk:MotionState.Idle;
            if(!actor.Vitals.Alive)deathClock+=dt;
            int pose=State==MotionState.Dead?7:State==MotionState.Falling||State==MotionState.Hurt?6:State==MotionState.Anticipation?4:State==MotionState.Attack||State==MotionState.Recovery?5:0;
            // Gait and breathing are continuous geometry, not an alternating pair of drawings.
            var sprite=actor.Definition.DirectionalArt.Frame(pose,direction);source.sprite=sprite;Bind(sprite,pose,XalkoraCast.SourceDirection(actor.Definition.Id,direction));source.enabled=false;
            Feet(h,distance);if(State==MotionState.Walk)WalkEvaluations++;if(State==MotionState.Recovery)RecoveryEvaluations++;
            float wind=0,strike=0,recovery=0,ultimate=1;var attack=actor.Attack.Current;
            if(attack!=null){if(State==MotionState.Anticipation)wind=Smooth(0,1,actor.Attack.Elapsed/Mathf.Max(.01f,attack.Windup));if(State==MotionState.Attack)strike=1;if(State==MotionState.Recovery){recovery=Mathf.Clamp01((actor.Attack.Elapsed-attack.Windup-attack.ActiveSeconds)/Mathf.Max(.01f,attack.Recovery));strike=1-Smooth(0,1,recovery);}if(attack.Ultimate)ultimate=1.5f;}
            bool beast=attack!=null&&XalkoraRepertoire.IsBeast(actor.Definition.Id);
            if(beast&&State==MotionState.Attack)strike=BeastStrike(attack.RepertoireId,Mathf.Clamp01((actor.Attack.Elapsed-attack.Windup)/attack.ActiveSeconds));
            float desired=(-wind*.045f+strike*.09f)*ultimate;
            lean=Mathf.SmoothDamp(lean,desired,ref leanVelocity,.055f,Mathf.Infinity,dt);
            Vector3 aim=visual.InverseTransformVector(attack!=null?actor.Attack.LockedDirection:transform.forward);aim.y=0;aim=aim.sqrMagnitude>.01f?aim.normalized:Vector3.right;
            float hurt=State==MotionState.Hurt?Mathf.Sin(Mathf.Clamp01((Time.time-actor.LastDamageAt)/.24f)*Mathf.PI):0;
            float breathe=Mathf.Sin(clock*(actor.Definition.Role==EnemyRole.Boss?1.9f:2.6f)+(float)(actor.SpawnId%7));
            float fold=State==MotionState.Falling?Smooth(0,1,DeathProgress):0;
            float width=BodyType==Anatomy.Upright?.20f:BodyType==Anatomy.SixLegged?.72f:.58f;
            for(int k=0;k<rest.Length;k++)
            {
                var p=rest[k];float y=p.y/h;float torso=Smooth(.22f,.62f,y);float feet=1-Smooth(.08f,BodyType==Anatomy.Upright?.40f:.48f,y);
                float slot=Mathf.Clamp((p.x/h+width)/(width*2)*legs-.5f,0,legs-1);int lo=Mathf.FloorToInt(slot),hi=Mathf.Min(legs-1,lo+1);
                Vector3 foot=Vector3.Lerp(offsets[lo],offsets[hi],slot-lo)*feet;
                Vector3 v=p+foot*Mathf.Clamp01(blendSpeed);
                if(State!=MotionState.Dead)
                {
                    // Continuous torso/head weighting keeps neck and head connected to the same surface.
                    v.y+=h*(breathe*.006f*torso+Mathf.Sin(cycle*2)*.009f*(1-feet)*Mathf.Clamp01(blendSpeed));
                    v.x+=h*Mathf.Sin(clock*1.4f+y*1.7f)*.007f*torso*(BodyType==Anatomy.Rooted?2:1);
                    v+=aim*(h*lean*Smooth(.08f,.72f,y));
                    float arm=Smooth(.18f,.40f,Mathf.Abs(p.x)/h)*Smooth(.25f,.48f,y)*(1-Smooth(.78f,1.1f,y));
                    if(attack!=null&&attack.Delivery!=EnemyDelivery.Melee&&!beast){v.y+=h*arm*(wind*.045f+strike*.075f)*ultimate;v.x+=Mathf.Sign(p.x)*h*arm*strike*.035f;}
                    else v.x+=Mathf.Sign(p.x)*h*arm*(wind*-.03f+strike*.075f)*ultimate;
                    if(attack!=null&&attack.Delivery==EnemyDelivery.Choreography&&State!=MotionState.Falling&&State!=MotionState.Hurt)
                    {
                        float q=Mathf.Clamp01((actor.Attack.Elapsed-attack.Windup)/attack.ActiveSeconds),beat=Mathf.Sin(q*Mathf.PI),roll=Mathf.Sin(q*Mathf.PI*2),side=Mathf.Sign(p.x);
                        float doing=State==MotionState.Attack?1:0;string id=actor.Definition.Id;
                        // Family anatomy, not the generic ranged/melee pose. Continuous weights
                        // carry neck and head with the torso on the same connected mesh.
                        if(beast)
                        {
                            // A limb's forceful stroke follows the same active clock as its contact.
                            // Feet remain in their existing support field; no second root mover.
                            float impact=doing*strike;
                            if(id.EndsWith("cazador-lianas")){v+=aim*h*arm*(impact*.17f-wind*.06f);v.x+=side*h*arm*impact*(q<.5f?.08f:-.08f);}
                            else if(id.EndsWith("quimera-jungla")){v+=aim*h*torso*impact*.12f;v.y-=h*torso*(wind*.035f+impact*.055f);v.x+=h*torso*impact*(attack.RepertoireId.EndsWith("tail")?roll*.08f:0);}
                            else {v.y+=h*arm*(wind*.17f-impact*.13f);v+=aim*h*torso*impact*.09f;v.y-=h*torso*impact*.04f;}
                        }
                        else if(id.EndsWith("insecto-acido")){v.y-=h*torso*(wind*.04f+doing*beat*.055f);v+=aim*h*torso*doing*beat*.06f;}
                        else if(id.EndsWith("sacerdote-esporas")){v.y+=h*arm*(wind*.07f+doing*beat*.12f);v.x+=side*h*arm*doing*roll*.03f;}
                        else if(id.EndsWith("mimico-vegetal")){v.x+=p.x*torso*(wind*-.1f+doing*beat*.15f);v.y-=h*torso*doing*beat*.05f;}
                        else if(id.EndsWith("quimera-jungla")){v.x+=h*torso*doing*roll*.065f;v.y-=h*torso*(wind*.035f+doing*beat*.035f);}
                        else if(id.EndsWith("heraldo-micotico")){v.y+=h*arm*doing*Mathf.Sin(q*Mathf.PI*4)*.045f;v.x+=side*h*arm*(wind*.04f+doing*beat*.08f);}
                        else if(id.EndsWith("devorarramas")){v.y-=h*torso*(wind*.055f+doing*Mathf.Abs(roll)*.06f);v+=aim*h*torso*doing*beat*.07f;}
                        else if(id.EndsWith("matriarca-prismatica")){v.x+=side*h*torso*(wind*.035f+doing*beat*.07f);v.y+=h*torso*doing*roll*.025f;}
                        else if(id.EndsWith("oraculo-esporal")){v.x+=h*torso*doing*roll*.055f;v.y+=h*arm*(wind*.055f+doing*beat*.08f);}
                        else if(id.EndsWith("madre-esporas")){v.x+=side*h*arm*(wind*.055f+doing*beat*.1f)*ultimate;v.y+=h*torso*doing*beat*.035f;}
                    }
                    if(State==MotionState.PhaseChange){v.y+=h*.025f*torso*Mathf.Sin(clock*9);v.x+=Mathf.Sign(p.x)*h*.025f*arm;}
                    v-=visual.InverseTransformVector(actor.LastHit.Direction)*h*.035f*hurt*torso;
                    if(fold>0)
                    {
                        float upper=Smooth(.12f,.66f,y),side=Mathf.Sin(direction*Mathf.PI*.25f);if(Mathf.Abs(side)<.1f)side=1;
                        float degrees=BodyType==Anatomy.Upright?78:BodyType==Anatomy.SixLegged?24:BodyType==Anatomy.Quadruped?43:34;
                        float angle=fold*degrees*Mathf.Deg2Rad*upper*Mathf.Sign(side),c=Mathf.Cos(angle),s=Mathf.Sin(angle),hip=h*.18f;
                        // Hip/torso hinge and buckling supports, not vertical scaling of the drawing.
                        float dx=v.x,dy=v.y-hip;v.x=c*dx-s*dy;v.y=s*dx+c*dy+hip-h*fold*(BodyType==Anatomy.Upright?.16f:.20f);
                        v.x+=Mathf.Sign(p.x)*h*.06f*fold*feet;
                    }
                }
                vertices[k]=v;MaximumVertexTravel=Mathf.Max(MaximumVertexTravel,(v-p).magnitude);
            }
            if(State==MotionState.Falling){float lift=Mathf.Max(0,-MinimumVisibleHeight+.002f);if(lift>0)for(int k=0;k<vertices.Length;k++)vertices[k].y+=lift;if(MinimumVisibleHeight<-.003f)GroundPenetrationFrames++;}
            mesh.vertices=vertices;mesh.RecalculateBounds();
            if(lastColor!=source.color){lastColor=source.color;for(int k=0;k<colors.Length;k++)colors[k]=lastColor;mesh.colors=colors;}
            skin.enabled=true;Evaluations++;UpdateEchoes();
        }
        public static float BeastStrike(string pattern,float t)
        {
            float Stroke(float a,float b)=>Smooth(a,a+(b-a)*.35f,t)*(1-Smooth(b-(b-a)*.25f,b,t));
            if(pattern.EndsWith("hunter_cross"))return Mathf.Max(Stroke(.12f,.36f),Stroke(.56f,.82f));
            if(pattern.EndsWith("devo_trample"))return Mathf.Max(Stroke(.10f,.28f),Mathf.Max(Stroke(.38f,.56f),Stroke(.66f,.84f)));
            return Stroke(.14f,.8f);
        }
        void UpdateEchoes()
        {
            if(!actor.Definition.Id.EndsWith("oraculo-esporal"))return;
            if(echoes==null)
            {
                var parent=source.transform.parent;var a=parent.Find("PerceptionEcho_NoCollider_0");var b=parent.Find("PerceptionEcho_NoCollider_1");if(a==null||b==null)return;
                echoes=new[]{a.GetComponent<SpriteRenderer>(),b.GetComponent<SpriteRenderer>()};echoSkins=new MeshRenderer[2];echoMaterial=new Material(skin.sharedMaterial){renderQueue=3000};echoMaterial.SetFloat("_ZWrite",0);
                for(int i=0;i<2;i++)
                {
                    // Unity prohibits MeshFilter and SpriteRenderer on the same object.
                    // Keep the presentation anchor and place the articulated mesh on a child.
                    var go=new GameObject("ArticulatedEcho_NoCollider");go.layer=echoes[i].gameObject.layer;go.transform.SetParent(echoes[i].transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;echoSkins[i]=go.AddComponent<MeshRenderer>();echoSkins[i].sharedMaterial=echoMaterial;echoSkins[i].shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            for(int i=0;i<2;i++){echoSkins[i].enabled=echoes[i].enabled;echoes[i].enabled=false;block.SetColor("_TintColor",echoes[i].color);echoSkins[i].SetPropertyBlock(block);}block.SetColor("_TintColor",Color.white);
        }
        void OnDisable(){if(source!=null)source.enabled=true;if(skin!=null)skin.enabled=false;if(echoSkins!=null)foreach(var r in echoSkins)if(r!=null)r.enabled=false;feetReady=false;}
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(echoMaterial!=null)Destroy(echoMaterial);}
    }
}
