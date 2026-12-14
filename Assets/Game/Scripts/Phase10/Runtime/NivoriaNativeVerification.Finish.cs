using System;
using System.Collections;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Nivoria { public sealed partial class NivoriaNativeVerification {
        IEnumerator FinishJourney()
        {
            UseRegional(NivoriaFrontier.RegionalEntry(3));
            for(int kind=0;kind<5;kind++)if(kind!=1){var enemy=frontier.FamilyEnemy(kind);CheckThat(enemy!=null&&enemy.Mover.Ready,"Finish family on regional navigation "+kind);CheckThat(enemy.Definition.DirectionalArt.SourceId=="NivoriaFinishFamily_"+kind,"Regional family art "+kind);world.Host.Arena.Player.Teleport(enemy.transform.position+Vector3.back*3,Quaternion.identity);yield return Capture("Finish-family-"+kind);enemy.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;CheckThat(world.Host.Actor.Session.HasClaimed("campaign:f10:family:"+kind),"Unique regional reward "+kind);}
            UseRegional(NivoriaFrontier.SecondaryHearth(3));CheckThat(frontier.CaptureState().checkpoint==3,"Northern expedition rest saves checkpoint");yield return Capture("Finish-northern-refuge");
            UseRegional(NivoriaFrontier.RouteMarker(0));var ghost=frontier.FamilyEnemy(1);CheckThat(ghost!=null&&ghost.Mover.Ready,"Ghost guards optional gallery supplies");ghost.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;UseRegional(NivoriaFrontier.CachePoint(0));CheckThat(NivoriaFinishRules.Choice(frontier.CaptureState().cacheChoices,0)==1,"Optional gallery supplies use real inventory");yield return Capture("Finish-gallery-cache-open");UseRegional(NivoriaFrontier.GalleryEntry);
            for(int id=1;id<=3;id++){UseRegional(NivoriaFrontier.RouteMarker(id));if(id==2)yield return TraversePermafrostAscent("Finish-Ascent");UseRegional(NivoriaFrontier.CachePoint(id)+Vector3.forward*4);CheckThat(NivoriaFinishRules.Choice(frontier.CaptureState().cacheChoices,id)==2,"Warmth is exclusive alternative "+id);yield return Capture("Finish-room-"+id);ReturnFromRegional(id);}
            UseRegional(NivoriaFrontier.SecondaryHearth(3));var state=frontier.CaptureState();CheckThat(state.familyDefeatedMask==31,"All five additional canonical families defeated");CheckThat(state.cacheChoices==79,"Four exclusive expedition decisions recorded");
            CheckThat(Bootstrap.Instance.Scenes.TryLoadMenu(),"Finish return menu");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Finish menu");CheckThat(Bootstrap.Instance.ContinueCampaign(),"Finish Continue");yield return Ready();yield return Wait(()=>Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.SecondaryHearth(3))<2,"Northern restore warp");CheckThat(frontier.CaptureState().familyDefeatedMask==31&&frontier.CaptureState().cacheChoices==79&&frontier.CaptureState().checkpoint==3,"New encounters, choices and northern rest survive Continue");CheckThat(Vector3.Distance(world.Host.Arena.Player.transform.position,NivoriaFrontier.SecondaryHearth(3))<2,"Continue restores northern refuge");RecordGeometryBudget();
        }
        IEnumerator ProfileFinish()
        {
            int fps=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;
            try{
                world.Host.Arena.Player.Teleport(frontier.Shelter,Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
                yield return NivoriaPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder,"exterior");
                UseRegional(NivoriaFrontier.RouteMarker(0));yield return null;world.Host.Arena.Binding.CameraRig.SnapToTarget();
                yield return NivoriaPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder,"gallery");UseRegional(NivoriaFrontier.GalleryEntry);
                for(int id=1;id<=3;id++){
                    UseRegional(NivoriaFrontier.RouteMarker(id));if(id==2)yield return TraversePermafrostAscent("Profile-Ascent");
                    world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
                    yield return NivoriaPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder,"dungeon-"+id);ReturnFromRegional(id);
                }
                RecordGeometryBudget();
            }

            finally{Application.targetFrameRate=fps;QualitySettings.vSyncCount=vsync;}
        }
}}
