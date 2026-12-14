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
    public sealed class CharacterLocomotionV3Journey
    {
        string priorSave,priorAppearance,folder;GameObject floor;VeldrathWorldDirector world;
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+80;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp] public IEnumerator Setup()
        {
            folder="ArtDirection/candidates/CharacterLocomotion_v004_MouseReview/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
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
            for(int costume=0;costume<2;costume++){
                appearance.Apply(costume==0?new CharacterIdentity():new CharacterIdentity{Upper=1,Lower=2,Footwear=1,Cape=1,Gloves=1,Belt=1});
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
            appearance.Apply(originalIdentity);Assert.That(combinations,Is.EqualTo(1024));Assert.IsTrue(badGripRejected);
            File.WriteAllText(folder+"/Summary.json",FormattableString.Invariant($"{{\"campaign\":true,\"combinations\":1024,\"captures\":256,\"offscreen\":true,\"newPoses\":128,\"oneTexelNegativeControl\":true,\"maximumGripErrorTexels\":{maximumGripErrorTexels}}}"));yield return null;
        }
        static void Capture(Camera camera,string path)
        {
            var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(480,360,24);Texture2D image=null;
            try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image=new Texture2D(480,360,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,480,360),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=previous;RenderTexture.active=active;if(image!=null)Object.Destroy(image);RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
