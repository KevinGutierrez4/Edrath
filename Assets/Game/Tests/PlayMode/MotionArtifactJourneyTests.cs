#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    public sealed class MotionArtifactJourneyTests : WeaponJourneyFixture
    {
        [Serializable] private sealed class Sample { public string equipment, sprite, state, gait; public int direction, frame; public Vector3 position; public float speed; public bool held, effects; }
        [Serializable] private sealed class Trace { public string utc; public List<Sample> samples = new List<Sample>(); }
        private string folder;
        private readonly Trace trace = new Trace();
        [Serializable] private sealed class RenderAudit { public string utc; public string[] renderers; public string[] contributions; }
        private void Begin()
        {
            trace.samples.Clear();
            folder = "Docs/Verification/MotionArtifacts/play-" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff"); Directory.CreateDirectory(folder);
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
            actor.GetComponent<CharacterAppearance>().Apply(new CharacterIdentity());
        }
        [UnityTest] public IEnumerator FourWeaponsKeepTheRepairedLocomotionThroughTurnsAndStops()
        {
            Begin();actor.BindInput(input,null);
            foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))foreach(float angle in new[]{0f,90f})foreach(float magnitude in new[]{.5f,1f})
            {
                Equip(kind);
                for(int d=0;d<8;d++)
                {
                    var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;
                    input.Frame=new GameplayInputFrame(new Vector2(direction.x,direction.z)*magnitude,Vector3.forward,InputCommand.None);
                    float end=Time.time+.24f;while(Time.time<end){CameraAngle(angle);yield return new WaitForEndOfFrame();Record(kind.ToString());}
                    Assert.That(avatar.Gait,Is.EqualTo(magnitude<1?PixelGait.Walk:PixelGait.Run));
                    var hand=actor.GetComponent<WeaponHandSockets>();Assert.That(hand.WeaponRenderer.enabled,Is.True);
                    Assert.That(Vector3.Distance(hand.GripWorldPosition(),hand.WeaponRenderer.transform.parent.position),Is.LessThan(.001f));
                    Assert.That(actor.GetComponentsInChildren<SpriteRenderer>(true).Count(r=>r.name=="HeldWeapon"),Is.EqualTo(1));
                    Capture(kind+"-moving-"+angle+"-"+magnitude+"-"+d);
                }
                input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);float stop=Time.time+.4f;while(Time.time<stop){CameraAngle(angle);yield return new WaitForEndOfFrame();}
                Assert.That(avatar.Gait,Is.EqualTo(PixelGait.Idle));
            }
            Assert.That(trace.samples.All(s=>s.held&&!s.effects),Is.True);trace.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(folder+"/trace.json",JsonUtility.ToJson(trace,true));
        }
        private void Unarmed()
        {
            combat.World.ClearTransients(); combat.enabled = false; combat.World.enabled = false;
            actor.GetComponent<WeaponAnimationBridge>().enabled = false; actor.GetComponent<WeaponHandSockets>().Present();
            Assert.That(actor.GetComponent<WeaponHandSockets>().WeaponRenderer.enabled, Is.False);
        }
        private void CameraAngle(float degrees)
        {
            rig.Output.transform.position = actor.transform.position + Quaternion.Euler(0,degrees,0)*Vector3.back*4.5f+Vector3.up*1.8f;
            rig.Output.transform.LookAt(actor.transform.position + Vector3.up*.9f);
        }
        private void Capture(string name)
        {
            var camera = rig.Output; camera.Render(); var previous=RenderTexture.active;
            try { RenderTexture.active=camera.targetTexture; var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false); image.ReadPixels(new Rect(0,0,image.width,image.height),0,0); image.Apply(); File.WriteAllBytes(folder+"/"+name+".png",image.EncodeToPNG()); Object.Destroy(image); }
            finally { RenderTexture.active=previous; }
        }
        private void Record(string equipment)
        {
            trace.samples.Add(new Sample { equipment=equipment,sprite=avatar.Portrait.sprite.name,state=avatar.CurrentState,gait=avatar.Gait.ToString(),direction=avatar.DirectionIndex,frame=Time.frameCount,position=actor.transform.position,speed=avatar.ActualSpeed,
                held=actor.GetComponent<WeaponHandSockets>().WeaponRenderer.enabled,effects=Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).Any(r=>r.enabled&&r.gameObject.activeInHierarchy) });
        }
        private Color32[] Pixels()
        {
            rig.Output.Render(); var previous=RenderTexture.active; RenderTexture.active=rig.Output.targetTexture;
            var image=new Texture2D(rig.Output.targetTexture.width,rig.Output.targetTexture.height,TextureFormat.RGBA32,false);
            image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();var pixels=image.GetPixels32();Object.Destroy(image);RenderTexture.active=previous;return pixels;
        }
        [UnityTest] public IEnumerator IdentifyEveryRendererContributingToTheUnarmedArtifact()
        {
            Begin(); Unarmed();actor.enabled=false;avatar.enabled=false;CameraAngle(180-7*45);avatar.Present(0);
            avatar.Animator.Play(Animator.StringToHash("Base Layer.Run_FrontRight"),0,2.2f/8);avatar.Animator.Update(0);Capture("all-renderers");
            var renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            var baseline=Pixels();var contributions=new List<string>();int n=0;
            foreach(var renderer in renderers)
            {
                renderer.enabled=false;var changed=Pixels().Where((p,i)=>!p.Equals(baseline[i])).Count();
                contributions.Add(renderer.name+" changedPixels="+changed);if(changed>0)Capture("without-"+(n++)+"-"+renderer.name);
                renderer.enabled=true;
            }
            File.WriteAllText(folder+"/renderers.json",JsonUtility.ToJson(new RenderAudit{utc=DateTime.UtcNow.ToString("O"),renderers=renderers.Select(r=>r.name+" "+r.GetType().Name+" "+r.bounds+" material="+r.sharedMaterial.name).ToArray(),contributions=contributions.ToArray()},true));
            yield return null;
        }
        [UnityTest] public IEnumerator IdentifyDistantRoomGeometryInTheUnarmedTrainingArena()
        {
            Begin();Object.FindAnyObjectByType<Edrath.UI.WeaponPrototypeHud>().Arena.Enter(true);Unarmed();actor.enabled=false;avatar.enabled=false;
            var room=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>new[]{"NorthWall","WestPillar","EastPillar","RestPointMarker","Floor"}.Contains(r.name)).ToArray();
            var data=new List<string>();
            foreach(float angle in new[]{0f,45f,90f,135f,180f,225f,270f,315f})
            {
                CameraAngle(angle);avatar.Present(0);avatar.Animator.Play(Animator.StringToHash("Base Layer.Run_"+PixelMotionSet.Views[avatar.DirectionIndex]),0,2.2f/8);avatar.Animator.Update(0);
                Capture("arena-"+angle);var baseline=Pixels();
                foreach(var renderer in room)
                {
                    bool previous=renderer.enabled;renderer.enabled=false;int changed=Pixels().Where((p,i)=>!p.Equals(baseline[i])).Count();
                    if(changed>0)Capture("arena-"+angle+"-without-"+renderer.name);data.Add("angle="+angle+" renderer="+renderer.name+" changed="+changed);renderer.enabled=previous;
                }
            }
            File.WriteAllLines(folder+"/room-contributions.txt",data);yield return null;
        }
        [UnityTest] public IEnumerator UnarmedOriginalFramesAndActualMotorReproduceWithoutEquipmentOrEffects()
        {
            Begin(); Unarmed(); actor.enabled=false; avatar.enabled=false;
            foreach(PixelGait gait in new[]{PixelGait.Walk,PixelGait.Run}) for(int d=0;d<8;d++)
            {
                CameraAngle(180-d*45); avatar.Present(0);
                avatar.Animator.Play(Animator.StringToHash("Base Layer."+PixelMotionSet.State(gait,d)),0,2.2f/8); avatar.Animator.Update(0);
                Assert.That(avatar.Portrait.sprite,Is.SameAs(avatar.Motion.Frame(gait,d,2)));
                Capture("unarmed-original-"+gait+"-"+PixelMotionSet.Views[d]); Record("Unarmed-original");
            }
            actor.enabled=true; avatar.enabled=true; actor.BindInput(input,null);
            foreach(float camera in new[]{0f,90f}) foreach(float magnitude in new[]{.5f,1f})
            {
                for(int d=0;d<8;d++)
                {
                    var direction=Quaternion.Euler(0,d*45,0)*Vector3.forward;
                    input.Frame=new GameplayInputFrame(new Vector2(direction.x,direction.z)*magnitude,Vector3.forward,InputCommand.None);
                    float end=Time.time+.24f; while(Time.time<end){CameraAngle(camera);yield return new WaitForEndOfFrame();Record("Unarmed");}
                    Assert.That(avatar.Gait,Is.EqualTo(magnitude<1?PixelGait.Walk:PixelGait.Run));
                    Capture("unarmed-moving-"+camera+"-"+magnitude+"-"+d);
                }
                input.Frame=new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);
                float stop=Time.time+.4f;while(Time.time<stop){CameraAngle(camera);yield return new WaitForEndOfFrame();Record("Unarmed-release");}
                Assert.That(avatar.Gait,Is.EqualTo(PixelGait.Idle)); Capture("unarmed-stopped-"+camera+"-"+magnitude);
            }
            Assert.That(trace.samples.All(s=>!s.held&&!s.effects),Is.True);
            trace.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(folder+"/trace.json",JsonUtility.ToJson(trace,true));Debug.Log("[MOTION-ARTIFACT] "+folder+" unarmed frames="+trace.samples.Count);
        }
    }
}
#endif
