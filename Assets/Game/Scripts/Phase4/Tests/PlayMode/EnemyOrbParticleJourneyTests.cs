#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Edrath.Enemies.Tests
{
    public sealed class EnemyOrbParticleJourneyTests
    {
        [UnityTest]public IEnumerator MeshOrbsRespectSharedBudgetPauseAndPoolReuse()
        {
            var roots=new GameObject[8];var emitters=new EnemyOrbParticles[8];float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;Time.timeScale=1;
            try
            {
                for(int i=0;i<8;i++){roots[i]=new GameObject("OrbBudget_TEST");emitters[i]=roots[i].AddComponent<EnemyOrbParticles>();emitters[i].Configure(Resources.Load<Material>("EnemyAbilities/Volume3"));Assert.That(roots[i].GetComponent<ParticleSystemRenderer>().renderMode,Is.EqualTo(ParticleSystemRenderMode.Mesh));}
                int peak=0;for(int frame=0;frame<30;frame++){foreach(var e in emitters)e.Step(Vector3.zero,Vector3.forward*5,.2f,false);yield return null;peak=Mathf.Max(peak,EnemyOrbParticles.TotalLive);Assert.That(EnemyOrbParticles.TotalLive,Is.LessThanOrEqualTo(EnemyOrbParticles.GlobalLimit));foreach(var e in emitters)Assert.That(e.Live,Is.LessThanOrEqualTo(EnemyOrbParticles.LocalLimit));}Assert.That(peak,Is.GreaterThan(32));
                Time.timeScale=0;yield return null;int paused=EnemyOrbParticles.TotalLive;foreach(var e in emitters)e.Step(Vector3.zero,Vector3.zero,.2f,false);yield return null;Assert.That(EnemyOrbParticles.TotalLive,Is.EqualTo(paused));
                foreach(var e in emitters)e.Clear();Assert.That(EnemyOrbParticles.TotalLive,Is.Zero);Time.timeScale=1;
                roots[0].SetActive(false);roots[0].SetActive(true);emitters[0].Configure(Resources.Load<Material>("EnemyAbilities/Volume0"));Assert.That(emitters[0].Live,Is.Zero);
                for(int i=0;i<3;i++){emitters[0].Step(Vector3.one,Vector3.zero,.25f,true);yield return null;}Assert.That(emitters[0].Live,Is.GreaterThan(0));
            }
            finally{Time.timeScale=1;Time.captureDeltaTime=prior;foreach(var root in roots)if(root!=null)Object.Destroy(root);}
            yield return null;
        }
    }
}
#endif
