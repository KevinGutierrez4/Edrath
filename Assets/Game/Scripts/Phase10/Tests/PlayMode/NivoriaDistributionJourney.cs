using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaDistributionJourney
    {
        string oldRoot,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> predicate,string label){float end=Time.realtimeSinceStartup+300;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup(){folder=".phase-evidence/NivoriaSpatialPlans_20261208/WalkReview-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Interact(frontier.GatePosition);Assert.True(frontier.Inside);frontier.ColdPerSecond=.01f;frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative services");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        void Interact(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.back*1.4f,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interaction at "+p);if(p==NivoriaFrontier.RouteMarker(2)&&frontier.InPermafrostAscent){world.Host.Arena.Player.Teleport(NivoriaFrontier.AscentSummit,Quaternion.identity);Assert.True(world.Interact(),"Fixture crosses the public summit interaction into the legacy interior");}else if(p==NivoriaFrontier.RegionalEntry(2)&&frontier.InPermafrostAscent){world.Host.Arena.Player.Teleport(NivoriaFrontier.AscentEntry,Quaternion.identity);Assert.True(world.Interact(),"Fixture exits via the new bridge interaction");}}
        IEnumerator Walk(Vector3 p){var actor=world.Host.Arena.Player;yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),p,()=>world.Host.Arena.PlayerVitals.Health.Restore(999));}
        IEnumerator Capture(string id){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+id+".png");}
        [UnityTest,Timeout(900000)]public IEnumerator DistinctMainCirculationIsWalkableInTheCumulativeCampaign(){
            for(int id=0;id<4;id++){
                var snapshot=world.Host.CaptureSnapshot();var state=snapshot.nivoria;state.inside=state.visited=true;state.galleryInside=id==0;state.dungeon=id;state.permafrostAscent=false;state.meltedMask=7;state.captainDefeated=true;state.mirrors=16;state.anchorsMask=7;state.cryptSealMask=7;state.familyDefeatedMask=31;state.regionalSolvedMask=7;state.regionalBossMask=7;state.cold=0;state.water=0;state.Validate(snapshot.canonicalVeldrath);frontier.RestoreFrom(snapshot);yield return null;yield return null;
                yield return Ready();frontier.ColdPerSecond=0;var origin=NivoriaFrontier.DungeonInteriorOrigin(id);var plan=NivoriaSpatialPlans.Get(id);world.Host.Arena.Player.Teleport(origin+NivoriaSpatialPlans.Entry(id),Quaternion.identity);
                var route=new System.Collections.Generic.List<Vector3>();foreach(var room in plan.rooms)route.Add(room.position+(room.key=="hub"?new Vector3(-9,.05f,-3):new Vector3(0,.05f,-6)));
                for(int n=0;n<route.Count;n++){yield return Walk(origin+route[n]);Assert.Greater(world.Host.Arena.Player.transform.position.y,origin.y+plan.MinimumY-.5f,"Continuous supported floor "+id+"/"+n);}
                route.Reverse();foreach(var point in route)yield return Walk(origin+point);yield return Walk(origin+NivoriaSpatialPlans.Entry(id));var path=route.ToArray();
                ExportPlan(id,origin);
                File.WriteAllText(folder+"/MainRoute"+id+".json",JsonUtility.ToJson(new RouteProof{id=id,points=path,walkedBothDirections=true}));
            }
        }
        void ExportPlan(int id,Vector3 origin){
            var root=GameObject.Find(id==0?"GaleriaDeLosNaufragos":"NivoriaInterior_"+id);var plan=new Plan();
            foreach(var c in root.GetComponentsInChildren<Collider>()){
                if(!c.enabled||c.isTrigger||c.bounds.min.y>origin.y+4)continue;
                var piece=new PlanPiece{name=c.name,floor=c.bounds.size.y<3.3f&&!c.name.Contains("Drum")};
                if(c is BoxCollider box){var half=box.size*.5f;piece.points=new[]{new Vector3(-half.x,0,-half.z),new Vector3(half.x,0,-half.z),new Vector3(half.x,0,half.z),new Vector3(-half.x,0,half.z)};for(int n=0;n<4;n++)piece.points[n]=box.transform.TransformPoint(piece.points[n]+box.center)-origin;}
                else if(c is MeshCollider mesh&&piece.floor){var points=mesh.sharedMesh.vertices;var triangles=mesh.sharedMesh.triangles;piece.points=new Vector3[triangles.Length];for(int n=0;n<triangles.Length;n++)piece.points[n]=mesh.transform.TransformPoint(points[triangles[n]])-origin;piece.triangles=true;}
                else{var min=c.bounds.min-origin;var max=c.bounds.max-origin;piece.points=new[]{min,new Vector3(max.x,0,min.z),max,new Vector3(min.x,0,max.z)};}
                plan.pieces.Add(piece);
            }
            File.WriteAllText(folder+"/PlanGeometry"+id+".json",JsonUtility.ToJson(plan));
        }
        [System.Serializable]class Plan{public System.Collections.Generic.List<PlanPiece> pieces=new System.Collections.Generic.List<PlanPiece>();}
        [System.Serializable]class PlanPiece{public string name;public bool floor,triangles;public Vector3[] points;}
        [System.Serializable]class RouteProof{public int id;public Vector3[] points;public bool walkedBothDirections;}
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
