using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Phase6;
using UnityEngine;
namespace Edrath.Veldrath
{
    public static class RouteSignAcceptance
    {
        [Serializable]sealed class Observation{public string text,scope="Static post view only; UI reading is verified separately through the interaction owner.";public bool interactionRegistered,floatingTextHidden;public Vector3 sign,actor;}
        public static IEnumerator Observe(VeldrathWorldDirector world,TextMesh label,string path,Action<bool,string> check)
        {
            var source=label.transform.parent.GetComponent<InventoryWorldSource>();
            bool registered=source!=null&&source.Kind==ResourceSourceKind.Sign&&world.Host.Sources.Contains(source)&&source.ReadText==label.text.Replace("\n"," · ");
            check(registered&&!label.gameObject.activeSelf,"Route post exposes reading through interaction instead of floating text");
            var rig=world.Host.Arena.Binding.CameraRig;var toward=label.transform.position-world.Host.Arena.Player.transform.position;rig.UseFreeOrbit();rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,12);
            for(int i=0;i<4;i++)yield return null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));VeldrathCapture.RenderInteger(rig.Output,path+".png",1600,900);
            File.WriteAllText(path+".json",JsonUtility.ToJson(new Observation{text=source?.ReadText,interactionRegistered=registered,floatingTextHidden=!label.gameObject.activeSelf,sign=label.transform.parent.position,actor=world.Host.Arena.Player.transform.position},true));
        }
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var owner=UnityEngine.Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var signs=owner.Signs;
            check(signs!=null&&signs.Bindings.Count>=13,"Existing and added route posts are registered once");
            var actor=world.Host.Arena.Player;var old=actor.transform.position;var rotation=actor.transform.rotation;bool enabled=actor.enabled;
            int xp=world.Host.Actor.Session.Experience,coins=world.Host.Actor.Session.Count("material.coins"),clears=world.Canonical.Facts.PreviousDungeonsCompleted;
            var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();Directory.CreateDirectory(folder);
            try
            {
                actor.enabled=false;
                var samples=owner.Wayfinding.Markers.GroupBy(m=>m.Dungeon).OrderBy(g=>g.Key).Select(g=>g.OrderBy(m=>m.Distance).ElementAt(g.Count()/2).Label.transform.parent.GetComponent<InventoryWorldSource>());
                foreach(var source in samples)
                {
                    var p=source.transform.position+Vector3.back*1.1f;p=ground.At(new Vector2(p.x,p.z));actor.Teleport(p+Vector3.up*.04f,Quaternion.identity);yield return null;
                    check(world.Host.Nearest()==source,"One existing selector chooses the nearby post");
                    check(world.Interact()&&world.Host.LastResult==source.ReadText,"Campaign interaction displays the canonical route information");
                    check(!world.Host.Panel.IsOpen&&!actor.InputSuspended,"Reading leaves gameplay input available without a modal");
                    Time.timeScale=0;check(!world.Host.Interact(),"Paused sign cannot be read");Time.timeScale=1;
                }
                check(xp==world.Host.Actor.Session.Experience&&coins==world.Host.Actor.Session.Count("material.coins")&&clears==world.Canonical.Facts.PreviousDungeonsCompleted,"Reading changes no currency, XP or dungeon completion");
                File.WriteAllText(folder+"/Scope.txt","Three explicit setup teleports; real campaign interaction callback, not injected keyboard input. UI response asserted as text; offscreen world camera captures do not contain overlay UI. Dedicated PlayMode exercises keyboard and gamepad.");
            }
            finally{Time.timeScale=1;actor.Teleport(old,rotation);actor.enabled=enabled;}
        }
    }
}
