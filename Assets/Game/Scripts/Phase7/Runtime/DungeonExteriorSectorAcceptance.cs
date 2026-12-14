using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Called only by the opt-in acceptance journey, never by normal campaign play.
    public static class DungeonExteriorSectorAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();check(sectors.Length==4,"Four authored dungeon exterior sectors ship in the cumulative scene");if(sectors.Length!=4)yield break;
            float end=Time.realtimeSinceStartup+20;while(sectors.Any(s=>!s.Bound)&&Time.realtimeSinceStartup<end)yield return null;
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var position=actor.transform.position;var rotation=actor.transform.rotation;bool free=rig.IsFreeOrbit;float yaw=rig.RenderedYaw,pitch=rig.RenderedPitch;
            try
            {
                rig.UseFreeOrbit();Directory.CreateDirectory(folder);
                foreach(var sector in sectors)
                {
                    string code="D"+(sector.DungeonIndex+1);check(sector.Bound,code+" uses the existing canonical entrance owner");check(sector.NewModelInstances>=10,code+" has new batched Tripo structure instances");
                    var trees=sector.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("BillboardTree_")).ToArray();check(trees.Length==sector.BillboardTrees&&trees.Length>=20&&trees.All(t=>t.GetComponentsInChildren<SpriteRenderer>().Length==1&&t.GetComponentsInChildren<MeshFilter>().Length==0),code+" trees remain 2D sprite billboards");
                    check(sector.transform.Find("Visuals").GetComponentsInChildren<Collider>().Length==0,code+" visual models do not own duplicate triangle collision");
                    check(sector.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterial!=null&&r.sharedMaterial.shader!=null&&!r.sharedMaterial.shader.name.Contains("InternalError")),code+" resolves all scenery materials in the actual player");
                    var p=sector.WalkPoints[Mathf.Max(0,sector.WalkPoints.Length-5)];var toward=Vector3.ProjectOnPlane(sector.transform.position-p,Vector3.up);actor.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(toward));float face=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                    rig.SnapToTarget();rig.SetOrbitAngles(face,12);for(int n=0;n<8;n++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/"+code+"-Sector.png",1600,900);
                }
            }
            finally{actor.Teleport(position,rotation);if(free)rig.SetOrbitAngles(yaw,pitch);else rig.UseAutomaticFollow();}
            if(Object.FindAnyObjectByType<VeldrathLandscapeFinish>()!=null)yield return LandscapeFinishAcceptance.Run(world,folder+"/Landscape",check);
        }
    }
}
