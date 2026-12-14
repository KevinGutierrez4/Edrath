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
    public sealed class ExteriorIntegrationApproachJourney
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
            folder="Docs/Phase9/ExteriorIntegration_20261206_01/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");
            Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==PhaseSevenScenes.Reference&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative campaign world");
            world.Canonical.AutomaticEncounters=false;world.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
            yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Input released");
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
                finish.SetDetailed(true);for(int n=0;n<12;n++)yield return null;Assert.IsTrue(site.Visual.gameObject.activeSelf);Assert.That(site.OldSigns.All(g=>!g.activeSelf),Is.True);Assert.That(Vector3.Distance(site.Label.transform.position,site.LabelPosition),Is.LessThan(.01f));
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
                var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(index));Assert.IsTrue(world.TryRest(rest,out var error),error);Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);
            }
            File.WriteAllText(folder+"/Result.json",JsonUtility.ToJson(new Evidence{success=true,scope="Fresh campaign; four full authored approach lengths walked by real motor after setup teleports, no automatic encounters; original rest/save, pause and frame fallback. Offscreen game camera evidence. Frame intervals are Editor batch observations, not standalone GPU/60fps certification. Door travel covered separately by ExteriorPlacesTravelJourney.",samples=samples,measurements=measurements},true));
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(folder+"/Timeline.json",JsonUtility.ToJson(new Evidence{success=false,scope="Samples retained even on failure; Result.json is the success receipt",samples=samples,measurements=measurements},true));Time.timeScale=1;driver.Move=Vector2.zero;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu cleanup");}
            UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;
        }
    }
}
