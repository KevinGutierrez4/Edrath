using Edrath.Enemies;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Persistence;
using Edrath.SceneFlow;
namespace Edrath.Veldrath
{
 public sealed partial class CanonicalVeldrathDirector
 {
  // An additional exit delegates to the same campaign loader and snapshot owner.
  // It cannot award a victory, an item or access to another region.
  public bool CompletedDungeonExitAvailable=>LocalDungeonIndex>=0?Completed>=3:InSanctuary&&Facts.BossDefeated&&Facts.coreClaimed&&Facts.Regional?.sanctuaryMemoryRevealed==true;
  public bool TryUseCompletedDungeonExit()
  {
   var exit=Host.Actor.GetComponent<DungeonCompletedExit>();if(exit==null||!exit.BelongsTo(World)||!exit.PlayerWithinExit)return false;
   if(!Usable||Host.Arena.State==ArenaState.Fighting||!CompletedDungeonExitAvailable)return false;
   if(LocalDungeonIndex>=0)return ReturnFromLocalDungeon();
   var save=Host.CaptureSnapshot();save.sceneId=PhaseSevenScenes.ReferenceId;
   save.restPointId=Facts.Regional.sanctuaryRegionalEntrance?VeldrathRegionalLocations.EntranceRestId(3):"reference-clearing";
   save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=Facts.exteriorCleared};
   return Bootstrap.Instance.TravelCampaign(save);
  }
 }
}
