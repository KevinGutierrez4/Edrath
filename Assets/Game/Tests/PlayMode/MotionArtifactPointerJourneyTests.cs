#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Tests
{
    public sealed class MotionArtifactPointerJourneyTests : WeaponJourneyFixture
    {
        private Mouse mouse;private InputFocusTestScope focus;
        [UnitySetUp] public IEnumerator Devices()
        {
            focus=new InputFocusTestScope();mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            var reader=Object.FindAnyObjectByType<GameplayInputReader>();reader.Initialize(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),actor.transform,rig.Output,new InputDevice[]{mouse});actor.BindInput(reader,rig.Output.transform);yield return null;
        }
        private IEnumerator Boundaries(bool armed)
        {
            combat.enabled=armed;combat.World.ClearTransients();combat.World.enabled=armed;
            if(armed)Equip(WeaponKind.Staff);int count=combat.Activations;float mana=vitals.Mana.Value;
            var inside=new Vector2(Screen.width*.6f,Screen.height*.45f);
            foreach(var outside in new[]{new Vector2(-8,Screen.height*.5f),new Vector2(Screen.width+8,Screen.height*.5f),new Vector2(Screen.width*.5f,-8),new Vector2(Screen.width*.5f,Screen.height+8)})foreach(ushort button in new ushort[]{1,2})
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=outside});yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=outside,buttons=button});yield return null;yield return FrameEnd();
                Debug.Log("[POINTER-BOUNDARY] armed="+armed+" screen="+Screen.width+"x"+Screen.height+" pointer="+mouse.position.ReadValue()+" action="+actions.Action+" activations="+combat.Activations+" mana="+vitals.Mana.Value);
                if(actions.Busy){var folder="Docs/Verification/MotionArtifacts/pointer-before-"+System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);Shot(folder+"/outside-click-started-action.png");}
                Assert.That(actions.Action,Is.EqualTo(CharacterAction.None),"A click outside the physical game viewport must not reach gameplay, including unarmed attack.");
                Assert.That(combat.Activations,Is.EqualTo(count));Assert.That(vitals.Mana.Value,Is.EqualTo(mana));
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside,buttons=button});yield return null;yield return null;
                Assert.That(actions.Busy,Is.False,"An outside-origin hold cannot become a world action on re-entry.");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside});yield return null;yield return null;
            }
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside,buttons=1});yield return null;yield return null;
            Assert.That(actions.Action,Is.EqualTo(CharacterAction.Attack),"Positive control: intentional world click remains the existing attack.");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=inside});yield return Complete();
        }
        [UnityTest] public IEnumerator OutsideClicksDoNotStartAnUnarmedAttack(){yield return Boundaries(false);}
        [UnityTest] public IEnumerator OutsideClicksDoNotStartArmedEffectsOrConsumeResources(){yield return Boundaries(true);}
        [UnityTest] public IEnumerator RapierImpactWitnessDistinguishesAnAcceptedAttackFromMovementOnly()
        {
            Equip(WeaponKind.Rapier);var forward=Quaternion.Euler(0,45,0)*Vector3.forward;var target=Target(forward*1.3f);
            actor.Teleport(origin,Quaternion.Euler(0,45,0));rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            rig.Output.transform.position=origin+Vector3.back*6+Vector3.up*2.8f;rig.Output.transform.LookAt(origin+Vector3.up*1.2f);avatar.Present(0);
            string folder="Docs/Verification/MotionArtifacts/rapier-witness-"+System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var director=Object.FindObjectsByType<CombatFxDirector>().SingleOrDefault(d=>d.gameObject.scene==actor.gameObject.scene);
            var pool=combat.World.IntegratedFeedback?director?.Pool:null;
            if(combat.World.IntegratedFeedback)Assert.That(pool,Is.Not.Null,"The integrated feedback owner must exist");
            int playedBefore=pool!=null?pool.Played:0;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(-8,Screen.height*.5f),buttons=1});yield return null;yield return FrameEnd();
            Assert.That(actions.Busy,Is.False);Assert.That(combat.Activations,Is.Zero);Shot(folder+"/outside-click-no-attack.png");
            if(pool!=null)Assert.That(pool.Played,Is.EqualTo(playedBefore),"Rejected click cannot emit integrated combat FX");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState());yield return null;
            var projected=rig.Output.WorldToViewportPoint(origin+forward*1.3f);var viewport=rig.Output.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>().Viewport;
            var cursor=new Vector2(viewport.x+projected.x*viewport.width,viewport.y+projected.y*viewport.height);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor,buttons=1});
            float deadline=Time.time+2;while(target.Hits==0){Assert.That(Time.time,Is.LessThan(deadline));yield return FrameEnd();}
            Assert.That(combat.Activations,Is.EqualTo(1));Shot(folder+"/intentional-rapier-impact.png");
            var lines=Object.FindObjectsByType<LineRenderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            if(pool==null)Assert.That(lines.Length,Is.GreaterThan(0));
            else
            {
                // The director presents queued releases in LateUpdate. Batch tests resume
                // in Update, so sample readiness rather than assuming EndOfFrame ordering.
                float feedbackDeadline=Time.time+1;
                while(pool.Played<=playedBefore){Assert.That(Time.time,Is.LessThan(feedbackDeadline),"Integrated effect readiness; release signals="+director.ReleaseSignals);yield return FrameEnd();}
                Assert.That(pool.Active,Is.GreaterThan(0),"Accepted attack must emit the current integrated effect");
            }
            File.WriteAllLines(folder+"/impact-renderers.txt",lines.Select(r=>r.name+" material="+r.sharedMaterial.name+" colour="+r.sharedMaterial.GetColor("_BaseColor")));
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Complete(.3f);
            // Integrated particles have their own authored lifetime. Let those existing
            // tails expire before asking whether movement emits a NEW combat effect.
            if(pool!=null){float settled=Time.time+5;while(pool.Active>0){Assert.That(Time.time,Is.LessThan(settled),"Integrated FX must retire");yield return FrameEnd();}}
            int playedAfter=pool!=null?pool.Played:0;
            actor.BindInput(input,null);input.Frame=new GameplayInputFrame(new Vector2(.7f,.7f),Vector3.forward,InputCommand.None);float end=Time.time+.3f;while(Time.time<end)yield return FrameEnd();
            Assert.That(combat.Activations,Is.EqualTo(1));Assert.That(Object.FindObjectsByType<LineRenderer>().Count(r=>r.enabled&&r.gameObject.activeInHierarchy),Is.Zero);Shot(folder+"/movement-only-no-impact-effect.png");
            if(pool!=null){Assert.That(pool.Played,Is.EqualTo(playedAfter),"Movement alone must not emit integrated combat FX");Assert.That(pool.Active,Is.Zero);}
            File.WriteAllText(folder+"/batch-state.json","{\"batch\":"+Application.isBatchMode.ToString().ToLowerInvariant()+",\"integrated\":"+(pool!=null).ToString().ToLowerInvariant()+",\"activations\":"+combat.Activations+",\"before\":"+playedBefore+",\"afterAttack\":"+playedAfter+",\"afterMovement\":"+(pool!=null?pool.Played:0)+"}");
        }
        private static object FrameEnd()=>Application.isBatchMode?null:(object)new WaitForEndOfFrame();
        private static void Shot(string path){if(Application.isBatchMode){Debug.Log("[RAPIER-WITNESS] Batch state checked; no presented screenshot: "+path);return;}var shot=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path,shot.EncodeToPNG());Object.Destroy(shot);}
        [UnityTearDown] public IEnumerator DevicesCleanup(){if(mouse!=null&&mouse.added)UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);focus?.Dispose();yield return null;}
    }
}
#endif
