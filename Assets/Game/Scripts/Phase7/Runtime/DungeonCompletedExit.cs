using UnityEngine;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
namespace Edrath.Veldrath
{
 // ICampaignInteraction is the existing actor extension point. No input is polled here.
 public sealed class DungeonCompletedExit:MonoBehaviour,ICampaignInteraction
 {
  VeldrathWorldDirector world;DungeonCompositionPresentation owner;Vector3 anchor;Transform seal;Vector3 sealScale;float openness;
  public bool Available=>world!=null&&world.Ready&&world.Canonical!=null&&world.Canonical.CompletedDungeonExitAvailable;
  public bool PlayerWithinExit=>Near;public bool BelongsTo(VeldrathWorldDirector context)=>world==context&&owner!=null&&owner.gameObject.scene==context.gameObject.scene;
  bool Near=>world!=null&&Vector3.ProjectOnPlane(transform.position-anchor,Vector3.up).sqrMagnitude<7.84f&&Mathf.Abs(transform.position.y-anchor.y)<2&&!Physics.Linecast(transform.position+Vector3.up,anchor+Vector3.up,world.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
  bool CanUse=>world!=null&&world.Ready&&Time.timeScale>0&&world.Host.Arena.PlayerVitals.Alive&&!world.Host.Panel.IsOpen&&!world.Host.Arena.Player.InputSuspended&&!world.Host.Arena.Player.GetComponent<CharacterActions>().Busy&&world.Host.Actor.Use.Phase==InventoryUsePhase.Idle&&world.Host.Arena.State!=ArenaState.Fighting;
  public string RegionHeading=>null;
  public string Prompt=>!CanUse||!Near?null:Available?"Volver a Veldrath · salida del guardián":world.Canonical.InSanctuary&&world.Canonical.Facts.BossDefeated?(!world.Canonical.Facts.coreClaimed?"Recoge el Núcleo de Savia":"Examina la memoria del Santuario"):"Salida sellada · derrota al guardián";
  public void Bind(VeldrathWorldDirector context,DungeonCompositionPresentation art)
  {world=context;owner=art;anchor=art.ExitAnchor;seal=art.ExitSeal;sealScale=seal!=null?seal.localScale:Vector3.one;openness=Available?0:1;}
  public void Unbind(DungeonCompositionPresentation art){if(owner!=art)return;world=null;owner=null;seal=null;}
  public bool TryInteract()
  {
   if(!CanUse||!Near)return false;if(!Available){world.SetNotice(Prompt);return true;}return world.Canonical.TryUseCompletedDungeonExit();
  }
  void Update()
  {
   if(world==null||seal==null||Time.timeScale<=0)return;bool closed=!Available;if(owner.ExitBarrier!=null&&owner.ExitBarrier.enabled!=closed)owner.ExitBarrier.enabled=closed;if(owner.ExitObstacle!=null&&owner.ExitObstacle.enabled!=closed)owner.ExitObstacle.enabled=closed;openness=Mathf.MoveTowards(openness,closed?1:0,Time.deltaTime*1.5f);seal.gameObject.SetActive(openness>.005f);seal.localScale=new Vector3(sealScale.x,sealScale.y*Mathf.Max(.001f,openness),sealScale.z);
  }
 }
}
