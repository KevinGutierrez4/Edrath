using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Explicit verification only. Normal campaign does not call this presentation/audio fixture.
    public static class FirstLamentPolishAcceptance
    {
        [Serializable]sealed class Witness
        {public string scope;public bool nativeCuePlaying,pausedClockHeld;public float active,combat,panel,traversal;public float[] rooms;public int feedback,errors,gateSignals,guideSignals;}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var f=Object.FindAnyObjectByType<FirstLamentFinish>();if(f==null||f.PolishRevision<=0)yield break;
            check(f.FeedbackBound,"Seven-point polish subscribes to the actual canonical totem result");
            check(f.ReturnArchMeshes.Length==2&&f.ReturnArchMeshes.All(m=>m.bounds.max.y>5),"Return arch visual crown lifted while retaining its original base");
            var portal=world.gameObject.scene.GetRootGameObjects().Single(g=>g.name=="ReturnToVeldrath");
            var colliders=portal.GetComponentsInChildren<CapsuleCollider>();
            check(colliders.Length==2&&colliders.All(c=>Mathf.Abs(c.radius-.33f)<.001f&&Mathf.Abs(c.height-2.6f)<.001f),"Original two portal capsules retain radius and height");
            check(f.TotemResponses.Length==3&&f.SecretResponses.Length==1&&f.GateResponses.Length==1,"Totem, gate and secret use separate scene-owned inlays");
            check(f.GetComponentsInChildren<Light>().Length==3,"Existing three bounce lights reused without additional shadow lights");
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var position=actor.transform.position;var rotation=actor.transform.rotation;
            var witness=new Witness{scope="Native presentation and direct cue playback fixture; actual wrong/correct totem interactions verified separately in PlayMode. No human duration or listening approval."};
            try
            {
                actor.Teleport(new Vector3(0,.04f,6),Quaternion.identity);rig.SetOrbitAngles(0,17);for(int i=0;i<4;i++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,folder+"/Polish-entry-clear-1920x1080.png",1920,1080);
                actor.Teleport(new Vector3(-9,.04f,26),Quaternion.identity);rig.SetOrbitAngles(-90,17);for(int i=0;i<4;i++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,folder+"/Polish-mural-focus-1920x1080.png",1920,1080);
                actor.Teleport(new Vector3(-11,.04f,26),Quaternion.identity);rig.SetOrbitAngles(-90,17);for(int i=0;i<4;i++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,folder+"/Polish-secret-trail-1920x1080.png",1920,1080);
                f.MechanismAudio.transform.position=actor.transform.position+Vector3.up;f.MechanismAudio.PlayOneShot(f.OpeningCue,.7f);
                yield return null;witness.nativeCuePlaying=f.MechanismAudio.isPlaying;
                if(!Application.isBatchMode)check(witness.nativeCuePlaying,"Native short mechanism cue produces an active AudioSource voice");
                float clock=f.ActiveVisitSeconds;Time.timeScale=0;float until=Time.realtimeSinceStartup+.2f;
                while(Time.realtimeSinceStartup<until)yield return null;
                witness.pausedClockHeld=Mathf.Abs(f.ActiveVisitSeconds-clock)<.0001f;check(witness.pausedClockHeld,"Visit clocks exclude paused time in actual player");
                Time.timeScale=1;yield return null;f.MechanismAudio.Stop();
                witness.active=f.ActiveVisitSeconds;witness.combat=f.CombatVisitSeconds;witness.panel=f.PanelVisitSeconds;witness.traversal=f.TraversalVisitSeconds;witness.rooms=f.RoomVisitSeconds;
                witness.feedback=f.TotemFeedbackEvents;witness.errors=f.IncorrectTotemAttempts;witness.gateSignals=f.GateOpeningSignals;witness.guideSignals=f.SecretGuideSignals;
                check(Mathf.Abs(witness.rooms.Sum()-witness.active)<.05f,"Per-room active time balances against the visit clock");
                File.WriteAllText(folder+"/Polish-visit-audio-witness.json",JsonUtility.ToJson(witness,true));
            }
            finally{Time.timeScale=1;if(f.MechanismAudio!=null)f.MechanismAudio.Stop();actor.Teleport(position,rotation);rig.SetOrbitAngles(0,17);}
        }
    }
}
