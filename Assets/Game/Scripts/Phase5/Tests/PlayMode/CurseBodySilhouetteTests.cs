#if UNITY_EDITOR
using System;
using System.Collections;
using Edrath.Character;
using Edrath.Mandate;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Phase5.Tests
{
    public sealed class CurseBodySilhouetteTests
    {
        IEnumerator Wait(Func<bool> ready,string label)
        {float until=Time.realtimeSinceStartup+30;while(!ready()){Assert.Less(Time.realtimeSinceStartup,until,label);yield return null;}}
        [UnityTest]public IEnumerator FiftyParticlesMoveOverTheBodyWithoutPaintingItAndFreezeOnPause()
        {
            float previousCapture=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;
            Time.timeScale=1;Application.runInBackground=true;
            try
            {
                var prior=SceneManager.GetActiveScene().handle;
                EditorSceneManager.LoadSceneInPlayMode(PhaseFiveScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
                MandateDemoHost host=null;MandateCueBinding cue=null;
                yield return Wait(()=>
                {
                    host=Object.FindAnyObjectByType<MandateDemoHost>();
                    if(host==null||host.gameObject.scene.handle==prior||!host.Ready||!host.Actor.CanAct)return false;
                    cue=host.Actor.GetComponent<MandateCueBinding>();return cue!=null&&cue.Ready;
                },"Fresh scene, actor and cue binding ready");
                host.Arena.Player.BindInput(null,null);Assert.True(host.AcquireFragment());Assert.True(host.Cause(CurseEffect.NumbHands));
                CurseBodySilhouette body=null;
                yield return Wait(()=>{body=cue.Pool.GetComponentInChildren<CurseBodySilhouette>();return body!=null&&body.Bound&&body.OpaquePixels>500&&body.Motes.particleCount==50;},"Fifty body particles ready");
                Assert.IsEmpty(body.GetComponentsInChildren<SpriteRenderer>(true),"No rendered veil or outline");
                Assert.Greater(body.VerticalCoverage,.85f,"Body sampling extends from head to feet");
                var source=host.Actor.GetComponent<CharacterAppearance>().CompositeSprite;var pixels=source.texture.GetPixels32();
                var first=new ParticleSystem.Particle[50];var second=new ParticleSystem.Particle[50];bool independentMotion=false;
                for(int frame=0;frame<8;frame++)
                {
                    int count=body.Motes.GetParticles(first),refresh=body.MaskRefreshes;yield return null;
                    int after=body.Motes.GetParticles(second);if(refresh!=body.MaskRefreshes)continue;
                    for(int i=0;i<count;i++)for(int j=0;j<after;j++)
                        if(first[i].randomSeed==second[j].randomSeed&&Vector3.Distance(first[i].position,second[j].position)>.0001f)independentMotion=true;
                }
                Assert.True(independentMotion,"Particles drift while the body pose stays unchanged");
                int initialRefresh=body.MaskRefreshes;
                for(int frame=0;frame<12;frame++){host.Arena.Player.Step(Vector2.right*.3f,1f/60);yield return null;}
                Assert.Greater(body.MaskRefreshes,initialRefresh,"Sampling follows the currently rendered pose");
                Assert.That(source.texture.GetPixels32(),Is.EqualTo(pixels),"Original character pixels unchanged");
                int pausedCount=body.Motes.GetParticles(first);Time.timeScale=0;yield return null;yield return null;
                Assert.AreEqual(pausedCount,body.Motes.GetParticles(second));
                for(int i=0;i<pausedCount;i++){Assert.AreEqual(first[i].position,second[i].position);Assert.AreEqual(first[i].remainingLifetime,second[i].remainingLifetime);}
                Time.timeScale=1;host.Actor.Vitals.ApplyInternalDamage(9999,Time.time);
                Assert.AreEqual(0,cue.Pool.Active);Assert.AreEqual(0,cue.Pool.LiveParticles);Assert.False(body.Bound);
            }
            finally{Time.captureDeltaTime=previousCapture;Time.timeScale=1;}
        }
    }
}
#endif
