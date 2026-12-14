#if UNITY_EDITOR
using System;
using System.Collections;
using Edrath.Enemies;
using Edrath.Mandate;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Tests
{
    public sealed class CurseParticleMovementTests
    {
        IEnumerator Wait(Func<bool> ready,string label){float until=Time.realtimeSinceStartup+15;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnityTest]public IEnumerator FollowingIsOptInAndLegacyPlacementRemainsFixed()
        {
            Time.timeScale=1;var root=new GameObject("own-pool-motion");var owner=new GameObject("cue-owner");
            try
            {
                var pool=root.AddComponent<CombatFxPool>();pool.enabled=false;pool.ConfigurePresentation(Resources.Load<CombatFxLibrary>("CombatFxApproved"),Resources.Load<CurseParticleLibrary>("Phase5CurseParticles").Entries);
                Assert.True(pool.PlayFollowing(CurseParticleLibrary.ActivationId,Vector3.up,owner));var following=root.transform.GetChild(0);Assert.True(following.gameObject.activeSelf);
                Assert.True(pool.Play(CurseParticleLibrary.ExpiryId,Vector3.left,owner));var fixedRoot=root.transform.GetChild(1);
                owner.transform.position=new Vector3(1,0,2);pool.Tick(.1f);Assert.AreEqual(owner.transform.position+Vector3.up,following.position);Assert.AreEqual(Vector3.left,fixedRoot.position);
                pool.CancelOwner(owner);Assert.AreEqual(0,pool.Active);Assert.AreEqual(0,pool.LiveParticles);
            }
            finally{Object.Destroy(root);Object.Destroy(owner);}yield return null;
        }
        [UnityTest]public IEnumerator RealProtagonistMovementKeepsTheCueAnchorWithTheActor()
        {
            Time.timeScale=1;Application.runInBackground=true;var previous=SceneManager.GetActiveScene().handle;
            EditorSceneManager.LoadSceneInPlayMode(PhaseFiveScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
            MandateDemoHost host=null;MandateCueBinding cue=null;
            yield return Wait(()=>{host=Object.FindAnyObjectByType<MandateDemoHost>();if(host==null||host.gameObject.scene.handle==previous||!host.Ready)return false;cue=host.Actor.GetComponent<MandateCueBinding>();return cue!=null&&cue.Ready;},"New scene, ready host and cue binding");
            host.Arena.Player.BindInput(null,null);
            yield return Wait(()=>host.Actor.CanAct,"Actor is alive, bound and unpaused before activation");
            Assert.True(host.AcquireFragment(),"Fresh scene receives Fragment: received="+host.Actor.Session.FragmentReceived+", alive="+host.Actor.Vitals.Alive+", scale="+Time.timeScale);
            Assert.True(host.Cause(CurseEffect.NumbHands),"Hands activation accepted");yield return Wait(()=>cue.Pool.LiveParticles>0,"Real C1 has live particles");
            Transform active=null;foreach(Transform child in cue.Pool.transform)if(child.gameObject.activeSelf){active=child;break;}Assert.NotNull(active);
            var initial=host.Actor.transform.position;var offset=active.position-initial;
            for(int i=0;i<12;i++){host.Arena.Player.Step(Vector2.right*.35f,1f/60);yield return null;}
            Assert.Greater(Vector3.Distance(initial,host.Actor.transform.position),.05f);Assert.Less(Vector3.Distance(active.position,host.Actor.transform.position+offset),.01f);Assert.True(host.Actor.Session.Has(CurseEffect.NumbHands));
        }
    }
}
#endif
