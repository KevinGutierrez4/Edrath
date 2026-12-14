using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Phase6;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Explicit opt-in fixture shared by Editor tests and the native executable. Never installed in normal play.
    // Bridge journeys use the real motor; encounter death injection verifies integration, not player combat balance.
    public sealed class RegionalImplementationAcceptance
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]public sealed class Sample{public string stage;public Vector3 position;public float expected,actual,time;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        readonly string root;readonly Action<bool,string> check;readonly Driver driver=new Driver();readonly List<Sample> samples=new List<Sample>();
        VeldrathWorldDirector world;VeldrathGround ground;float nextSample;string stage;
        public RegionalImplementationAcceptance(string folder,Action<bool,string> assertion){root=folder;check=assertion;Directory.CreateDirectory(root);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=60)
        {float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        void Check(bool condition,string label){check(condition,label);if(!condition)throw new InvalidOperationException(label);}
        void Teleport(Vector3 position){driver.Move=Vector2.zero;world.Host.Arena.Player.Teleport(ground.At(new Vector2(position.x,position.z))+Vector3.up*.04f,Quaternion.identity);}
        void Trace()
        {
            var player=world.Host.Arena.Player;var p=player.transform.position;float expected=ground.At(new Vector2(p.x,p.z)).y;
            var hit=Physics.RaycastAll(p+Vector3.up*2,Vector3.down,5,player.Settings.GroundLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(player.transform)).OrderBy(h=>h.distance).FirstOrDefault();
            if(hit.collider==null||p.y<expected-.25f||p.y-expected>.5f||Mathf.Abs(hit.point.y-expected)>.12f)throw new InvalidOperationException(stage+" physical support mismatch at "+p+" expected "+expected+" collider "+hit.collider?.name+" y="+hit.point.y);
            samples.Add(new Sample{stage=stage,position=p,expected=expected,actual=hit.point.y,time=Time.time});
        }
        IEnumerator Walk(IEnumerable<Vector3> points,float seconds=150)
        {
            float end=Time.realtimeSinceStartup+seconds;
            foreach(var target in points)while(Vector3.ProjectOnPlane(target-world.Host.Actor.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                if(Time.realtimeSinceStartup>end)throw new TimeoutException(stage+" blocked at "+world.Host.Actor.transform.position+" toward "+target);
                var delta=target-world.Host.Actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                if(Time.time>=nextSample){Trace();nextSample=Time.time+.15f;}yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>world.Host.Arena.Player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Motor settles");Trace();
        }
        IEnumerator Shot(string name)
        {world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+".png");}
        public IEnumerator Run()
        {
            File.WriteAllText(root+"/Scope.txt","Real cumulative Boot/campaign. Setup teleports between sampled sites are explicit. Six bridges walked with production motor, collider traces, no flight. Eight encounters use actual Arena/AI/rewards with injected lethal damage after spawn: not eight manual combat wins or final balance approval. Isolated persistence; no user save modification. Off-screen camera renders, no OS foreground calls.");
            Application.runInBackground=true;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");
            Check(Bootstrap.Instance.BeginCampaign(),"Normal campaign entry");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative reference ready");
            world.Canonical.AutomaticEncounters=false;var host=world.Host;var arena=host.Arena;var orbit=arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;arena.Player.BindInput(driver,null);ground=Object.FindAnyObjectByType<VeldrathGround>();
            var network=ground.RegionalSurface.RiverTerrain;network.Validate();Check(network.Bridges.Length==6,"Six current bridges");
            for(int b=0;b<6;b++)
            {
                stage="Bridge"+(b+1);var bridge=network.Bridges[b];var centres=bridge.Left.Zip(bridge.Right,(l,r)=>(l+r)*.5f).ToList();var direction=(centres[1]-centres[0]).normalized;centres.Insert(0,centres[0]-direction*1.5f);centres.Add(centres.Last()+(centres.Last()-centres[centres.Count-2]).normalized*1.5f);
                Teleport(centres[0]);yield return null;yield return Shot(stage+"-start");
                var path=new NavMeshPath();Check(NavMesh.CalculatePath(centres[0],centres.Last(),NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,stage+" navigation connected");
                yield return Walk(centres);yield return Shot(stage+"-arrival");Check(Vector3.ProjectOnPlane(host.Actor.transform.position-centres.Last(),Vector3.up).magnitude<.7f,stage+" real motor crossed");
            }
            stage="Pause";driver.Move=Vector2.up;Time.timeScale=0;float pausedTime=Time.time;var pausedPosition=host.Actor.transform.position;
            for(int i=0;i<12;i++)yield return null;Check(Time.time==pausedTime&&Vector3.Distance(pausedPosition,host.Actor.transform.position)<.001f,"Pause freezes scaled water clock and motor");Time.timeScale=1;driver.Move=Vector2.zero;yield return null;
            var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");settlements.Validate();Check(settlements.Buildings.Count(b=>b.Settlement==0)>=3&&settlements.Buildings.Count(b=>b.Settlement==1)>=3,"Both reserved settlements populated");
            foreach(var spec in settlements.Services)
            {
                var source=host.Sources.Single(s=>s.PersistentId==spec.Id);Teleport(source.transform.position+Vector3.back*1.4f);yield return null;
                Check(source.InReach(host.Actor),spec.Id+" physical service access");Check(host.Stations.Open(source),spec.Id+" existing service opens");Check(host.Panel.IsOpen&&arena.Player.InputSuspended,spec.Id+" modal owns input");host.Stations.Close();Check(!arena.Player.InputSuspended,spec.Id+" modal releases input");
            }
            for(int i=0;i<2;i++){Teleport(settlements.Buildings.First(b=>b.Settlement==i).Position+Vector3.back*9);yield return Shot("Settlement"+(i+1));}
            var perf=world.gameObject.AddComponent<RegionalPerformanceProbe>();perf.Begin(root,"Settlement2 stationary production camera, 30 warmup + 3x90 frames; no before comparison, driven measurement only");yield return Wait(()=>perf.Done,"Performance windows");Object.Destroy(perf);
            var exterior=world.Canonical.ExteriorContent;Check(exterior!=null&&exterior.Zones.Length==8,"Eight integrated exterior zones");
            Teleport(world.RestPoints[0].transform.position);yield return null;Check(world.TryRest(world.RestPoints[0],out var initialSaveError),"Checkpoint before regional combat: "+initialSaveError);
            int priorExperience=host.Actor.Session.Experience;Teleport(exterior.Zones[0].Centre);world.Canonical.AutomaticEncounters=true;yield return Wait(()=>world.Canonical.ActiveRegionalEncounter==0,"Automatic regional proximity trigger");world.Canonical.AutomaticEncounters=false;
            var enemiesBeforePause=arena.Actors.Select(a=>a.transform.position).ToArray();Time.timeScale=0;pausedTime=Time.time;for(int i=0;i<12;i++)yield return null;
            Check(Time.time==pausedTime&&arena.Actors.Select((a,i)=>Vector3.Distance(a.transform.position,enemiesBeforePause[i])<.001f).All(v=>v),"Pause freezes live regional encounter");Time.timeScale=1;
            Check(arena.PlayerVitals.ReceiveAt(new DamageHit(100000,sourceTeam:2),Time.time),"Fixture death uses existing damage receiver");yield return Wait(()=>arena.State==ArenaState.Defeated,"Regional player death");
            Check((world.Canonical.Facts.Regional?.exteriorEncounterMask??0)==0&&host.Actor.Session.Experience==priorExperience,"Death grants no regional clear or completion XP");
            Check(world.LoadSaved(),"Death reload uses saved cumulative checkpoint");yield return null;
            Check(world.Canonical.ActiveRegionalEncounter<0&&arena.EnemiesAlive==0&&arena.PlayerVitals.Alive,"Reload cancels encounter and clears actors");
            for(int i=0;i<8;i++)
            {
                var zone=exterior.Zones[i];Teleport(zone.Centre);yield return null;Check(world.Canonical.TryStartRegionalEncounter(i),"Zone "+i+" starts through distance and state guards");
                Check(arena.EnemiesAlive==zone.Enemies.Length,"Zone "+i+" canonical spawns");Check(world.Canonical.Completed==0,"Regional encounter preserves legacy progress "+i);yield return Shot("Encounter"+(i+1));
                stage="Encounter"+(i+1);var nearest=arena.Actors.OrderBy(a=>Vector3.Distance(a.transform.position,host.Actor.transform.position)).First();var toward=Vector3.ProjectOnPlane(nearest.transform.position-host.Actor.transform.position,Vector3.up).normalized;
                yield return Walk(new[]{nearest.transform.position-toward*3.5f},20);yield return Wait(()=>arena.Actors.Any(a=>a.Brain.State==EnemyState.Chase||a.Brain.State==EnemyState.Windup||a.Brain.State==EnemyState.Active||a.Brain.State==EnemyState.Recovery),"Zone "+i+" perceives and engages real player",12);
                Check(arena.Actors.All(a=>a.Definition.DirectionalArt!=null&&a.Mover!=null&&a.Brain.enabled),"Zone "+i+" existing 2D AI active");
                foreach(var enemy in arena.Actors.ToArray())enemy.Vitals.ReceiveAt(new DamageHit(100000,host.Actor.gameObject,1,(ulong)(100+i)),Time.time);
                yield return Wait(()=>world.Canonical.ActiveRegionalEncounter<0,"Zone "+i+" resolves rewards");
                Check((world.Canonical.Facts.Regional.exteriorEncounterMask&(1<<i))!=0&&host.Actor.Session.HasClaimed(zone.Id+":cleared"),"Zone "+i+" completion and claim committed");int xp=host.Actor.Session.Experience;Check(!world.Canonical.TryStartRegionalEncounter(i)&&host.Actor.Session.Experience==xp,"Zone "+i+" cannot duplicate rewards");
            }
            foreach(var resource in exterior.Resources)
            {
                var source=host.Sources.Single(s=>s.PersistentId==resource.Id);Teleport(source.transform.position+Vector3.back*1.2f);yield return null;int xp=host.Actor.Session.Experience;
                Check(source.TryCollect(host.Actor),resource.Id+" existing gathering grants resources");Check(host.Actor.Session.Experience==xp+resource.Experience&&!source.TryCollect(host.Actor),resource.Id+" one-time XP cannot be farmed");
            }
            Teleport(world.RestPoints[0].transform.position);yield return null;Check(world.TryRest(world.RestPoints[0],out var restError),"Real rest/save: "+restError);
            var snapshot=host.CaptureSnapshot();Check(world.Canonical.CanRestoreSnapshot(snapshot),"Regional campaign snapshot validates");int experience=host.Actor.Session.Experience;
            Check(world.LoadSaved(),"Real saved campaign reloads through existing owner");Check(world.Canonical.Facts.Regional.exteriorEncounterMask==255&&host.Actor.Session.Experience==experience,"Eight regional clears and XP survive restoration");
            Check(exterior.Resources.All(r=>host.Actor.Session.HasClaimed(r.Id))&&exterior.Zones.All(z=>host.Actor.Session.HasClaimed(z.Id+":cleared")),"Resource and encounter claims survive disk reload");
            Check(world.Canonical.Completed==0&&world.Canonical.Facts.exteriorCleared==0,"No fabricated legacy victories");
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));File.WriteAllText(root+"/CampaignSnapshot.json",JsonUtility.ToJson(snapshot,true));
            Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");
        }
        public IEnumerator Resume()
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Resume main menu");
            var boot=Bootstrap.Instance;byte[] before=File.ReadAllBytes(boot.CampaignSaves.FilePath);var saved=boot.CampaignSaves.Load();Check(saved.Success,"Regional checkpoint exists on disk");
            var menu=Object.FindAnyObjectByType<MainMenuView>();Check(menu.ContinueButton.interactable,"Continue is available for regional checkpoint");menu.ContinueButton.onClick.Invoke();
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!boot.Scenes.IsLoading;},"Continue cumulative campaign");
            world.Canonical.AutomaticEncounters=false;var host=world.Host;ground=Object.FindAnyObjectByType<VeldrathGround>();var orbit=host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            Check(world.Canonical.Facts.Regional.exteriorEncounterMask==255,"Continue retains all eight exterior clears");Check(host.Actor.Session.Experience==saved.Data.inventory.experience,"Continue retains exact experience");
            var exterior=world.Canonical.ExteriorContent;Check(exterior.Resources.All(r=>host.Actor.Session.HasClaimed(r.Id)),"Continue retains gathered one-time sources");
            Teleport(exterior.Zones[0].Centre);yield return null;Check(!world.Canonical.TryStartRegionalEncounter(0),"Continue cannot reopen cleared encounter");
            Check(host.Sources.Select(s=>s.PersistentId).Distinct().Count()==host.Sources.Count,"Continue creates no duplicate service or resource IDs");
            Check(File.ReadAllBytes(boot.CampaignSaves.FilePath).SequenceEqual(before),"Continue and denied repeat leave checkpoint bytes unchanged");yield return Shot("continued-regional-campaign");
            boot.Scenes.TryLoadMenu();yield return Wait(()=>!boot.Scenes.IsLoading,"Resume cleanup");
        }
    }
}
