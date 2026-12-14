using System;
using Edrath.CameraSystem;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Tests
{
    public sealed class CameraOrbitModelTests
    {
        private ThirdPersonOrbitSettings profile;
        [SetUp]public void Setup()=>profile=ScriptableObject.CreateInstance<ThirdPersonOrbitSettings>();
        [TearDown]public void Cleanup()=>UnityEngine.Object.DestroyImmediate(profile);
        [Test]public void MousePixelsHaveTheSameAngularMeaningAtDifferentFrameRates()
        {
            foreach(int fps in new[]{30,60,120}){
                var pose=new CameraOrbitPose();pose.Reset(0,17,0,profile);
                for(int i=0;i<fps;i++)pose.Step(CameraOrbitPose.LookDegrees(new Vector2(600f/fps,0),Vector2.zero,1f/fps,profile),0,false,1f/fps,(i+1f)/fps,profile);
                Assert.That(pose.Yaw,Is.EqualTo(72).Within(.001f));Assert.That(pose.Pitch,Is.EqualTo(17));
            }
        }
        [Test]public void StickIsAngularSpeedAndSupportsACompleteRevolutionWithoutRecenter()
        {
            profile.StickSpeed=new Vector2(360,110);
            foreach(int fps in new[]{30,60,120}){
                var pose=new CameraOrbitPose();pose.Reset(0,17,0,profile);float travel=0;
                for(int i=0;i<fps;i++){float before=pose.Yaw;pose.Step(CameraOrbitPose.LookDegrees(Vector2.zero,Vector2.right,1f/fps,profile),90,false,1f/fps,(i+1f)/fps,profile);travel+=Mathf.DeltaAngle(before,pose.Yaw);}
                Assert.That(travel,Is.EqualTo(360).Within(.01f));Assert.That(Mathf.DeltaAngle(0,pose.Yaw),Is.EqualTo(0).Within(.01f));
                pose.Step(Vector2.zero,90,true,1,10,profile);Assert.That(Mathf.DeltaAngle(0,pose.Yaw),Is.EqualTo(0).Within(.01f));
            }
        }
        [Test]public void PitchClampsAndInversionDoesNotChangeHorizontalSensitivity()
        {
            var normal=CameraOrbitPose.LookDegrees(new Vector2(10,10),Vector2.zero,.02f,profile);profile.InvertY=true;
            var inverse=CameraOrbitPose.LookDegrees(new Vector2(10,10),Vector2.zero,.02f,profile);Assert.That(normal.x,Is.EqualTo(inverse.x));Assert.That(normal.y,Is.EqualTo(-inverse.y));
            var pose=new CameraOrbitPose();pose.Reset(0,17,0,profile);pose.Step(new Vector2(0,1000),0,false,.02f,1,profile);Assert.That(pose.Pitch,Is.EqualTo(profile.MaximumPitch));
            pose.Step(new Vector2(0,-1000),0,false,.02f,2,profile);Assert.That(pose.Pitch,Is.EqualTo(profile.MinimumPitch));
        }
        [Test]public void OptionalRecenterWaitsForLookIdleAndActualMovement()
        {
            profile.Recenter=true;var pose=new CameraOrbitPose();pose.Reset(90,17,0,profile);
            pose.Step(Vector2.zero,0,true,1,1,profile);Assert.That(pose.Yaw,Is.EqualTo(90));
            pose.Step(Vector2.zero,0,false,1,3,profile);Assert.That(pose.Yaw,Is.EqualTo(90));
            pose.Step(Vector2.zero,0,true,.5f,4,profile);Assert.That(pose.Yaw,Is.EqualTo(45));
            pose.Step(new Vector2(10,0),0,true,.1f,5,profile);Assert.That(pose.Yaw,Is.EqualTo(55));
            pose.Step(Vector2.zero,0,true,.1f,6,profile);Assert.That(pose.Yaw,Is.EqualTo(55));
        }
        [Test]public void PauseAndInvalidProfilesCannotCorruptTheLastValidPose()
        {
            var pose=new CameraOrbitPose();pose.Reset(40,17,0,profile);pose.Step(new Vector2(10,10),0,true,0,1,profile);Assert.That(pose.Yaw,Is.EqualTo(40));Assert.That(pose.Pitch,Is.EqualTo(17));
            profile.Distance=float.NaN;Assert.Throws<ArgumentOutOfRangeException>(()=>pose.Reset(10,10,1,profile));Assert.That(pose.Yaw,Is.EqualTo(40));
            Assert.Throws<ArgumentOutOfRangeException>(()=>CameraOrbitPose.LookDegrees(new Vector2(float.NaN,0),Vector2.zero,.02f,profile));
        }
        [Test]public void OrbitMovementUsesTheCurrentViewWhileThePreviousModeKeepsItsHeldGestureBasis()
        {
            var camera=new GameObject("Orbit movement basis test");
            try{
                var current=new Edrath.Player.CameraRelativeMoveFrame{Continuous=true};var previous=new Edrath.Player.CameraRelativeMoveFrame();
                Assert.That(Vector3.Distance(current.Resolve(Vector2.up,camera.transform),Vector3.forward),Is.LessThan(.001f));previous.Resolve(Vector2.up,camera.transform);
                camera.transform.rotation=Quaternion.Euler(0,90,0);
                Assert.That(Vector3.Distance(current.Resolve(Vector2.up,camera.transform),Vector3.right),Is.LessThan(.001f));
                Assert.That(Vector3.Distance(previous.Resolve(Vector2.up,camera.transform),Vector3.forward),Is.LessThan(.001f));
                Assert.That(current.Resolve(Vector2.one,camera.transform).magnitude,Is.EqualTo(1).Within(.001f));
                Assert.That(current.Resolve(Vector2.zero,camera.transform),Is.EqualTo(Vector3.zero));camera.transform.rotation=Quaternion.identity;
                Assert.That(current.Resolve(Vector2.zero,camera.transform),Is.EqualTo(Vector3.zero));
            }finally{UnityEngine.Object.DestroyImmediate(camera);}
        }
    }
}
