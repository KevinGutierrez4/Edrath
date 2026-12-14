#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System;
using System.IO;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class AnimationRedesignJourneyTests : WeaponJourneyFixture
    {
        [Serializable] private sealed class Sample { public string sprite,gait; public int direction; public float speed; public Vector3 position; }
        [Serializable] private sealed class Trace { public string utc; public List<Sample> samples=new List<Sample>(); }
        [UnityTest,Timeout(240000)] public IEnumerator OptInAxeCarryFollowsActualWalkRunTurnsAndStopsWithoutDuplicateProps()
        {
            var library=Resources.Load<WeaponPresentationLibrary>("WeaponPresentationLibrary");var bundle=library.Bundles.Single(b=>b.Kind==WeaponKind.Axe);
            Assert.That(bundle.EnabledForPrototype,Is.False);Equip(WeaponKind.Axe);
            var hands=actor.GetComponent<WeaponHandSockets>();var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(new CharacterIdentity());
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;actor.BindInput(input,null);
            string folder="Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/Evidence/play-carry-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);var trace=new Trace{utc=DateTime.UtcNow.ToString("O")};
            try
            {
                bundle.EnabledForPrototype=true;
                foreach(float cameraAngle in new[]{0f,90f})foreach(float magnitude in new[]{.5f,1f})
                {
                    var seen=new System.Collections.Generic.HashSet<int>();
                    for(int d=0;d<8;d++)
                    {
                        var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;
                        input.Frame=new GameplayInputFrame(new Vector2(direction.x,direction.z)*magnitude,Vector3.forward,InputCommand.None);
                        float until=Time.time+.36f;
                        while(Time.time<until)
                        {
                            rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,cameraAngle,0)*Vector3.back*4.5f+Vector3.up*1.8f;
                            rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);
                            yield return new WaitForEndOfFrame();
                        }
                        Assert.That(avatar.Gait,Is.EqualTo(magnitude<1?PixelGait.Walk:PixelGait.Run));
                        Assert.That(avatar.Portrait.sprite.name,Does.StartWith(avatar.Gait+"_Axe_"+PixelMotionSet.Views[avatar.DirectionIndex]+"_"));seen.Add(avatar.DirectionIndex);
                        Assert.That(hands.CurrentFrame,Is.Not.Null);Assert.That(hands.Embedded,Is.True);
                        Assert.That(hands.WeaponRenderer.enabled||hands.HandOccluder.enabled,Is.False,"Embedded axe must not acquire a second prop/fist.");
                        Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));
                        trace.samples.Add(new Sample{sprite=avatar.Portrait.sprite.name,gait=avatar.Gait.ToString(),direction=avatar.DirectionIndex,speed=avatar.ActualSpeed,position=actor.transform.position});
                        CaptureWorld(folder+"/camera"+cameraAngle+"-speed"+magnitude+"-heading"+d+".png");
                    }
                    Assert.That(seen.Count,Is.EqualTo(8),"Real movement must actually reach eight presentation views.");
                    input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);float stop=Time.time+.45f;while(Time.time<stop)yield return new WaitForEndOfFrame();
                    Assert.That(avatar.Gait,Is.EqualTo(PixelGait.Idle));Assert.That(avatar.Portrait.sprite.name,Does.StartWith("Idle_Axe_"));
                }
                Assert.That(trace.samples.Count,Is.EqualTo(32));Assert.That(combat.ActiveAttack,Is.False);
            }
            finally { input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);bundle.EnabledForPrototype=false;File.WriteAllText(folder+"/trace.json",JsonUtility.ToJson(trace,true)); }
        }
        private void CaptureWorld(string path)
        {
            var camera=rig.Output;camera.Render();var previous=RenderTexture.active;Texture2D image=null;
            try{RenderTexture.active=camera.targetTexture;image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{RenderTexture.active=previous;if(image!=null)Object.Destroy(image);}
        }
        [UnityTest,Timeout(240000)] public IEnumerator CandidateClipsKeepTheirPosedHeadsAndModulesAcrossEveryRegisteredFrame()
        {
            var library=Resources.Load<WeaponPresentationLibrary>("WeaponPresentationLibrary");var bundle=library.Bundles.Single(b=>b.Kind==WeaponKind.Axe);Assert.That(bundle.EnabledForPrototype,Is.False);
            Equip(WeaponKind.Axe);var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();
            actor.enabled=false;avatar.enabled=false;appearance.enabled=false;hands.enabled=false;actor.GetComponent<WeaponAnimationBridge>().enabled=false;rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            avatar.ConfigureAdditionalController(bundle.Controller);avatar.Animator.enabled=false;
            var looks=new[]{new CharacterIdentity(),new CharacterIdentity{Mark=1,Lower=4,Footwear=1,Scarf=1,Belt=2},new CharacterIdentity{HairStyle=4,HairColor=3,HeadShape=1,Upper=3,Scarf=2,Gloves=1,Shoulders=1}};
            string folder="Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign/Evidence/play-modules-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);int samples=0;
            for(int look=0;look<looks.Length;look++)foreach(string gait in new[]{"Idle","Walk","Run"})
            {
                appearance.Apply(looks[look]);var atlas=new Texture2D(2048,1536,TextureFormat.RGBA32,false);atlas.SetPixels32(new Color32[2048*1536]);
                try
                {
                    foreach(var row in library.Sources.Where(s=>s.Sprite.name.StartsWith(gait+"_Axe_")).OrderBy(s=>s.Direction).ThenBy(s=>int.Parse(s.Sprite.name.Split('_').Last())))
                    {
                        rig.Output.transform.position=origin+Quaternion.Euler(0,-45*row.Direction,0)*Vector3.forward*4.5f+Vector3.up*3.5f;rig.Output.transform.LookAt(origin+Vector3.up*.9f);avatar.Present(0);
                        int frame=int.Parse(row.Sprite.name.Split('_').Last());avatar.Animator.Play(Animator.StringToHash("Base Layer."+gait+"_"+PixelMotionSet.Views[row.Direction]),0,(frame+.1f)/8f);avatar.Animator.Update(0);
                        Assert.That(avatar.Portrait.sprite,Is.SameAs(row.Sprite),"The override must actually supply the requested frame.");
                        appearance.Present();hands.Present();yield return new WaitForEndOfFrame();
                        var sprite=appearance.CompositeSprite;Assert.That(sprite,Is.Not.Null);Assert.That(sprite.name,Is.EqualTo(row.Sprite.name));Assert.That(sprite.pivot,Is.EqualTo(row.Sprite.pivot));
                        var pixels=sprite.texture.GetPixels32();Assert.That(pixels.All(p=>p.a==0||p.a==255),Is.True);Assert.That(hands.Embedded&&!hands.WeaponRenderer.enabled,Is.True);
                        atlas.SetPixels32(frame*256,(7-row.Direction)*192,256,192,pixels);samples++;
                    }
                    atlas.Apply();File.WriteAllBytes(folder+"/look"+look+"-"+gait+".png",atlas.EncodeToPNG());
                }
                finally{Object.Destroy(atlas);}
            }
            Assert.That(samples,Is.EqualTo(576));File.WriteAllText(folder+"/result.json","{\"samples\":576,\"actualClipFrames\":true,\"humanApproval\":false}");
        }
        [UnityTest] public IEnumerator OptionalClipSetPresentsRealSpritesAndYieldsControllerOwnership()
        {
            Equip(WeaponKind.Axe);
            var bridge = actor.GetComponent<WeaponAnimationBridge>();
            var original = bridge.Visuals.Controller;
            var overrides = new AnimatorOverrideController(original);
            var external = new AnimatorOverrideController(original);
            var library = ScriptableObject.CreateInstance<WeaponPresentationLibrary>();
            var field = typeof(WeaponAnimationBridge).GetField("presentationLibrary", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            var previousLibrary = field.GetValue(bridge);
            int activations = combat.Activations;
            float mana = vitals.Mana.Value;
            try
            {
                var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                overrides.GetOverrides(pairs);
                int mapped = 0;
                for (int i = 0; i < pairs.Count; i++)
                    if (pairs[i].Key.name.StartsWith("Idle_"))
                    {
                        string walkName = pairs[i].Key.name.Replace("Idle_", "Walk_");
                        pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, original.animationClips.Single(c => c.name == walkName));
                        mapped++;
                    }
                Assert.That(mapped, Is.EqualTo(8), "Exercise all real directional idle bindings, using archived walk sprites as an explicit diagnostic witness.");
                overrides.ApplyOverrides(pairs);
                library.Bundles = new[] { new WeaponPresentationBundle { Kind = WeaponKind.Axe, EnabledForPrototype = true, Controller = overrides } };
                field.SetValue(bridge, library);
                avatar.Present(0);
                Assert.That(avatar.EffectiveController, Is.SameAs(overrides));
                Assert.That(avatar.CurrentState, Does.StartWith("Idle_"));
                Assert.That(avatar.Portrait.sprite.name, Does.StartWith("Walk_"), "A real frame must come from the replacement clip, not just a changed controller field.");

                bridge.enabled = false;
                Assert.That(avatar.EffectiveController, Is.SameAs(original), "Disabling an owning bridge restores its own original controller.");
                bridge.enabled = true;
                avatar.Present(0);
                Assert.That(avatar.EffectiveController, Is.SameAs(overrides));
                avatar.ConfigureAdditionalController(external);
                avatar.Present(0);
                Assert.That(avatar.EffectiveController, Is.SameAs(external), "An explicit external art probe must keep ownership.");
                Assert.That(avatar.Portrait.sprite.name, Does.StartWith("Idle_"));
                bridge.enabled = false;
                Assert.That(avatar.EffectiveController, Is.SameAs(external), "Cleanup must not reset another presenter's controller.");
                Assert.That(combat.Activations, Is.EqualTo(activations));
                Assert.That(vitals.Mana.Value, Is.EqualTo(mana));
                Assert.That(actions.Busy, Is.False);
                yield return null;
            }
            finally
            {
                field.SetValue(bridge, previousLibrary);
                avatar.ConfigureAdditionalController(original);
                bridge.enabled = true;
                Object.Destroy(overrides); Object.Destroy(external); Object.Destroy(library);
            }
        }
    }
}
#endif
