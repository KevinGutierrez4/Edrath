#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class VisualAuditJourneyTests:WeaponJourneyFixture
    {
        [Serializable] private sealed class Round
        {
            public int round,cachedSources,deadSources,patchSprites,livePatchTextures,heldWeapons;
            public long patchBytes;
        }
        [Serializable] private sealed class Soak { public string utc,instrument="editor-windowed",folder; public List<Round> rounds=new List<Round>(); }
        [Serializable]private sealed class LightSample{public int pass,direction,pixels;public Color ambient;public float ambientR,ambientG,ambientB,skinLinearRatio;}
        [Serializable]private sealed class LightProbeReport{public string utc,folder,scope="Temporary PlayMode environment candidates; scene assets unchanged";public List<LightSample> samples=new List<LightSample>();}
        [Serializable]private sealed class CarrySample{public string weapon,sprite,phase;public int direction,frame;public bool leftHand;public Vector2 left,right;public float gripError;}
        [Serializable]private sealed class CarryReport{public string utc,folder;public List<CarrySample> samples=new List<CarrySample>();}
        private string folder;
        private void Begin()
        {
            folder="Docs/VisualAuditAndCamera/Evidence/play-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            actor.enabled=false;avatar.enabled=false;actor.GetComponent<CharacterAppearance>().enabled=false;
            actor.GetComponent<WeaponAnimationBridge>().enabled=false;rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
        }
        private void Frame(PixelGait gait,int direction,int frame)
        {
            rig.Output.transform.position=actor.transform.position+Quaternion.Euler(0,180-direction*45,0)*Vector3.back*4.5f+Vector3.up*1.8f;
            rig.Output.transform.LookAt(actor.transform.position+Vector3.up*.9f);avatar.Present(0);
            avatar.Animator.Play(Animator.StringToHash("Base Layer."+PixelMotionSet.State(gait,direction)),0,(frame+.1f)/8);avatar.Animator.Update(0);
            Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(gait+"_"+PixelMotionSet.Views[direction]+"_"+frame));
        }
        private void Capture(string name)
        {
            var camera=rig.Output;camera.Render();var previous=RenderTexture.active;
            try{RenderTexture.active=camera.targetTexture;var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG());Object.Destroy(image);}
            finally{RenderTexture.active=previous;}
        }
        private Color32[] RenderPixels()
        {
            var camera=rig.Output;camera.Render();var previous=RenderTexture.active;
            try{RenderTexture.active=camera.targetTexture;var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();var pixels=image.GetPixels32();Object.Destroy(image);return pixels;}
            finally{RenderTexture.active=previous;}
        }
        [UnityTest]public IEnumerator DistantSceneRenderersAreDistinguishedFromAnUnarmedHeadArtifact()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;actor.GetComponent<CharacterAppearance>().Apply(new CharacterIdentity());
            Frame(PixelGait.Idle,7,0);avatar.Animator.Play(Animator.StringToHash("Base Layer.Dodge_FrontRight"),0,2.1f/8);avatar.Animator.Update(0);actor.GetComponent<CharacterAppearance>().Present();actor.GetComponent<WeaponHandSockets>().Present();yield return new WaitForEndOfFrame();
            Capture("baseline-all-renderers");var baseline=RenderPixels();var rows=new List<string>();int externalContributors=0,portraitChanges=-1;
            var renderers=Object.FindObjectsByType<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            foreach(var renderer in renderers){
                int changes=0;try{renderer.enabled=false;var pixels=RenderPixels();for(int y=164;y<172;y++)for(int x=468;x<502;x++){int i=(539-y)*960+x;if(!pixels[i].Equals(baseline[i]))changes++;}if(changes>0)Capture("stripe-without-"+renderer.GetEntityId()+"-"+renderer.name);}
                finally{renderer.enabled=true;}
                bool external=!renderer.transform.IsChildOf(actor.transform);if(changes>0&&external)externalContributors++;if(renderer==avatar.Portrait)portraitChanges=changes;
                rows.Add(renderer.name+" type="+renderer.GetType().Name+" position="+renderer.transform.position+" external="+external+" stripeRegionChangedPixels="+changes);
            }
            File.WriteAllLines(folder+"/stripe-renderer-contributions.txt",rows);Assert.That(externalContributors,Is.GreaterThan(0),"The suspected distant geometry must actually alter the stripe region.");Assert.That(portraitChanges,Is.Zero,"Removing the portrait must not remove the distant stripe.");Capture("restored-all-renderers");Assert.That(RenderPixels(),Is.EqualTo(baseline),"Every renderer must be restored after isolation.");
            Debug.Log("[STRIPE-RENDERER-AUDIT] "+folder);yield return null;
        }
        [UnityTest] public IEnumerator UnarmedExactSourceFramesExposeLocomotionIslandsAndActionHeadChanges()
        {
            Begin();var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(new CharacterIdentity());
            combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;
            var hands=actor.GetComponent<WeaponHandSockets>();hands.Present();
            Frame(PixelGait.Walk,2,2);appearance.Present();yield return new WaitForEndOfFrame();Capture("unarmed-Walk_Left_2");
            Assert.That(hands.WeaponRenderer.enabled,Is.False);Assert.That(Object.FindObjectsByType<LineRenderer>().Any(r=>r.enabled&&r.gameObject.activeInHierarchy),Is.False);
            var source=avatar.Motion.Frame(PixelGait.Walk,2,2);var pixels=source.texture.GetPixels32();
            // Exact far island found by offline connected-component audit; evidence, not a required defect.
            int stray=0;for(int y=34;y<=37;y++)if(pixels[y*source.texture.width+3].a!=0)stray++;
            var witnesses=new List<string>{"Walk_Left_2 far-island opaque pixels="+stray+" at x=3, y=34..37 (Unity lower origin)","Unarmed=true effects=false"};
            foreach(string action in new[]{"Attack","Dodge","Hurt"})foreach(int frame in new[]{0,2,4,7}){
                Frame(PixelGait.Idle,0,0);avatar.Animator.Play(Animator.StringToHash("Base Layer."+action+"_Front"),0,(frame+.1f)/8);avatar.Animator.Update(0);appearance.Present();
                witnesses.Add(action+" frame="+frame+" sprite="+avatar.Portrait.sprite.name);yield return new WaitForEndOfFrame();Capture("unarmed-"+action+"-Front-"+frame);
            }
            File.WriteAllLines(folder+"/source-witnesses.txt",witnesses);Debug.Log("[VISUAL-AUDIT] unarmed source witnesses "+folder);yield return null;
        }
        private Round Measure(int round)
        {
            var hands=actor.GetComponent<WeaponHandSockets>();var cache=(Dictionary<Sprite,Sprite[]>)typeof(WeaponHandSockets).GetField("patches",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(hands);
            var patches=cache.Values.SelectMany(p=>p).Where(p=>p!=null).ToArray();
            return new Round{round=round,cachedSources=cache.Count,deadSources=cache.Keys.Count(k=>k==null),patchSprites=patches.Length,livePatchTextures=patches.Select(p=>p.texture).Where(t=>t!=null).Distinct().Count(),patchBytes=patches.Sum(p=>Profiler.GetRuntimeMemorySizeLong(p)),heldWeapons=actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon")};
        }
        [UnityTest]public IEnumerator ExactActionSpritesRenderInEightViewsWithOriginalAndModularAppearance()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var index=new List<string>();
            for(int look=0;look<2;look++){
                appearance.Apply(look==0?new CharacterIdentity():new CharacterIdentity{HairStyle=5,Upper=4,Lower=2,Gloves=2,Cape=1});
                foreach(string action in new[]{"Attack","Dodge","Hurt"})for(int d=0;d<8;d++)foreach(int frame in new[]{2,4}){
                    Frame(PixelGait.Idle,d,0);Assert.That(avatar.DirectionIndex,Is.EqualTo(d));
                    string name=action+"_"+PixelMotionSet.Views[d]+"_"+frame;
                    avatar.Animator.Play(Animator.StringToHash("Base Layer."+action+"_"+PixelMotionSet.Views[d]),0,(frame+.1f)/8);avatar.Animator.Update(0);
                    Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);
                    yield return new WaitForEndOfFrame();Capture("look"+look+"-"+name);index.Add("look="+look+" direction="+d+" frame="+frame+" sprite="+name+" source="+appearance.CompositeSprite.name+" unarmed=true");
                }
            }
            Assert.That(index.Count,Is.EqualTo(96));File.WriteAllLines(folder+"/exact-action-capture-index.txt",index);Debug.Log("[EXACT-ACTION-RENDERS] "+folder+" samples="+index.Count+" Explicit Animator sampling, not a combat-input journey.");
        }
        [UnityTest,Timeout(180000)] public IEnumerator HandPatchOwnershipRemainsBoundedAcrossRepeatedWardrobeAndFrameCycles()
        {
            Begin();Equip(WeaponKind.Bow);var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();
            var report=new Soak{utc=DateTime.UtcNow.ToString("O"),folder=folder};
            for(int round=1;round<=3;round++){
                for(int look=0;look<6;look++){
                    appearance.Apply(new CharacterIdentity{HairStyle=3+look,Upper=1+look%5,Lower=1+look%4,Gloves=1+look%3});
                    for(int direction=0;direction<8;direction++)foreach(int frame in new[]{0,2}){
                        Frame(PixelGait.Run,direction,frame);appearance.Present();hands.Present();yield return new WaitForEndOfFrame();
                        Assert.That(Vector3.Distance(hands.GripWorldPosition(),(hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand).position),Is.LessThan(.001f));
                    }
                }
                yield return null;report.rounds.Add(Measure(round));File.WriteAllText(folder+"/hand-patch-soak.json",JsonUtility.ToJson(report,true));
                Debug.Log("[HAND-PATCH-SOAK] "+JsonUtility.ToJson(report.rounds.Last()));Capture("round-"+round+"-bow");
            }
            Assert.That(report.rounds.All(r=>r.heldWeapons==1),Is.True,"No duplicate props.");
            Assert.That(report.rounds.Last().cachedSources,Is.LessThanOrEqualTo(64),"Hand patches must have a bounded owner across transient cosmetic frames.");
            Assert.That(report.rounds.Last().patchSprites,Is.LessThanOrEqualTo(report.rounds[0].patchSprites+4),"Repeated wardrobe changes must not retain each obsolete patch until actor destruction.");
        }
        [UnityTest]public IEnumerator FallingAndLyingHeadsRenderWithBothAppearancesAndKeepTheFinalHold()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var index=new List<string>();
            for(int look=0;look<2;look++){
                appearance.Apply(look==0?new CharacterIdentity():new CharacterIdentity{HairStyle=5,Upper=4,Lower=2,Gloves=2,Cape=1});
                for(int d=0;d<8;d++){
                    Color32[] final=null;
                    foreach(int frame in new[]{2,4,6,7}){
                        Frame(PixelGait.Idle,d,0);string name="Death_"+PixelMotionSet.Views[d]+"_"+frame;
                        avatar.Animator.Play(Animator.StringToHash("Base Layer.Death_"+PixelMotionSet.Views[d]),0,(frame+.1f)/8);avatar.Animator.Update(0);
                        Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);
                        var pixels=appearance.CompositeSprite.texture.GetPixels32();if(frame==6)final=pixels;if(frame==7)Assert.That(pixels,Is.EqualTo(final),"Final death hold must not twitch or change wardrobe.");
                        yield return new WaitForEndOfFrame();Capture("look"+look+"-"+name);index.Add("look="+look+" direction="+d+" frame="+frame+" sprite="+name+" unarmed=true");
                    }
                }
            }
            Assert.That(index.Count,Is.EqualTo(64));File.WriteAllLines(folder+"/exact-death-capture-index.txt",index);Debug.Log("[EXACT-DEATH-RENDERS] "+folder+" samples="+index.Count+" Explicit Animator sampling; combat/death state journeys remain separate.");
        }
        [UnityTest]public IEnumerator HairStylesRenderInAllViewsDuringLocomotionAndInclinedActions()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var index=new List<string>();
            for(int style=3;style<=8;style++){
                appearance.Apply(new CharacterIdentity{HairStyle=style});
                for(int d=0;d<8;d++)foreach(string action in new[]{"Idle","Walk","Run","Dodge"}){
                    Frame(PixelGait.Idle,d,0);string name=action+"_"+PixelMotionSet.Views[d]+"_2";
                    avatar.Animator.Play(Animator.StringToHash("Base Layer."+action+"_"+PixelMotionSet.Views[d]),0,2.1f/8);avatar.Animator.Update(0);
                    Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);
                    yield return new WaitForEndOfFrame();Capture("hair"+style+"-"+name);index.Add("style="+style+" direction="+d+" source="+name+" hasPosedHead="+(action=="Dodge"));
                }
            }
            appearance.Apply(new CharacterIdentity());appearance.Present();Assert.That(appearance.CompositeSprite,Is.EqualTo(avatar.Portrait.sprite),"Original default appearance must remain the original frame.");
            Assert.That(index.Count,Is.EqualTo(192));File.WriteAllLines(folder+"/hair-style-capture-index.txt",index);Debug.Log("[HAIR-STYLE-RENDERS] "+folder+" samples="+index.Count+" Original frames and combat rules untouched.");
        }
        [UnityTest]public IEnumerator AmbientReadabilityCandidatesAreMeasuredAndRestoreTheOriginalEnvironment()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;actor.GetComponent<CharacterAppearance>().Apply(new CharacterIdentity());
            var savedMode=RenderSettings.ambientMode;var savedColor=RenderSettings.ambientLight;var savedProbe=RenderSettings.ambientProbe;var report=new LightProbeReport{utc=DateTime.UtcNow.ToString("O"),folder=folder};Color32[] baseline=null;
            var skin=new HashSet<uint>{0x704b43,0xa8755f,0xcea184,0xedc8a0};
            try{
                for(int pass=0;pass<3;pass++){
                    if(pass>0){RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=pass==1?new Color(.5f,.52f,.58f):new Color(.6f,.62f,.67f);}
                    yield return null;
                    for(int d=0;d<8;d++){
                        Frame(PixelGait.Idle,d,0);actor.GetComponent<CharacterAppearance>().Present();yield return new WaitForEndOfFrame();Capture("ambient"+pass+"-"+PixelMotionSet.Views[d]);var pixels=RenderPixels();if(pass==0&&d==0)baseline=pixels;
                        var sprite=avatar.Portrait.sprite;var original=sprite.texture.GetPixels32();float observed=0,source=0;int count=0,w=(int)sprite.rect.width;
                        for(int i=0;i<original.Length;i++){
                            var p=original[i];if(p.a==0||!skin.Contains((uint)(p.r<<16|p.g<<8|p.b)))continue;
                            var local=new Vector3((i%w+.5f-sprite.pivot.x)/sprite.pixelsPerUnit,(i/w+.5f-sprite.pivot.y)/sprite.pixelsPerUnit,0);var vp=rig.Output.WorldToViewportPoint(avatar.Portrait.transform.TransformPoint(local));
                            int x=Mathf.FloorToInt(vp.x*960),y=Mathf.FloorToInt(vp.y*540);if(vp.z<=0||x<0||x>=960||y<0||y>=540)continue;var q=pixels[y*960+x];
                            observed+=LinearLuminance(q);source+=LinearLuminance(p);count++;
                        }
                        Assert.That(count,Is.GreaterThan(10),"Skin sampling must hit actual source pixels.");var colors=new Color[1];var probe=RenderSettings.ambientProbe;probe.Evaluate(new[]{Vector3.forward},colors);
                        report.samples.Add(new LightSample{pass=pass,direction=d,pixels=count,ambient=RenderSettings.ambientLight,ambientR=colors[0].r,ambientG=colors[0].g,ambientB=colors[0].b,skinLinearRatio=observed/Mathf.Max(.001f,source)});
                    }
                }
            }finally{RenderSettings.ambientMode=savedMode;RenderSettings.ambientLight=savedColor;RenderSettings.ambientProbe=savedProbe;}
            Frame(PixelGait.Idle,0,0);actor.GetComponent<CharacterAppearance>().Present();yield return new WaitForEndOfFrame();Capture("restored-original-environment");Assert.That(RenderPixels(),Is.EqualTo(baseline),"Temporary lighting audit must restore the original render exactly.");
            File.WriteAllText(folder+"/ambient-readability.json",JsonUtility.ToJson(report,true));Assert.That(report.samples.Single(s=>s.pass==2&&s.direction==0).skinLinearRatio,Is.GreaterThan(report.samples.Single(s=>s.pass==1&&s.direction==0).skinLinearRatio*1.25f),"The two controlled ambient levels must visibly change real rendered skin regardless of the scene's current baseline.");Debug.Log("[AMBIENT-READABILITY] "+folder+" 24 measured renders, environment restored; no production lighting change.");
        }
        private static float LinearLuminance(Color32 color)=>.2126f*Mathf.GammaToLinearSpace(color.r/255f)+.7152f*Mathf.GammaToLinearSpace(color.g/255f)+.0722f*Mathf.GammaToLinearSpace(color.b/255f);
        [UnityTest]public IEnumerator UpperGarmentsRenderDuringLocomotionAndInclinedActionsWithoutEquipment()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var index=new List<string>();
            for(int upper=1;upper<=5;upper++){
                appearance.Apply(new CharacterIdentity{Upper=upper});
                for(int d=0;d<8;d++)foreach(string action in new[]{"Idle","Walk","Run","Dodge","Hurt"}){
                    Frame(PixelGait.Idle,d,0);string name=action+"_"+PixelMotionSet.Views[d]+"_2";avatar.Animator.Play(Animator.StringToHash("Base Layer."+action+"_"+PixelMotionSet.Views[d]),0,2.1f/8);avatar.Animator.Update(0);
                    Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);yield return new WaitForEndOfFrame();Capture("upper"+upper+"-"+name);index.Add("upper="+upper+" direction="+d+" source="+name+" unarmed=true");
                }
            }
            Assert.That(index.Count,Is.EqualTo(200));File.WriteAllLines(folder+"/upper-garment-capture-index.txt",index);Debug.Log("[UPPER-GARMENT-RENDERS] "+folder+" samples="+index.Count+" Captures and frame selection verified; garment quality requires visual review.");
        }
        [UnityTest]public IEnumerator LowerBootsAndCapesRenderInEightViewsDuringLocomotionAndInclinedActions()
        {
            Begin();combat.World.ClearTransients();combat.enabled=false;combat.World.enabled=false;
            var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var index=new List<string>();
            foreach(string kind in new[]{"Lower","Boots","Capes","Shoulders"})for(int variant=1;variant<=(kind=="Lower"?4:3);variant++){
                var identity=new CharacterIdentity();if(kind=="Lower")identity.Lower=variant;else if(kind=="Boots")identity.Footwear=variant;else if(kind=="Capes")identity.Cape=variant;else identity.Shoulders=variant;appearance.Apply(identity);
                for(int d=0;d<8;d++)foreach(string action in new[]{"Idle","Walk","Run","Attack","Hurt"}){
                    Frame(PixelGait.Idle,d,0);string name=action+"_"+PixelMotionSet.Views[d]+"_2";
                    avatar.Animator.Play(Animator.StringToHash("Base Layer."+action+"_"+PixelMotionSet.Views[d]),0,2.1f/8);avatar.Animator.Update(0);
                    Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(name));appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.False);
                    yield return new WaitForEndOfFrame();Capture(kind+variant+"-"+name);index.Add("kind="+kind+" variant="+variant+" view="+d+" source="+name+" unarmed=true");
                }
            }
            Assert.That(index.Count,Is.EqualTo(520));File.WriteAllLines(folder+"/lower-boots-capes-index.txt",index);
            Debug.Log("[LOWER-BOOTS-CAPES-SHOULDERS] "+folder+" 520 actual diagnostic renders; visual inspection required, not combat activations.");
        }
        [UnityTest]public IEnumerator FourWeaponCarryFramesAreCapturedAcrossBothWalkingProfiles()
        {
            Begin();var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(new CharacterIdentity());var hands=actor.GetComponent<WeaponHandSockets>();var report=new CarryReport{utc=DateTime.UtcNow.ToString("O"),folder=folder};
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
                Equip(kind);
                foreach(int d in new[]{2,6})for(int frame=0;frame<8;frame++){
                    Frame(PixelGait.Walk,d,frame);appearance.Present();hands.Present();Assert.That(hands.WeaponRenderer.enabled,Is.True);var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;float error=Vector3.Distance(hands.GripWorldPosition(),hand.position);
                    Assert.That(error,Is.LessThan(.001f));Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));yield return new WaitForEndOfFrame();Capture("carry-"+kind+"-Walk_"+PixelMotionSet.Views[d]+"_"+frame);
                    report.samples.Add(new CarrySample{weapon=kind.ToString(),sprite=avatar.Portrait.sprite.name,direction=d,frame=frame,leftHand=hands.CurrentBinding.LeftHand,left=hands.CurrentFrame.Left,right=hands.CurrentFrame.Right,gripError=error});
                }
            }
            Assert.That(report.samples.Count,Is.EqualTo(64));File.WriteAllText(folder+"/profile-carry.json",JsonUtility.ToJson(report,true));Debug.Log("[PROFILE-CARRY-RENDERS] "+folder+" 64 original production frames; no candidate art or anchor changes applied.");
        }
        [UnityTest]public IEnumerator EveryEmbeddedWeaponPoseIsRenderedWithDefaultAndIsolatedShirt()
        {
            Begin();combat.World.ClearTransients();var appearance=actor.GetComponent<CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();var visuals=actor.GetComponent<WeaponAnimationBridge>().Visuals;var rows=new List<string>();bool enabledBefore=avatar.Animator.enabled;
            try{foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){Equip(kind);for(int d=0;d<8;d++)for(int frame=0;frame<8;frame++)foreach(bool shirt in new[]{false,true}){
                avatar.Animator.enabled=true;Frame(PixelGait.Idle,d,0);avatar.Animator.enabled=false;
                var source=visuals.Pose(kind,d,frame);avatar.Portrait.sprite=source;appearance.Apply(new CharacterIdentity{Upper=shirt?1:0});appearance.Present();hands.Present();
                Assert.That(avatar.DirectionIndex,Is.EqualTo(d));Assert.That(hands.Embedded,Is.True);Assert.That(hands.WeaponRenderer.enabled,Is.False);Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));
                yield return new WaitForEndOfFrame();Assert.That(avatar.Portrait.sprite.name,Is.EqualTo(source.name));string phase=shirt?"shirt":"default";Capture(phase+"-"+source.name);rows.Add(phase+" "+source.name+" direct-source-diagnostic=true no-combat-activation=true");
            }}}finally{avatar.Animator.enabled=enabledBefore;}
            Assert.That(rows.Count,Is.EqualTo(512));File.WriteAllLines(folder+"/embedded-pose-review-index.txt",rows);Debug.Log("[EMBEDDED-POSE-SHIRT] "+folder+" 512 exact-source diagnostic renders. Covers all poses, not timing or actual attacks; actual combat journey is separate.");
        }
        [UnityTest]public IEnumerator BowProfilePalmCalibrationIsComparedOnATemporaryLibraryAcrossAllLocomotionFrames()
        {
            Begin();Equip(WeaponKind.Bow);var appearance=actor.GetComponent<CharacterAppearance>();appearance.Apply(new CharacterIdentity());var hands=actor.GetComponent<WeaponHandSockets>();var original=hands.Library;
            bool oldLeft=original.Binding(WeaponKind.Bow,2).LeftHand,oldRight=original.Binding(WeaponKind.Bow,6).LeftHand;
            var candidate=Object.Instantiate(original);candidate.name="BowProfilePalmCalibration_TestOnly";profiles.Add(candidate);candidate.Binding(WeaponKind.Bow,2).LeftHand=true;candidate.Binding(WeaponKind.Bow,6).LeftHand=false;
            // Keep the original pre-adoption negative control meaningful in later full suites.
            var baseline=Object.Instantiate(original);baseline.name="BowProfilePalmBaseline_TestOnly";profiles.Add(baseline);
            UnityEditor.EditorJsonUtility.FromJsonOverwrite(File.ReadAllText("Docs/VisualAuditAndCamera/Evidence/bow-profile-palm-adoption-20261106-01/library-before.json"),baseline);
            var field=typeof(WeaponHandSockets).GetField("grips",BindingFlags.NonPublic|BindingFlags.Instance);var report=new CarryReport{utc=DateTime.UtcNow.ToString("O"),folder=folder};
            try{foreach(PixelGait gait in new[]{PixelGait.Idle,PixelGait.Walk,PixelGait.Run})foreach(int d in new[]{2,6})for(int frame=0;frame<8;frame++)foreach(bool calibrated in new[]{false,true}){
                field.SetValue(hands,calibrated?candidate:baseline);Frame(gait,d,frame);appearance.Present();hands.Present();var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;float error=Vector3.Distance(hands.GripWorldPosition(),hand.position);
                Assert.That(error,Is.LessThan(.001f));Assert.That(hands.WeaponRenderer.enabled,Is.True);string phase=calibrated?"candidate":"baseline";yield return new WaitForEndOfFrame();Capture(phase+"-Bow-"+gait+"_"+PixelMotionSet.Views[d]+"_"+frame);
                report.samples.Add(new CarrySample{weapon="Bow",sprite=avatar.Portrait.sprite.name,phase=phase,direction=d,frame=frame,leftHand=hands.CurrentBinding.LeftHand,left=hands.CurrentFrame.Left,right=hands.CurrentFrame.Right,gripError=error});
            }}finally{field.SetValue(hands,original);hands.Present();}
            Assert.That(original.Binding(WeaponKind.Bow,2).LeftHand,Is.EqualTo(oldLeft));Assert.That(original.Binding(WeaponKind.Bow,6).LeftHand,Is.EqualTo(oldRight));Assert.That(hands.Library,Is.SameAs(original));Assert.That(report.samples.Count,Is.EqualTo(96));
            File.WriteAllText(folder+"/bow-profile-calibration.json",JsonUtility.ToJson(report,true));Debug.Log("[BOW-PALM-CALIBRATION] "+folder+" baseline/candidate 48 paired frames; original library restored. Socket geometry checks do not grant visual acceptance.");
        }
    }
}
#endif
