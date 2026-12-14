#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Prologue;
using Edrath.CameraSystem;
using Edrath.ArtTests;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueFragmentReview
    {
        [UnityTest,Timeout(120000)]
        public IEnumerator ArtifactMovesReactsAndPausesWithoutChangingNarrativeState()
        {
            string root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/FragmentReview","Fragment");Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);
            float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_ForbiddenRuins.unity",new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<6;i++)yield return null;
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();var presentation=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();var director=binding.GetComponent<PrologueInteractionDirector>();Assert.NotNull(presentation);
                Assert.Zero(presentation.GetComponentsInChildren<Collider>().Length,"Presentation must not change walkable collision");
                var originalFacts=JsonUtility.ToJson(director.CaptureFacts());float far=presentation.Proximity;var before=presentation.Body.localPosition;
                var parts=presentation.Body.GetComponentsInChildren<MeshRenderer>();var bounds=parts[0].bounds;foreach(var part in parts)bounds.Encapsulate(part.bounds);Assert.Greater(bounds.size.y,1.2f,"The imported seal must stand upright");Assert.Less(bounds.size.magnitude,2.5f,"The slivers must remain within the artifact's world-space envelope");
                foreach(var r in presentation.GetComponentsInChildren<Renderer>())foreach(var material in r.sharedMaterials)
                {Assert.NotNull(material);Assert.True(material.shader.isSupported,material.name);foreach(var m in ShaderUtil.GetShaderMessages(material.shader))Assert.AreNotEqual(UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error,m.severity,m.message);}
                var approach=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="ApproachFragment");Assert.Greater(Vector3.Dot(Vector3.ProjectOnPlane(presentation.Body.TransformDirection(Vector3.down),Vector3.up).normalized,Vector3.ProjectOnPlane(approach.position-presentation.Body.position,Vector3.up).normalized),.95f,"Worked face must face the approach");Physics.SyncTransforms();Assert.True(Physics.Raycast(approach.position+Vector3.up*4,Vector3.down,out var hit,12,binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));binding.Player.Teleport(hit.point+Vector3.up*.045f,Quaternion.LookRotation(Vector3.ProjectOnPlane(presentation.transform.position-hit.point,Vector3.up)));
                for(int i=0;i<75;i++)yield return null;Assert.Greater(presentation.Proximity,far+.3f);Assert.Greater(Vector3.Distance(before,presentation.Body.localPosition),.005f);Assert.Greater(presentation.Motes.particleCount,0);Assert.LessOrEqual(presentation.Motes.particleCount,80);
                Assert.NotNull(binding.Player.GetComponent<PixelMotionAvatar>().Portrait.sprite);Assert.AreEqual(originalFacts,JsonUtility.ToJson(director.CaptureFacts()),"Visual proximity must not acquire the Fragment");
                PrologueInteractionReview.Capture(binding,root+"/GameplayApproach.png");
                var stopped=presentation.Body.localPosition;float stoppedClock=presentation.SceneTime;Time.timeScale=0;for(int i=0;i<8;i++)yield return null;Assert.AreEqual(stopped,presentation.Body.localPosition);Assert.AreEqual(stoppedClock,presentation.SceneTime);Time.timeScale=1;
                var rig=binding.GetComponent<ThirdPersonCameraRig>();Assert.NotNull(rig);rig.enabled=false;
                var focus=presentation.transform.position+Vector3.up*.72f;binding.View.transform.SetPositionAndRotation(focus+new Vector3(2.9f,1.25f,3.5f),Quaternion.LookRotation(new Vector3(-2.9f,-1.25f,-3.5f)));binding.View.fieldOfView=42;
                int peak=0;for(int i=0;i<180;i++){yield return null;peak=Math.Max(peak,presentation.Motes.particleCount);var animated=parts[0].bounds;foreach(var part in parts)animated.Encapsulate(part.bounds);Assert.Less(animated.size.magnitude,2.5f,"Animation separated the Fragment pieces");if(i%3==0)VeldrathCapture.Render(binding.View,root+"/Film/"+(i/3).ToString("D4")+".png",960,540);if(i==60){File.WriteAllText(root+"/GeometryBounds.txt","before="+bounds+"\nafter="+animated+"\n"+string.Join("\n",parts.Select(p=>p.name+" "+p.bounds)));VeldrathCapture.Render(binding.View,root+"/ArtifactDetail.png",1280,720);}}
                File.WriteAllText(root+"/Result.json","{\"executed\":true,\"animated\":true,\"proximityResponse\":true,\"pauseVerified\":true,\"narrativeUnchanged\":true,\"particlePeak\":"+peak+",\"shaderErrors\":0,\"cameraDetailIsReviewOnly\":true,\"contactSequenceImplemented\":false,\"humanArtApproved\":false}");
            }
            finally{Time.captureDeltaTime=prior;Time.timeScale=1;}
        }
    }
}
#endif
