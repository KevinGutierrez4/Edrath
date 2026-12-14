using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class ExteriorDetailApproachJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public int dungeon;public Vector3 position;public string stage;}
        [Serializable]sealed class Measurement{public int dungeon,frames;public float medianMs,p95Ms,worstMs;public long allocatedBytes;}
        [Serializable]sealed class Evidence{public bool success;public string scope;public List<Sample> samples;public List<Measurement> measurements;}
        readonly Driver driver=new Driver();readonly List<Sample> samples=new List<Sample>();readonly List<Measurement> measurements=new List<Measurement>();
        string folder,oldSave,oldAppearance;VeldrathWorldDirector world;InputSettings oldSettings,settings;
        IEnumerator Wait(Func<bool> predicate,string label)
        {float end=Time.realtimeSinceStartup+90;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();measurements.Clear();driver.Move=Vector2.zero;
            folder=(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/ExteriorDetail")+"/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");
            string name=TestContext.CurrentContext.Test.Name;
            if(name.StartsWith("PortalTravel",StringComparison.Ordinal)){
                string n=name.Substring("PortalTravel".Length);
                string src=".phase-evidence/WeaponFinish_20261213/Runs/art-replay-Staff-"+n+"/Journey/FullJourney/BeforeDungeon-"+n+".json";
                if(!File.Exists(src))Assert.Ignore("Requires isolated campaign checkpoint");
                Directory.CreateDirectory(folder+"/Campaign");
                File.Copy(src,folder+"/Campaign/campaign.json");
                Assert.True(Bootstrap.Instance.ContinueCampaign());
            }else Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign world");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
            yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released");yield return Wait(()=>Object.FindAnyObjectByType<ExteriorDetailPresentation>()?.Ready==true,"Ground and rest details ready");
        }
        IEnumerator Walk(int index,Vector3 goal,float tolerance=.4f)
        {
            var actor=world.Host.Arena.Player;float end=Time.realtimeSinceStartup+18;
            while(Vector3.ProjectOnPlane(actor.transform.position-goal,Vector3.up).magnitude>tolerance)
            {
                Assert.Less(Time.realtimeSinceStartup,end,"D"+(index+1)+" real motor blocked at "+actor.transform.position+" toward "+goal);
                var delta=goal-actor.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;yield return null;
            }
            driver.Move=Vector2.zero;samples.Add(new Sample{dungeon=index+1,position=actor.transform.position,stage="motor-waypoint"});yield return null;
        }
        [UnityTest,Timeout(300000)]public IEnumerator ThreeExposedBanksAndFourFinishTogglesRetainGroundingAndPresentation()
        {
            var finish=Object.FindAnyObjectByType<ExteriorIntegrationPresentation>();yield return Wait(()=>finish!=null&&finish.Ready,"Finish ready");var ground=Object.FindAnyObjectByType<VeldrathGround>();var actor=world.Host.Arena.Player;
            foreach(var site in finish.Sites)
            {
                // D1-D3 have exposed walking shoulders. D4's remaining banks form
                // foundations outside the authored paths; do not steer through them.
                var top=site.BankTops[0];var away=Vector3.ProjectOnPlane(top-site.Portal,Vector3.up).normalized;var start=top+away*4.5f;start=ground.At(new Vector2(start.x,start.z));actor.Teleport(start+Vector3.up*.04f,Quaternion.LookRotation(-away));yield return null;
                if(site.Index<3){yield return Walk(site.Index,top,.42f);for(int n=0;n<12;n++)yield return null;Assert.That(actor.transform.position.y-ground.At(new Vector2(actor.transform.position.x,actor.transform.position.z)).y,Is.GreaterThan(.25f),"Physical bank ascent D"+(site.Index+1));}
                else
                {
                    var at=new Vector3(540.01f,3.84f,577.50f);var direction=Vector3.ProjectOnPlane(top-at,Vector3.up).normalized;
                    var hits=Physics.CapsuleCastAll(at+Vector3.up*.45f,at+Vector3.up*1.45f,.4f,direction,5,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(actor.transform));
                    File.WriteAllText(folder+"/D4-OffRouteCollision.txt",string.Join("\n",hits.Select(h=>h.collider.name+" | "+h.collider.GetType().Name+" | distance="+h.distance+" | bounds="+h.collider.bounds)));
                }
                for(int n=0;n<12;n++)yield return null;Assert.That(finish.ActiveSites,Is.InRange(1,2));Assert.That(finish.ActiveAmbientSites,Is.EqualTo(1));Assert.That(site.Audio.All(a=>a.GetComponent<Edrath.UI.EdrathAudioChannel>()!=null),Is.True);
                finish.SetDetailed(false);yield return null;Assert.IsFalse(site.Visual.gameObject.activeSelf);Assert.That(site.OldSigns.All(g=>g.activeSelf),Is.True);foreach(var change in site.Surfaces)Assert.That(change.Target.sharedMaterials,Is.EqualTo(change.Before));Assert.That(site.Effects.All(f=>!f.isPlaying),Is.True);
                finish.SetDetailed(true);for(int n=0;n<12;n++)yield return null;Assert.IsTrue(site.Visual.gameObject.activeSelf);var textSite=Object.FindAnyObjectByType<ExteriorDetailPresentation>().Sites[site.Index];Assert.That(textSite.Label.GetComponent<Renderer>().sharedMaterial.shader.name,Is.EqualTo("Edrath/Veldrath/InscribedWorldText"));Assert.AreSame(textSite.LabelMaterialBefore.mainTexture,textSite.LabelMaterial.mainTexture);Assert.That(site.OldSigns.All(g=>!g.activeSelf),Is.True);Assert.That(Vector3.Distance(site.Label.transform.position,site.LabelPosition),Is.LessThan(.01f));
                if(site.Index<3){yield return Walk(site.Index,start,.25f);Assert.That(actor.transform.position.y-ground.At(new Vector2(start.x,start.z)).y,Is.LessThan(.3f),"Return to surrounding ground");}
            }
        }
        [UnityTest,Timeout(480000)]public IEnumerator FourAuthoredApproachesRemainWalkableWithBillboardTreesAndPersistentEntrances()
        {
            var sectors=Object.FindObjectsByType<DungeonExteriorSector>().OrderBy(s=>s.DungeonIndex).ToArray();Assert.That(sectors.Length,Is.EqualTo(4));yield return Wait(()=>sectors.All(s=>s.Bound),"Four presentation bindings");
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;rig.UseFreeOrbit();
            var place=Object.FindAnyObjectByType<DungeonExteriorPlacePresentation>();yield return Wait(()=>place!=null&&place.Ready,"Exterior places ready");var integration=Object.FindAnyObjectByType<ExteriorIntegrationPresentation>();yield return Wait(()=>integration!=null&&integration.Ready,"Integration ready");var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();yield return Wait(()=>threshold.Ready,"Threshold ready");
            foreach(var e in threshold.Entries.Where(e=>e.Index>0)){Assert.IsFalse(e.LegacyLandmark.activeSelf);Assert.IsTrue(e.AlignedLandmark.activeSelf);}
            threshold.enabled=false;foreach(var e in threshold.Entries.Where(e=>e.Index>0)){Assert.IsTrue(e.LegacyLandmark.activeSelf);Assert.IsFalse(e.AlignedLandmark.activeSelf);}threshold.enabled=true;
            foreach(var sector in sectors)
            {
                int index=sector.DungeonIndex;actor.Teleport(sector.WalkPoints[0]+Vector3.up*.04f,Quaternion.identity);yield return null;
                for(int i=1;i<sector.WalkPoints.Length;i++)yield return Walk(index,sector.WalkPoints[i]);
                Assert.That(Vector3.Distance(actor.transform.position,world.Canonical.RegionalEntrancePosition(index)),Is.LessThan(3),"Canonical E destination reached through the complete authored approach");
                var ground=Object.FindAnyObjectByType<VeldrathGround>();var p=sector.WalkPoints[Mathf.Max(0,sector.WalkPoints.Length-5)];var toward=Vector3.ProjectOnPlane(sector.transform.position-p,Vector3.up);actor.Teleport(p+Vector3.up*.04f,Quaternion.LookRotation(toward));
                float yaw=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;rig.SnapToTarget();rig.SetOrbitAngles(yaw,12);for(int n=0;n<8;n++)yield return null;
                integration.SetDetailed(false);for(int n=0;n<12;n++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+(index+1)+"-Before.png",1600,900);integration.SetDetailed(true);for(int n=0;n<12;n++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+(index+1)+"-GameCamera.png",1600,900);
                rig.SetOrbitAngles(yaw+35,22);for(int n=0;n<4;n++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/D"+(index+1)+"-Oblique.png",1600,900);
                var times=new List<float>();for(int n=0;n<90;n++){yield return null;times.Add(Time.unscaledDeltaTime*1000);}times.Sort();measurements.Add(new Measurement{dungeon=index+1,frames=90,medianMs=times[45],p95Ms=times[85],worstMs=times[89],allocatedBytes=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()});
                var tree=sector.GetComponentsInChildren<VeldrathPlantView>().First(v=>v.name.StartsWith("BillboardTree_"));Assert.IsNotNull(tree.Surface);Assert.That(tree.GetComponentsInChildren<MeshFilter>().Length,Is.Zero);
                var original=world.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>()).Single(t=>t.name=="RegionalDungeonEntrance_"+(index+1));
                if(index>0){sector.enabled=false;Assert.IsTrue(original.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").All(r=>!r.enabled),"Retired marker tubes must not return when scene art is disabled");sector.enabled=true;Assert.IsTrue(original.GetComponentsInChildren<Renderer>().Where(r=>r.name=="RootArchPillar").All(r=>!r.enabled));}
                var before=actor.transform.position;Time.timeScale=0;driver.Move=Vector2.up;float until=Time.realtimeSinceStartup+.15f;while(Time.realtimeSinceStartup<until)yield return null;Assert.That(Vector3.Distance(before,actor.transform.position),Is.LessThan(.001f));driver.Move=Vector2.zero;Time.timeScale=1;
                // The original rest marker is a solid stone 2.4m west of its logical point.
                // Arriving directly from the western road hits that stone in D3. Approach from
                // the south as a player would, rather than treating straight-line steering as pathfinding.
                var restGoal=world.Canonical.RegionalEntranceRestPosition(index);var restApproach=restGoal+Vector3.back*3;restApproach=ground.At(new Vector2(restApproach.x,restApproach.z));
                // The new courtyard has real walls. Follow its available route with the
                // real motor instead of steering a straight line through masonry.
                foreach(var goal in new[]{restApproach})
                {
                    Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(actor.transform.position,out var from,2,UnityEngine.AI.NavMesh.AllAreas),"Motor start projects to navigation");Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(goal,out var to,2,UnityEngine.AI.NavMesh.AllAreas),"Rest route projects to navigation");Assert.That(Vector3.ProjectOnPlane(to.position-goal,Vector3.up).magnitude,Is.LessThan(1),"Navigation projection stays near real rest route");var path=new UnityEngine.AI.NavMeshPath();Assert.IsTrue(UnityEngine.AI.NavMesh.CalculatePath(from.position,to.position,UnityEngine.AI.NavMesh.AllAreas,path),"Calculated rest route");Assert.That(path.status,Is.EqualTo(UnityEngine.AI.NavMeshPathStatus.PathComplete));foreach(var corner in path.corners.Skip(1))yield return Walk(index,corner,.1f);yield return Walk(index,goal,.15f);
                }
                // The logical rest point is beside its physical stone; the existing
                // carved NavMesh is coarser than the motor's collision there. Prove
                // the final reserved metres physically rather than requiring an agent on it.
                yield return Walk(index,restGoal,.15f);
                var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(index));Assert.IsTrue(world.TryRest(rest,out var error),error);var detail=Object.FindAnyObjectByType<ExteriorDetailPresentation>().Sites[index];Assert.That(detail.Label.text,Is.EqualTo("Descansar"));Assert.IsFalse(detail.Billboard.enabled);Assert.That(Vector3.Distance(detail.Label.transform.position,detail.LabelPosition),Is.LessThan(.01f));Assert.That(detail.Stone.sharedMaterial,Is.EqualTo(detail.RestMaterial));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            }
            File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(new Evidence{success=true,scope="Fresh campaign; four full authored approach lengths walked by real motor after setup teleports, no automatic encounters; original rest/save, pause and frame fallback. Offscreen game camera evidence. Frame intervals are Editor batch observations, not standalone GPU/60fps certification. Door travel covered separately by ExteriorPlacesTravelJourney.",samples=samples,measurements=measurements},true));
        }
        [UnityTest,Timeout(300000)]public IEnumerator FourPortalViews()
        {
            var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();
            yield return Wait(()=>threshold!=null&&threshold.Ready,"Ready");
            var rig=world.Host.Arena.Binding.CameraRig;rig.UseFreeOrbit();
            foreach(var e in threshold.Entries){
                var pos=e.Approach.OrderBy(p=>Mathf.Abs(Vector3.Distance(p,e.Portal)-14)).First();
                var actor=world.Host.Arena.Player;
                var toward=Vector3.ProjectOnPlane(e.Portal-pos,Vector3.up).normalized;
                actor.Teleport(pos+Vector3.up*.08f,Quaternion.LookRotation(toward));
                rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,7);
                for(int f=0;f<18;f++)yield return null;
                string path=folder+"/D"+(e.Index+1);
                VeldrathCapture.RenderInteger(rig.Output,path+"-Cam.png",1280,720);
                var view=new GameObject("Survey").AddComponent<Camera>();view.CopyFrom(rig.Output);view.enabled=false;
                view.fieldOfView=48;view.orthographic=false;
                view.transform.position=e.Portal+e.Outward*30+Vector3.up*6;
                view.transform.LookAt(e.Portal+Vector3.up*5);
                VeldrathCapture.Render(view,path+"-Wide.png",1280,720);Object.Destroy(view.gameObject);
                File.WriteAllLines(path+".txt",new[]{pos.ToString(),e.Portal.ToString(),e.Outward.ToString()}.Concat(Object.FindObjectsByType<MeshRenderer>().Where(r=>Vector3.Distance(r.bounds.center,e.Portal)<32&&r.bounds.size.magnitude>3).Select(r=>r.transform.parent?.name+" / "+r.name+" "+r.bounds.center+" "+r.bounds.size+" "+r.sharedMaterial?.name)));
            }
        }
        [UnityTest]public IEnumerator PortalTravel0()=>RealEntry(0);
        [UnityTest]public IEnumerator PortalTravel1()=>RealEntry(1);
        [UnityTest]public IEnumerator PortalTravel2()=>RealEntry(2);
        [UnityTest]public IEnumerator PortalTravel3()=>RealEntry(3);
        IEnumerator RealEntry(int index){
            var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();
            yield return Wait(()=>threshold!=null&&threshold.Ready,"Threshold");
            var e=threshold.Entries.Single(x=>x.Index==index);
            var player=world.Host.Arena.Player;
            var target=world.Canonical.RegionalEntrancePosition(index);
            player.Teleport(target+Vector3.up*.08f,Quaternion.LookRotation(-e.Outward));
            yield return null;
            Assert.That(FindSkyline(index),Is.True);
            Assert.True(world.Canonical.TravelRegionalDungeon(index));
            string scene=index==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(index);
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.gameObject.scene.path==scene&&!Bootstrap.Instance.Scenes.IsLoading;},"Dungeon travel");
            yield return Wait(()=>world.Host.Actor.GetComponent<PilgrimWing>()?.Inside==true,"Entry to connected wing");
            File.WriteAllText(folder+"/Entry.txt",scene+" "+world.Host.Actor.transform.position);
            Physics.SyncTransforms();
            var props=Object.FindObjectsByType<MeshFilter>().Where(x=>x.gameObject.scene==world.gameObject.scene&&x.name.EndsWith(" · legado")).ToArray();
            Assert.Greater(props.Length,0);
            int hits=0;
            foreach(var item in props){
                var solid=item.GetComponent<MeshCollider>();
                Assert.True(solid!=null&&solid.enabled&&solid.sharedMesh==item.sharedMesh,item.name);
                var b=solid.bounds;
                if(solid.Raycast(new Ray(b.center+Vector3.up*(b.extents.y+1),Vector3.down),out _,b.size.y+2))hits++;
            }
            File.WriteAllText(folder+"/Solids.txt",scene+" props="+props.Length+" ray hits="+hits);
            Assert.Greater(hits,0);
            var plan=world.Host.Actor.GetComponent<PilgrimWing>().Plan;
            var path=new UnityEngine.AI.NavMeshPath();
            for(int n=1;n<plan.rooms.Count;n++){
                Assert.True(UnityEngine.AI.NavMesh.CalculatePath(plan.Room(0),plan.Room(n),UnityEngine.AI.NavMesh.AllAreas,path),"Room "+n);
                Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete,path.status,"Room "+n);
            }
            File.AppendAllText(folder+"/Solids.txt"," connected rooms="+plan.rooms.Count);
            if(index!=0)yield break;
            var wing=world.Host.Actor.GetComponent<PilgrimWing>();
            var arena=world.Host.Arena;
            Assert.IsTrue(world.RestPoints.Any(p=>p.transform.Find("Hito de savia/Ámbar")!=null));
            var room=wing.Plan.Room(1);var first=wing.Plan.Room(0);
            arena.Player.Teleport(room+Vector3.up*.085f-Vector3.forward*6,Quaternion.LookRotation((room-first).normalized));
            arena.Binding.CameraRig.SnapToTarget();arena.Binding.CameraRig.SetOrbitAngles(0,17);Physics.SyncTransforms();
            world.Canonical.AutomaticEncounters=true;
            arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();
            yield return new WaitForSecondsRealtime(1);
            File.WriteAllText(folder+"/State.txt",$"{arena.State} idx {arena.WaveIndex} world {world.Ready} alive {arena.PlayerVitals.Alive} clock {Time.timeScale} locked {arena.Player.InputSuspended} pos {arena.Player.transform.position} room {room} open {world.Host.Panel.IsOpen} auto {world.Canonical.AutomaticEncounters} step {wing.Step} done {world.Host.Actor.Session.VeldrathFact("pilgrim.1.done")}");
            VeldrathCapture.Render(arena.Binding.CameraRig.Output,folder+"/Ala.png");
            yield return Wait(()=>arena.EnemiesAlive>0,"Patrulla del ala");
            Assert.AreEqual(1,arena.PatrolRoom);
            Assert.AreEqual(0,world.Canonical.Completed);
            yield return new WaitForSeconds(.45f);
            VeldrathCapture.Render(arena.Binding.CameraRig.Output,folder+"/Patrulla.png");
            File.WriteAllLines(folder+"/Guardia.txt",arena.Actors.Select(a=>a.Definition.Id+" "+string.Join(",",a.Definition.Attacks.Select(x=>x.Label))));
            var attacker=arena.Actors.First();
            float offered=attacker.Definition.Attacks[0].Damage,before=arena.PlayerVitals.Health.Value;
            Assert.True(arena.PlayerVitals.ReceiveAt(new Edrath.Character.DamageHit(offered,attacker.gameObject,attacker.Vitals.Team,98765UL),Time.time+2));
            float lost=before-arena.PlayerVitals.Health.Value;
            Assert.Greater(lost,0);
            File.WriteAllText(folder+"/Damage.txt",attacker.Definition.Id+" offered="+offered+" applied="+lost);
            foreach(var enemy in arena.Actors)
              if(enemy.Definition.Id=="veldrath:lobo-corrupto"||enemy.Definition.Id=="veldrath:bestia-savia")
                Assert.True(enemy.Definition.Attacks.All(a=>a.Delivery==Edrath.Enemies.EnemyDelivery.Melee));
        }
        static bool FindSkyline(int index)=>GameObject.Find("Cuenca monumental D"+(index+1))?.GetComponent<MeshFilter>()?.sharedMesh?.vertexCount>100;
        [UnityTest,Timeout(400000)]public IEnumerator ViewRoads(){
            var threshold=Object.FindAnyObjectByType<DungeonThresholdPresentation>();
            yield return Wait(()=>threshold!=null&&threshold.Ready,"Approaches");
            var rig=world.Host.Arena.Binding.CameraRig;rig.UseFreeOrbit();
            var sectors=Object.FindObjectsByType<DungeonExteriorSector>();
            var actor=world.Host.Arena.Player;
            foreach(var e in threshold.Entries){
                var path=sectors.Single(s=>s.DungeonIndex==e.Index).WalkPoints;
                var dir=Vector3.ProjectOnPlane(e.Portal-path[0],Vector3.up).normalized;
                var prefix=folder+"/D"+(e.Index+1);
                int n=path.Length;
                File.WriteAllLines(prefix+"-points.txt",path.Select(pt=>pt.ToString("F2")));
                int at=n/4;
                actor.Teleport(path[at]+Vector3.up*.08f,Quaternion.LookRotation(dir));
                rig.SnapToTarget();rig.SetOrbitAngles(Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,14);
                for(int f=0;f<14;f++)yield return null;
                VeldrathCapture.RenderInteger(rig.Output,prefix+"-Play.png",1280,720);
                var cam=new GameObject("Survey").AddComponent<Camera>();cam.CopyFrom(rig.Output);cam.enabled=false;
                cam.transform.position=(e.Portal+path[0])*.5f+Vector3.up*76;
                cam.transform.rotation=Quaternion.LookRotation(Vector3.down,dir);
                cam.orthographic=true;cam.orthographicSize=Vector3.Distance(e.Portal,path[0])*.5f+10;
                cam.farClipPlane=220;
                bool fog=RenderSettings.fog;
                try{RenderSettings.fog=false;VeldrathCapture.Render(cam,prefix+"-Top.png",800,1200);}
                finally{RenderSettings.fog=fog;}
                cam.orthographic=false;cam.fieldOfView=50;cam.transform.position=path[0]+Vector3.up*13-dir*7;
                cam.transform.LookAt(path[n/2]);
                VeldrathCapture.Render(cam,prefix+"-Slope.png",1280,720);
                Object.Destroy(cam.gameObject);
                var logs=new List<string>();
                var side=Vector3.Cross(Vector3.up,dir);
                for(int i=0;i<n;i++){
                    string line=i+" ";
                    for(int k=-12;k<=12;k++){
                        var check=path[i]+side*k;
                        var hits=Physics.OverlapCapsule(check+Vector3.up*.75f,check+Vector3.up*1.5f,.46f,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
                        line+=hits.Any(c=>!c.transform.IsChildOf(actor.transform))?"X":".";
                    }
                    logs.Add(line);
                }
                File.WriteAllLines(prefix+"-clear.txt",logs);
            }
            File.WriteAllLines(folder+"/meshes.txt",Object.FindObjectsByType<MeshFilter>().Where(f=>f.sharedMesh&&(f.name.Contains("Road")||f.name.Contains("Trail")||f.name.Contains("Approach")||f.name.Contains("Shoulder"))).Select(f=>f.name+" "+f.sharedMesh.name+" "+f.sharedMesh.isReadable+" "+f.GetComponent<Renderer>()?.bounds));
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(folder+"/Timeline.json",JsonUtility.ToJson(new Evidence{success=false,scope="Samples retained even on failure; Result.json is the success receipt",samples=samples,measurements=measurements},true));Time.timeScale=1;driver.Move=Vector2.zero;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}
            UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;
        }
    }
}
