#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.InputSystem;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueThresholdReview
    {
        sealed class Driver:IGameplayInputSource{public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [UnityTest,Timeout(180000)] public IEnumerator ThresholdCoversTheVisibleOpeningAndAdmitsTheOriginalMotor()
        {
            string root=Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")+"/Threshold";Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);string old=Bootstrap.TestPersistenceRoot;Bootstrap.TestPersistenceRoot=root+"/Saves";float dt=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Ruins,new LoadSceneParameters(LoadSceneMode.Single));var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();for(int i=0;i<8;i++)yield return null;Assert.True(binding.Ready);var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();Assert.AreEqual(20,points.Length);var p=points[5].position;var dir=Vector3.ProjectOnPlane(points[6].position-p,Vector3.up).normalized;
                Assert.NotNull(GameObject.Find("Basamento continuo · Unión galería-bajada"));binding.Player.Teleport(p+Vector3.up*.045f,Quaternion.LookRotation(dir));binding.CameraRig.SnapToTarget();for(int i=0;i<4;i++)yield return null;
                var overlays=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=binding.View;c.planeDistance=binding.View.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();VeldrathCapture.Render(binding.View,root+"/After.png",1280,720);foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}
                var target=RenderTexture.GetTemporary(1280,720,24);var prior=binding.View.targetTexture;binding.View.targetTexture=target;
                foreach(var pixel in new[]{new Vector2(1100,650),new Vector2(1000,630)}){var ray=binding.View.ViewportPointToRay(new Vector3(pixel.x/1280,1-pixel.y/720));Assert.True(Physics.Raycast(ray,out var hit,30,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));Assert.Greater(hit.normal.y,.99f,"The old image showed a vertical slab cap, not a floor: "+pixel);Assert.That(hit.point.y,Is.EqualTo(-.02f).Within(.01f));}
                binding.View.targetTexture=prior;RenderTexture.ReleaseTemporary(target);
                var input=new Driver();binding.Player.Teleport(p-dir*2+Vector3.up*.06f,Quaternion.LookRotation(dir));binding.Player.BindInput(input,null);var goal=p+dir*1.2f;float until=Time.realtimeSinceStartup+12;int samples=0;while(Vector3.ProjectOnPlane(goal-binding.Player.transform.position,Vector3.up).magnitude>.2f){input.Move=new Vector2(dir.x,dir.z)*.65f;yield return null;Assert.Less(Time.realtimeSinceStartup,until,"Threshold blocked movement");Assert.Greater(binding.Player.transform.position.y,-.4f);Assert.True(Physics.Raycast(binding.Player.transform.position+Vector3.up*.3f,Vector3.down,1,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));samples++;}input.Move=Vector2.zero;Assert.Greater(samples,5);
                File.WriteAllText(root+"/Result.json","{\"visiblePixelsHitHorizontalFoundation\":true,\"realMotorCrossed\":true,\"supportSamples\":"+samples+",\"twentyAnchorsPreserved\":true}");
            }
            finally{Time.captureDeltaTime=dt;Bootstrap.TestPersistenceRoot=old;if(Bootstrap.Instance!=null)UnityEngine.Object.Destroy(Bootstrap.Instance.gameObject);}
        }
    }
}
#endif
