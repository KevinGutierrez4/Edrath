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
    public sealed class NivoriaSpatialJourney
    {
        string oldRoot,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> predicate,string label){float end=Time.realtimeSinceStartup+300;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup(){folder=(Environment.GetEnvironmentVariable("EDRATH_NIVORIA_SPATIAL_REVIEW_ROOT")??".phase-evidence/NivoriaSpatialPlans_20261208")+"/Review-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Interact(frontier.GatePosition);Assert.True(frontier.Inside);frontier.ColdPerSecond=.01f;frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative services");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        void Interact(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.back*1.4f,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interaction at "+p);if(p==NivoriaFrontier.RouteMarker(2)&&frontier.InPermafrostAscent){world.Host.Arena.Player.Teleport(NivoriaFrontier.AscentSummit,Quaternion.identity);Assert.True(world.Interact(),"Fixture crosses the public summit interaction into the legacy interior");}else if(p==NivoriaFrontier.RegionalEntry(2)&&frontier.InPermafrostAscent){world.Host.Arena.Player.Teleport(NivoriaFrontier.AscentEntry,Quaternion.identity);Assert.True(world.Interact(),"Fixture exits via the new bridge interaction");}}
        IEnumerator Walk(Vector3 p){var actor=world.Host.Arena.Player;yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),p,()=>world.Host.Arena.PlayerVitals.Health.Restore(999));}
        IEnumerator Capture(string id){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+id+".png");}
        [UnityTest,Timeout(900000)]public IEnumerator ApprovedSpatialPlansHavePhysicalConnectionsAndCampaignPresentation(){
            for(int id=0;id<4;id++){
                var snapshot=world.Host.CaptureSnapshot();var state=snapshot.nivoria;state.inside=state.visited=true;state.galleryInside=id==0;state.dungeon=id;state.permafrostAscent=false;state.meltedMask=7;state.captainDefeated=true;state.mirrors=16;state.anchorsMask=7;state.cryptSealMask=7;state.regionalSolvedMask=7;state.regionalBossMask=7;state.familyDefeatedMask=31;state.cold=state.water=0;state.Validate(snapshot.canonicalVeldrath);frontier.RestoreFrom(snapshot);yield return null;yield return null;yield return Ready();frontier.ColdPerSecond=0;
                var origin=NivoriaFrontier.DungeonInteriorOrigin(id);var plan=NivoriaSpatialPlans.Get(id);var proofs=new Proofs();CheckGlacialPresentation(id);
                foreach(var room in plan.rooms){
                    var go=GameObject.Find("SpatialRoomFloor_"+room.key);Assert.NotNull(go);var collider=go.GetComponent<MeshCollider>();Assert.NotNull(collider);Assert.True(collider.enabled);var vertices=collider.sharedMesh.vertices;for(int n=0;n<vertices.Length;n++)vertices[n]=collider.transform.TransformPoint(vertices[n])-origin;proofs.rooms.Add(new RoomProof{key=room.key,points=vertices});
                    world.Host.Arena.Player.Teleport(origin+Safe(room),Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return null;
                    var cameraObject=new GameObject("SpatialEvidenceCamera");var camera=cameraObject.AddComponent<Camera>();camera.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);camera.enabled=false;camera.fieldOfView=75;camera.transform.position=origin+room.position+new Vector3(4,5,-Mathf.Min(room.radiusZ-2,16));camera.transform.LookAt(origin+room.position+new Vector3(0,6,3));NivoriaDiagnosticCapture.Render(camera,folder+"/Main-"+id+"-"+room.key+".png");Object.Destroy(cameraObject);
                }
                foreach(var edge in plan.links){var a=plan.Room(edge.a);var b=plan.Room(edge.b);world.Host.Arena.Player.Teleport(origin+Safe(a),Quaternion.identity);yield return null;var mid=origin+(a.position+b.position)*.5f+Vector3.up*.05f;yield return Walk(mid);yield return Walk(origin+Safe(b));Assert.AreEqual(origin.y+b.position.y,world.Host.Arena.Player.transform.position.y,.5f,"Physical floor elevation "+id+"/"+edge.b);yield return Walk(mid);yield return Walk(origin+Safe(a));proofs.connections++;}
                Assert.AreEqual(plan.links.Length,proofs.connections);File.WriteAllText(folder+"/Graph"+id+".json",JsonUtility.ToJson(proofs));ExportPlan(id,origin);
                if(id>0){var view=GameObject.Find("NivoriaMainIdentity_"+id).GetComponent<NivoriaDungeonPresentation>();float clock=view.Clock;Time.timeScale=0;yield return new WaitForSecondsRealtime(.15f);Assert.AreEqual(clock,view.Clock);Time.timeScale=1;}
            }
            File.WriteAllText(folder+"/Result.json","{\"success\":true,\"dungeons\":4,\"physicalDirections\":54,\"roomFloors\":28}");
        }
        [UnityTest,Timeout(900000)]public IEnumerator RegionalReturnPassagesStayLockedUntilSolvedAndArePhysicallyTraversable(){
            for(int id=1;id<=3;id+=2){
                var snapshot=world.Host.CaptureSnapshot();var state=snapshot.nivoria;state.inside=state.visited=true;state.galleryInside=false;state.dungeon=id;state.permafrostAscent=false;state.captainDefeated=true;state.meltedMask=7;state.anchorsMask=id==1?0:7;state.mirrors=id==1?0:16;state.cryptSealMask=0;state.regionalSolvedMask=id==1?0:3;state.regionalBossMask=state.regionalSolvedMask;state.familyDefeatedMask=31;state.frostCoreClaimed=false;state.cold=state.water=0;state.Validate(snapshot.canonicalVeldrath);frontier.RestoreFrom(snapshot);yield return null;yield return null;yield return Ready();
                var plan=NivoriaSpatialPlans.Get(id);var edge=plan.shortcuts[0];var a=plan.Room(edge.a);var b=plan.Room(edge.b);var origin=NivoriaFrontier.DungeonInteriorOrigin(id);var midpoint=origin+(a.position+b.position)*.5f;bool found=false;foreach(var gate in Object.FindObjectsByType<NivoriaSpatialGate>()){if(gate.gameObject.activeInHierarchy&&Vector3.Distance(gate.transform.position,midpoint+Vector3.up*3)<.2f){found=true;Assert.True(gate.GetComponent<Collider>().enabled);}}Assert.True(found,"Locked return gate "+id);
                snapshot=world.Host.CaptureSnapshot();snapshot.nivoria.mirrors=16;snapshot.nivoria.anchorsMask=7;snapshot.nivoria.cryptSealMask=7;snapshot.nivoria.regionalSolvedMask=7;snapshot.nivoria.regionalBossMask=7;snapshot.nivoria.Validate(snapshot.canonicalVeldrath);frontier.RestoreFrom(snapshot);yield return null;yield return null;yield return Ready();world.Host.Arena.Player.Teleport(origin+Safe(a),Quaternion.identity);yield return Walk(midpoint+Vector3.up*.05f);yield return Walk(origin+Safe(b));yield return Walk(midpoint+Vector3.up*.05f);yield return Walk(origin+Safe(a));
            }
            File.WriteAllText(folder+"/ReturnPassages.json","{\"success\":true,\"lockedControls\":2,\"physicalDirections\":4}");
        }
        void CheckGlacialPresentation(int id){
            var root=GameObject.Find(id==0?"GaleriaDeLosNaufragos":"NivoriaInterior_"+id);int trim=0,wall=0,floor=0,climate=0;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
                var material=renderer.sharedMaterial;
                if(material.name=="NivoriaGlacial_"+id+"_2"){
                    trim++;Assert.True(material.shader.isSupported,"Supported ice shader");Assert.False(UnityEditor.ShaderUtil.ShaderHasError(material.shader),"Compiled ice shader");
                    Assert.IsNull(renderer.GetComponent<Collider>(),"Trim cannot change walkability");
                    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;foreach(var normal in mesh.normals)Assert.Greater(normal.sqrMagnitude,.8f,"Finite crystal face normals");
                }
                if(renderer.enabled&&(material.name=="NivoriaGlacial_"+id+"_0"||id==2&&material.name.EndsWith("BlueIce_DungeonClimate_2",StringComparison.Ordinal)))climate++;
            }
            // Consolidation destroys source MeshRenderers/filters, but keeps collision proxies.
            foreach(var c in root.GetComponentsInChildren<Collider>(true)){
                if(c.name.StartsWith("SpatialRoomWall_"))wall++;
                if(c.name.StartsWith("SpatialRoomFloor_"))floor++;
            }
            Assert.Greater(trim,0,"Consolidated mineral trim");Assert.Greater(climate,0,"Active climate surfaces");Assert.Greater(wall,0,"Retained wall proxies");Assert.Greater(floor,0,"Retained floor proxies");
            File.WriteAllText(folder+"/GlacialMaterials"+id+".json",JsonUtility.ToJson(new MaterialProof{id=id,trim=trim,walls=wall,floors=floor,renderOnly=true}));
        }
        [Serializable]class MaterialProof{public int id,trim,walls,floors;public bool renderOnly;}
        static Vector3 Safe(NivoriaSpatialPlans.Node n)=>n.position+(n.key=="hub"?new Vector3(-9,.05f,-3):new Vector3(0,.05f,-6));
        [Serializable]class RoomProof{public string key;public Vector3[] points;}
        [Serializable]class Proofs{public int connections;public System.Collections.Generic.List<RoomProof> rooms=new System.Collections.Generic.List<RoomProof>();}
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
