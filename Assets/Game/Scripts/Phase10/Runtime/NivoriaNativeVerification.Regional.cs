using System;
using System.Collections;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaNativeVerification
    {
        void UseRegional(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.back*1.4f,Quaternion.identity);Physics.SyncTransforms();CheckThat(world.Interact(),"Regional interaction "+p);}
        IEnumerator RegionalJourney()
        {
            UseRegional(frontier.GatePosition);CheckThat(frontier.Inside,"Revisit Nivoria with the same campaign");frontier.ColdPerSecond=.01f;
            UseRegional(NivoriaFrontier.NpcPoint(0));CheckThat(world.Host.Panel.IsOpen&&world.Host.Arena.Player.InputSuspended&&Cursor.lockState==CursorLockMode.None,"Regional dialogue owns input and pointer");yield return Capture("Refuge-conversation");world.Host.Panel.Close();
            for(int i=0;i<3;i++)UseRegional(NivoriaFrontier.NotesPoint(i));UseRegional(NivoriaFrontier.NpcPoint(0));CheckThat(frontier.CaptureState().explorerCompleted,"Exploration quest rewards notes exactly once");world.Host.Panel.Close();UseRegional(NivoriaFrontier.NpcPoint(1));world.Host.Panel.Close();
            for(int id=1;id<=3;id++){
                UseRegional(NivoriaFrontier.RouteMarker(id));CheckThat(frontier.CurrentRegionalDungeon==id,"Enter canonical dungeon "+id);if(id==2)yield return TraversePermafrostAscent();yield return Capture("Regional-entry-"+id);
                if(id==1){foreach(int i in new[]{0,1,1,2})UseRegional(NivoriaFrontier.Mechanism(id,i));CheckThat(frontier.CaptureState().mirrors==16,"Mirror clue aligns the three reflectors");}
                if(id==2){UseRegional(NivoriaFrontier.FreezeSwitch);yield return null;float remaining=frontier.CaptureState().freezeRemaining;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);CheckThat(frontier.CaptureState().freezeRemaining==remaining,"Pause preserves frozen crossing");Time.timeScale=1;for(int i=0;i<3;i++){yield return Walk(NivoriaFrontier.Mechanism(id,i)+Vector3.back*1.4f);CheckThat(world.Interact(),"Anchor physically reached "+i);}CheckThat(frontier.CaptureState().anchorsMask==7,"Three anchors keep crossing safe");}
                if(id==3)for(int i=0;i<3;i++){var guard=frontier.CryptGuard(i);CheckThat(guard!=null&&guard.Vitals.Alive,"Crypt guard protects seal "+i);UseRegional(NivoriaFrontier.Mechanism(id,i));CheckThat((frontier.CaptureState().cryptSealMask&(1<<i))==0,"Living guard blocks seal "+i);guard.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;UseRegional(NivoriaFrontier.Mechanism(id,i));}
                var boss=frontier.RegionalBoss(id);CheckThat(boss!=null&&boss.Mover.Ready,"Regional boss uses existing AI and navigation "+id);world.Host.Arena.Player.Teleport(boss.transform.position+Vector3.back*6,Quaternion.identity);
                yield return Wait(()=>boss.Attack.Stage==EnemyAttackStage.Windup,"Boss telegraph "+id);int shots=boss.Attack.ProjectilesLaunched;float health=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(.15f);CheckThat(world.Host.Arena.PlayerVitals.Health.Value==health,"Regional telegraph precedes damage "+id);yield return Capture("Regional-boss-windup-"+id);
                if(id==1)
                {
                    // Preserve the old reflected-ray regression without assuming it wins the
                    // autonomous selection over the newly installed repertoire every time.
                    var reflected=Array.Find(boss.Definition.Attacks,a=>a.Delivery==EnemyDelivery.Projectile&&a.ProjectileRelayHomeOffset.sqrMagnitude>.001f&&a.MinimumPhase==1);
                    CheckThat(reflected!=null,"Legacy reflected ray retained alongside new repertoire");
                    boss.Brain.enabled=false;boss.Attack.Cancel();
                    yield return Wait(()=>{boss.Attack.Tick();return boss.Attack.Ready;},"Reflected ray cooldown");
                    yield return Wait(()=>boss.Attack.TryBegin(reflected,world.Host.Arena.Player.transform.position),"Legacy reflected ray legal start");shots=boss.Attack.ProjectilesLaunched;
                    yield return Wait(()=>{boss.Attack.Tick();return boss.Attack.ProjectilesLaunched>shots;},"Astral reflected projectile");
                    CheckThat(boss.Attack.ProjectilesLaunched==shots+1,"One reflected ray emits one projectile");boss.Brain.enabled=true;
                }
                boss.Vitals.ApplyInternalDamage(boss.Vitals.Profile.MaximumHealth*.55f,Time.time);yield return Wait(()=>boss.Brain.Phase==2,"Regional phase two "+id);world.Host.Arena.Player.Teleport(boss.transform.position+Vector3.back*8,Quaternion.identity);yield return Wait(()=>boss.Attack.Stage==EnemyAttackStage.Windup&&boss.Attack.Current.MinimumPhase==2,"Actual phase two attack selection "+id);yield return Capture("Regional-boss-phase-two-"+id);int before=boss.Attack.ProjectilesLaunched,volley=boss.Attack.Current.ProjectileCount;
                if(boss.Attack.Current.Delivery==EnemyDelivery.GroundBurst||boss.Attack.Current.Delivery==EnemyDelivery.Choreography){bool repertoire=boss.Attack.Current.Delivery==EnemyDelivery.Choreography;int executed=0;ulong expectedId=boss.Attack.AttackId;Action<EnemyAttackController> counted=a=>{if(a.AttackId==expectedId)executed++;};boss.Attack.Executed+=counted;try{yield return Wait(()=>executed>0,"Actual phase two spatial pattern "+id);CheckThat(executed==1&&boss.Attack.ProjectilesLaunched==before,"Distinct phase two spatial pattern emitted once "+id);if(repertoire)CheckThat(boss.Attack.Repertoire.Running&&boss.Attack.Repertoire.VertexCount>0&&!boss.Attack.Repertoire.GeometryOverflowed,"Phase two repertoire uses bounded real mesh "+id);}finally{boss.Attack.Executed-=counted;}}
                else{yield return Wait(()=>boss.Attack.ProjectilesLaunched>=before+volley,"Actual phase two volley "+id);CheckThat(boss.Attack.ProjectilesLaunched==before+volley,"Distinct phase two projectile pattern emitted once "+id);}boss.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;CheckThat((frontier.CaptureState().regionalBossMask&(1<<(id-1)))!=0&&boss.Attack.Stage==EnemyAttackStage.Idle,"Death records progress and cancels attacks "+id);yield return Wait(()=>world.Host.Arena.PlayerVitals.Alive&&!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy&&!world.Host.Arena.Player.InputSuspended,"Player recovered before boss reward "+id);UseRegional(NivoriaFrontier.RegionalRewardPoint(id));
                if(id<3){ReturnFromRegional(id);if(id==1){UseRegional(NivoriaFrontier.NpcPoint(1));CheckThat(frontier.CaptureState().scholarCompleted,"Mirror quest reward");world.Host.Panel.Close();}}
            }
            CheckThat(frontier.CaptureState().frostCoreClaimed&&world.Host.Actor.Session.Count("quest.nucleus_frost")==1,"Frost core reaches real inventory");UseRegional(NivoriaFrontier.RegionalRewardPoint(3));CheckThat(world.Host.Actor.Session.Count("quest.nucleus_frost")==1,"Core cannot duplicate");UseRegional(NivoriaFrontier.RegionalHearth(3));CheckThat(world.Host.Saves.Load().Success,"Regional rest writes valid quest and boss progress");
            CheckThat(Bootstrap.Instance.Scenes.TryLoadMenu(),"Regional return to menu");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Regional menu");CheckThat(Bootstrap.Instance.ContinueCampaign(),"Regional normal Continue");yield return Ready();yield return Wait(()=>frontier.CurrentRegionalDungeon==3,"Crypt restored");CheckThat(frontier.CaptureState().regionalBossMask==7&&frontier.CaptureState().notesMask==7&&frontier.CaptureState().scholarCompleted&&frontier.CaptureState().explorerCompleted&&frontier.CaptureState().frostCoreClaimed&&world.Host.Actor.Session.Count("quest.nucleus_frost")==1,"Continue preserves all four dungeon rewards and quests");CheckThat(frontier.RegionalBoss(3)==null,"Cleared queen does not respawn after Continue");yield return Capture("Regional-final-continue");RecordGeometryBudget();
        }
        [Serializable]sealed class GeometryBudget{public long instantiatedTriangles,instantiatedVertices;public int meshInstances,activeRenderers,allRenderers,pointLights;}
        void RecordGeometryBudget(){var root=GameObject.Find("Nivoria_ConnectedLandscape_v002");if(root==null)throw new InvalidOperationException("Regional geometry root missing");var budget=new GeometryBudget();foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){var mesh=filter.sharedMesh;if(mesh==null)continue;budget.meshInstances++;budget.instantiatedVertices+=mesh.vertexCount;for(int i=0;i<mesh.subMeshCount;i++)budget.instantiatedTriangles+=(long)mesh.GetIndexCount(i)/3;}var renderers=root.GetComponentsInChildren<Renderer>(true);budget.allRenderers=renderers.Length;foreach(var r in renderers)if(r.enabled&&r.gameObject.activeInHierarchy)budget.activeRenderers++;foreach(var light in root.GetComponentsInChildren<Light>(true))if(light.type==LightType.Point)budget.pointLights++;System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"GeometryBudget.json"),JsonUtility.ToJson(budget,true));CheckThat(budget.instantiatedTriangles>0&&budget.meshInstances>0,"Native geometry budget measured, not inferred from reference image");}
    }
}
