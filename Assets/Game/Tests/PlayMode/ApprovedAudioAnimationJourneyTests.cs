#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Audio;
using Edrath.CameraSystem;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class ApprovedAudioAnimationJourneyTests:WeaponJourneyFixture
    {
        private void BackgroundFixture()
        {
            var orbit=Object.FindFirstObjectByType<ThirdPersonOrbitControl>();if(orbit!=null)orbit.enabled=false;
            Time.timeScale=1;
        }
        [UnityTest] public IEnumerator ApprovedReleaseAndRealContactUseSeparatePoolVoicesAndPauseStopsNewSounds()
        {
            BackgroundFixture();
            foreach(WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))){
                combat.World.ClearTransients();combat.World.PlaySound(kind,WeaponMove.Basic,origin);
                var sources=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(s=>s.name.StartsWith("WeaponVoice_")).ToArray();
                Assert.That(sources.Any(s=>s.isPlaying&&s.clip==GameAudioBank.WeaponRelease(kind)),Is.True,kind.ToString());
                Assert.That(sources.Any(s=>s.isPlaying&&s.clip==GameAudioBank.WeaponContact(kind)),Is.False,"A miss must not sound like contact.");
                int sounds=combat.World.SoundEvents;Time.timeScale=0;combat.World.PlayContact(kind,origin);combat.World.PlaySound(kind,WeaponMove.Basic,origin);
                Assert.That(combat.World.SoundEvents,Is.EqualTo(sounds));Time.timeScale=1;
                yield return new WaitForSeconds(.06f);
            }
            combat.World.ClearTransients();Equip(WeaponKind.Axe);var target=Target(new Vector3(0,0,1.4f));
            Assert.That(combat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),Is.True);
            bool heardContact=false;float deadline=Time.realtimeSinceStartup+6;
            while(actions.Busy){
                heardContact|=Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Any(s=>s.isPlaying&&s.clip==GameAudioBank.WeaponContact(WeaponKind.Axe));
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline));yield return null;
            }
            Assert.That(target.Hits,Is.EqualTo(1));Assert.That(heardContact,Is.True);
        }
        [UnityTest] public IEnumerator ActualWalkRunPresentationAdvancesByTravelAndKeepsActorCameraAndPauseOwnership()
        {
            BackgroundFixture();actor.enabled=false;avatar.enabled=false;
            rig.Output.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
            string folder="Docs/CharacterPolish/AudioR02Integration_20261202_01/Motion-"+System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);
            var timeline=new System.Text.StringBuilder();timeline.AppendLine("step,speed,distance,phase,gait,frame");
            int changing=0;int oldFrame=avatar.FrameIndex;
            for(int step=0;step<100;step++){
                actor.Step(Vector2.up*(step<40?.4f:1),1f/60);
                Vector3 position=actor.transform.position,camera=rig.Output.transform.position;Quaternion facing=actor.transform.rotation;
                avatar.Present(1f/60);Assert.That(actor.transform.position,Is.EqualTo(position));Assert.That(actor.transform.rotation,Is.EqualTo(facing));Assert.That(rig.Output.transform.position,Is.EqualTo(camera));
                Assert.That(avatar.LastStrideDistance,Is.GreaterThanOrEqualTo(0));if(avatar.FrameIndex!=oldFrame)changing++;oldFrame=avatar.FrameIndex;
                timeline.AppendLine(System.FormattableString.Invariant($"{step},{avatar.ActualSpeed},{avatar.LastStrideDistance},{avatar.Phase},{avatar.Gait},{avatar.FrameIndex}"));
            }
            Assert.That(changing,Is.GreaterThan(8));Assert.That(avatar.Gait,Is.EqualTo(Edrath.ArtTests.PixelGait.Run));
            float phase=avatar.Phase;Time.timeScale=0;avatar.Present(0);Assert.That(avatar.Phase,Is.EqualTo(phase));Time.timeScale=1;
            var appearance=actor.GetComponent<Edrath.Character.CharacterAppearance>();var hands=actor.GetComponent<WeaponHandSockets>();
            for(int d=0;d<8;d++){
                rig.Output.transform.position=actor.transform.position+Quaternion.AngleAxis(-45*d,Vector3.up)*Vector3.forward*5+Vector3.up*2;
                rig.Output.transform.LookAt(actor.transform.position+Vector3.up);avatar.Present(0);appearance.Present();hands.Present();
                Assert.That(avatar.DirectionIndex,Is.EqualTo(d));Assert.That(avatar.Phase,Is.EqualTo(phase));
                Capture(rig.Output,folder+"/run-view-"+d+".png");
            }
            File.WriteAllText(folder+"/Timeline.csv",timeline.ToString());yield return null;
        }
        private static void Capture(Camera camera,string path)
        {
            var original=camera.targetTexture;var old=RenderTexture.active;var target=RenderTexture.GetTemporary(640,360,24);Texture2D image=null;
            try{camera.targetTexture=target;camera.Render();RenderTexture.active=target;image=new Texture2D(640,360,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,640,360),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=original;RenderTexture.active=old;if(image!=null)Object.Destroy(image);RenderTexture.ReleaseTemporary(target);}
        }
    }
}
#endif
