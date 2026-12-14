using System;
using System.Collections;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class CharacterMotionPolishJourney
    {
        string priorSave,priorAppearance,folder;GameObject floor;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+80;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp] public IEnumerator Setup()
        {
            folder="ArtDirection/candidates/CharacterMotionPolish_v005/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            priorSave=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Path.GetFullPath(folder+"/Save");Time.timeScale=1;
            CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");
            Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign");
            Assert.That(world.gameObject.scene.path,Is.EqualTo(PhaseSevenScenes.Reference));world.Canonical.AutomaticEncounters=false;
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;AudioListener.pause=false;if(floor!=null)Object.Destroy(floor);
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu");}
            Bootstrap.TestPersistenceRoot=priorSave;AppearanceProfileStore.TestRoot=priorAppearance;
        }
        [UnityTest,Timeout(240000)] public IEnumerator CampaignPlayerRendersEveryNewPoseWithAllWeaponsAndWardrobeAndPreservesMotionOwnership()
        {
            var actor=world.Host.Arena.Player;actor.enabled=false;actor.BindInput(null,null);
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var combat=actor.GetComponent<WeaponCombat>();
            avatar.enabled=false;var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;
            // Same coordinate range as the existing weapon fixture: at 3000m one
            // float ULP exceeds the submillimetre grip assertion before any defect.
            var origin=new Vector3(300,0,300);floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=origin+Vector3.down*.5f;floor.transform.localScale=new Vector3(30,1,30);Physics.SyncTransforms();actor.Teleport(origin,Quaternion.identity);
            camera.transform.position=origin+Vector3.back*4+Vector3.up*2;camera.transform.LookAt(origin+Vector3.up);
            int changes=0,previous=-1;for(int step=0;step<100;step++){
                actor.Step(Vector2.up*(step<40?.4f:1),1f/60);var position=actor.transform.position;var facing=actor.transform.rotation;var cameraPosition=camera.transform.position;
                avatar.Present(1f/60);Assert.That(actor.transform.position,Is.EqualTo(position));Assert.That(actor.transform.rotation,Is.EqualTo(facing));Assert.That(camera.transform.position,Is.EqualTo(cameraPosition));
                if(previous!=avatar.FrameIndex)changes++;previous=avatar.FrameIndex;
            }
            Assert.Greater(changes,8);float phase=avatar.Phase;Time.timeScale=0;avatar.Present(0);Assert.That(avatar.Phase,Is.EqualTo(phase));Time.timeScale=1;
            var originalIdentity=appearance.Identity.Copy();int combinations=0;float maximumGripErrorTexels=0;bool badGripRejected=false;
            for(int costume=0;costume<6;costume++){
                appearance.Apply(costume==0?new CharacterIdentity():new CharacterIdentity{Upper=costume,Lower=2,Footwear=1,Cape=1,Gloves=1,Belt=1,Shoulders=1});
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){combat.UnlockForTraining(kind);Assert.IsTrue(combat.TryEquip(kind));
                    for(int d=0;d<8;d++){
                        camera.transform.position=actor.transform.position+Quaternion.AngleAxis(-45*d,Vector3.up)*Vector3.forward*3.5f+Vector3.up*1.5f;camera.transform.LookAt(actor.transform.position+Vector3.up*.95f);avatar.Present(0);Assert.That(avatar.DirectionIndex,Is.EqualTo(d));
                        foreach(var gait in new[]{PixelGait.Walk,PixelGait.Run})for(int f=0;f<8;f++){
                            string state=PixelMotionSet.State(gait,d);avatar.Animator.Play(Animator.StringToHash("Base Layer."+state),0,f/8f);avatar.Animator.Update(0);
                            var expected=avatar.Motion.Frame(gait,d,f);Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(expected.name));appearance.Present();hands.Present();
                            Assert.That(hands.CurrentFrame.Sprite,Is.SameAs(expected));Assert.That(hands.WeaponRenderer.enabled,Is.True);Assert.That(hands.Embedded,Is.False);
                            var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;
                            float GripErrorTexels()=>avatar.Portrait.transform.InverseTransformVector(hands.GripWorldPosition()-hand.position).magnitude*expected.pixelsPerUnit;
                            float error=GripErrorTexels();maximumGripErrorTexels=Mathf.Max(maximumGripErrorTexels,error);
                            Assert.Less(error,.05f,"Grip must remain within 1/20 source texel: "+expected.name);
                            if(combinations==0){
                                var weapon=hands.WeaponRenderer.transform;var saved=weapon.localPosition;
                                try{weapon.localPosition+=Vector3.right/expected.pixelsPerUnit;Assert.Greater(GripErrorTexels(),.5f,"Negative control must reject a real one-texel offset");badGripRejected=true;}
                                finally{weapon.localPosition=saved;}
                                Assert.Less(GripErrorTexels(),.05f);
                            }
                            if(kind==WeaponKind.Staff)Capture(camera,folder+"/"+costume+"-"+state+"-"+f+".png");combinations++;
                        }
                    }
                }
            }
            appearance.Apply(originalIdentity);Assert.That(combinations,Is.EqualTo(3072));Assert.IsTrue(badGripRejected);
            File.WriteAllText(folder+"/Summary.json",FormattableString.Invariant($"{{\"campaign\":true,\"combinations\":3072,\"captures\":768,\"offscreen\":true,\"newPoses\":128,\"oneTexelNegativeControl\":true,\"maximumGripErrorTexels\":{maximumGripErrorTexels}}}"));yield return null;
        }

        [UnityTest,Timeout(240000)] public IEnumerator NaturalTransitionsIdleGripPauseAndDeathKeepTheRealCampaignMotor()
        {
            var actor=world.Host.Arena.Player;actor.enabled=false;actor.BindInput(null,null);
            var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var combat=actor.GetComponent<WeaponCombat>();
            avatar.enabled=false;appearance.enabled=false;hands.enabled=false;var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;
            var origin=new Vector3(300,0,300);floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=origin+Vector3.down*.5f;floor.transform.localScale=new Vector3(60,1,60);Physics.SyncTransforms();actor.Teleport(origin,Quaternion.identity);
            camera.transform.position=origin+Vector3.back*4+Vector3.up*2;camera.transform.LookAt(origin+Vector3.up);
            appearance.Apply(new CharacterIdentity{Upper=4,Gloves=1,Shoulders=1,Belt=1});
            var timeline=new System.Text.StringBuilder("step,gait,phase,distance,transitionBefore,transitionAfter,tilt\n");int transitions=0;var oldGait=avatar.Gait;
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
            // A valid non-zero presentation offset must survive an action just
            // like the physical distance clock. Exercise it on the real avatar.
            var offset=typeof(PixelMotionAvatar).GetField("posePhaseOffset",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);Assert.NotNull(offset);offset.SetValue(avatar,.125f);avatar.Present(0);float resumePhase=avatar.Phase;
            var actions=actor.GetComponent<CharacterActions>();Assert.IsTrue(actions.TryAttack(.12f,Time.time));avatar.Present(0);actions.Tick(Time.time+.2f);avatar.Present(0);Assert.That(avatar.Phase,Is.EqualTo(resumePhase).Within(.00001f),"Returning from an action keeps the chosen supporting phase");
            actor.Teleport(actor.transform.position+Vector3.right,actor.transform.rotation);avatar.Present(1f/60);Assert.That(avatar.LastStrideDistance,Is.Zero,"One-metre setup correction is not a step");
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){combat.UnlockForTraining(kind);Assert.IsTrue(combat.TryEquip(kind));float minimum=100,maximum=-100;
                for(int step=0;step<90;step++){actor.Step(Vector2.zero,1f/60);avatar.Present(1f/60);appearance.Present();hands.Present();minimum=Mathf.Min(minimum,hands.MotionTilt);maximum=Mathf.Max(maximum,hands.MotionTilt);var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.Less(Vector3.Distance(hands.GripWorldPosition(),hand.position),.001f);yield return null;}
                Assert.Greater(maximum-minimum,.05f,kind+" idle motion");Capture(camera,folder+"/Idle-"+kind+".png");
            }
            Time.timeScale=0;yield return null;float phase=avatar.Phase,tilt=hands.MotionTilt;for(int i=0;i<10;i++){avatar.Present(0);appearance.Present();hands.Present();Assert.That(avatar.Phase,Is.EqualTo(phase));Assert.That(hands.MotionTilt,Is.EqualTo(tilt));yield return null;}Time.timeScale=1;
            actor.GetComponent<CharacterVitals>().ApplyInternalDamage(99999,Time.time);avatar.Present(.016f);appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);Assert.That(hands.HandOccluder.enabled,Is.False);
            actor.GetComponent<CharacterVitals>().RestoreAtRest();
        }
        static void Capture(Camera camera,string path)
        {
            var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(480,360,24);Texture2D image=null;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image=new Texture2D(480,360,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,480,360),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;if(image!=null)Object.Destroy(image);RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
