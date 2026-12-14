using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Only the existing opt-in acceptance runner invokes this; not normal gameplay.
    public static class FirstLamentConceptTargetAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var host=world.Host;var actor=host.Arena.Player;var rig=host.Arena.Binding.CameraRig;var combat=host.Arena.PlayerCombat;var saved=combat.CaptureState(Time.time);
            try
            {
                foreach(WeaponKind weapon in Enum.GetValues(typeof(WeaponKind)))
                {
                    actor.Teleport(new Vector3(0,.04f,34),Quaternion.identity);combat.UnlockForTraining(weapon);check(combat.TryEquip(weapon),"Target reference equipment "+weapon);rig.UseFreeOrbit();rig.SetOrbitAngles(0,17);yield return null;yield return null;yield return null;
                    foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(rig.Output,folder+"/Target-"+weapon+"-"+size.x+"x"+size.y+".png",size.x,size.y);
                    if(!Application.isBatchMode){yield return VeldrathCapture.WaitForCaptureFrame();var window=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/Target-"+weapon+"-window.png",window.EncodeToPNG());Object.Destroy(window);}
                }
                actor.Teleport(new Vector3(0,.04f,45),Quaternion.identity);rig.SetOrbitAngles(180,17);yield return null;yield return null;VeldrathCapture.Render(rig.Output,folder+"/Target-threshold-reverse.png",1600,900);
                var root=Object.FindAnyObjectByType<FirstLamentArchitecture>().Presentation.transform.Find("ApprovedConceptPresentation");check(root!=null&&root.GetComponentsInChildren<Collider>().Length==0,"Presentation keeps physical proxies in the existing collision owner");
                var contacts=Object.FindAnyObjectByType<FirstLamentArchitecture>().Collision.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name.StartsWith("RootContact_")).ToArray();check(contacts.Length==90&&contacts.All(c=>c.enabled&&!c.isTrigger),"Ninety smooth trunk contact proxies load in the existing collision owner");
                File.WriteAllText(folder+"/TargetScope.txt","Actual campaign camera, first dungeon; reference position(0,.04,34), yaw0/pitch17; four weapons/four offscreen resolutions, native windows only if not batch. Equipment restored before saving. Reverse threshold recorded. Does not certify artistic equality to the concept or human acceptance.");
                yield return FirstLamentFinishAcceptance.Run(world,folder,check);
            }
            finally{combat.RestoreState(saved,Time.time);}
        }
    }
}
