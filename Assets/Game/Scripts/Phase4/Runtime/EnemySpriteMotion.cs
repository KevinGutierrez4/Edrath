using System.Collections.Generic;
using Edrath.Character;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.Enemies
{
    // A small CPU skin for the existing eight-view sprites. It owns only render geometry.
    // No skeleton package, texture mutation, Animator clock, root motion or gameplay callbacks.
    public sealed class EnemySpriteMotion:MonoBehaviour
    {
        private const int Columns=24, Rows=36;
        private sealed class BindFrame { public Vector3[] Points;public Vector2[] Uv;public int[] Triangles;public bool[] Opaque;public float Height; }
        private static readonly Dictionary<Sprite,BindFrame> Frames=new Dictionary<Sprite,BindFrame>();
        private static readonly Dictionary<Texture2D,Color32[]> Pixels=new Dictionary<Texture2D,Color32[]>();
        private EnemyActor actor;
        private EnemyVisualStyle style;
        private SpriteRenderer metadata;
        private MeshRenderer skin,ornaments;
        private Mesh mesh,ornamentMesh;
        private MaterialPropertyBlock block;
        private Vector3[] posed,ornamentRest,ornamentPosed;
        private Sprite currentSprite;
        private BindFrame bind;
        private EnemyVisualEffects fx;
        private Vector3 previousPosition, leftAnchor,rightAnchor,leftSwing,rightSwing;
        private Vector3 leftFoot,rightFoot,leftKnee,rightKnee,leftHip,rightHip;
        private bool leftWasPlant,rightWasPlant,initializedFeet;
        private float cycle,speed,clock,phaseChangedAt,deathFacing=1,nextStatusFx,previousCycle;
        private int previousPhase=1,damageEvents,lastDirection=-1;
        private ulong lastImpact;
        private float torsoAngle,armAngle,breath,h;
        private Quaternion torso;
        private Quaternion leftUpperRotation,leftLowerRotation,rightUpperRotation,rightLowerRotation;
        private Vector3 hipOffset,fallOffset;
        private Color tint;
        private bool dead;

        public string Pose{get;private set;}="Idle";
        public bool LeftPlanted{get;private set;}
        public bool RightPlanted{get;private set;}
        public Vector3 LeftFootWorld=>transform.TransformPoint(leftFoot);
        public Vector3 RightFootWorld=>transform.TransformPoint(rightFoot);
        public float Cycle=>cycle;
        public int Vertices=>posed!=null?posed.Length:0;
        public int PoseUpdates{get;private set;}
        public float AnimationClock=>clock;
        public Vector3 FootGeometryWorld(bool left)
        {
            if(bind==null||posed==null)return transform.position;
            float x=(left?-1:1)*h*.085f;
            for(int i=0;i<Columns;i++)
                if(bind.Points[i].x<=x&&bind.Points[i+1].x>=x)
                    return transform.TransformPoint(Vector3.Lerp(posed[i],posed[i+1],Mathf.InverseLerp(bind.Points[i].x,bind.Points[i+1].x,x)));
            return transform.TransformPoint(left?leftFoot:rightFoot);
        }
        public MeshRenderer SkinRenderer=>skin;
        public EnemyVisualEffects Effects=>fx;
        public EnemyVisualStyle Style=>style;
        public float LastEvaluationMicroseconds{get;private set;}
        public bool LegacyView {get;set;}

        public void Configure(EnemyActor subject,SpriteRenderer source,Material spriteMaterial,Material lineMaterial)
        {
            actor=subject;metadata=source;var library=Resources.Load<EnemyVisualLibrary>("EnemyVisualLibrary");
            style=library!=null?library.For(actor.Definition.Role):EnemyVisualLibrary.Default(actor.Definition.Role);
            style.Validate();transform.localScale=Vector3.one*style.Scale;previousPosition=actor.transform.position;
            mesh=new Mesh{name="EnemyArticulatedSprite"};mesh.MarkDynamic();
            var meshObject=new GameObject("ArticulatedPixels");meshObject.transform.SetParent(transform,false);meshObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            skin=meshObject.AddComponent<MeshRenderer>();skin.sharedMaterial=spriteMaterial;skin.shadowCastingMode=ShadowCastingMode.Off;skin.receiveShadows=true;
            block=new MaterialPropertyBlock();metadata.enabled=false;
            var trim=new GameObject("RoleSilhouette");trim.transform.SetParent(transform,false);
            ornamentMesh=new Mesh{name="EnemyRoleSilhouette"};trim.AddComponent<MeshFilter>().sharedMesh=ornamentMesh;
            ornaments=trim.AddComponent<MeshRenderer>();ornaments.sharedMaterial=lineMaterial;ornaments.shadowCastingMode=ShadowCastingMode.Off;
            fx=EnemyVisualEffects.Get(actor,lineMaterial,library);damageEvents=actor.Vitals.DamageEvents;
        }

        private static BindFrame Bind(Sprite sprite)
        {
            if(Frames.TryGetValue(sprite,out var result))return result;
            var texture=sprite.texture;var rect=sprite.rect;
            int minX=0,minY=0,maxX=(int)rect.width-1,maxY=(int)rect.height-1;
            if(texture.isReadable)
            {
                if(!Pixels.TryGetValue(texture,out var pixels)){pixels=texture.GetPixels32();Pixels.Add(texture,pixels);}
                minX=(int)rect.width;minY=(int)rect.height;maxX=maxY=0;
                for(int y=0;y<rect.height;y++)for(int x=0;x<rect.width;x++)
                    if(pixels[((int)rect.y+y)*texture.width+(int)rect.x+x].a>32)
                    {minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}
            }
            minX=Mathf.Max(0,minX-2);maxX=Mathf.Min((int)rect.width-1,maxX+2);
            int count=(Columns+1)*(Rows+1);result=new BindFrame{Points=new Vector3[count],Uv=new Vector2[count],Triangles=new int[Columns*Rows*6],Opaque=new bool[count],Height=(maxY-minY)/sprite.pixelsPerUnit};
            for(int y=0;y<=Rows;y++)for(int x=0;x<=Columns;x++)
            {
                int index=y*(Columns+1)+x;float px=Mathf.Lerp(minX,maxX,(float)x/Columns),py=Mathf.Lerp(minY,maxY,(float)y/Rows);
                result.Points[index]=new Vector3((px-sprite.pivot.x)/sprite.pixelsPerUnit,(py-minY)/sprite.pixelsPerUnit,0);
                result.Uv[index]=new Vector2((rect.x+px)/texture.width,(rect.y+py)/texture.height);
                result.Opaque[index]=!Pixels.TryGetValue(texture,out var sample)||sample[((int)rect.y+Mathf.RoundToInt(py))*texture.width+(int)rect.x+Mathf.RoundToInt(px)].a>32;
            }
            for(int y=0,i=0;y<Rows;y++)for(int x=0;x<Columns;x++)
            {
                int a=y*(Columns+1)+x,b=a+Columns+1;
                result.Triangles[i++]=a;result.Triangles[i++]=b;result.Triangles[i++]=a+1;
                result.Triangles[i++]=a+1;result.Triangles[i++]=b;result.Triangles[i++]=b+1;
            }
            Frames.Add(sprite,result);return result;
        }

        private void Select(Sprite sprite)
        {
            if(sprite==currentSprite)return;currentSprite=sprite;bind=Bind(sprite);h=bind.Height;
            posed=new Vector3[bind.Points.Length];mesh.Clear();mesh.vertices=bind.Points;mesh.uv=bind.Uv;mesh.triangles=bind.Triangles;
            var normals=new Vector3[posed.Length];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.back;mesh.normals=normals;
            block.SetTexture("_BaseMap",sprite.texture);block.SetTexture("_MainTex",sprite.texture);
            BuildSilhouette();
        }

        public void Render(Sprite sprite,int direction)
        {
            if(actor==null||sprite==null||skin==null)return;
            if(LegacyView){transform.localScale=Vector3.one;metadata.enabled=actor.Vitals.Alive;skin.enabled=false;ornaments.enabled=false;return;}
            transform.localScale=Vector3.one*style.Scale;metadata.enabled=false;Select(sprite);
            // Pause freezes posing, foot locks, feedback and death exactly, including its initial frame.
            if(Time.timeScale<=0&&PoseUpdates>0)return;
            long began=System.Diagnostics.Stopwatch.GetTimestamp();float dt=Time.deltaTime;clock+=dt;
            var displacement=actor.transform.position-previousPosition;previousPosition=actor.transform.position;
            float distance=Vector3.ProjectOnPlane(displacement,Vector3.up).magnitude;
            if(distance>1||lastDirection>=0&&Mathf.Abs(Mathf.DeltaAngle(lastDirection*45,direction*45))>90)initializedFeet=false;
            lastDirection=direction;
            float actualSpeed=actor.Mover.Velocity.magnitude;
            speed=Mathf.Lerp(speed,actualSpeed,1-Mathf.Exp(-dt*14));
            dead=!actor.Vitals.Alive;
            bool walking=!dead&&actor.Definition.Role!=EnemyRole.Flying&&actualSpeed>.06f;
            if(walking&&distance<1)cycle+=distance/style.Stride;
            Pose=dead?(Time.time-actor.DeathAt<.72f?"Death":"Dead"):actor.Status.Staggered?"Stagger":Time.time-actor.LastDamageAt<.22f?"Hurt":
                actor.Brain.State==EnemyState.PhaseTransition?"Special":actor.Attack.Stage!=EnemyAttackStage.Idle?actor.Attack.Stage.ToString():
                walking?(speed>actor.Definition.PatrolSpeed*1.25f?"Run":"Walk"):actor.Definition.Role==EnemyRole.Flying?"Hover":"Idle";
            SetPose(direction,dt);
            Feet(walking,dt);
            float minimum=float.PositiveInfinity;
            for(int i=0;i<posed.Length;i++){posed[i]=Deform(bind.Points[i]);if(bind.Opaque[i])minimum=Mathf.Min(minimum,posed[i].y);}
            float deathLift=dead?Mathf.Max(0,-actor.Definition.HoverHeight/style.Scale+.01f-minimum):0;
            if(deathLift>0)for(int i=0;i<posed.Length;i++)posed[i].y+=deathLift;
            mesh.vertices=posed;mesh.RecalculateBounds();
            for(int i=0;i<ornamentRest.Length;i++)
            {
                var point=ornamentRest[i];
                if(style.Role==EnemyRole.Flying&&!dead&&Pose!="Stagger")
                {float side=point.x<0?-1:1;var hinge=new Vector3(side*h*.17f,h*.7f,0);point=Quaternion.AngleAxis(side*Mathf.Sin(clock*5)*13,Vector3.forward)*(point-hinge)+hinge;}
                ornamentPosed[i]=TorsoPoint(point)+Vector3.up*deathLift;
            }
            ornamentMesh.vertices=ornamentPosed;ornamentMesh.RecalculateBounds();
            block.SetColor("_BaseColor",tint);block.SetColor("_Color",tint);skin.SetPropertyBlock(block);
            // A settled corpse remains still until the encounter retires it; no pop or looping death.
            skin.enabled=true;ornaments.enabled=true;
            Feedback(walking);
            PoseUpdates++;LastEvaluationMicroseconds=(float)((System.Diagnostics.Stopwatch.GetTimestamp()-began)*1000000.0/System.Diagnostics.Stopwatch.Frequency);
        }

        private void SetPose(int direction,float dt)
        {
            float side=direction<=3?-1:1;
            breath=Mathf.Sin(clock*(actor.Definition.Role==EnemyRole.Armored?1.5f:2.2f))*style.Breath;
            torsoAngle=breath*90;armAngle=walkingArm();hipOffset=new Vector3(0,-h*.035f+breath*.4f,0);fallOffset=Vector3.zero;
            tint=style.Tint;float hurtAge=Time.time-actor.LastDamageAt;
            var attack=actor.Attack.Current;
            if(actor.Attack.Stage!=EnemyAttackStage.Idle&&attack!=null)
            {
                float a=actor.Attack.Elapsed,windup=Mathf.SmoothStep(0,1,Mathf.Clamp01(a/attack.Windup));
                if(actor.Attack.Stage==EnemyAttackStage.Windup){armAngle=side*style.AttackAngle*windup;torsoAngle=-side*7*windup;hipOffset.y-=h*.025f*windup;}
                else if(actor.Attack.Stage==EnemyAttackStage.Active)
                {float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((a-attack.Windup)/attack.ActiveSeconds));armAngle=Mathf.Lerp(side*style.AttackAngle,-side*style.AttackAngle*.65f,t);torsoAngle=side*Mathf.Lerp(-7,11,t);}
                else
                {float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((a-attack.Windup-attack.ActiveSeconds)/attack.Recovery));armAngle=-side*style.AttackAngle*.65f*(1-t);torsoAngle=side*11*(1-t);}
                if(attack.Delivery==EnemyDelivery.Projectile||attack.Delivery==EnemyDelivery.Radial||attack.Delivery==EnemyDelivery.HealAllies)
                    armAngle=side*Mathf.Clamp(Mathf.Abs(armAngle),0,55);
            }
            if(actor.Attack.Current?.Vocal==true&&actor.Attack.Stage!=EnemyAttackStage.Idle){armAngle=0;torsoAngle=0;hipOffset=Vector3.zero;}
            if(actor.Brain.Phase!=previousPhase){previousPhase=actor.Brain.Phase;phaseChangedAt=Time.time;BuildSilhouette();}
            if(actor.Definition.Role==EnemyRole.Boss&&previousPhase==2)tint=Color.Lerp(tint,new Color(.97f,.7f,.87f),.45f);
            if(Pose=="Special"){armAngle=side*65*Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-phaseChangedAt)/.5f));torsoAngle=0;}
            if(!dead&&hurtAge<.25f)
            {float impulse=Mathf.Exp(-hurtAge*12)*Mathf.Sin(hurtAge*34);if(actor.Definition.Id.StartsWith("veldrath:")&&!Edrath.UI.EdrathUiTheme.ReducedMotion)hipOffset.x-=side*Mathf.Min(.18f,h*.072f)*impulse;torsoAngle+=side*style.HurtAngle*impulse;tint=Color.Lerp(tint,new Color(1,.72f,.6f),Mathf.Clamp01(1-hurtAge/.11f));}
            if(actor.Status.Staggered&&!dead){armAngle=-side*20;torsoAngle+=Mathf.Sin(clock*19)*3;hipOffset.y-=h*.05f;}
            if(actor.Definition.Role==EnemyRole.Flying&&!dead)hipOffset.y+=Mathf.Sin(clock*3.2f)*.035f;
            if(dead)
            {
                float t=Mathf.Clamp01((Time.time-actor.DeathAt)/.72f);t=Mathf.SmoothStep(0,1,t);
                deathFacing=side;torsoAngle=deathFacing*82*t;armAngle=-side*18*t;hipOffset=new Vector3(0,-h*(.035f+.25f*t),0);
                fallOffset.y=-actor.Definition.HoverHeight*t;
                tint=Color.Lerp(style.Tint,new Color(.24f,.23f,.25f),t*.8f);
            }
            // The armored source holds a single weapon across both hands. Rotating its two
            // halves independently would stretch that weapon. Its anticipation is carried
            // by the torso/knees; one-handed sources allow a bounded shoulder articulation.
            bool twoHanded=style.Role==EnemyRole.Armored||style.Role==EnemyRole.Elite||style.Role==EnemyRole.Boss;
            armAngle=twoHanded?0:Mathf.Clamp(armAngle,style.Role==EnemyRole.Normal||style.Role==EnemyRole.Flying?-30:-22,style.Role==EnemyRole.Normal||style.Role==EnemyRole.Flying?30:22);
            torso=Quaternion.AngleAxis(torsoAngle,Vector3.forward);
        }
        private float walkingArm()=>Mathf.Sin(cycle*Mathf.PI*2)*Mathf.Min(18,speed*7);

        private void Feet(bool walking,float dt)
        {
            leftHip=new Vector3(-h*.085f,h*.42f,0)+hipOffset;rightHip=new Vector3(h*.085f,h*.42f,0)+hipOffset;
            bool flying=actor.Definition.Role==EnemyRole.Flying;
            if(!initializedFeet)
            {
                leftAnchor=transform.TransformPoint(new Vector3(-h*.085f,0,0));rightAnchor=transform.TransformPoint(new Vector3(h*.085f,0,0));
                leftSwing=leftAnchor;rightSwing=rightAnchor;leftWasPlant=rightWasPlant=false;initializedFeet=true;
            }
            Foot(0,leftHip,ref leftAnchor,ref leftSwing,ref leftWasPlant,walking,dt,out leftFoot,out leftKnee,out bool lp);
            Foot(.5f,rightHip,ref rightAnchor,ref rightSwing,ref rightWasPlant,walking,dt,out rightFoot,out rightKnee,out bool rp);
            LeftPlanted=lp&&!dead;RightPlanted=rp&&!dead;
            if(dead||flying)
            {
                LeftPlanted=RightPlanted=false;
                leftFoot=new Vector3(-h*.085f,0,0);rightFoot=new Vector3(h*.085f,0,0);
                leftKnee=Vector3.Lerp(leftHip,leftFoot,.5f);rightKnee=Vector3.Lerp(rightHip,rightFoot,.5f);
            }
            leftUpperRotation=Quaternion.FromToRotation(Vector3.down,(leftKnee-leftHip).normalized);
            rightUpperRotation=Quaternion.FromToRotation(Vector3.down,(rightKnee-rightHip).normalized);
            leftLowerRotation=Quaternion.FromToRotation(Vector3.down,(leftFoot-leftKnee).normalized);
            rightLowerRotation=Quaternion.FromToRotation(Vector3.down,(rightFoot-rightKnee).normalized);
        }
        private void Foot(float offset,Vector3 hip,ref Vector3 anchor,ref Vector3 swing,ref bool wasPlant,bool walking,float dt,out Vector3 foot,out Vector3 knee,out bool planted)
        {
            float phase=Mathf.Repeat(cycle+offset,1);planted=walking&&phase<.55f;
            var forward=actor.Mover.Velocity.sqrMagnitude>.01f?actor.Mover.Velocity.normalized:actor.transform.forward;
            Vector3 rest=transform.TransformPoint(new Vector3(hip.x,0,0));
            if(planted)
            {
                if(!wasPlant)anchor=rest+forward*style.Stride*.19f;
                foot=transform.InverseTransformPoint(anchor);swing=anchor;
            }
            else if(walking)
            {
                float t=Mathf.Clamp01((phase-.55f)/.45f);var target=rest+forward*style.Stride*.19f;
                var point=Vector3.Lerp(swing,target,Mathf.SmoothStep(0,1,t))+Vector3.up*(Mathf.Sin(t*Mathf.PI)*style.StepHeight);
                foot=transform.InverseTransformPoint(point);
            }
            else{anchor=Vector3.Lerp(anchor,rest,1-Mathf.Exp(-dt*18));swing=anchor;foot=transform.InverseTransformPoint(anchor);}
            wasPlant=planted;
            var delta=foot-hip;float length=h*.21f,distance=Mathf.Clamp(delta.magnitude,.02f,length*1.995f);
            var axis=delta.sqrMagnitude>.0001f?delta.normalized:Vector3.down;
            // Bend toward the actor's actual facing, independent of the viewing direction.
            var hint=transform.InverseTransformDirection(actor.transform.forward);
            hint=Vector3.ProjectOnPlane(hint,axis).normalized;if(hint.sqrMagnitude<.01f)hint=Vector3.forward;
            knee=hip+axis*distance*.5f+hint*Mathf.Sqrt(Mathf.Max(0,length*length-distance*distance*.25f));
        }
        private Vector3 TorsoPoint(Vector3 point)
        {
            var pivot=new Vector3(0,h*.42f,0);
            return torso*(point-pivot)+pivot+hipOffset+fallOffset;
        }
        private Vector3 Deform(Vector3 v)
        {
            if(v.y<h*.36f&&Mathf.Abs(v.x)<h*.18f&&!dead)
            {
                bool left=v.x<0;var hip=left?leftHip:rightHip;var knee=left?leftKnee:rightKnee;var foot=left?leftFoot:rightFoot;
                var restHip=new Vector3(left?-h*.085f:h*.085f,h*.42f,0);var restKnee=new Vector3(restHip.x,h*.21f,0);
                if(v.y<h*.05f)return foot+new Vector3(v.x-restHip.x,v.y,0);
                var upper=hip+(left?leftUpperRotation:rightUpperRotation)*(v-restHip);
                var lower=knee+(left?leftLowerRotation:rightLowerRotation)*(v-restKnee);
                float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(h*.18f,h*.24f,v.y));
                var leg=Vector3.Lerp(lower,upper,blend)+fallOffset;
                return Vector3.Lerp(leg,TorsoPoint(v),Mathf.SmoothStep(0,1,Mathf.InverseLerp(h*.28f,h*.36f,v.y)));
            }
            float armWeight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(h*.13f,h*.21f,Mathf.Abs(v.x)))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(h*.76f,h*.85f,v.y)));
            if(armWeight>0)
            {
                float side=v.x<0?-1:1;var shoulder=new Vector3(side*h*.14f,h*.73f,0);
                float angle=(v.x<0?-1:1)==(lastDirection<=3?-1:1)?armAngle:-armAngle*.4f;
                if(actor.Attack.Current!=null&&(actor.Attack.Current.Delivery==EnemyDelivery.Radial||actor.Attack.Current.Delivery==EnemyDelivery.HealAllies)||Pose=="Special")angle=side*Mathf.Abs(armAngle);
                v=Vector3.Lerp(v,Quaternion.AngleAxis(angle,Vector3.forward)*(v-shoulder)+shoulder,armWeight);
            }
            return TorsoPoint(v);
        }

        private void Feedback(bool walking)
        {
            if(actor.Vitals.DamageEvents!=damageEvents)
            {damageEvents=actor.Vitals.DamageEvents;fx.Burst(actor.Muzzle,new Color(.72f,.48f,.26f),actor.Definition.Role==EnemyRole.Armored?8:5,.04f,.35f);}
            if(dead)
            {if(lastImpact!=ulong.MaxValue){lastImpact=ulong.MaxValue;fx.Burst(actor.Muzzle,style.Accent,10,.06f,.1f);}return;}
            if(actor.Attack.Stage==EnemyAttackStage.Active&&lastImpact!=actor.Attack.AttackId)
            {
                lastImpact=actor.Attack.AttackId;fx.Burst(actor.Muzzle,actor.Attack.Current.Telegraph,actor.Definition.Role==EnemyRole.Boss?8:4,.045f,.15f);
            }
            if(walking&&Mathf.FloorToInt(cycle*2)!=Mathf.FloorToInt(previousCycle*2))
                fx.Burst((LeftPlanted?LeftFootWorld:RightFootWorld)+Vector3.up*.02f,new Color(.42f,.39f,.34f),2,.055f,.1f);
            previousCycle=cycle;
            if(Time.time>=nextStatusFx&&(actor.Status.Poisoned||actor.Status.Staggered||actor.Brain.State==EnemyState.PhaseTransition))
            {
                nextStatusFx=Time.time+.25f;fx.Burst(actor.Muzzle+Vector3.up*.2f,actor.Status.Poisoned?new Color(.47f,.7f,.18f):style.Accent,2,.035f,.15f);
            }
        }

        private void BuildSilhouette()
        {
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            var across=style.Role==EnemyRole.Flying?Vector3.right:-transform.InverseTransformDirection(actor.transform.right);
            System.Func<float,float,Vector3> point=(x,y)=>across*(x*h)+Vector3.up*(y*h)+Vector3.back*.018f;
            System.Action<float,float,float,float,Color> rect=(x,y,w,height,color)=>
            {
                int i=vertices.Count;vertices.Add(point(x,y));vertices.Add(point(x+w,y));vertices.Add(point(x+w,y+height));vertices.Add(point(x,y+height));
                color=new Color(color.r*.42f,color.g*.42f,color.b*.42f,color.a);
                for(int j=0;j<4;j++)colors.Add(color);triangles.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
            };
            Color dark=Color.Lerp(style.Accent,Color.black,.6f),edge=Color.Lerp(style.Accent,Color.white,.2f);
            switch(style.Role)
            {
                case EnemyRole.Normal:rect(-.075f,.35f,.15f,.035f,dark);break;
                case EnemyRole.Armored:
                    for(int i=0;i<3;i++){rect(-.23f-i*.015f,.68f-i*.035f,.1f,.045f,i==0?edge:dark);rect(.13f+i*.015f,.68f-i*.035f,.1f,.045f,i==0?edge:dark);}break;
                case EnemyRole.Ranged:
                    rect(.18f,.4f,.055f,.4f,dark);for(int i=0;i<3;i++)rect(.18f+i*.017f,.8f,.009f,.12f,edge);break;
                case EnemyRole.Afflicter:
                    for(int i=0;i<3;i++){rect(-.14f+i*.11f,.37f,.035f,.07f,dark);rect(-.135f+i*.11f,.38f,.025f,.035f,style.Accent);}break;
                case EnemyRole.Support:
                    rect(-.2f,.04f,.018f,.94f,dark);rect(-.23f,.89f,.08f,.025f,edge);rect(-.2f,.94f,.025f,.07f,style.Accent);break;
                case EnemyRole.Flying:
                    for(int i=0;i<5;i++){rect(-.22f-i*.035f,.68f-i*.05f,.08f,.13f,dark);rect(.14f+i*.035f,.68f-i*.05f,.08f,.13f,dark);}break;
                case EnemyRole.Elite:
                    rect(-.025f,.96f,.05f,.12f,style.Accent);rect(-.21f,.7f,.08f,.045f,edge);rect(.13f,.7f,.08f,.045f,edge);break;
                case EnemyRole.Boss:
                    for(int i=0;i<3;i++){rect(-.18f-i*.035f,.9f+i*.045f,.045f,.08f,edge);rect(.135f+i*.035f,.9f+i*.045f,.045f,.08f,edge);}
                    rect(-.22f,.67f,.1f,.08f,dark);rect(.12f,.67f,.1f,.08f,dark);
                    if(actor.Brain.Phase==2)for(int i=0;i<12;i++){float angle=i*Mathf.PI/6;rect(Mathf.Cos(angle)*.23f-.012f,1.02f+Mathf.Sin(angle)*.18f,.024f,.035f,new Color(.72f,.28f,.53f));}
                    break;
            }
            ornamentRest=vertices.ToArray();ornamentPosed=new Vector3[ornamentRest.Length];ornamentMesh.Clear();ornamentMesh.vertices=ornamentRest;ornamentMesh.colors=colors.ToArray();ornamentMesh.triangles=triangles.ToArray();
        }
        private void OnDisable(){if(skin!=null)skin.enabled=false;if(ornaments!=null)ornaments.enabled=false;}
        private void OnDestroy(){if(mesh!=null)Destroy(mesh);if(ornamentMesh!=null)Destroy(ornamentMesh);}
    }
}
