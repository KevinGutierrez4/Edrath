using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
namespace Edrath.Veldrath
{
    public static class RouteContinuityAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var owner=UnityEngine.Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var view=owner.Continuity;
            check(view?.Root!=null&&view.Error==null,"Route continuity is integrated with the existing scenery owner");if(view?.Root==null)yield break;
            check(view.Placements.Count>=40&&view.Placements.Count<=320,"Continuity uses a bounded number of existing shared details");
            check(view.Placements.Any(p=>p.Layer==0)&&view.Placements.Any(p=>p.Layer==2)&&view.Placements.Any(p=>p.Layer==3),"Grass, old roots and masonry connect the three stages");
            check(view.Root.GetComponentsInChildren<Collider>(true).Length==0&&view.Root.GetComponentsInChildren<Camera>(true).Length==0,"Continuity adds no collision or camera");
            check(view.Draw.RenderDistance==44&&view.Draw.Batches.All(b=>b.Mesh!=null&&b.Material!=null&&b.Matrices.Length<=1023),"Shared instancing retains distance and per-batch budgets");
            var actor=world.Host.Arena.Player;var position=actor.transform.position;var rotation=actor.transform.rotation;bool enabled=actor.enabled;
            var rig=world.Host.Arena.Binding.CameraRig;bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;
            var route=UnityEngine.Object.FindAnyObjectByType<FirstLamentRoute>();var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();Directory.CreateDirectory(folder);
            try
            {
                actor.enabled=false;
                foreach(float fraction in new[]{.24f,.52f,.82f})
                {
                    var target=view.Placements.OrderBy(p=>Mathf.Abs(p.Distance-route.Length*fraction)).First();var at=VeldrathWayfindingPlan.At(route.Path,Mathf.Max(0,target.Distance-8));
                    actor.Teleport(ground.At(new Vector2(at.Position.x,at.Position.z))+Vector3.up*.04f,Quaternion.LookRotation(at.Forward));
                    var toward=target.Position-actor.transform.position;rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,15);
                    string key="Stage-"+Mathf.RoundToInt(fraction*100);
                    view.SetActive(false);for(int i=0;i<4;i++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/"+key+"-before.png",1600,900);
                    view.SetActive(true);for(int i=0;i<4;i++)yield return null;view.Draw.Submit(rig.Output);check(view.Draw.SubmittedInstances>0,"Continuity submits visible instances at stage "+key);
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/"+key+"-after.png",1600,900);
                }
                File.WriteAllText(folder+"/Placements.txt",string.Join("\n",view.Placements.Select(p=>p.Layer+" "+p.Distance+" "+p.Position)));
                File.WriteAllText(folder+"/Scope.txt","Three explicit setup teleports; paired offscreen production-camera renders with only continuity enabled/disabled. Existing wind/time may differ between frames; pixel differences are not treated as sole proof. No human art approval or performance benchmark. Instances="+view.Placements.Count+"; rejected candidates="+view.Rejected);
            }
            finally{view.SetActive(true);actor.Teleport(position,rotation);actor.enabled=enabled;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
        }
    }
}
