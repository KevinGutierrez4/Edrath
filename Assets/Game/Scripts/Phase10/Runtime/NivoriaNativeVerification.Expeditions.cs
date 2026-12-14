using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaNativeVerification
    {
        IEnumerator ExpeditionJourney()
        {
            frontier.ColdPerSecond=0;
            for(int id=0;id<4;id++){
                UseRegional(NivoriaFrontier.RouteMarker(id));if(id==2)yield return TraversePermafrostAscent("Expedition-Ascent");yield return null;
                var o=NivoriaFrontier.DungeonInteriorOrigin(id);var actor=world.Host.Arena.Player;
                actor.Teleport(o+NivoriaSpatialPlans.Entry(id),Quaternion.identity);
                for(int room=0;room<3;room++){
                    var station=NivoriaFrontier.ExpeditionStation(id,room);foreach(var point in NivoriaDungeonLayouts.WingApproach(id,room))yield return Walk(o+point+Vector3.up*.05f);
                    CheckThat(Vector3.Distance(actor.transform.position,station)<3,"Physical expedition approach "+id+"/"+room);
                    if(room<2){EnemyActor guard=null;foreach(var e in frontier.RegionalEnemies)if(e!=null&&e.isActiveAndEnabled&&e.Vitals.Alive&&Vector3.Distance(e.Home,station)<12){guard=e;break;}CheckThat(guard!=null&&guard.Mover.Ready,"Wing encounter uses shared navigation "+id+"/"+room);actor.Teleport(guard.Home+Vector3.back*3,Quaternion.identity);yield return Wait(()=>guard.Attack.Stage==EnemyAttackStage.Windup,"Wing attack telegraph");CheckThat(guard.Attack.Current!=null&&guard.Attack.Current.Windup>=.5f,"Existing readable enemy attack "+id+"/"+room);guard.Vitals.ApplyInternalDamage(99999,Time.time);yield return null;CheckThat(guard.Attack.Stage==EnemyAttackStage.Idle,"Wing death cancels attack "+id+"/"+room);yield return Wait(()=>!actor.GetComponent<CharacterActions>().Busy,"Wing player recovery");actor.Teleport(station+Vector3.back*2,Quaternion.identity);}
                    CheckThat(world.Interact(),"Use expedition station "+id+"/"+room);if((frontier.CaptureState().dungeonWingMask&(1<<(id*3+room)))==0)CheckThat(world.Interact(),"Retry activated thermal anchor "+id+"/"+room);
                    CheckThat(((frontier.CaptureState().dungeonWingMask>>(id*3))&7)==(1<<(room+1))-1,"Persist real expedition sequence "+id+"/"+room);
                    var view=GameObject.Find("NivoriaExpedition_"+id).GetComponent<NivoriaDungeonPresentation>();float clock=view.Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.12f);CheckThat(view.Clock==clock,"Native expedition pause "+id+"/"+room);Time.timeScale=1;
                    var go=new GameObject("NativeExpeditionCamera");var camera=go.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=72;var centre=NivoriaFrontier.ExpeditionStation(id,room);camera.transform.position=centre+new Vector3(4,4,-10);camera.transform.LookAt(centre+new Vector3(-1,3,5));NivoriaDiagnosticCapture.Render(camera,Path.Combine(folder,"Expedition-"+id+"-"+room+".png"));Destroy(go);
                    if(room==2)CheckThat(actor.transform.position.y>2.7f,"Native controller reached upper chamber "+id);
                }
                actor.Teleport(NivoriaFrontier.ExpeditionReward(id)+Vector3.back*1.7f,Quaternion.identity);CheckThat(world.Interact(),"Claim expedition deposit "+id);CheckThat((frontier.CaptureState().dungeonWingRewardMask&(1<<id))!=0,"Persistent expedition reward "+id);int coins=world.Host.Actor.Session.Count("material.coins");CheckThat(world.Interact()&&coins==world.Host.Actor.Session.Count("material.coins"),"Expedition reward cannot duplicate "+id);
                foreach(var point in NivoriaDungeonLayouts.WingReturn(id))yield return Walk(o+point+Vector3.up*.05f);if(id==0)UseRegional(NivoriaFrontier.GalleryEntry);else ReturnFromRegional(id);
            }
            CheckThat(frontier.CaptureState().dungeonWingMask==4095&&frontier.CaptureState().dungeonWingDefeatedMask==255&&frontier.CaptureState().dungeonWingRewardMask==15,"All four expedition campaigns complete");UseRegional(NivoriaFrontier.SecondaryHearth(3));CheckThat(Bootstrap.Instance.Scenes.TryLoadMenu(),"Expedition menu");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Expedition menu load");CheckThat(Bootstrap.Instance.ContinueCampaign(),"Expedition normal Continue");yield return Ready();yield return Wait(()=>frontier.Inside,"Expedition restore warp");CheckThat(frontier.CaptureState().dungeonWingMask==4095&&frontier.CaptureState().dungeonWingDefeatedMask==255&&frontier.CaptureState().dungeonWingRewardMask==15,"Native Continue preserves all expedition facts");
        }
    }
}
