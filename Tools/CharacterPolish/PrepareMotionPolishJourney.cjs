const fs=require('fs'),assert=require('assert/strict');
let text=fs.readFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/CharacterLocomotionV3Journey.cs','utf8');
text=text.replace('public sealed class CharacterLocomotionV3Journey','public sealed class CharacterMotionPolishJourney').replaceAll('CharacterLocomotion_v004_MouseReview','CharacterMotionPolish_v005');
text=text.replace('costume<2','costume<6').replace('appearance.Apply(costume==0?new CharacterIdentity():new CharacterIdentity{Upper=1,Lower=2,Footwear=1,Cape=1,Gloves=1,Belt=1});','appearance.Apply(costume==0?new CharacterIdentity():new CharacterIdentity{Upper=costume,Lower=2,Footwear=1,Cape=1,Gloves=1,Belt=1,Shoulders=1});');
text=text.replaceAll('1024','3072').replaceAll('256','768');
const method=`
        [UnityTest,Timeout(240000)] public IEnumerator NaturalTransitionsIdleGripPauseAndDeathKeepTheRealCampaignMotor()
        {
            var actor=world.Host.Arena.Player;actor.enabled=false;actor.BindInput(null,null);
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var combat=actor.GetComponent<WeaponCombat>();
            avatar.enabled=false;appearance.enabled=false;hands.enabled=false;var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;
            var origin=new Vector3(300,0,300);floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=origin+Vector3.down*.5f;floor.transform.localScale=new Vector3(60,1,60);Physics.SyncTransforms();actor.Teleport(origin,Quaternion.identity);
            camera.transform.position=origin+Vector3.back*4+Vector3.up*2;camera.transform.LookAt(origin+Vector3.up);
            appearance.Apply(new CharacterIdentity{Upper=4,Gloves=1,Shoulders=1,Belt=1});
            var timeline=new System.Text.StringBuilder("step,gait,phase,distance,transitionBefore,transitionAfter,tilt\\n");int transitions=0;var oldGait=avatar.Gait;
            for(int step=0;step<300;step++){
                float magnitude=step<40?.4f:step<90?1:step<120?0:step<160?.4f:step<210?1:step<240?0:.4f;
                actor.Step(Vector2.up*magnitude,1f/60);var position=actor.transform.position;var rotation=actor.transform.rotation;var cameraPosition=camera.transform.position;
                avatar.Present(1f/60);appearance.Present();hands.Present();
                Assert.That(actor.transform.position,Is.EqualTo(position));Assert.That(actor.transform.rotation,Is.EqualTo(rotation));Assert.That(camera.transform.position,Is.EqualTo(cameraPosition));
                if(avatar.Gait!=oldGait){transitions++;Assert.That(avatar.LastTransitionScoreAfter,Is.LessThanOrEqualTo(avatar.LastTransitionScoreBefore+.0001f));oldGait=avatar.Gait;}
                var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.Less(Vector3.Distance(hands.GripWorldPosition(),hand.position),.001f);
                timeline.AppendLine(FormattableString.Invariant($"{step},{avatar.Gait},{avatar.Phase},{avatar.LastStrideDistance},{avatar.LastTransitionScoreBefore},{avatar.LastTransitionScoreAfter},{hands.MotionTilt}"));yield return null;
            }
            Assert.GreaterOrEqual(transitions,5);File.WriteAllText(folder+"/MotionTimeline.csv",timeline.ToString());
            var offset=typeof(PixelMotionAvatar).GetField("posePhaseOffset",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);Assert.NotNull(offset);offset.SetValue(avatar,.125f);avatar.Present(0);float resumePhase=avatar.Phase;
            var actions=actor.GetComponent<CharacterActions>();Assert.IsTrue(actions.TryAttack(.12f,Time.time));avatar.Present(0);actions.Tick(Time.time+.2f);avatar.Present(0);Assert.That(avatar.Phase,Is.EqualTo(resumePhase).Within(.00001f));
            actor.Teleport(actor.transform.position+Vector3.right,actor.transform.rotation);avatar.Present(1f/60);Assert.That(avatar.LastStrideDistance,Is.Zero,"One-metre setup correction is not a step");
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){combat.UnlockForTraining(kind);Assert.IsTrue(combat.TryEquip(kind));float minimum=100,maximum=-100;
                for(int step=0;step<90;step++){actor.Step(Vector2.zero,1f/60);avatar.Present(1f/60);appearance.Present();hands.Present();minimum=Mathf.Min(minimum,hands.MotionTilt);maximum=Mathf.Max(maximum,hands.MotionTilt);var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.Less(Vector3.Distance(hands.GripWorldPosition(),hand.position),.001f);yield return null;}
                Assert.Greater(maximum-minimum,.05f,kind+" idle motion");Capture(camera,folder+"/Idle-"+kind+".png");
            }
            Time.timeScale=0;yield return null;float phase=avatar.Phase,tilt=hands.MotionTilt;for(int i=0;i<10;i++){avatar.Present(0);appearance.Present();hands.Present();Assert.That(avatar.Phase,Is.EqualTo(phase));Assert.That(hands.MotionTilt,Is.EqualTo(tilt));yield return null;}Time.timeScale=1;
            actor.GetComponent<CharacterVitals>().ApplyInternalDamage(99999,Time.time);avatar.Present(.016f);appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);Assert.That(hands.HandOccluder.enabled,Is.False);
            actor.GetComponent<CharacterVitals>().RestoreAtRest();
        }
`;
assert(text.includes('static void Capture'));text=text.replace('        static void Capture',method+'        static void Capture');
fs.writeFileSync('Assets/Game/Scripts/Phase7/Tests/PlayMode/CharacterMotionPolishJourney.cs',text,{flag:'wx'});console.log({created:true,poseCombinations:3072,poseCaptures:768,newRuntimeChecks:true});
