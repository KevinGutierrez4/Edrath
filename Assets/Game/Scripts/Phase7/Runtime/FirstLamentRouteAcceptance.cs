using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Opt-in diagnostic only. One setup teleport, then the unchanged production motor.
    public static class FirstLamentRouteAcceptance
    {
        [Serializable]sealed class Evidence
        {public bool completed;public float length,speed,simulatedSeconds;public int steps;public string scope="One setup teleport to settlement gate. Fixed 1/60 motor steps, three steps per rendered frame. Not a human pace or combat balance assessment.";public List<Vector3> samples=new List<Vector3>();}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var route=Object.FindAnyObjectByType<FirstLamentRoute>();check(route!=null,"Settlement-to-First-Lament route is integrated");if(route==null)yield break;
            var actor=world.Host.Arena.Player;var position=actor.transform.position;var rotation=actor.transform.rotation;bool enabled=actor.enabled;
            var rig=world.Host.Arena.Binding.CameraRig;bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;
            bool automatic=world.AutomaticEncounters,regional=world.Canonical.AutomaticEncounters;int xp=world.Host.Actor.Session.Experience,cleared=world.Canonical.Facts.PreviousDungeonsCompleted;
            var evidence=new Evidence{length=route.Length,speed=actor.Settings.MoveSpeed};Directory.CreateDirectory(folder);
            try
            {
                check(Vector3.Dot(actor.ResolveMovementIntent(Vector2.right),Vector3.right)>.99f,"Route fixture uses the existing world-relative harness input binding");
                world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;actor.enabled=false;rig.UseFreeOrbit();
                actor.Teleport(route.Path[0]+Vector3.up*.04f,Quaternion.identity);int budget=Mathf.CeilToInt(route.Length/actor.Settings.MoveSpeed*120)+600;int frame=0,shot=0;float walked=0;var seen=new HashSet<TextMesh>();
                foreach(var goal in route.Path.Skip(1))
                {
                    while(Vector3.ProjectOnPlane(goal-actor.transform.position,Vector3.up).magnitude>.35f&&budget-->0)
                    {
                        var before=actor.transform.position;var delta=goal-before;actor.Step(new Vector2(delta.x,delta.z).normalized,1/60f);evidence.steps++;walked+=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude;
                        if(frame++%3==0){evidence.samples.Add(actor.transform.position);yield return null;}
                    }
                    if(budget<=0)throw new InvalidDataException("First Lament road motor blocked at "+actor.transform.position+" toward "+goal);
                    foreach(var sign in route.Signs.Where(s=>!seen.Contains(s)&&Vector3.ProjectOnPlane(s.transform.position-actor.transform.position,Vector3.up).magnitude<9))
                    {
                        yield return RouteSignAcceptance.Observe(world,sign,folder+"/Guide-"+seen.Count,check);seen.Add(sign);
                    }
                    if(shot<5&&walked>=route.Length*shot/4)
                    {
                        var next=route.Path[Mathf.Min(Array.IndexOf(route.Path,goal)+8,route.Path.Length-1)];var forward=Vector3.ProjectOnPlane(next-actor.transform.position,Vector3.up);rig.SnapToTarget();if(forward.sqrMagnitude>.01f)rig.SetOrbitAngles(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg,15);
                        for(int n=0;n<4;n++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/Route-"+shot+".png",1600,900);shot++;
                    }
                }
                actor.Step(Vector2.zero,1/60f);evidence.simulatedSeconds=evidence.steps/60f;rig.SnapToTarget();yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/Route-arrival.png",1600,900);
                check(Vector3.ProjectOnPlane(actor.transform.position-route.Path.Last(),Vector3.up).magnitude<.8f,"Production motor walks the entire settlement road and curved dungeon approach");
                check(route.Signs.Length==3&&route.Signs.All(s=>s!=null&&s.text.Contains("Primer Lamento")),"Three route guides identify the actual destination");
                check(world.Host.Actor.Session.Experience==xp&&world.Canonical.Facts.PreviousDungeonsCompleted==cleared,"Walking the route fabricates no experience or dungeon completions");evidence.completed=true;
            }
            finally
            {
                File.WriteAllText(folder+"/MotorEvidence.json",JsonUtility.ToJson(evidence,true));actor.Teleport(position,rotation);actor.enabled=enabled;world.AutomaticEncounters=automatic;world.Canonical.AutomaticEncounters=regional;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();
            }
        }
    }
}
