using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Player;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathEnvironmentJourneys
    {
        IEnumerator Load()
        {
            VeldrathTestWorld.IsolateSave();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(VeldrathLayout.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(VeldrathLayout.ScenePath);
#endif
            float until=Time.realtimeSinceStartup+15;
            while(Object.FindAnyObjectByType<VeldrathGround>()==null||Object.FindAnyObjectByType<ProtagonistSceneBinding>()?.CameraRig.Output==null){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Terrain/camera readiness");yield return null;}
            yield return VeldrathTestWorld.Ready();yield return null;
        }
        [UnityTest]public IEnumerator PlantViewKeepsColliderFixedFacesCameraAndCullsAtDistance()
        {
            yield return Load();var plants=Object.FindObjectsByType<VeldrathPlantView>();Assert.That(plants.Length,Is.GreaterThanOrEqualTo(700));
            var tree=plants.First(p=>p.GetComponent<CapsuleCollider>()!=null);var rootPosition=tree.transform.position;var rootRotation=tree.transform.rotation;
            var temporary=new GameObject("PlantViewDiagnosticCamera");var camera=temporary.AddComponent<Camera>();camera.enabled=false;
            try
            {
                camera.transform.position=rootPosition+new Vector3(5,3,0);tree.Bind(camera);for(int i=0;i<9;i++)yield return null;
                Assert.That(tree.Surface.enabled,Is.True);var forward=tree.Surface.transform.forward;Assert.That(Mathf.Abs(forward.y),Is.LessThan(.0001f));Assert.That(Vector3.Dot(forward,-Vector3.right),Is.GreaterThan(.99f));
                Assert.That(tree.transform.position,Is.EqualTo(rootPosition));Assert.That(Quaternion.Angle(tree.transform.rotation,rootRotation),Is.LessThan(.001f));
                camera.transform.position=rootPosition+Vector3.forward*(tree.CullDistance+20);for(int i=0;i<9;i++)yield return null;Assert.That(tree.Surface.enabled,Is.False);
                camera.transform.position=rootPosition+Vector3.back*4;for(int i=0;i<9;i++)yield return null;Assert.That(tree.Surface.enabled,Is.True);Assert.That(tree.GetComponent<Collider>().enabled,Is.True);
            }
            finally{tree.Bind(Object.FindAnyObjectByType<ProtagonistSceneBinding>().CameraRig.Output);Object.Destroy(temporary);}
        }
        [UnityTest]public IEnumerator ActualGameCameraShowsDecoratedRoutesAndClearings()
        {
            yield return Load();var binding=Object.FindAnyObjectByType<ProtagonistSceneBinding>();var ground=Object.FindAnyObjectByType<VeldrathGround>();if(binding.OrbitControl!=null)binding.OrbitControl.enabled=false;
            var actor=binding.Player;actor.BindInput(null,null);actor.enabled=false;var actions=actor.GetComponent<CharacterActions>();if(actions!=null)actions.enabled=false;
            string[] names={"entrance","main-path","dense-west","north-clearing"};Vector2[] positions={new Vector2(0,-5),new Vector2(-3,8),new Vector2(-24,31),new Vector2(0,78)};
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-edrath-f7-evidence");string output=at>=0?args[at+1]:null;
            for(int n=0;n<positions.Length;n++)
            {
                actor.Teleport(ground.At(positions[n])+Vector3.up*.035f,Quaternion.identity);binding.CameraRig.SnapToTarget();if(binding.CameraRig.IsFreeOrbit)binding.CameraRig.SetOrbitAngles(n==2?90:0,17);
                for(int i=0;i<12;i++)yield return null;
                Assert.That(binding.CameraRig.Output.enabled,Is.True);Assert.That(binding.CameraRig.enabled,Is.True);Assert.That(ground.Ground.GetComponent<TerrainCollider>().enabled,Is.True);
                var planes=GeometryUtility.CalculateFrustumPlanes(binding.CameraRig.Output);int visible=Object.FindObjectsByType<VeldrathPlantView>().Count(p=>p.Surface.enabled&&GeometryUtility.TestPlanesAABB(planes,p.Surface.bounds));Assert.That(visible,Is.GreaterThan(2),names[n]);
                if(output!=null)VeldrathCapture.Render(binding.CameraRig.Output,Path.Combine(output,names[n]+"-game-camera.png"));Debug.Log("[PHASE7-SHOT] "+names[n]+" frame="+Time.frameCount+" plantsInFrustum="+visible+" actor="+actor.transform.position);
            }
        }
    }
}
