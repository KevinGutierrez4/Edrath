using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    public static class FirstLamentEntranceAcceptance
    {
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var entry=Object.FindAnyObjectByType<FirstLamentEntrancePresentation>();if(entry==null)yield break;
            check(entry.Bound,"New entrance binds to the existing first-dungeon return owner");
            var portal=world.gameObject.scene.GetRootGameObjects().Single(g=>g.name=="ReturnToVeldrath");
            check(portal.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").Count(r=>!r.enabled)==2,"Prior thin arch retained but hidden visually");
            check(portal.GetComponentsInChildren<CapsuleCollider>().Count(c=>c.enabled&&Mathf.Abs(c.radius-.33f)<.001f)==2,"Original two portal capsules remain active");
            check(entry.GetComponentsInChildren<Collider>().Length==0&&entry.Triangles>1000&&entry.Triangles<=12000,"Scene-owned entrance has bounded geometry and no duplicate physics");
            var lamps=entry.GetComponentsInChildren<Light>();check(lamps.Length==3&&lamps.Count(l=>l.name.StartsWith("ExitAmber"))==2&&lamps.All(l=>l.shadows==LightShadows.None&&l.range<=5),"Two amber lamps and one cool passage lamp stay bounded without shadow maps");
            var flames=entry.GetComponentsInChildren<ParticleSystem>();check(flames.Length==2&&flames.All(f=>f.main.maxParticles<=12&&!f.main.useUnscaledTime),"Two brazier flames are capped and follow scaled pause time");
            var vista=entry.GetComponentsInChildren<Renderer>().Single(r=>r.name=="QuietTransitionBackdrop");check(vista.sharedMaterial.GetTexture("_EmissionMap")!=null&&vista.sharedMaterial.IsKeywordEnabled("_EMISSION"),"Textured distant forest vista remains readable after material validation");
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;var position=actor.transform.position;var rotation=actor.transform.rotation;
            try
            {
                actor.Teleport(new Vector3(0,.04f,8),Quaternion.Euler(0,180,0));rig.SetOrbitAngles(180,10);for(int i=0;i<4;i++)yield return null;
                foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
                    VeldrathCapture.RenderInteger(rig.Output,folder+"/Entrance-approved-"+size.x+"x"+size.y+".png",size.x,size.y);
                actor.Teleport(new Vector3(0,.04f,6),Quaternion.identity);rig.SetOrbitAngles(0,17);for(int i=0;i<4;i++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,folder+"/Entrance-away-clear-1920x1080.png",1920,1080);
                check(entry.Architecture.activeInHierarchy,"Entrance remains active after reverse-view capture");
            }
            finally{actor.Teleport(position,rotation);rig.SetOrbitAngles(0,17);}
        }
    }
}
