const fs=require('fs'),path=require('path'),assert=require('assert/strict');
const base='.phase-backups/CharacterMotionPolishBefore_20261203_01',stage='Tools/CharacterPolish/MotionPolishStaging';
assert(!fs.existsSync('ArtDirection/candidates/CharacterMotionPolish_v005/Applied.json'),'Initial staging already applied; edit and verify the active source instead.');
function prepare(file,patch){let text=fs.readFileSync(base+'/'+file,'utf8');const replace=(a,b)=>{assert(text.includes(a),'Missing patch '+a);text=text.replace(a,b);};patch(replace);const target=stage+'/'+path.basename(file);fs.writeFileSync(target,text);}
prepare('Assets/Game/Scripts/Runtime/Character/ModularCosmeticSpriteCache.cs',r=>{
 r('fit.Shoulder(registered.LeftHand)','fit.Shoulder(true)');r('fit.Shoulder(registered.RightHand)','fit.Shoulder(false)');
 r('private BodyFit(Vector2 neck,Vector2 waist,float width){','private readonly AppearanceSource Source;\n            private BodyFit(AppearanceSource source,Vector2 neck,Vector2 waist,float width){Source=source;');
 r('new BodyFit(source.HeadPose.Enabled?','new BodyFit(source,source.HeadPose.Enabled?');
 r('public Vector2 Shoulder(Vector2 hand)=>Neck-Up*6+Across*(Vector2.Dot(hand-Neck,Across)>=0?1:-1)*(Width/2-5);','public Vector2 Shoulder(bool left)=>RegisteredShoulder(Source,left);');
 r('private readonly struct BodyFit',`public static Vector2 RegisteredShoulder(AppearanceSource source,bool left)
        {
            // Hand X is not an anatomical side: a swinging arm may cross the chest.
            bool rear=source.Direction>=3&&source.Direction<=5;
            bool screenLeft=left==rear;
            var point=screenLeft?source.ShoulderLeft:source.ShoulderRight;
            return point.sqrMagnitude>1?point:source.Neck+new Vector2(screenLeft?-9:9,-6);
        }
        private readonly struct BodyFit`);
});
prepare('Assets/Game/Scripts/Runtime/Character/AccessorySpritePresentation.cs',r=>{
 r('void Pad(Vector2 hand){var point=fit.Shoulder(hand);','void Pad(bool anatomicalLeft){var point=fit.Shoulder(anatomicalLeft);');
 r('if(profile)Pad(direction==2?source.LeftHand:source.RightHand);else{Pad(source.LeftHand);Pad(source.RightHand);}','if(profile)Pad(direction==2);else{Pad(true);Pad(false);}');
 r('void Glove(Vector2 hand){var toward=fit.Shoulder(hand)-hand;var up=toward.sqrMagnitude>1?toward.normalized:fit.Up;bool left=Vector2.Dot(hand-fit.Neck,fit.Across)<0;','void Glove(Vector2 hand,bool anatomicalLeft){var shoulder=fit.Shoulder(anatomicalLeft);var toward=shoulder-hand;var up=toward.sqrMagnitude>1?toward.normalized:fit.Up;bool left=Vector2.Dot(shoulder-fit.Neck,fit.Across)<0;');
 r('Glove(source.LeftHand);Glove(source.RightHand);','Glove(source.LeftHand,true);Glove(source.RightHand,false);');
});
prepare('Assets/Game/Scripts/Runtime/ArtTests/PixelMotionAvatar.cs',r=>{
 r('private bool hasFootSample;','private bool hasFootSample;\n        private readonly PixelPoseContinuity poseContinuity=new PixelPoseContinuity();\n        private Sprite lastMotionSprite; private PixelGait lastMotionGait; private int lastMotionDirection; private float posePhaseOffset;\n        public float LastTransitionScoreBefore { get; private set; }\n        public float LastTransitionScoreAfter { get; private set; }');
 r('LastStrideDistance=travelled<=Mathf.Max(walkStrideMeters,runStrideMeters)*2?travelled:0;','LastStrideDistance=PixelLocomotionClock.ValidTravel(travelled,dt,ActualSpeed,Mathf.Max(walkStrideMeters,runStrideMeters)*2);');
 r('if (ActionPresenter != null && ActionPresenter.TryPresent(DirectionIndex, out var custom)) { state = custom.State; progress = custom.Progress; }',`PixelActionPresentation custom=default;bool customAction=ActionPresenter!=null&&ActionPresenter.TryPresent(DirectionIndex,out custom);
            if(customAction){state=custom.State;progress=custom.Progress;}
            if(!acting&&!customAction){
                if(lastMotionSprite!=null&&lastMotionGait!=Gait&&lastMotionDirection==DirectionIndex){
                    float physical=Phase;
                    float matched=poseContinuity.ClosestPhase(motion,lastMotionSprite,Gait,DirectionIndex,physical);
                    LastTransitionScoreBefore=poseContinuity.Score(lastMotionSprite,motion.Frame(Gait,DirectionIndex,Mathf.Min(7,(int)(physical*8))));
                    LastTransitionScoreAfter=poseContinuity.Score(lastMotionSprite,motion.Frame(Gait,DirectionIndex,Mathf.Min(7,(int)(matched*8))));
                    posePhaseOffset=Mathf.Repeat(matched-physical,1);
                }
                Phase=Mathf.Repeat(Phase+posePhaseOffset,1);progress=Phase;
                lastMotionSprite=motion.Frame(Gait,DirectionIndex,FrameIndex);lastMotionGait=Gait;lastMotionDirection=DirectionIndex;
            }else{lastMotionSprite=null;posePhaseOffset=0;}`);
});
prepare('Assets/Game/Scripts/Runtime/ArtTests/PixelLocomotionClock.cs',r=>{
 r('private bool idle=true;',`private bool idle=true;
        public static float ValidTravel(float distance,float dt,float planarSpeed,float teleportLimit)
        {
            if(dt<=0||distance<0||float.IsNaN(distance)||float.IsInfinity(distance))return 0;
            // Scene setup and external correction must not become a hidden stride.
            float plausible=Mathf.Max(.02f,Mathf.Max(0,planarSpeed)*dt*2+.02f);
            return distance<=Mathf.Min(teleportLimit,plausible)?distance:0;
        }`);
});
prepare('Assets/Game/Scripts/Runtime/Weapons/WeaponHandSockets.cs',r=>{
 r('public float CarryTilt => carryTilt;','public float CarryTilt => carryTilt;\n        private float motionTilt;\n        public float MotionTilt => motionTilt;');
 r('var rotation = Quaternion.Euler(0, 0, binding.Angle+carryTilt);',`var gaitNow=frame.Sprite.name.StartsWith("Run_")?PixelGait.Run:frame.Sprite.name.StartsWith("Walk_")?PixelGait.Walk:PixelGait.Idle;
            float desiredMotion=LocomotionTilt(combat.Equipped,gaitNow,avatar.Phase,avatar.DirectionIndex);
            motionTilt=Mathf.MoveTowardsAngle(motionTilt,desiredMotion,60*Time.deltaTime);
            var rotation = Quaternion.Euler(0, 0, binding.Angle+carryTilt+motionTilt);`);
 r('public static float BowCarryTarget',`public static float LocomotionTilt(WeaponKind kind,PixelGait gait,float phase,int direction)
        {
            float amplitude;
            if(gait==PixelGait.Idle)amplitude=kind==WeaponKind.Staff?.6f:kind==WeaponKind.Axe?.35f:kind==WeaponKind.Rapier?1.1f:.45f;
            else if(kind==WeaponKind.Bow)amplitude=0; // Existing bow stance is already direction-calibrated.
            else amplitude=(kind==WeaponKind.Staff?2:kind==WeaponKind.Axe?1.5f:1)*(gait==PixelGait.Run?2:1);
            float side=direction>=3&&direction<=5?-1:1;
            return Mathf.Sin(phase*Mathf.PI*2)*amplitude*side;
        }
        public static float BowCarryTarget`);
});
console.log(JSON.stringify({staged:true,files:6,liveRuntimeChanged:false}));
