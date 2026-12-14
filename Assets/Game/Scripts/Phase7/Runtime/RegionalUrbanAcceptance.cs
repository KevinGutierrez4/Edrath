using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Opt-in acceptance journey, not a controller installed in normal campaign play.
    public sealed class RegionalUrbanAcceptance
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        readonly string folder;readonly Action<bool,string> assertion;readonly Driver driver=new Driver();VeldrathWorldDirector world;VeldrathGround ground;
        public RegionalUrbanAcceptance(string output,Action<bool,string> check){folder=output;assertion=check;Directory.CreateDirectory(folder);}
        void Check(bool ok,string label){assertion(ok,label);if(!ok)throw new InvalidOperationException(label);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=65){float until=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        IEnumerator WalkTo(Vector3 target)
        {
            var player=world.Host.Arena.Player;var path=new NavMeshPath();Check(NavMesh.SamplePosition(target,out var end,1,NavMesh.AllAreas)&&NavMesh.CalculatePath(player.transform.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Complete city path to "+target);
            float until=Time.realtimeSinceStartup+75,nextTrace=0;File.AppendAllText(folder+"/MotorJourney.txt","PATH "+player.transform.position+" -> "+target+" corners="+string.Join(";",path.corners.Select(c=>c.ToString()))+"\n");
            foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-player.transform.position,Vector3.up).sqrMagnitude>.0064f)
            {
                if(Time.realtimeSinceStartup>until)throw new TimeoutException("City motor blocked at "+player.transform.position+" toward "+corner);
                var delta=corner-player.transform.position;driver.Move=Vector2.ClampMagnitude(new Vector2(delta.x,delta.z)*3,1);if(Time.realtimeSinceStartup>nextTrace){File.AppendAllText(folder+"/MotorJourney.txt",Time.time+" "+player.transform.position+" toward "+corner+"\n");nextTrace=Time.realtimeSinceStartup+2;}
                if(player.transform.position.y<ground.At(new Vector2(player.transform.position.x,player.transform.position.z)).y-.25f)throw new InvalidOperationException("City ground penetration");yield return null;
            }
            driver.Move=Vector2.zero;yield return null;Check(Vector3.ProjectOnPlane(end.position-player.transform.position,Vector3.up).magnitude<1,"Production motor arrives at city destination");
        }
        IEnumerator Shot(string name)
        {world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+name+".png",1280,720);}
        public IEnumerator Run()
        {
            Application.runInBackground=true;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            File.WriteAllText(folder+"/Scope.txt","Fresh normal Boot/campaign, isolated save. Setup teleports between the two cities are explicit. Production motor follows actual baked paths through streets and toward gates; real existing merchant/workbench/blacksmith modals. Native game-camera renders; no OS foreground activation, no player save writes. Technical checks do not grant human artistic approval.");
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");
            Check(Bootstrap.Instance.BeginCampaign(),"Normal cumulative campaign entry");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"World");
            world.Canonical.AutomaticEncounters=false;ground=Object.FindAnyObjectByType<VeldrathGround>();var arena=world.Host.Arena;var orbit=arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;arena.Player.BindInput(driver,null);
            var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var keepers=Object.FindObjectsByType<RegionalServiceKeeperView>();Check(keepers.Length==4,"Four distinct regional service NPCs");
            foreach(var identity in catalogue.Entries){var keeper=keepers.SingleOrDefault(k=>k.Art==identity.Art);Check(keeper!=null&&keeper.Body.color==Color.white&&keeper.Body.sprite!=null,"Independent white-renderer sprite bank: "+identity.Label);}
            var cities=GameObject.Find("VeldrathStoreCities");Check(cities!=null&&cities.GetComponentsInChildren<LODGroup>().Length>=40,"Store cities loaded through cumulative campaign");
            var grass=GameObject.Find("StoreGroundCoverInstances").GetComponent<VeldrathGrassBatch>();Check(grass.TotalInstances>60000,"Dense real Store ground cover present");
            var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            for(int town=0;town<2;town++)
            {
                var centre=ground.At(town==0?new Vector2(249.6f,21.6f):new Vector2(297.6f,357.6f));arena.Player.Teleport(centre+Vector3.up*.04f,Quaternion.identity);yield return null;
                yield return Shot("City"+(town+1)+"-arrival");
                foreach(var offset in new[]{new Vector3(6,0,-18),new Vector3(18,0,-6),new Vector3(6,0,18),Vector3.zero})yield return WalkTo(ground.At(new Vector2(centre.x+offset.x,centre.z+offset.z)));
                foreach(var spec in settlements.Services.Where(s=>s.Id.Contains("town"+town)))
                {
                    yield return WalkTo(spec.Position+Vector3.back*1.6f);var source=world.Host.Sources.Single(s=>s.PersistentId==spec.Id);Check(world.Host.Stations.Open(source),"Existing city service opens: "+spec.Id);
                    Check(world.Host.Panel.IsOpen&&arena.Player.InputSuspended,"Service modal owns input: "+spec.Id);Check(Cursor.visible&&Cursor.lockState==CursorLockMode.None,"Service mouse is available: "+spec.Id);yield return Shot("City"+(town+1)+"-service"+(int)spec.Kind);world.Host.Stations.Close();
                    Check(!arena.Player.InputSuspended,"Service returns control: "+spec.Id);
                }
                // Walk an actual regional road across the city boundary, not just a central courtyard.
                var route=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads").Routes.OrderBy(r=>r.Points.Min(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(centre.x,centre.z)))).First();
                var outside=route.Points.Where(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(centre.x,centre.z))>settlements.BoundaryRadius(town)+5).OrderBy(p=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(centre.x,centre.z))).First();
                yield return WalkTo(outside);yield return Shot("City"+(town+1)+"-gate");Check(grass.SubmittedInstances>0&&grass.SubmittedInstances<grass.TotalInstances,"Grass actually submits and culls outside city "+town);
                Directory.CreateDirectory(folder+"/PerformanceCity"+(town+1));var probe=world.gameObject.AddComponent<RegionalPerformanceProbe>();probe.Begin(folder+"/PerformanceCity"+(town+1),"Urban gate, production camera, store houses/grass; 30 warmup + 3x90 frames. Absolute measurement only, no comparative FPS claim.");yield return Wait(()=>probe.Done,"Frame windows");Object.Destroy(probe);
            }
            float time=Time.time;var sprites=keepers.Select(k=>k.Body.sprite).ToArray();Time.timeScale=0;for(int i=0;i<15;i++)yield return null;Check(Time.time==time&&keepers.Select((k,i)=>k.Body.sprite==sprites[i]).All(v=>v),"Pause freezes NPC idle presentation");Time.timeScale=1;
            Check(world.Canonical.Completed==0&&!world.Canonical.Facts.BossDefeated,"Urban art does not complete story or encounters");
        }
    }
}
