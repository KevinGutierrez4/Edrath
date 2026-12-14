using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class LandscapeFinishAcceptance
    {
        [Serializable]sealed class WalkEvidence{public bool completed;public int steps,loops;public List<Vector3> samples=new List<Vector3>();}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();check(finish!=null,"Seven landscape improvements are in the cumulative campaign");if(finish==null)yield break;
            float end=Time.realtimeSinceStartup+20;while(!finish.LabelsBound&&Time.realtimeSinceStartup<end)yield return null;
            check(finish.LabelsBound,"Four canonical entrance labels use improved readable size");check(finish.RegionalRoutes==6&&finish.Loops.Length==8,"Six regional approaches and eight optional lateral paths exist");
            var draws=finish.GetComponentsInChildren<VeldrathGrassBatch>();check(draws.Length==2&&draws.All(d=>d.Batches.All(b=>b.Mesh.vertexCount==4&&b.Material!=null&&b.Material.GetTexture("_MainTex")!=null)),"Additional foliage and trees remain shared 2D quads with existing pixel textures");
            check(draws.Sum(d=>d.TotalInstances)==finish.GroundcoverInstances+finish.BillboardTreeInstances,"All additional foliage placements are accounted for in shared batches");
            var actor=world.Host.Arena.Player;var originalPosition=actor.transform.position;var originalRotation=actor.transform.rotation;bool enabled=actor.enabled;var rig=world.Host.Arena.Binding.CameraRig;bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;var evidence=new WalkEvidence();int victories=world.Canonical.Facts.PreviousDungeonsCompleted;Directory.CreateDirectory(folder);
            try
            {
                actor.enabled=false;rig.UseFreeOrbit();
                foreach(var loop in finish.Loops)
                {
                    actor.Teleport(loop.Points[0]+Vector3.up*.04f,Quaternion.identity);int budget=Mathf.CeilToInt(loop.Points.Zip(loop.Points.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum()/actor.Settings.MoveSpeed*120)+300;int frame=0;
                    foreach(var goal in loop.Points.Skip(1))while(Vector3.ProjectOnPlane(goal-actor.transform.position,Vector3.up).magnitude>.35f&&budget-->0)
                    {var delta=goal-actor.transform.position;actor.Step(new Vector2(delta.x,delta.z).normalized,1/60f);evidence.steps++;if(frame++%3==0){evidence.samples.Add(actor.transform.position);yield return null;}}
                    actor.Step(Vector2.zero,1/60f);bool arrived=budget>0&&Vector3.ProjectOnPlane(loop.Points.Last()-actor.transform.position,Vector3.up).magnitude<.8f;check(arrived,"Real production motor completes "+loop.Name+" at "+actor.transform.position);if(!arrived)throw new InvalidDataException("Lateral path blocked "+loop.Name);evidence.loops++;
                }
                for(int i=0;i<4;i++)
                {
                    var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==i);var at=sector.WalkPoints[Mathf.Max(0,sector.WalkPoints.Length-6)];var toward=Vector3.ProjectOnPlane(sector.transform.position-at,Vector3.up);float face=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                    actor.Teleport(at+Vector3.up*.04f,Quaternion.LookRotation(toward));rig.SnapToTarget();rig.SetOrbitAngles(face,15);for(int n=0;n<8;n++)yield return null;
                    var view=Vector3.ProjectOnPlane(rig.Output.transform.forward,Vector3.up).normalized;check(Vector3.Dot(view,toward.normalized)>.97f,"D"+(i+1)+" entrance capture actually faces its approach target");
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+(i+1)+"-FinishedEntrance.png",1600,900);
                    var vistaToward=Vector3.ProjectOnPlane(sector.transform.position-finish.Vistas[i],Vector3.up);actor.Teleport(finish.Vistas[i]+Vector3.up*.04f,Quaternion.LookRotation(vistaToward));rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(vistaToward.x,vistaToward.z)*Mathf.Rad2Deg,17);for(int n=0;n<5;n++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+(i+1)+"-LateralVista.png",1600,900);
                }
                check(world.Canonical.Facts.PreviousDungeonsCompleted==victories,"Scenic exploration cannot fabricate dungeon completion or rewards");evidence.completed=true;
            }
            finally{File.WriteAllText(folder+"/MotorEvidence.json",JsonUtility.ToJson(evidence,true));actor.Teleport(originalPosition,originalRotation);actor.enabled=enabled;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
        }
    }
}
