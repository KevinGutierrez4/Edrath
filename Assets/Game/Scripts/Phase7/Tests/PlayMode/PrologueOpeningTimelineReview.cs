#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEditor.SceneManagement;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueOpeningTimelineReview
    {
        [UnityTest,Timeout(180000)]
        public IEnumerator OriginVillageOpeningPlaysItsAuthoredTimeline()
        {
            string root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/TimelineReview","Opening");
            Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);
            float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_OriginVillage.unity",new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;yield return null;
                var director=UnityEngine.Object.FindAnyObjectByType<PlayableDirector>();var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
                Assert.NotNull(director);Assert.NotNull(camera);Assert.NotNull(director.playableAsset);
                Assert.NotNull(GameObject.Find("Relieve continuo de la aldea").GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_ForestTex"),"Forest albedo reference must persist after reload");
                Vector3 start=camera.transform.position;bool moved=false;int frame=0;float until=Time.realtimeSinceStartup+150;
                director.time=0;director.Play();
                while(director.time<director.duration-1)
                {
                    yield return null;Assert.Less(Time.realtimeSinceStartup,until);
                    moved|=Vector3.Distance(start,camera.transform.position)>.1f;
                    Assert.Greater(camera.transform.position.y,.5f,"Camera fell below the authored shot");
                    Assert.Less(camera.transform.forward.y,-.04f,"Camera lost its downward composition");
                    if(frame%3==0)VeldrathCapture.Render(camera,root+"/Film/"+(frame/3).ToString("D4")+".png",768,432);
                    if(frame==120||frame==360||frame==660||frame==960||frame==1200)VeldrathCapture.Render(camera,root+"/Shot-"+frame+".png",1280,720);
                    frame++;
                }
                Assert.True(moved,"Timeline did not move its Cinemachine camera");
                File.WriteAllText(root+"/Result.json","{\"executed\":true,\"cameraMoved\":true,\"fullPrologueComplete\":false,\"frames\":"+frame+"}");
            }
            finally {Time.captureDeltaTime=prior;Time.timeScale=1;}
        }
    }
}
#endif
