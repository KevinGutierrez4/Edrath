using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class PurposefulEncounterAcceptance
    {
        [Serializable]sealed class Evidence
        {public bool completed;public int setupTeleports,steps,walkedFlanks;public float simulatedSeconds;public string scope="Explicit setup teleports between eight encounter sites; each flank walked using the unchanged production motor at 1/90 s, three steps per rendered frame. Encounters disabled only during spatial observation. No human combat wins or balance acceptance.";public List<Vector3> samples=new List<Vector3>();}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var staging=Object.FindAnyObjectByType<PurposefulEncounters>();check(staging!=null,"Eight purposeful encounter layouts are in the cumulative campaign");if(staging==null)yield break;
            var actor=world.Host.Arena.Player;var oldPosition=actor.transform.position;var oldRotation=actor.transform.rotation;bool oldEnabled=actor.enabled;
            bool automatic=world.AutomaticEncounters,regional=world.Canonical.AutomaticEncounters;int xp=world.Host.Actor.Session.Experience,mask=world.Canonical.Facts.Regional?.exteriorEncounterMask??0;
            var rig=world.Host.Arena.Binding.CameraRig;bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;var evidence=new Evidence();Directory.CreateDirectory(folder);
            try
            {
                check(staging.Sites.Length==8,"All eight regional encounters retain their existing owner");
                check(Vector3.Dot(actor.ResolveMovementIntent(Vector2.right),Vector3.right)>.99f,"Spatial fixture uses the existing world-relative input binding");
                actor.enabled=false;world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;rig.UseFreeOrbit();
                foreach(var site in staging.Sites)
                {
                    if(site.Cover!=null)
                    {
                        var ground=Object.FindAnyObjectByType<VeldrathGround>();var c=site.Cover.transform.position;
                        var from=ground.At(new Vector2(c.x+site.Forward.x*3,c.z+site.Forward.z*3))+Vector3.up*1.1f;var to=ground.At(new Vector2(c.x-site.Forward.x*3,c.z-site.Forward.z*3))+Vector3.up*1.1f;
                        var delta=to-from;check(Physics.RaycastAll(from,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider==site.Cover),"Encounter "+site.ZoneIndex+" has solid cover at actual character eye height");
                        check(site.Cover.GetComponent<NavMeshObstacle>().carving,"Encounter "+site.ZoneIndex+" cover participates in navigation");
                    }
                    foreach(var goal in new[]{site.LeftFlank,site.RightFlank})
                    {
                        actor.Teleport(site.Approach+Vector3.up*.04f,Quaternion.LookRotation(site.Forward));evidence.setupTeleports++;yield return null;
                        var path=new NavMeshPath();bool complete=NavMesh.CalculatePath(site.Approach,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;check(complete,"Encounter "+site.ZoneIndex+" flank has a complete carved navigation path");if(!complete)throw new InvalidDataException("Incomplete flank path "+site.ZoneIndex);
                        float length=path.corners.Zip(path.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum();int budget=Mathf.CeilToInt(length/actor.Settings.MoveSpeed*180)+300;
                        foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-actor.transform.position,Vector3.up).magnitude>.17f&&budget-->0)
                        {
                            var d=corner-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1/90f);evidence.steps++;if(evidence.steps%3==0){evidence.samples.Add(actor.transform.position);yield return null;}
                        }
                        actor.Step(Vector2.zero,1/90f);bool arrived=budget>0&&Vector3.ProjectOnPlane(goal-actor.transform.position,Vector3.up).magnitude<.65f;check(arrived,"Production motor reaches encounter "+site.ZoneIndex+" flank");if(!arrived)throw new InvalidDataException("Motor blocked at "+actor.transform.position+" goal "+goal);evidence.walkedFlanks++;
                    }
                    var toward=Vector3.ProjectOnPlane((site.Cover!=null?site.Cover.transform.position:world.Canonical.ExteriorContent.Zones[site.ZoneIndex].Centre)-actor.transform.position,Vector3.up);rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,15);for(int n=0;n<4;n++)yield return null;
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/EncounterLayout-"+(site.ZoneIndex+1)+".png",1600,900);
                }
                check(world.Host.Actor.Session.Experience==xp&&(world.Canonical.Facts.Regional?.exteriorEncounterMask??0)==mask,"Spatial exploration cannot grant encounter XP or clear flags");evidence.completed=true;
            }
            finally
            {
                evidence.simulatedSeconds=evidence.steps/90f;File.WriteAllText(folder+"/MotorEvidence.json",JsonUtility.ToJson(evidence,true));actor.Teleport(oldPosition,oldRotation);actor.enabled=oldEnabled;world.AutomaticEncounters=automatic;world.Canonical.AutomaticEncounters=regional;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();
            }
        }
    }
}
