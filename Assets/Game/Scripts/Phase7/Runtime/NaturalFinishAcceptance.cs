using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class NaturalFinishAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var finish=Object.FindAnyObjectByType<NaturalEnvironmentFinish>();if(finish==null)yield break;Directory.CreateDirectory(folder);
            check(finish.Water.Length==4&&finish.Water.All(r=>r!=null&&r.sharedMaterial.shader.name=="Edrath/NaturalRiverFlow"),"Four river arms use the actual natural-current shader");
            check(finish.GroundSurfaces.Length==4&&finish.GroundSurfaces.All(r=>r.sharedMaterial.GetTexture("_BaseMap")!=null),"Four weathered sector floors ship in the campaign");
            check(finish.GetComponentsInChildren<VeldrathGrassBatch>().Sum(d=>d.TotalInstances)==finish.RubbleInstances+finish.BankPlantInstances,"All natural-finish scenery is accounted for in shared batches");
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var camera=rig.Output;var at=actor.transform.position;var rot=actor.transform.rotation;bool enabled=actor.enabled,free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch,scale=Time.timeScale;int mask=camera.cullingMask;var clear=camera.clearFlags;var background=camera.backgroundColor;
            try
            {
                actor.enabled=false;var direction=Vector3.ProjectOnPlane(finish.RiverViewTarget-finish.RiverViewPosition,Vector3.up).normalized;actor.Teleport(finish.RiverViewPosition+Vector3.up*.04f,Quaternion.LookRotation(direction));rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,20);for(int i=0;i<6;i++)yield return null;
                VeldrathCapture.RenderInteger(camera,folder+"/RiverShore.png",1600,900);
                var stablePosition=camera.transform.position;var stableRotation=camera.transform.rotation;
                camera.cullingMask=1<<4;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;Time.timeScale=0;yield return null;
                camera.transform.SetPositionAndRotation(stablePosition,stableRotation);VeldrathCapture.Render(camera,folder+"/WaterPausedA.png",640,360);yield return null;yield return null;camera.transform.SetPositionAndRotation(stablePosition,stableRotation);VeldrathCapture.Render(camera,folder+"/WaterPausedB.png",640,360);
                var a=File.ReadAllBytes(folder+"/WaterPausedA.png");var b=File.ReadAllBytes(folder+"/WaterPausedB.png");check(a.SequenceEqual(b),"Rendered river current freezes exactly during pause");
                Time.timeScale=1;float end=Time.time+.4f;while(Time.time<end)yield return null;camera.transform.SetPositionAndRotation(stablePosition,stableRotation);VeldrathCapture.Render(camera,folder+"/WaterResumed.png",640,360);var resumed=File.ReadAllBytes(folder+"/WaterResumed.png");check(!a.SequenceEqual(resumed),"Rendered river current advances again after resume");
            }
            finally{Time.timeScale=scale;camera.cullingMask=mask;camera.clearFlags=clear;camera.backgroundColor=background;actor.Teleport(at,rot);actor.enabled=enabled;if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
        }
    }
}
