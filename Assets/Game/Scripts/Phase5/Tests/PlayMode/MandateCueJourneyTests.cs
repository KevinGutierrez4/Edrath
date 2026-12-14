#if UNITY_EDITOR
using System;
using System.Collections;
using Edrath.Mandate;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Tests
{
    public sealed class MandateCueJourneyTests
    {
        MandateDemoHost host;MandateCueBinding cues;MandateSession session;
        IEnumerator Wait(Func<bool> ready){float until=Time.realtimeSinceStartup+15;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,"C1/C2 readiness");yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            Time.timeScale=1;Application.runInBackground=true;var prior=SceneManager.GetActiveScene().handle;
            MandateDemoHost.TrialPersistenceRootOverride=System.IO.Path.GetFullPath("Docs/VFX/Evidence/C1C2-20261114-01/PlaySaves/"+Guid.NewGuid().ToString("N"));
            EditorSceneManager.LoadSceneInPlayMode(PhaseFiveScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();if(host==null||host.gameObject.scene.handle==prior||!host.Ready)return false;cues=host.Actor.GetComponent<MandateCueBinding>();return cues!=null&&cues.Ready;});
            host.Arena.Player.BindInput(null,null);if(host.Arena.Binding.OrbitControl!=null)host.Arena.Binding.OrbitControl.enabled=false;
            session=host.Actor.Session;Assert.True(host.AcquireFragment());
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;MandateDemoHost.TrialPersistenceRootOverride=null;yield return null;}
        [UnityTest]public IEnumerator EachEffectActivatesOneVisualAndRefreshDoesNotDuplicate()
        {
            foreach(CurseEffect kind in Enum.GetValues(typeof(CurseEffect)))
            {
                session.Restore(new MandateSaveState());host.AcquireFragment();host.Recover();int requested=cues.Requested,accepted=cues.Accepted;
                Assert.True(host.Cause(kind));yield return Wait(()=>cues.Accepted==accepted+1);Assert.AreEqual(requested+1,cues.Requested);Assert.AreEqual(CurseTransitionKind.Activated,cues.LastTransition.Kind);Assert.True(cues.LastTransition.Includes(kind));
                host.Cause(kind);host.Actor.Notify(MandateDemoHost.EventId("hud"),"ENSAYO");yield return null;Assert.AreEqual(accepted+1,cues.Accepted);
            }
        }
        [UnityTest]public IEnumerator RestoreKeepsPrewarmedPoolInactiveWithoutExtraInstances()
        {
            Assert.NotNull(cues.Pool);int created=cues.Pool.Created;Assert.AreEqual(0,cues.Pool.Active);
            session.Restore(new MandateSaveState{fragmentReceived=true,effects=new[]{new CurseEffectState{Kind=CurseEffect.NumbHands,Remaining=10}}});
            yield return null;yield return null;
            Assert.True(session.Has(CurseEffect.NumbHands));Assert.AreEqual(created,cues.Pool.Created);Assert.AreEqual(0,cues.Pool.Active);Assert.AreEqual(0,cues.Pool.LiveParticles);Assert.AreEqual(0,cues.Requested);
            Assert.True(host.Cause(CurseEffect.BrokenVision));yield return Wait(()=>cues.Accepted==1);
            Assert.AreEqual(created,cues.Pool.Created);Assert.AreEqual(1,cues.Requested);
        }
        [UnityTest]public IEnumerator ExpiryAndMitigationUseDifferentApprovedResourcesOnce()
        {
            host.Cause(CurseEffect.ObediencePain);int count=cues.Accepted;yield return Wait(()=>cues.Accepted>count);yield return Wait(()=>!session.Has(CurseEffect.ObediencePain));yield return Wait(()=>cues.LastTransition.Kind==CurseTransitionKind.Expired);string expiry=cues.LastCueId;
            session.Restore(new MandateSaveState());host.AcquireFragment();host.Cause(CurseEffect.NumbHands);yield return null;
            count=cues.Accepted;Assert.True(host.Actor.Mitigate(MandateDemoHost.EventId("m"),.3f));yield return Wait(()=>cues.Accepted==count+1);Assert.AreEqual(CurseTransitionKind.Mitigated,cues.LastTransition.Kind);Assert.AreNotEqual(expiry,cues.LastCueId);Assert.True(session.Has(CurseEffect.NumbHands));
            count=cues.Accepted;host.Actor.Mitigate(MandateDemoHost.EventId("same"),.3f);host.Actor.Purify(MandateDemoHost.EventId("purify"));yield return null;Assert.AreEqual(count,cues.Accepted);
        }
        [UnityTest]public IEnumerator LoadClearsBothPendingAndLiveSignalsWithoutReplay()
        {
            host.Cause(CurseEffect.NumbHands);Assert.True(host.SaveTrial());Assert.True(host.LoadTrial());yield return null;Assert.AreEqual(0,cues.Pool.Active);Assert.AreEqual(0,cues.PendingCount);
            int accepted=cues.Accepted;host.Cause(CurseEffect.BrokenVision);yield return Wait(()=>cues.Pool.Active>0);Assert.True(host.LoadTrial());yield return null;Assert.AreEqual(0,cues.Pool.Active);Assert.AreEqual(accepted+1,cues.Accepted);Assert.True(session.Has(CurseEffect.NumbHands));Assert.False(session.Has(CurseEffect.BrokenVision));
        }
        [UnityTest]public IEnumerator PauseDeathRespawnAndBindingReconfigurationHaveNoOrphans()
        {
            host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Pool.LiveParticles>0);float clock=cues.Pool.SimulationClock,remaining=session.Remaining(CurseEffect.NumbHands);
            Time.timeScale=0;yield return null;yield return null;Assert.AreEqual(clock,cues.Pool.SimulationClock);Assert.AreEqual(remaining,session.Remaining(CurseEffect.NumbHands));Time.timeScale=1;
            host.Actor.Vitals.ApplyInternalDamage(9999,Time.time);Assert.AreEqual(0,cues.Pool.Active);Assert.AreEqual(0,cues.PendingCount);int accepted=cues.Accepted;
            host.Recover();yield return Wait(()=>host.Actor.Vitals.Alive);Assert.AreEqual(accepted,cues.Accepted);Assert.True(session.Has(CurseEffect.NumbHands));
            host.Actor.Configure(session,true);host.Actor.Configure(session,true);Assert.True(cues.Ready);host.Cause(CurseEffect.BrokenVision);yield return Wait(()=>cues.Accepted==accepted+1);Assert.AreEqual(1,Object.FindObjectsByType<MandateCueContext>().Length);
        }
        [UnityTest]public IEnumerator FullPoolRejectsVisualWithoutChangingCurseOrHud()
        {
            // Exhaust the twelve instance slots independently of the particle budget.
            // Twelve fifty-particle C1 cues cannot fit inside the unchanged 256 limit.
            for(int n=0;n<12;)
            {for(int k=0;k<4&&n<12;k++,n++)Assert.True(cues.Pool.Play(CurseParticleLibrary.MitigationId,host.transform.position,host.gameObject));yield return null;}
            Assert.AreEqual(12,cues.Pool.Active);int reject=cues.Rejected,played=cues.Pool.Played;
            host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Rejected>reject);Assert.AreEqual(played,cues.Pool.Played);Assert.True(session.Has(CurseEffect.NumbHands));Assert.NotNull(Object.FindAnyObjectByType<MandateHud>());Assert.LessOrEqual(cues.Pool.Reserved,256);cues.Pool.Clear();
        }
        [UnityTest]public IEnumerator SimultaneousSixEffectsRespectPerFrameLimitWithoutRetryLoop()
        {
            int requested=cues.Requested,accepted=cues.Accepted,rejected=cues.Rejected;
            Assert.True(host.Actor.Apply(MandateDemoHost.EventId("all"),0,(CurseEffect[])Enum.GetValues(typeof(CurseEffect))));
            yield return Wait(()=>cues.PendingCount==0);Assert.AreEqual(6,cues.Requested-requested);Assert.AreEqual(5,cues.Accepted-accepted);Assert.AreEqual(1,cues.Rejected-rejected);
            accepted=cues.Accepted;yield return null;yield return null;Assert.AreEqual(accepted,cues.Accepted);Assert.LessOrEqual(cues.Pool.Active,12);Assert.LessOrEqual(cues.Pool.Reserved,256);
        }
        [UnityTest]public IEnumerator SceneChangeRemovesPoolAndSubscriptions()
        {
            host.Cause(CurseEffect.NumbHands);yield return Wait(()=>cues.Pool.Active>0);var old=session;var next=SceneManager.CreateScene("C1C2-empty-"+Guid.NewGuid().ToString("N"));SceneManager.SetActiveScene(next);
            yield return SceneManager.UnloadSceneAsync(host.gameObject.scene);Assert.IsNull(Object.FindAnyObjectByType<MandateCueContext>());Assert.IsNull(Object.FindAnyObjectByType<MandateCueBinding>());
            old.SetAvailable(true);Assert.DoesNotThrow(()=>old.Apply("after-unload",0,CurseEffect.BrokenVision));
        }
    }
}
#endif
