using Edrath.Weapons;
using System;
using System.Collections;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaNativeVerification
    {
        IEnumerator TraversePermafrostAscent(string capturePrefix="Ascent")
        {
            CheckThat(frontier.InPermafrostAscent,"Bridge begins the Permafrost mountain dungeon");yield return Capture(capturePrefix+"-entry-bridge");
            for(int i=1;i<NivoriaFrontier.AscentWaypointCount;i++)
            {
                yield return Walk(NivoriaFrontier.AscentWaypoint(i));CheckThat(Mathf.Abs(world.Host.Arena.Player.transform.position.y-NivoriaFrontier.AscentWaypoint(i).y)<.6f,"Physical mountain ramp height "+i);
                if(i>=2&&i<=4)
                {
                    var enemy=frontier.AscentSpecter(i-2);
                    if(enemy!=null&&enemy.Vitals.Alive){CheckThat(enemy.Definition.Role==EnemyRole.Flying&&enemy.Mover.Ready,"Existing aerial specter uses mountain navigation "+i);yield return Wait(()=>enemy.Attack.Stage==EnemyAttackStage.Windup,"Mountain specter warning");yield return Capture(capturePrefix+"-aerial-warning-"+i);float clock=enemy.Attack.Elapsed;Time.timeScale=0;yield return new WaitForSecondsRealtime(.15f);CheckThat(enemy.Attack.Elapsed==clock,"Pause freezes mountain windup");Time.timeScale=1;
                        if(i==2){enemy.Mover.Suspend(true);var player=world.Host.Arena.Player;var spot=enemy.transform.position+Vector3.left*1.35f;spot.y=NivoriaFrontier.AscentWaypoint(i).y+.05f;player.Teleport(spot,Quaternion.identity);float hp=enemy.Vitals.Health.Value;var combat=world.Host.Arena.PlayerCombat;combat.UnlockForTraining(WeaponKind.Axe);CheckThat(combat.TryEquip(WeaponKind.Axe),"Axe fixture equipped for airborne collision");CheckThat(combat.TryUse(WeaponMove.Basic,Vector3.right,Time.time),"Actual axe swing against airborne specter");float end=Time.time+4;while(enemy.Vitals.Health.Value>=hp&&Time.time<end)yield return null;CheckThat(enemy.Vitals.Health.Value<hp,"Actual axe damages the hovering mountain specter");}
                        enemy.Vitals.ApplyInternalDamage(9999,Time.time);yield return null;int shots=enemy.Attack.ProjectilesLaunched;yield return new WaitForSeconds(.15f);CheckThat(enemy.Attack.Stage==EnemyAttackStage.Idle&&enemy.Attack.ProjectilesLaunched==shots,"Mountain specter death cancels pending damage");}
                }
            }
            yield return Capture(capturePrefix+"-summit-rift");UseRegional(NivoriaFrontier.AscentSummit);CheckThat(!frontier.InPermafrostAscent&&frontier.CurrentRegionalDungeon==2,"Summit descends into the existing Fosa");
        }
        void ReturnFromRegional(int id)
        {
            UseRegional(NivoriaFrontier.RegionalEntry(id));if(id==2){CheckThat(frontier.InPermafrostAscent,"Fosa exit reconnects to the summit");UseRegional(NivoriaFrontier.AscentEntry);CheckThat(frontier.CurrentRegionalDungeon==0,"Entry bridge returns to Nivoria");}
        }
    }
}
