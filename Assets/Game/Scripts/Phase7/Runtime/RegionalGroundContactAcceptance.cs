using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.SceneFlow;
using Edrath.Weapons;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Explicit diagnostic journey. The normal campaign never installs this fixture.
    public sealed class RegionalGroundContactAcceptance
    {
        [Serializable]sealed class Row{public string species,state;public int site;public Vector3 actor,ground,foot;public float gap;public string sprite;}
        [Serializable]sealed class Trace{public string scope;public List<Row> samples=new List<Row>();public float maximumAbsoluteGap;}
        readonly string folder;readonly Action<bool,string> assert;readonly bool enforce,reuseReadyWorld;readonly Trace trace=new Trace{scope="Actual campaign/nav/physics and rendered sprite geometry. Setup teleports/spawns and lethal diagnostic damage explicit. Not manual combat or human art acceptance."};
        VeldrathWorldDirector world;readonly Dictionary<Texture2D,Color32[]> pixels=new Dictionary<Texture2D,Color32[]>();
        public RegionalGroundContactAcceptance(string path,Action<bool,string> assertion,bool requireContact,bool reuse=false){folder=path;assert=assertion;enforce=requireContact;reuseReadyWorld=reuse;Directory.CreateDirectory(path);}
        IEnumerator Wait(Func<bool> ready,string name,float seconds=60){float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(name);yield return null;}}
        Vector3 Foot(EnemyPresentation presentation)
        {
            var body=presentation.BodyRenderer;var motion=presentation.Motion;
            if(motion!=null&&motion.SkinRenderer!=null)
            {
                var mesh=motion.SkinRenderer.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var uv=mesh.uv;var texture=body.sprite.texture;if(!pixels.TryGetValue(texture,out var colors))pixels[texture]=colors=texture.GetPixels32();Vector3 best=Vector3.up*float.MaxValue;
                for(int i=0;i<v.Length;i++){int x=Mathf.Clamp(Mathf.RoundToInt(uv[i].x*texture.width),0,texture.width-1),y=Mathf.Clamp(Mathf.RoundToInt(uv[i].y*texture.height),0,texture.height-1);if(colors[y*texture.width+x].a<128)continue;var p=motion.SkinRenderer.transform.TransformPoint(v[i]);if(p.y<best.y)best=p;}return best;
            }
            var sprite=body.sprite;var tex=sprite.texture;if(!pixels.TryGetValue(tex,out var p0))pixels[tex]=p0=tex.GetPixels32();var r=sprite.rect;int minimum=(int)r.height;
            for(int y=0;y<(int)r.height;y++){bool found=false;for(int x=0;x<(int)r.width;x++)if(p0[((int)r.y+y)*tex.width+(int)r.x+x].a>=128){found=true;break;}if(found){minimum=y;break;}}
            return body.transform.TransformPoint(new Vector3(0,(minimum-sprite.pivot.y)/sprite.pixelsPerUnit,0));
        }
        void Sample(EnemyActor actor,int site,string state)
        {
            var hits=Physics.RaycastAll(actor.transform.position+Vector3.up*2,Vector3.down,6,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.5f&&WeaponCollisionQueries.Receiver(h.collider)==null).OrderBy(h=>h.distance).ToArray();if(hits.Length==0)throw new InvalidOperationException("No physical ground under "+actor.Definition.Id);
            var foot=Foot(actor.GetComponent<EnemyPresentation>());float gap=foot.y-hits[0].point.y;trace.maximumAbsoluteGap=Mathf.Max(trace.maximumAbsoluteGap,Mathf.Abs(gap));trace.samples.Add(new Row{species=actor.Definition.Id,state=state,site=site,actor=actor.transform.position,ground=hits[0].point,foot=foot,gap=gap,sprite=actor.GetComponent<EnemyPresentation>().BodyRenderer.sprite.name});
        }
        IEnumerator Shot(EnemyActor actor,int site,string state)
        {
            var camera=world.Host.Arena.Binding.CameraRig.Output;world.Host.Arena.Player.Teleport(actor.transform.position+new Vector3(0,0,-5),Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(camera,folder+"/"+site+"-"+actor.Definition.Id.Replace(':','-')+"-"+state+".png",1280,720);
        }
        public IEnumerator Run()
        {
            Time.timeScale=1;Application.runInBackground=true;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            world=Object.FindAnyObjectByType<VeldrathWorldDirector>();if(!reuseReadyWorld||world==null||!world.Ready){yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");assert(Bootstrap.Instance.BeginCampaign(),"Normal cumulative Boot entry for contact audit");}
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"World");world.Canonical.AutomaticEncounters=false;var arena=world.Host.Arena;var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");var ground=Object.FindAnyObjectByType<VeldrathGround>();
            var orbit=arena.Binding.OrbitControl;bool previousEnabled=orbit.enabled;
            Debug.Log("[GROUND-CONTACT-HARNESS] before fixture focus: focused="+Application.isFocused+" timeScale="+Time.timeScale+" paused="+orbit.IsPaused);
            // Explicit controlled fixture focus, like the other campaign acceptance journeys.
            // Never replace the production focus/pause policy or count this as a physical focus test.
            orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            Debug.Log("[GROUND-CONTACT-HARNESS] after fixture focus: timeScale="+Time.timeScale+" paused="+orbit.IsPaused);
            assert(Time.timeScale>0,"Controlled contact fixture has a running scaled clock; not a native focus test");
            try
            {
            var sites=new[]{ground.At(new Vector2(0,18)),world.Canonical.ExteriorContent.Zones[3].Centre,world.Canonical.ExteriorContent.Zones[6].Centre};
            for(int site=0;site<sites.Length;site++)foreach(var profile in catalogue.Profiles)
            {
                arena.RestoreEncounterCheckpoint(0);yield return null;var actor=arena.Spawn(profile,sites[site],Quaternion.Euler(0,180,0));actor.Brain.enabled=false;actor.Mover.Stop();yield return null;yield return null;Sample(actor,site,"idle");yield return Shot(actor,site,"alive");
                var target=actor.transform.position+Vector3.right*2;bool moving=actor.Mover.MoveTo(target,profile.PatrolSpeed,.1f);assert(moving,"Real NavMesh movement accepted: "+profile.Id+" site"+site);float until=Time.time+.4f;while(Time.time<until){Sample(actor,site,"moving");yield return null;}actor.Mover.Stop();
                actor.Vitals.ReceiveAt(new DamageHit(100000,sourceTeam:3),Time.time);assert(!actor.Vitals.Alive,"Diagnostic death uses receiver: "+profile.Id);yield return null;Sample(actor,site,"death");until=Time.time+.9f;while(Time.time<until)yield return null;Sample(actor,site,"corpse");yield return Shot(actor,site,"corpse");
            }
            arena.RestoreEncounterCheckpoint(0);File.WriteAllText(folder+"/ContactTrace.json",JsonUtility.ToJson(trace,true));assert(trace.samples.Count>=72,"Contact audit covers six families and three real surfaces, alive/moving/death/corpse");if(enforce)assert(trace.samples.All(r=>Mathf.Abs(r.gap)<.055f),"Opaque feet/corpses remain within5.5cm of physical ground; max="+trace.maximumAbsoluteGap);assert(world.Canonical.Completed==0&&!world.Canonical.Facts.BossDefeated,"Presentation audit does not complete story");
            }
            finally{if(orbit!=null)orbit.enabled=previousEnabled;}
        }
    }
}
