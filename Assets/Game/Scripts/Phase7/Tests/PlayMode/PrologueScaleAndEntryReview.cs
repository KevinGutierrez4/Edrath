#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Prologue;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueScaleAndEntryReview
    {
        static string Root(string name)
        {
            var root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/ScaleAndEntryReview",name);
            Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);return root;
        }
        static float WorldTexel(PixelMotionAvatar avatar)=>avatar.Portrait.transform.lossyScale.y/avatar.Portrait.sprite.pixelsPerUnit;
        [UnityTest,Timeout(120000)]
        public IEnumerator PhysicalScaleStaysConstantAcrossCamerasAndResolutions()
        {
            var root=Root("ScaleSweep");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab");
            Assert.False(prefab.GetComponent<PixelMotionAvatar>().PreserveWorldScale,"Campaign prefab policy must remain unchanged");
            int cases=0;float worstLegacy=0;var rows=new List<string>{"scene,mode,distance,fov,height,texelMeters,expectedMeters"};
            foreach(var scene in new[]{PrologueScenes.Village,PrologueScenes.Ruins})
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<4;i++)yield return null;
                var avatar=UnityEngine.Object.FindAnyObjectByType<PixelMotionAvatar>();var actor=avatar.Actor;var camera=avatar.View;
                Assert.True(avatar.PreserveWorldScale);Assert.True(actor.GetComponent<CharacterAppearance>().Identity.IsDefault);
                foreach(var opening in UnityEngine.Object.FindObjectsByType<PrologueOpeningPerformance>()){opening.Timeline.Stop();opening.enabled=false;}
                foreach(var entry in UnityEngine.Object.FindObjectsByType<PrologueEntryTransition>())entry.enabled=false;
                actor.enabled=false;
                var brain=camera.GetComponents<MonoBehaviour>().FirstOrDefault(c=>c.GetType().FullName=="Unity.Cinemachine.CinemachineBrain");if(brain!=null)brain.enabled=false;
                float expected=actor.Settings.Height/116f;
                foreach(float distance in new[]{3f,5,7,10,14,20,35})foreach(float fov in new[]{38f,48,58})foreach(int height in new[]{480,720,1080})
                {
                    var target=RenderTexture.GetTemporary(height*16/9,height,24);
                    try
                    {
                        camera.targetTexture=target;camera.fieldOfView=fov;camera.transform.position=actor.transform.position+new Vector3(0,1,-distance);camera.transform.rotation=Quaternion.identity;
                        foreach(bool fixedScale in new[]{false,true})
                        {
                            avatar.SetPreserveWorldScale(fixedScale);float texel=WorldTexel(avatar);
                            rows.Add(string.Join(",",new[]{scene,fixedScale?"fixed":"legacy",distance.ToString(CultureInfo.InvariantCulture),fov.ToString(CultureInfo.InvariantCulture),height.ToString(),texel.ToString("R",CultureInfo.InvariantCulture),expected.ToString("R",CultureInfo.InvariantCulture)}));
                            if(fixedScale){Assert.That(texel,Is.EqualTo(expected).Within(.00001f));Assert.Less(Vector3.Distance(avatar.Portrait.transform.position,actor.transform.position),.0001f);cases++;}
                            else worstLegacy=Mathf.Max(worstLegacy,texel/expected);
                        }
                    }
                    finally{camera.targetTexture=null;RenderTexture.ReleaseTemporary(target);}
                }
                // Real scene, same camera and pose: preserve the visible before/after comparison.
                camera.fieldOfView=48;camera.transform.position=actor.transform.position+new Vector3(0,1.05f,-7);camera.transform.rotation=Quaternion.identity;
                foreach(bool fixedScale in new[]{false,true})
                {
                    avatar.SetPreserveWorldScale(fixedScale);actor.GetComponent<CharacterAppearance>().Present();
                    VeldrathCapture.Render(camera,root+"/"+(scene==PrologueScenes.Village?"Village":"Ruins")+(fixedScale?"-fixed":"-legacy")+".png");
                }
                Assert.True(actor.GetComponent<CharacterAppearance>().Identity.IsDefault);
            }
            Assert.Greater(worstLegacy,2,"Reproduce the original distance-dependent growth");
            File.WriteAllLines(root+"/Sweep.csv",rows);
            File.WriteAllText(root+"/Result.json","{\"fixedCases\":"+cases+",\"largestLegacyScaleRatio\":"+worstLegacy.ToString(CultureInfo.InvariantCulture)+",\"originalWardrobe\":true,\"campaignPrefabUnchanged\":true}");
        }
        static void Capture(Camera camera,string file,int width=768,int height=432)
        {
            var host=UnityEngine.Object.FindAnyObjectByType<PrologueTransitionHost>();var canvas=host!=null?host.GetComponentInChildren<Canvas>():null;
            // Overlay canvases are absent from off-screen camera renders. Bind only for this capture.
            if(canvas!=null){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.1f;Canvas.ForceUpdateCanvases();}
            try{VeldrathCapture.Render(camera,file,width,height);}
            finally{if(canvas!=null){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}}
        }
        [UnityTest,Timeout(300000)]
        public IEnumerator OpeningKeepsOriginalSizeAndContinuesIntoPlayableRuins()
        {
            var root=Root("OpeningEntry");float old=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PrologueScenes.Village,new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<4;i++)yield return null;
                var opening=UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();var actor=opening.Actor;var avatar=actor.GetComponent<PixelMotionAvatar>();
                float expected=actor.Settings.Height/116f;opening.Timeline.time=0;opening.Timeline.Play();
                var rows=new List<string>{"frame,time,scene,worldTexel,opacity,arrivals"};int frame=0,arrivals=0;float travelled=0;int next=0;float[] shots={16,21,26,30,38,46,57,68,76};
                bool blackout=false,blocked=false;float timeout=Time.realtimeSinceStartup+230;bool finished=false;
                while(!finished)
                {
                    yield return null;Assert.Less(Time.realtimeSinceStartup,timeout,"Prologue transition did not finish");
                    var host=UnityEngine.Object.FindAnyObjectByType<PrologueTransitionHost>();var current=UnityEngine.Object.FindAnyObjectByType<PixelMotionAvatar>();
                    if(current!=null)
                    {
                        Assert.That(WorldTexel(current),Is.EqualTo(expected).Within(.00001f));
                        Assert.True(current.GetComponent<CharacterAppearance>().Identity.IsDefault,"Customized clothing returned");
                    }
                    var camera=Camera.allCameras.FirstOrDefault(c=>c.isActiveAndEnabled&&c.targetTexture==null);
                    if(camera!=null&&frame%3==0)Capture(camera,root+"/Film/"+(frame/3).ToString("D4")+".png");
                    if(opening!=null)
                    {
                        arrivals=opening.Arrivals;travelled=opening.Travelled;
                        if(next<shots.Length&&opening.Timeline.time>=shots[next]){Capture(camera,root+"/Shot-"+shots[next].ToString("00")+".png",1280,720);next++;}
                    }
                    if(host!=null&&host.Opacity>.99f)blackout=true;
                    var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();
                    if(binding!=null&&binding.Ready&&PrologueTransitionHost.InProgress)
                    {Assert.True(binding.Player.InputSuspended);Assert.True(binding.Input.GameplayBlocked);blocked=true;}
                    if(frame%15==0)
                    {
                        rows.Add(string.Join(",",frame,Time.time.ToString(CultureInfo.InvariantCulture),SceneManager.GetActiveScene().name,current!=null?WorldTexel(current).ToString(CultureInfo.InvariantCulture):"",host!=null?host.Opacity.ToString(CultureInfo.InvariantCulture):"0",arrivals));
                        File.WriteAllLines(root+"/Continuity.csv",rows);
                    }
                    finished=binding!=null&&binding.Ready&&!PrologueTransitionHost.InProgress;
                    frame++;
                }
                var arrived=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();
                Assert.AreEqual(8,arrivals);Assert.Greater(travelled,55);Assert.AreEqual(shots.Length,next);Assert.True(blackout);Assert.True(blocked);
                Assert.IsNull(PrologueTransitionHost.LastError);Assert.False(SceneManager.GetSceneByPath(PrologueScenes.Village).isLoaded);
                Assert.False(arrived.Player.InputSuspended);Assert.False(arrived.Input.GameplayBlocked);Assert.True(arrived.Player.isActiveAndEnabled);
                Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<Edrath.Player.ProtagonistController>().Length);
                Assert.AreEqual(1,Camera.allCameras.Count(c=>c.isActiveAndEnabled&&c.targetTexture==null));
                Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<AudioListener>().Count(l=>l.isActiveAndEnabled));
                Assert.IsNull(arrived.Player.GetComponent<Edrath.Weapons.WeaponCombat>());
                // Prove the arrival is playable through the original input reader and motor.
                var inputSettings=UnityEngine.InputSystem.InputSystem.settings;var clone=UnityEngine.Object.Instantiate(inputSettings);
                UnityEngine.InputSystem.Keyboard keyboard=null;
                try
                {
                    clone.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
                    clone.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    UnityEngine.InputSystem.InputSystem.settings=clone;
                    keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
                    arrived.Input.RuntimeActions.devices=new UnityEngine.InputSystem.InputDevice[]{keyboard};
                    var movement=arrived.Input.RuntimeActions.FindActionMap(Edrath.InputSystem.GameplayInputReader.MapName,true).FindAction("Move",true);
                    // Test-only bindings on the reader's private clone; saved remaps remain untouched.
                    for(int i=0;i<movement.bindings.Count;i++)if(movement.bindings[i].isPartOfComposite&&movement.bindings[i].name=="up")movement.ApplyBindingOverride(i,"<Keyboard>/w");
                    Assert.True(movement.enabled);Assert.True(movement.controls.Contains(keyboard.wKey));Assert.True(keyboard.enabled);
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
                    var before=arrived.Player.transform.position;
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.W));
                    for(int i=0;i<30;i++){yield return null;if(frame%3==0)Capture(arrived.View,root+"/Film/"+(frame/3).ToString("D4")+".png");frame++;}
                    File.WriteAllText(root+"/ManualInput.txt","before="+before+" after="+arrived.Player.transform.position+" raw="+movement.ReadValue<Vector2>()+" frame="+arrived.Input.Frame.Move+" blocked="+arrived.Input.GameplayBlocked+" suspended="+arrived.Player.InputSuspended+" key="+keyboard.wKey.isPressed+" device="+keyboard.enabled);
                    Assert.Greater(Vector3.ProjectOnPlane(arrived.Player.transform.position-before,Vector3.up).magnitude,.2f,"Manual control did not resume");
                    UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
                }
                finally{if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);UnityEngine.InputSystem.InputSystem.settings=inputSettings;UnityEngine.Object.Destroy(clone);}
                Capture(arrived.View,root+"/Ruins-arrival.png",1280,720);
                File.WriteAllText(root+"/Result.json","{\"eightArrivals\":true,\"worldScaleStable\":true,\"originalWardrobe\":true,\"blackoutObserved\":true,\"inputBlockedDuringFade\":true,\"ruinsPlayable\":true,\"oldSceneUnloaded\":true,\"oneActorCameraListener\":true,\"fullPrologueComplete\":false,\"frames\":"+frame+"}");
            }
            finally{Time.captureDeltaTime=old;Time.timeScale=1;}
        }
    }
}
#endif
