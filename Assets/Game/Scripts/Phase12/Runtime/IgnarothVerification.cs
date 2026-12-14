using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using Edrath.Xalkora;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Ignaroth
{
    // Explicit opt-in driver only; ordinary campaign launches never install this fixture.
    public sealed class IgnarothVerification:MonoBehaviour
    {
        [Serializable]public sealed class Outcome{public bool success;public int checks,runtimeErrors;public string error="";public List<string> passed=new List<string>();}
        public Outcome Result=new Outcome();string folder;bool native;VeldrathWorldDirector world;NivoriaFrontier north;XalkoraFrontier jungle;IgnarothFrontier fire;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-edrath-ignaroth-verify");if(i<0)return;if(i+1>=args.Length)throw new ArgumentException("Ignaroth evidence folder required");var folder=Path.GetFullPath(args[i+1]);if(Directory.Exists(folder))throw new IOException("Preserve earlier verification");Directory.CreateDirectory(folder);Bootstrap.PersistenceRootOverride=Path.Combine(folder,"Save");var g=new GameObject("IgnarothNativeVerification");DontDestroyOnLoad(g);var driver=g.AddComponent<IgnarothVerification>();driver.native=true;driver.folder=folder;}
        IEnumerator Start(){if(!native)yield break;Application.runInBackground=true;Application.targetFrameRate=60;var stack=new Stack<IEnumerator>();stack.Push(Review(folder));while(stack.Count>0){bool moved=false;object current=null;try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}catch(Exception e){Result.error=e.ToString();break;}if(!moved){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}File.WriteAllText(Path.Combine(folder,"Result.json"),JsonUtility.ToJson(Result,true));Application.Quit(Result.success&&Result.runtimeErrors==0?0:1);}
        void Check(bool value,string label){if(!value)throw new InvalidOperationException(label);Result.passed.Add(label);Result.checks++;File.WriteAllText(Path.Combine(folder,"Progress.json"),JsonUtility.ToJson(Result,true));}
        void ErrorLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)Result.runtimeErrors++;}
        IEnumerator Wait(Func<bool> condition,string label){float until=Time.realtimeSinceStartup+240;while(!condition()){if(Time.realtimeSinceStartup>until)throw new TimeoutException(label);yield return null;}}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();north=Object.FindAnyObjectByType<NivoriaFrontier>();jungle=Object.FindAnyObjectByType<XalkoraFrontier>();fire=Object.FindAnyObjectByType<IgnarothFrontier>();return world!=null&&world.Ready&&north!=null&&north.Ready&&jungle!=null&&jungle.Ready&&fire!=null&&fire.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative regional services");world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        void Use(Vector3 p){world.Host.Arena.Player.Teleport(p,Quaternion.identity);Physics.SyncTransforms();Check(world.Interact(),"Existing E interaction at "+p);}
        IEnumerator Shot(string name){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,Path.Combine(folder,name+".png"));}
        IEnumerator Walk(Vector3 p){var actor=world.Host.Arena.Player;yield return NivoriaSpatialRoutes.Traverse(()=>actor.transform.position,(axis,dt)=>actor.Step(axis,dt),p);Check(Vector3.ProjectOnPlane(actor.transform.position-p,Vector3.up).magnitude<1.5f,"Real motor arrival "+p);}
        IEnumerator ReviewDungeon(int id)
        {
            Check(fire.ActiveDungeon==id,"Campaign dungeon entry "+id);
            var view=fire.DungeonView(id);
            Check(view!=null&&view.transform.Find("Suelo continuo de la mazmorra")!=null,
                "Authored interior floor "+id);
            yield return Shot("Dungeon-"+id+"-Entry");
            float heat=fire.Heat,clock=view.Clock;
            Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);
            Check(view.Clock==clock&&fire.Heat==heat,"Interior pause freezes environment "+id);
            Time.timeScale=1;
            for(int station=0;station<3;station++)
            {
                if(id==2)
                {
                    var source=IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Source(id)-Vector3.forward*2;
                    yield return Walk(source);
                    Check(world.Interact()&&fire.CarryingForgeEnergy,"Forge energy acquired");
                }
                var target=IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Station(id,station)-Vector3.forward*2;
                yield return Walk(target);
                if(id==2)yield return Wait(()=>view.Clock%10>=3.2f,"Forge cooling window");
                Check(world.Interact(),"Interior mechanism E interaction "+id+"-"+station);
                Check((fire.DungeonMechanisms(id)&(1<<station))!=0,"Interior mechanism committed "+id+"-"+station);
                yield return null;
                yield return Shot("Dungeon-"+id+"-Mechanism-"+station);
            }
            Check(fire.DungeonMechanisms(id)==7,"Interior final passages unlocked "+id);
            for(int room=1;room<IgnarothDungeonLayout.Rooms[id].Length;room++)
            {
                var chamber=IgnarothDungeonLayout.Rooms[id][room];
                var centre=IgnarothDungeonLayout.Ground(id,chamber.Centre-Vector3.forward*(chamber.Bounds.height*.5f-4));
                yield return Walk(IgnarothDungeonLayout.Origin(id)+centre);
                var player=world.Host.Arena.Player;
                player.Teleport(player.transform.position,Quaternion.identity);
                yield return Shot("Dungeon-"+id+"-Room-"+room);
            }
            var rest=IgnarothDungeonLayout.Origin(id)+IgnarothDungeonLayout.Ground(id,new Vector3(-5,0,1));
            yield return Walk(rest);
            Check(world.Interact(),"Dungeon rest and atomic save "+id);
            var saved=world.Host.Saves.Load();
            Check(saved.Success&&saved.Data.ignaroth.Dungeon==id
                &&saved.Data.ignaroth.MechanismMask(id)==7,"Interior save readback "+id);
            if(id==0)
            {
                Check(Bootstrap.Instance.Scenes.TryLoadMenu(),"Menu from dungeon checkpoint");
                yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Dungeon menu ready");
                Check(Bootstrap.Instance.ContinueCampaign(),"Continue an interior checkpoint");
                yield return Ready();
                yield return Wait(()=>fire.ActiveDungeon==id&&fire.DungeonView(id)!=null,"Restored interior owner");
                Check(fire.DungeonMechanisms(id)==7,"Mechanisms survive interior reload");
            }
            yield return Walk(IgnarothDungeonLayout.Entry(id)+Vector3.forward*2);
            Check(world.Interact()&&fire.ActiveDungeon<0,"Dungeon exit returns to its exterior "+id);
            Check(Vector3.Distance(world.Host.Arena.Player.transform.position,
                IgnarothLayout.Origin+IgnarothLayout.Mouth(id))<4,"Matching exterior threshold "+id);
        }
        public IEnumerator Review(string output)
        {
            folder=output;Directory.CreateDirectory(folder);Application.logMessageReceived+=ErrorLog;
            try{
                yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot menu");Check(Bootstrap.Instance.BeginCampaign(),"Normal campaign entry");yield return Ready();
                var bag=world.Host.Actor.Session;var facts=world.Canonical.Facts;facts.EnableRegionalCampaign();for(int i=0;i<3;i++){facts.Regional.clearedEncounters[i]=facts.Regional.mechanismProgress[i]=3;}facts.Regional.airflowMask=5;facts.Regional.airflowTouchedMask=7;facts.totemMask=7;facts.sanctuaryCleared=3;Check(bag.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}),"Isolated Savia fixture");facts.coreClaimed=true;facts.Validate();Use(north.GatePosition);yield return null;
                Check(bag.Claim("campaign:f10:frost-core",0,new[]{new ItemStack("quest.nucleus_frost",1)}),"Isolated Escarcha fixture");var saved=world.Host.CaptureSnapshot();saved.nivoria.captainDefeated=true;saved.nivoria.meltedMask=7;saved.nivoria.mirrors=16;saved.nivoria.anchorsMask=7;saved.nivoria.cryptSealMask=7;saved.nivoria.regionalSolvedMask=saved.nivoria.regionalBossMask=7;saved.nivoria.frostCoreClaimed=true;north.RestoreFrom(saved);yield return null;Use(XalkoraFrontier.Gate);yield return Wait(()=>jungle.Inside&&!north.Inside,"Xalkora ownership");yield return null;
                if (XalkoraArchipelagoLayout.Enabled)
                {
                    var landing = XalkoraRoutes.Origin + XalkoraArchipelagoLayout.Landing(0) + Vector3.up * .06f;
                    world.Host.Arena.Player.Teleport(landing, Quaternion.identity);
                    yield return null;
                    // Follow the village trail from the landing, then walk to the travel sign.
                    var trail = XalkoraArchipelagoLayout.Trail(0);
                    for (int point = 2; point < trail.Length - 1; point++)
                        yield return Walk(XalkoraRoutes.Origin + trail[point]);
                    yield return Walk(IgnarothFrontier.Gate);
                }
                Check(world.Interact(), "Use Ignaroth gate after walking from Xalkora");yield return null;Check(!fire.Inside,"No entry without Germination core");
                Check(bag.Claim(IgnarothRules.RequiredClaim,0,new[]{new ItemStack("quest.nucleus_germination",1)}),"Isolated completed F11 core fixture");saved=world.Host.CaptureSnapshot();var s=saved.inventory.xalkora;s.visited=s.inside=s.coreClaimed=true;s.dungeon=-1;s.checkpoint=s.dock=0;s.solvedMask=s.bossMask=15;s.baitMask=s.acidMask=s.dreamMask=s.templeMask=7;s.Validate(true);jungle.RestoreFrom(saved);yield return null;yield return null;Use(IgnarothFrontier.Gate);yield return Wait(()=>fire.Inside&&!jungle.Inside,"One regional owner at Ignaroth arrival");Check(bag.Continent==4,"Existing inventory continent 4");yield return Shot("Arrival");
                var actor=world.Host.Arena.Player;
                foreach(var kit in new[]{"Geologia","Rocas","Ruinas","Geotermia","Detalles"})
                {
                    var group=fire.Landscape.transform.Find("Conjunto - "+kit);
                    var found=new System.Collections.Generic.HashSet<string>();
                    if(group!=null) foreach(var mesh in group.GetComponentsInChildren<MeshFilter>())
                    {
                        if(mesh.sharedMesh && mesh.GetComponent<MeshRenderer>().sharedMaterial.mainTexture)
                            found.Add(mesh.sharedMesh.name);
                    }
                    Check(found.Count==4,"Four distinct textured meshes instantiated for "+kit);
                }
                var bridgeCentre=IgnarothLayout.Origin+IgnarothLayout.BastionBridgeCentre;
                var geology=fire.Landscape.transform.Find("Conjunto - Geologia");
                int groundedOutcrops=0;
                foreach(Transform outcrop in geology)
                {
                    var renderers=outcrop.GetComponentsInChildren<MeshRenderer>();
                    if(renderers.Length==0) continue;
                    var bounds=renderers[0].bounds;
                    foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    var centre=fire.Landscape.transform.InverseTransformPoint(bounds.center);
                    float lowest=IgnarothLayout.Ground(centre).y;
                    for(int sample=0;sample<16;sample++)
                    {
                        float angle=sample*Mathf.PI*2/16;
                        var offset=new Vector3(Mathf.Cos(angle)*bounds.extents.x,0,
                            Mathf.Sin(angle)*bounds.extents.z)*.88f;
                        lowest=Mathf.Min(lowest,IgnarothLayout.Ground(centre+offset).y);
                    }
                    Check(bounds.min.y-fire.Landscape.transform.position.y<=lowest+.12f,
                        "Outcrop seated against downhill ground "+outcrop.name);
                    groundedOutcrops++;
                }
                Check(groundedOutcrops==8,"Eight large outcrops checked at their footprint");
                Check(Physics.Raycast(bridgeCentre+Vector3.up*15,Vector3.down,out var deckHit,25)
                    && deckHit.collider.name=="Puente de los baluartes","Physical bridge spans the eastern rift");
                Check(deckHit.point.y-IgnarothLayout.Height(IgnarothLayout.BastionBridgeCentre.x,
                    IgnarothLayout.BastionBridgeCentre.z)>4,"Lava gorge below the walking deck");
                for(int route=0;route<IgnarothLayout.Routes.Length;route++){
                    var points=IgnarothLayout.Routes[route];actor.Teleport(IgnarothLayout.Origin+IgnarothLayout.Ground(IgnarothLayout.FromUV(points[0])),Quaternion.identity);yield return null;
                    for(int i=1;i<points.Length;i++)yield return Walk(IgnarothLayout.Origin+IgnarothLayout.Ground(IgnarothLayout.FromUV(points[i])));
                    yield return Shot("Route-"+route);
                }
                string[] facades={"Mine","Bastion","Forge","Seal"};
                for(int id=0;id<4;id++)
                {
                    actor=world.Host.Arena.Player;
                    var facade=fire.Landscape.transform.Find("Fachada - "+facades[id]);
                    Check(facade!=null && facade.GetComponentInChildren<MeshRenderer>().bounds.size.y>9,
                        "Imported monumental exterior "+facades[id]);
                    var mouth=IgnarothLayout.Mouth(id);
                    var routeUV=IgnarothLayout.Routes[id+1];
                    var previous=IgnarothLayout.FromUV(routeUV[routeUV.Length-2]);
                    var vantage=IgnarothLayout.Ground(Vector3.MoveTowards(mouth,previous,15));
                    if(id==1)
                    {
                        // The approach to the bastion is on the bridge deck above the terrain.
                        vantage=IgnarothLayout.BastionBridgeCentre-IgnarothLayout.BastionBridgeAxis*7;
                        var deckCollider=fire.Landscape.transform.Find("Puente de los baluartes").GetComponent<Collider>();
                        var probe=new Ray(IgnarothLayout.Origin+vantage+Vector3.up*16,Vector3.down);
                        Check(deckCollider.Raycast(probe,out var surface,30),"Bastion approach capture uses walkable bridge surface");
                        vantage=surface.point-IgnarothLayout.Origin+Vector3.up*.06f;
                    }
                    var direction=Vector3.ProjectOnPlane(mouth+Vector3.forward*7-vantage,Vector3.up);
                    actor.Teleport(IgnarothLayout.Origin+vantage,Quaternion.LookRotation(direction));
                    yield return Shot("Approach-"+id);
                    Use(IgnarothLayout.Origin+mouth);
                    yield return ReviewDungeon(id);
                    yield return Shot("Entrance-"+id);
                }
                Check(fire.CaptureState().discoveredMask==15,"Four examined exteriors persisted in facts");
                foreach(var landmark in new[]{"Traviesa de la aproximacion minera",
                    "Aguja de obsidiana del bastion","Crisol de escoria de la forja","Diente de la caldera"})
                    Check(fire.Landscape.transform.Find(landmark)!=null,
                        "Sector approach integrated "+landmark);
                int beacons=0,crystals=0;
                foreach(Transform detail in fire.Landscape.transform)
                {
                    if(detail.name=="Baliza del sector") beacons++;
                    if(detail.name=="Cristal de obsidiana") crystals++;
                }
                Check(beacons==4,"Four decorated approach beacons");
                Check(crystals>=12,"Obsidian clusters integrated outside the paths");
                int pools=0,fissures=0;
                bool lavaClearOfPaths=true;
                foreach(Transform patch in fire.Landscape.transform)
                {
                    if(!patch.name.StartsWith("Poza de lava ")&&!patch.name.StartsWith("Fisura de lava ")) continue;
                    if(patch.name.StartsWith("Poza de lava ")) pools++;else fissures++;
                    var mesh=patch.GetComponent<MeshFilter>().sharedMesh;
                    var vertices=mesh.vertices;
                    var colors=mesh.colors;
                    for(int vertex=0;vertex<vertices.Length;vertex++)
                        if(colors[vertex].b>.01f && IgnarothLayout.RoadDistance(vertices[vertex])<5)
                            lavaClearOfPaths=false;
                }
                Check(pools==8&&fissures>=14,"Eight lava pools and regional fissures integrated");
                Check(lavaClearOfPaths,"Molten patch vertices preserve the walking corridors");
                Check(fire.Landscape.transform.Find("Volcan de la Caldera")!=null
                    &&fire.Landscape.transform.Find("Cono de escoria central")!=null,"Two volcanic landforms integrated");
                for(int river=0;river<2;river++)
                {
                    var ribbon=fire.Landscape.transform.Find("Rio de lava "+river);
                    Check(ribbon!=null&&ribbon.GetComponent<MeshFilter>().sharedMesh.vertexCount==1089
                        &&ribbon.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BasaltDetail")!=null,
                        "Textured lava channel "+river);
                }
                actor=world.Host.Arena.Player;
                var volcanoView=IgnarothLayout.Ground(new Vector3(95,0,315));
                actor.Teleport(IgnarothLayout.Origin+volcanoView,
                    Quaternion.LookRotation(new Vector3(37,0,75)));
                yield return Shot("Volcano");
                var riverView=IgnarothLayout.Ground(new Vector3(142,0,264));
                actor.Teleport(IgnarothLayout.Origin+riverView,
                    Quaternion.LookRotation(new Vector3(14,0,30)));
                yield return Shot("LavaRiver");
                var fields=IgnarothLayout.Ground(new Vector3(-8,0,48));
                actor.Teleport(IgnarothLayout.Origin+fields,Quaternion.identity);
                yield return Shot("LavaFields");
                actor.Teleport(IgnarothLayout.Origin+IgnarothLayout.Ground(IgnarothLayout.Refuge-Vector3.forward*31),Quaternion.identity);
                yield return Shot("CityGate");
                var yard=IgnarothLayout.Ground(IgnarothLayout.Refuge+new Vector3(8,0,-10));
                actor.Teleport(IgnarothLayout.Origin+yard,Quaternion.LookRotation(new Vector3(12,0,6)));
                yield return Shot("Workshop");
                actor.Teleport(IgnarothLayout.Origin+IgnarothLayout.Vent(0),Quaternion.identity);float health=world.Host.Arena.PlayerVitals.Health.Value;yield return new WaitForSeconds(1.2f);Check(fire.Heat>0&&world.Host.Arena.PlayerVitals.Health.Value<health,"Visible vent adds heat and damage");yield return Shot("ThermalVent");float heat=fire.Heat,clock=fire.Landscape.Clock;health=world.Host.Arena.PlayerVitals.Health.Value;Time.timeScale=0;yield return new WaitForSecondsRealtime(.2f);Check(fire.Heat==heat&&fire.Landscape.Clock==clock&&world.Host.Arena.PlayerVitals.Health.Value==health,"Pause freezes heat damage and lava clock");Time.timeScale=1;
                actor.Teleport(IgnarothFrontier.Refuge,Quaternion.identity);yield return null;Check(fire.SaveRefuge(),"Checkpoint uses existing atomic save");Check(fire.Heat==0&&world.Host.Saves.Load().Success,"Cooling and atomic readback");yield return Shot("Refuge");
                actor.Teleport(IgnarothLayout.Origin+IgnarothLayout.Vent(0),Quaternion.identity);world.Host.Arena.PlayerVitals.ApplyInternalDamage(99999,Time.time);yield return null;heat=fire.Heat;clock=fire.Landscape.Clock;yield return new WaitForSecondsRealtime(.2f);Check(fire.Heat==heat&&fire.Landscape.Clock==clock,"Death stops environment effects and heat");
                Check(Bootstrap.Instance.Scenes.TryLoadMenu(),"Return to existing menu");yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Menu ready");Check(Bootstrap.Instance.ContinueCampaign(),"Normal Continue");yield return Ready();yield return Wait(()=>fire.Inside&&Vector3.Distance(world.Host.Arena.Player.transform.position,IgnarothFrontier.Refuge)<1,"Restored Ignaroth checkpoint");Check(fire.CaptureState().discoveredMask==15&&!north.Inside&&!jungle.Inside,"Progress preserved with single location owner");
                Use(IgnarothFrontier.Entry);yield return Wait(()=>!fire.Inside&&jungle.Inside&&Vector3.Distance(world.Host.Arena.Player.transform.position,IgnarothFrontier.Gate+Vector3.right*3)<1,"Return to same Xalkora campaign");Check(world.Host.Actor.Session.HasClaimed(IgnarothRules.RequiredClaim),"F11 earned core retained");Use(IgnarothFrontier.Gate);yield return Wait(()=>fire.Inside,"Ignaroth revisit");Check(fire.CaptureState().discoveredMask==15,"Revisit preserves discovery");Check(Result.runtimeErrors==0,"No runtime error logs");Result.success=true;File.WriteAllText(Path.Combine(folder,"Result.json"),JsonUtility.ToJson(Result,true));
            }finally{Time.timeScale=1;Application.logMessageReceived-=ErrorLog;}
        }
    }
}
