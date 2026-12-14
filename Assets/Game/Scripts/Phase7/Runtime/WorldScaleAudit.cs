using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Explicit opt-in measurement/capture journey, not a normal gameplay component.
    public sealed class WorldScaleAudit
    {
        [Serializable]public sealed class Metric{public string kind,name;public float height,width,groundGap,canvasHeight,physicalFootGap;public Vector3 position;}
        [Serializable]public sealed class Report{public string utc,scope;public Metric hero;public List<Metric> npcs=new List<Metric>(),houses=new List<Metric>();}
        public static Bounds OpaqueBounds(SpriteRenderer body)
        {
            var sprite=body.sprite;var rect=sprite.rect;var pixels=sprite.texture.GetPixels32();int loX=(int)rect.width,loY=(int)rect.height,hiX=-1,hiY=-1;
            for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)if(pixels[((int)rect.y+y)*sprite.texture.width+(int)rect.x+x].a>=128){loX=Mathf.Min(loX,x);hiX=Mathf.Max(hiX,x);loY=Mathf.Min(loY,y);hiY=Mathf.Max(hiY,y);}
            if(hiY<loY)throw new InvalidDataException("Empty body sprite");
            var low=body.transform.TransformPoint(new Vector3((loX-sprite.pivot.x)/sprite.pixelsPerUnit,(loY-sprite.pivot.y)/sprite.pixelsPerUnit,0));
            var high=body.transform.TransformPoint(new Vector3((hiX+1-sprite.pivot.x)/sprite.pixelsPerUnit,(hiY+1-sprite.pivot.y)/sprite.pixelsPerUnit,0));
            var bounds=new Bounds(low,Vector3.zero);bounds.Encapsulate(high);
            bounds.Encapsulate(body.transform.TransformPoint(new Vector3((loX-sprite.pivot.x)/sprite.pixelsPerUnit,(hiY+1-sprite.pivot.y)/sprite.pixelsPerUnit,0)));
            bounds.Encapsulate(body.transform.TransformPoint(new Vector3((hiX+1-sprite.pivot.x)/sprite.pixelsPerUnit,(loY-sprite.pivot.y)/sprite.pixelsPerUnit,0)));return bounds;
        }
        static IEnumerator Wait(Func<bool> ready){float end=Time.realtimeSinceStartup+90;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException("Scale audit world readiness");yield return null;}}
        public static IEnumerator Run(string folder,bool validate=false,bool newCampaign=true)
        {
            Directory.CreateDirectory(folder);yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null);
            if(newCampaign){if(!Bootstrap.Instance.BeginCampaign())throw new InvalidOperationException("Normal campaign entry required");}else{var menu=Object.FindAnyObjectByType<MainMenuView>();if(!menu.ContinueButton.interactable)throw new InvalidOperationException("Scale verification requires existing isolated campaign");menu.ContinueButton.onClick.Invoke();}VeldrathWorldDirector world=null;
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;});world.Canonical.AutomaticEncounters=false;
            var arena=world.Host.Arena;var orbit=arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            var life=Object.FindAnyObjectByType<UrbanLifeDirector>();yield return Wait(()=>life!=null&&life.Ready);var ground=Object.FindAnyObjectByType<VeldrathGround>();
            yield return null;
            Metric Measure(SpriteRenderer body,string kind,string name){var b=OpaqueBounds(body);var p=body.GetComponentInParent<HumanoidVisualGrounding>();float support=float.NaN;if(p!=null)foreach(var hit in Physics.RaycastAll(p.transform.position+Vector3.up*.25f,Vector3.down,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(hit.normal.y>.6f&&!hit.collider.transform.IsChildOf(p.transform))support=float.IsNaN(support)?hit.point.y:Mathf.Max(support,hit.point.y);return new Metric{kind=kind,name=name,height=b.size.y,width=b.size.x,canvasHeight=body.bounds.size.y,groundGap=b.min.y-ground.At(new Vector2(b.center.x,b.center.z)).y,physicalFootGap=float.IsNaN(support)?0:b.min.y-support,position=body.transform.position};}
            var hero=arena.Player.GetComponent<PixelMotionAvatar>().Portrait;var report=new Report{utc=DateTime.UtcNow.ToString("O"),scope="Opaque pixel bounds and real world transforms, no canvas-based height estimate. Normal cumulative Boot/campaign, isolated persistence."};
            report.hero=Measure(hero,"Hero","Approved protagonist");
            var keepers=Object.FindObjectsByType<RegionalServiceKeeperView>();foreach(var k in keepers)report.npcs.Add(Measure(k.Body,"ServiceKeeper",k.name));
            foreach(var r in life.Residents)report.npcs.Add(Measure(r.Body,"Resident",r.name));
            foreach(var e in Object.FindObjectsByType<CanonicalExplorerView>())report.npcs.Add(Measure(e.Body,"StoryNpc",e.name));foreach(var e in Object.FindObjectsByType<VeldrathApothecaryView>())report.npcs.Add(Measure(e.Body,"StoryNpc",e.name));
            var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            foreach(var spec in settlements.Buildings){var go=GameObject.Find(spec.Id);if(go==null)throw new InvalidDataException(spec.Id);var rr=go.GetComponentsInChildren<MeshRenderer>(true);var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);report.houses.Add(new Metric{kind="House",name=spec.Id,height=b.size.y,width=Mathf.Max(b.size.x,b.size.z),position=go.transform.position,groundGap=b.min.y-ground.At(new Vector2(b.center.x,b.center.z)).y});}
            File.WriteAllText(folder+"/Measurements.json",JsonUtility.ToJson(report,true));
            for(int i=0;i<keepers.Length;i++)
            {
                var k=keepers[i];var p=k.transform.position+Vector3.right*1.9f+Vector3.back*.3f;arena.Player.Teleport(ground.At(new Vector2(p.x,p.z))+Vector3.up*.04f,Quaternion.identity);yield return null;arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(arena.Binding.CameraRig.Output,folder+"/Npc"+i+"-player-same-distance.png");
            }
            for(int town=0;town<2;town++)
            {
                var spec=settlements.Buildings.Where(b=>b.Settlement==town).Skip(1).First();var front=Quaternion.Euler(0,spec.Yaw,0)*Vector3.back;var p=spec.Position+front*(spec.Size.y*.5f+2);arena.Player.Teleport(ground.At(new Vector2(p.x,p.z))+Vector3.up*.04f,Quaternion.LookRotation(-front));yield return null;arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(arena.Binding.CameraRig.Output,folder+"/Town"+town+"-house-player.png");
            }
            if(validate&&report.npcs.Any(n=>n.kind!="StoryNpc"&&(n.height/report.hero.height<.85f||n.height/report.hero.height>1.12f)))throw new InvalidDataException("Humanoid NPC/player scale ratio outside reviewed range");
            if(validate&&(Mathf.Abs(report.hero.height-2.1154327f)>.02f||report.houses.Any(h=>h.height<5.79f)))throw new InvalidDataException("Approved hero or minimum house height changed");
            if(validate&&report.npcs.Any(n=>Mathf.Abs(n.physicalFootGap)>.11f))throw new InvalidDataException("Opaque NPC feet separated from real support");
            Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading);
        }
    }
}
