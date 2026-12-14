#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Prologue;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Veldrath.Tests
{
    public sealed class PrologueOpeningPerformanceReview
    {
        [UnityTest,Timeout(300000)]
        public IEnumerator OriginalActorLeavesHomeAndReachesRuinsInTheAuthoredOpening()
        {
            string root=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/PrologueProduction_20261208/OpeningActingReview","OpeningActing");Assert.False(Directory.Exists(root));Directory.CreateDirectory(root);
            float old=Time.captureDeltaTime;Time.captureDeltaTime=1f/30;
            try
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Prologue_OriginVillage.unity",new LoadSceneParameters(LoadSceneMode.Single));for(int i=0;i<4;i++)yield return null;
                var entry=UnityEngine.Object.FindAnyObjectByType<PrologueEntryTransition>();if(entry!=null)entry.enabled=false; // Dedicated walk review; continuity is exercised by PrologueScaleAndEntryReview.
                var performance=UnityEngine.Object.FindAnyObjectByType<PrologueOpeningPerformance>();Assert.NotNull(performance);var actor=performance.Actor;var avatar=actor.GetComponent<PixelMotionAvatar>();var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();
                Assert.False(actor.enabled);Assert.True(actor.InputSuspended);Assert.NotNull(avatar.Portrait.sprite);Assert.IsNull(actor.GetComponent<Edrath.Weapons.WeaponCombat>());Assert.IsNull(actor.GetComponent<Edrath.Character.CharacterActions>());Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<Edrath.InputSystem.GameplayInputReader>());
                var csv=new List<string>{"frame,time,x,y,z,arrivals,travelled,gait,direction,grounded"};var sprites=new HashSet<Sprite>();var directions=new HashSet<int>();int frame=0,walking=0;float end=Time.realtimeSinceStartup+240;int nextShot=0;float[] moments={16,21,26,30,38,46,57,68,76};
                performance.Timeline.time=0;performance.Timeline.Play();float lastMoved=Time.time;
                while(performance.Timeline.time<77.7||performance.Arrivals<8)
                {
                    yield return null;Assert.Less(Time.realtimeSinceStartup,end,"Cinematic actor blocked at "+actor.transform.position+" arrivals="+performance.Arrivals+" time="+performance.Timeline.time);
                    if(Vector3.ProjectOnPlane(actor.Motor.Velocity,Vector3.up).sqrMagnitude>.001f||performance.Timeline.state!=UnityEngine.Playables.PlayState.Paused||performance.Arrivals==8)lastMoved=Time.time;
                    Assert.Less(Time.time-lastMoved,3.5f,"Held timeline without physical progress at "+actor.transform.position+" arrivals="+performance.Arrivals);
                    sprites.Add(avatar.Portrait.sprite);directions.Add(avatar.DirectionIndex);if(avatar.Gait==PixelGait.Walk)walking++;
                    if(frame%3==0)VeldrathCapture.Render(camera,root+"/Film/"+(frame/3).ToString("D4")+".png",768,432);
                    if(frame%15==0){csv.Add(string.Join(",",new[]{frame.ToString(),((float)performance.Timeline.time).ToString("F3",System.Globalization.CultureInfo.InvariantCulture),actor.transform.position.x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),actor.transform.position.y.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),actor.transform.position.z.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),performance.Arrivals.ToString(),performance.Travelled.ToString("F3",System.Globalization.CultureInfo.InvariantCulture),avatar.Gait.ToString(),avatar.DirectionIndex.ToString(),actor.Motor.Grounded.ToString()}));File.WriteAllLines(root+"/Journey.csv",csv);}
                    if(nextShot<moments.Length&&performance.Timeline.time>=moments[nextShot])
                    {
                        string label="Shot-"+moments[nextShot].ToString("00");VeldrathCapture.Render(camera,root+"/"+label+".png",1280,720);
                        var projected=camera.WorldToViewportPoint(actor.transform.position+Vector3.up*.95f);float pitch=Vector3.Angle(camera.transform.forward,Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up));File.AppendAllText(root+"/Framing.txt",label+" "+projected+" pitch="+pitch+"\n");Assert.Greater(projected.z,camera.nearClipPlane);Assert.That(projected.x,Is.InRange(.02f,.98f),label);Assert.That(projected.y,Is.InRange(.02f,.98f),label);Assert.Less(pitch,45,label+" flattens the upright Pixel Art billboard");nextShot++;
                    }
                    if(frame>40&&performance.Timeline.time<19)Assert.Less(actor.Motor.Velocity.magnitude,.1f,"The explorer should remain beside the desk before leaving");
                    frame++;
                }
                Assert.AreEqual(8,performance.Arrivals);Assert.True(performance.DoorOpen);Assert.Greater(performance.Travelled,55);Assert.Greater(walking,200);Assert.Greater(sprites.Count,12);Assert.Greater(directions.Count,2);Assert.AreEqual(moments.Length,nextShot);
                File.WriteAllLines(root+"/Journey.csv",csv);File.WriteAllText(root+"/Result.json","{\"executed\":true,\"arrivals\":8,\"travelledMeters\":"+performance.Travelled.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"walkingFrames\":"+walking+",\"uniqueSprites\":"+sprites.Count+",\"views\":"+directions.Count+",\"timelineHolds\":"+performance.Holds+",\"doorOpened\":true,\"playerControlsAbsent\":true,\"originalMotorUsed\":true,\"exclusiveActingAnimationsComplete\":false,\"fullPrologueComplete\":false}");
            }
            finally{Time.timeScale=1;Time.captureDeltaTime=old;}
        }
    }
}
#endif
