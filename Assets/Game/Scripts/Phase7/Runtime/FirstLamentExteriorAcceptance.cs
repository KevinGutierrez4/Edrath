using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    public static class FirstLamentExteriorAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().SingleOrDefault(p=>p.Exterior);
            check(entry!=null,"First Lament exterior facade is installed in the cumulative world");if(entry==null)yield break;
            float end=Time.realtimeSinceStartup+20;while(!entry.Bound&&Time.realtimeSinceStartup<end)yield return null;
            check(entry.Bound,"Exterior presentation binds to the existing D1 entrance");
            var portal=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="RegionalDungeonEntrance_1");
            check(portal.GetComponentsInChildren<Renderer>().Count(r=>r.name=="RootArchPillar"&&!r.enabled)==2,"Only the original D1 frame is hidden");
            check(portal.GetComponentsInChildren<CapsuleCollider>().Count(c=>c.enabled)==2,"Existing D1 physics stays active");
            check(Quaternion.Angle(portal.rotation,entry.transform.rotation)<.01f,"Retained D1 physical posts align with the road-facing facade");
            check(Vector3.Distance(entry.transform.position,world.Canonical.RegionalEntrancePosition(0))<.01f,"Facade matches the canonical interaction point");
            check(entry.Triangles<=26000&&entry.GetComponentsInChildren<Collider>().Length==19,"Exterior geometry and collision counts remain bounded");
            check(entry.Architecture.GetComponentsInChildren<Collider>().Length==0,"Presentation and physics have separate owners");
            for(int i=2;i<=4;i++)
            {
                var other=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="RegionalDungeonEntrance_"+i);
                check(other.GetComponentsInChildren<Renderer>().Count(r=>r.name=="RootArchPillar"&&!r.enabled)==2,"D"+i+" retires marker tubes while retaining its authored entrance");
                check(other.GetComponentsInChildren<CapsuleCollider>().Count(c=>c.enabled)==2,"D"+i+" retains canonical portal physics");
            }
            var flames=entry.GetComponentsInChildren<ParticleSystem>();check(flames.Length==2&&flames.All(p=>p.main.maxParticles<=12&&!p.main.useUnscaledTime),"Exterior fire uses two capped scaled-time emitters");
            var earth=entry.Architecture.transform.Find("EarthTrackToThreshold").GetComponent<Renderer>().sharedMaterial;
            check(earth.IsKeywordEnabled("_ALPHATEST_ON")&&earth.GetTexture("_BaseMap")!=null,"Own irregular soil edge cutout survives material and shader validation");
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var position=actor.transform.position;var rotation=actor.transform.rotation;
            bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;
            try
            {
                var ground=Object.FindAnyObjectByType<VeldrathGround>();var p=entry.transform.TransformPoint(new Vector3(0,0,10));p=ground.At(new Vector2(p.x,p.z));
                var toward=Vector3.ProjectOnPlane(entry.transform.position-p,Vector3.up);actor.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(toward));rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,12);for(int i=0;i<4;i++)yield return null;
                Directory.CreateDirectory(folder);
                foreach(var size in new[]{new Vector2Int(1600,900),new Vector2Int(1280,960),new Vector2Int(2560,1080)})
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/ExteriorEntrance-"+size.x+"x"+size.y+".png",size.x,size.y);
                var goal=entry.transform.TransformPoint(new Vector3(0,0,2));goal=ground.At(new Vector2(goal.x,goal.z));var route=new NavMeshPath();
                bool path=NavMesh.CalculatePath(p,goal,NavMesh.AllAreas,route);
                check(path&&route.status==NavMeshPathStatus.PathComplete,"Navigation reaches the real entrance approach after carving");
            }
            finally{actor.Teleport(position,rotation);if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
            yield return DungeonExteriorSectorAcceptance.Run(world,folder+"/FourSectors",check);
            yield return NaturalFinishAcceptance.Run(world,folder+"/NaturalFinish",check);
            yield return EnvironmentPolishAcceptance.Run(world,folder+"/EnvironmentPolish",check);
            yield return FirstLamentRouteAcceptance.Run(world,folder+"/FirstLamentRoute",check);
            yield return PurposefulEncounterAcceptance.Run(world,folder+"/PurposefulEncounters",check);
            yield return NaturalWayfindingAcceptance.Run(world,folder+"/NaturalWayfinding",check);
            yield return RouteSignAcceptance.Run(world,folder+"/InteractiveSigns",check);
            yield return RouteContinuityAcceptance.Run(world,folder+"/RouteContinuity",check);
        }
    }
}
