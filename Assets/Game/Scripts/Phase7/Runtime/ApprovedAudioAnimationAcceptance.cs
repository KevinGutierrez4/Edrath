using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Audio;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Veldrath
{
    // Called only by the explicit isolated native verification flag after Boot/campaign resume.
    public static class ApprovedAudioAnimationAcceptance
    {
        public static IEnumerator Run(Action<bool,string> check)
        {
            // The shared Resume audit deliberately returns to the menu. Re-enter through
            // Continue, rather than looking for a player after its scene was unloaded.
            var boot=Bootstrap.Instance;
            var world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();
            bool entered=false;byte[] checkpoint=null;
            if(world==null){
                var menu=UnityEngine.Object.FindAnyObjectByType<MainMenuView>();
                if(boot==null||menu==null||!menu.ContinueButton.interactable)throw new InvalidOperationException("R02 native probe requires a real Continue checkpoint.");
                checkpoint=File.ReadAllBytes(boot.CampaignSaves.FilePath);menu.ContinueButton.onClick.Invoke();entered=true;
                float deadline=Time.realtimeSinceStartup+65;
                while(world==null||!world.Ready||boot.Scenes.IsLoading){
                    if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("R02 Continue readiness");
                    yield return null;world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();
                }
            }
            var orbit=world.Host.Arena.Binding.OrbitControl;
            if(orbit!=null){orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;}
            var actor=world.Host.Arena.Player;
            var combat=actor!=null?actor.GetComponent<WeaponCombat>():null;
            check(actor!=null&&combat!=null&&actor.GetComponent<PixelMotionAvatar>()!=null,"R02 audio and animation components in resumed cumulative campaign");
            if(combat==null)yield break;
            var bank=Resources.LoadAll<AudioClip>("GameAudio_r02");
            check(bank.Length==16,"R02 all sixteen approved clips included in player");
            foreach(var clip in bank){
                var data=new float[clip.samples];bool loaded=clip.GetData(data,0);
                check(loaded&&clip.channels==1&&clip.frequency==44100&&data.Any(v=>Mathf.Abs(v)>.001f)&&data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v)&&Mathf.Abs(v)<.9f),"R02 playable mono PCM recording: "+clip.name);
            }
            for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)check(GameAudioBank.Conversation(i)!=null&&GameAudioBank.Conversation(i)!=GameAudioBank.Conversation(j),"R02 distinct NPC gestures "+i+"/"+j);
            float timeScale=Time.timeScale;
            try{
                Time.timeScale=1;
                foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
                    combat.World.ClearTransients();combat.World.PlaySound(kind,WeaponMove.Basic,actor.transform.position);
                    var voices=UnityEngine.Object.FindObjectsByType<AudioSource>().Where(s=>s.name.StartsWith("WeaponVoice_")).ToArray();
                    check(voices.Any(s=>s.isPlaying&&s.clip==GameAudioBank.WeaponRelease(kind)),"R02 approved release on actual pooled voice: "+kind);
                    combat.World.SetFeedbackAudioPaused(true);
                    check(!voices.Any(s=>s.isPlaying),"R02 voice pool pauses: "+kind);
                    int count=combat.World.SoundEvents;Time.timeScale=0;combat.World.PlaySound(kind,WeaponMove.Basic,actor.transform.position);
                    check(combat.World.SoundEvents==count,"R02 no new sound while paused: "+kind);
                    Time.timeScale=1;combat.World.SetFeedbackAudioPaused(false);
                    check(voices.Any(s=>s.isPlaying&&s.clip==GameAudioBank.WeaponRelease(kind)),"R02 voice pool resumes: "+kind);
                    yield return null;
                }
            }finally{combat.World.ClearTransients();Time.timeScale=timeScale;}
            if(entered){
                boot.Scenes.TryLoadMenu();float deadline=Time.realtimeSinceStartup+65;
                while(boot.Scenes.IsLoading||UnityEngine.Object.FindAnyObjectByType<MainMenuView>()==null){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("R02 menu cleanup");yield return null;}
                check(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(checkpoint),"R02 native audio probe leaves checkpoint bytes unchanged");
            }
        }
    }
}
