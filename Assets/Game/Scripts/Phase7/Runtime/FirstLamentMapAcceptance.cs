using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Core;
using Edrath.SceneFlow;
using Edrath.UI;
using Edrath.InputSystem;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Opt-in isolated acceptance fixture. Normal campaign never installs this driver.
    public sealed class FirstLamentMapAcceptance
    {
        readonly string folder; readonly Action<bool,string> check;
        [Serializable]sealed class HelpReadback{public string text;public float preferredHeight,availableHeight,panelWidth,panelHeight;}
        public FirstLamentMapAcceptance(string output,Action<bool,string> assertion){folder=output;check=assertion;Directory.CreateDirectory(folder);}
        void Require(bool ok,string label){check(ok,label);if(!ok)throw new InvalidOperationException(label);}
        IEnumerator Wait(Func<bool> ready,string label){float end=Time.realtimeSinceStartup+120;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        VeldrathWorldDirector world;
        sealed class IdleDriver:IGameplayInputSource {public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        readonly IdleDriver driver=new IdleDriver();
        static Rect UiBounds(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return Rect.MinMaxRect(corners.Min(p=>p.x),corners.Min(p=>p.y),corners.Max(p=>p.x),corners.Max(p=>p.y));}
        string routeBlock;
        bool RouteClear(Vector3[] corners)
        {
            routeBlock=null;var actor=world.Host.Arena.Player;
            for(int i=1;i<corners.Length;i++)
            {
                var delta=Vector3.ProjectOnPlane(corners[i]-corners[i-1],Vector3.up);if(delta.magnitude<.01f)continue;
                foreach(var hit in Physics.CapsuleCastAll(corners[i-1]+Vector3.up*.45f,corners[i-1]+Vector3.up*1.35f,actor.Settings.Radius-.02f,delta.normalized,delta.magnitude,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore))
                    if(!Edrath.Weapons.WeaponCollisionQueries.IsOwner(hit.collider,actor.gameObject)&&Edrath.Weapons.WeaponCollisionQueries.Receiver(hit.collider)==null){routeBlock=hit.collider.name;return false;}
            }
            return true;
        }
        IEnumerator World(string path)
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.gameObject.scene.path==path&&!Bootstrap.Instance.Scenes.IsLoading;},path);world.Canonical.AutomaticEncounters=false;
            File.AppendAllText(folder+"/FocusSetup.txt",path+" before suspension="+world.Host.Arena.Player.InputSuspended+" timeScale="+Time.timeScale+"\n");
            var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);
            Require(!world.Host.Arena.Player.InputSuspended,"Diagnostic driver resumed after scene focus "+path);
        }
        IEnumerator Walk(Vector3 destination)
        {
            var actor=world.Host.Arena.Player;var path=new NavMeshPath();
            bool sawBlocked=false;
            yield return Wait(()=>{bool navigable=NavMesh.CalculatePath(actor.transform.position,destination,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0&&Vector3.Distance(path.corners.Last(),destination)<1;bool clear=navigable&&RouteClear(path.corners);if(navigable&&!clear&&!sawBlocked){sawBlocked=true;File.AppendAllText(folder+"/NavigationReadiness.txt",destination+" waits for carved route around "+routeBlock+"\n");}return clear;},"Physically clear navigable destination "+destination);
            bool enabled=actor.enabled;actor.enabled=false;
            try
            {
                int budget=Mathf.CeilToInt(path.corners.Zip(path.corners.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum()/actor.Settings.MoveSpeed*100)+300;int step=0;
                foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-actor.transform.position,Vector3.up).magnitude>.35f&&budget-->0)
                {var d=corner-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1/60f);if(step++%3==0)yield return null;}
                actor.Step(Vector2.zero,1/60f);Require(budget>0&&Vector3.ProjectOnPlane(destination-actor.transform.position,Vector3.up).magnitude<.8f,"Real motor reaches "+destination+" actual "+actor.transform.position);Require(actor.transform.position.y>-.1f&&actor.transform.position.y<.3f,"Original floor supports actor");
            }
            finally{actor.enabled=enabled;}
        }
        public IEnumerator Run(bool newCampaign,bool profile)
        {
            yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Dungeon menu");
            Require(Bootstrap.Instance.BeginCampaign(),"Fresh isolated campaign for dungeon comparison");yield return World(PhaseSevenScenes.Reference);
            Require(Object.FindAnyObjectByType<FirstLamentMapIntegration>()==null,"Collection absent from exterior");
            var exteriorAmbient=RenderSettings.ambientLight;var exteriorFog=RenderSettings.fogColor;
            yield return FirstLamentExteriorAcceptance.Run(world,folder,check);
            var legacy=Object.FindAnyObjectByType<StudioEnvironmentIntegration>();Require(legacy!=null&&legacy.Placements.Length==100&&legacy.Bridges.Length==6,"Previous exterior collection retained");
            yield return Wait(()=>world.Canonical.RegionalEntrancesReady,"Regional entrances");
            world.Host.Arena.Player.Teleport(world.Canonical.RegionalEntrancePosition(0)+Vector3.back*1.4f+Vector3.up*.04f,Quaternion.identity);yield return null;
            Require(world.Canonical.InteractSpecial(),"Actual exterior entrance enters first dungeon");yield return World(PhaseSevenScenes.FirstLament);
            Require(world.Canonical.LocalDungeonIndex==0,"First dungeon active through campaign loader");
            var state=Object.FindAnyObjectByType<FirstLamentMapIntegration>();Require(state!=null&&state.Placements.Length==33,"33 collection pieces inside first dungeon");Require(state.Placements.Select(p=>p.PartId).Distinct().Count()==33&&state.Placements.Sum(p=>p.Triangles)==884932,"All source parts once, unchanged triangles");
            var roomArt=Object.FindAnyObjectByType<FirstLamentRoomArt>();
            if(roomArt!=null)
            {
                yield return Wait(()=>roomArt.Ready,"Room presentation binds existing UI");Require(roomArt.VisualRoot.GetComponentsInChildren<Collider>().Length==0,"Room visual finish adds no physics");
                var help=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.transform.parent.name=="DungeonHelpToggle");
                var controls=help.GetComponentInParent<Canvas>().transform.Find("Controls").gameObject;Require(!controls.activeSelf,"Controls start collapsed");help.onClick.Invoke();Require(controls.activeSelf&&!world.Host.Arena.Player.InputSuspended&&Time.timeScale>0,"Full help opens without pausing or suspending gameplay");
                Canvas.ForceUpdateCanvases();var inventory=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="OpenInventory");Require(!UiBounds(controls.GetComponent<RectTransform>()).Overlaps(UiBounds(inventory.GetComponent<RectTransform>())),"Full help does not overlap inventory launcher");var label=controls.GetComponentInChildren<UnityEngine.UI.Text>();
                File.WriteAllText(folder+"/Help-open-metrics.json",JsonUtility.ToJson(new HelpReadback{text=label.text,preferredHeight=label.preferredHeight,availableHeight=label.rectTransform.rect.height,panelWidth=controls.GetComponent<RectTransform>().rect.width,panelHeight=controls.GetComponent<RectTransform>().rect.height},true));
                Require(label.preferredHeight<=label.rectTransform.rect.height+.1f,"Every help line fits its panel");
                var helpBounds=UiBounds(controls.GetComponent<RectTransform>());var viewport=UiBounds(controls.GetComponentInParent<Canvas>().GetComponent<RectTransform>());
                Require(helpBounds.xMin>=viewport.xMin-.1f&&helpBounds.xMax<=viewport.xMax+.1f&&helpBounds.yMin>=viewport.yMin-.1f&&helpBounds.yMax<=viewport.yMax+.1f,"Full help fits actual viewport");
                if(!Application.isBatchMode){yield return VeldrathCapture.WaitForCaptureFrame();var shot=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/Help-open-window.png",shot.EncodeToPNG());Object.Destroy(shot);}
                help.onClick.Invoke();Require(!controls.activeSelf,"Help closes again");Require(roomArt.VisualRoot.GetComponentsInChildren<Light>().Count(l=>l.enabled)==3,"Native local-light budget retained");
            }
            var architecture=Object.FindAnyObjectByType<FirstLamentArchitecture>();
            void Show(bool visible){if(roomArt!=null){state.SetPresentation(true);roomArt.SetPolished(architecture!=null||visible);}else state.SetPresentation(visible);}
            var rig=world.Host.Arena.Binding.CameraRig;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;
            foreach(var p in state.Placements){Require(p.Root.activeInHierarchy&&p.Root.transform.localScale==Vector3.one,"Placed "+p.PartId);Require(p.Root.GetComponentsInChildren<MeshFilter>().All(f=>!f.sharedMesh.isReadable),"GPU-only source mesh "+p.PartId);}
            var physics=state.GetComponentsInChildren<Collider>(true);var physicsEnabled=physics.Select(c=>c.enabled).ToArray();Require(physics.Length==33,"Separate bounded solid proxies");
            // Explicit diagnostic checkpoint only; the separate complete FirstLament journey proves real combat.
            Require(world.Host.Arena.RestoreEncounterCheckpoint(1),"Diagnostic checkpoint exposes mural without claiming a combat victory");
            yield return Walk(new Vector3(-9,0,24.7f));Require(world.Canonical.InteractSpecial()&&world.Host.Panel.IsOpen,"Mural remains accessible");world.Host.Panel.Close();
            foreach(int i in new[]{0,2,1}){yield return Walk(world.Canonical.TotemPositions[i]+Vector3.back*1.3f);Require(world.Canonical.InteractSpecial(),"Totem accessible "+i);}
            Require(world.Canonical.Facts.Regional.mechanismProgress[0]==3,"Unchanged I III II puzzle opens original gate");
            yield return Walk(new Vector3(-20,0,33.3f));Require(world.Canonical.InteractSpecial(),"Original secret chest accessible");
            yield return Walk(new Vector3(0,0,53));yield return Walk(new Vector3(0,0,77));yield return Walk(new Vector3(0,0,96));
            var viewGo=new GameObject("Interior evidence camera");var view=viewGo.AddComponent<Camera>();view.enabled=false;view.fieldOfView=55;view.nearClipPlane=.05f;view.farClipPlane=180;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.10f,.13f,.11f);
            try
            {
                foreach(var site in new[]{("Entry",6f,"FLP_09"),("Mural",29f,"FLP_01"),("Sap",59f,"FLP_08"),("Guardian",96f,"FLP_12")})
                {
                    var actor=world.Host.Arena.Player;actor.Teleport(new Vector3(0,.04f,site.Item2),Quaternion.identity);var p=state.Placements.Single(x=>x.PartId==site.Item3);var delta=p.Root.transform.position-actor.transform.position;
                    rig.UseFreeOrbit();rig.SetOrbitAngles(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,22);yield return null;yield return null;
                    var center=new Vector3(0,0,site.Item2);view.transform.position=center+new Vector3(19,20,-24);view.transform.LookAt(center);
                    foreach(bool visible in architecture!=null?new[]{true}:new[]{false,true}){Show(visible);yield return null;VeldrathCapture.Render(view,folder+"/"+site.Item1+(visible?"-overview-after":"-overview-before")+".png",1600,900);VeldrathCapture.Render(rig.Output,folder+"/"+site.Item1+(visible?"-game-after":"-game-before")+".png");}
                    Show(true);Require(physics.Select((c,i)=>c.enabled==physicsEnabled[i]).All(v=>v),"Visual comparison preserves collisions "+site.Item1);Require(rig.Output.enabled,"Production camera renders "+site.Item1);
                    if(!Application.isBatchMode){yield return VeldrathCapture.WaitForCaptureFrame();var window=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/"+site.Item1+"-window.png",window.EncodeToPNG());Object.Destroy(window);}
                    if(site.Item1=="Mural")foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(rig.Output,folder+"/Mural-"+size.x+"x"+size.y+".png",size.x,size.y);
                    if(profile){int cap=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;try{foreach(bool visible in architecture!=null?new[]{true}:new[]{false,true}){Show(visible);string output=folder+"/Perf-"+site.Item1+(visible?"-after":"-before");Directory.CreateDirectory(output);var probe=world.gameObject.AddComponent<RegionalPerformanceProbe>();probe.Begin(output,architecture!=null?"New architecture only; not a before/after comparison; cap=-1 vsync=0":"Interior: same camera/colliders; room finish if present, otherwise collection="+visible+"; cap=-1 vsync=0");yield return Wait(()=>probe.Done,"Interior windows");Object.Destroy(probe);}}finally{Application.targetFrameRate=cap;QualitySettings.vSyncCount=vsync;Show(true);}}
                }
                if(roomArt!=null)
                {
                    var actor=world.Host.Arena.Player;actor.Teleport(new Vector3(-8.5f,.04f,26),Quaternion.identity);rig.UseFreeOrbit();rig.SetOrbitAngles(-90,15);yield return null;yield return null;
                    VeldrathCapture.Render(rig.Output,folder+"/MuralRelief-game.png");
                    if(!Application.isBatchMode){yield return VeldrathCapture.WaitForCaptureFrame();var window=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(folder+"/MuralRelief-window.png",window.EncodeToPNG());Object.Destroy(window);}
                    foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(rig.Output,folder+"/MuralRelief-"+size.x+"x"+size.y+".png",size.x,size.y);
                }
            }
            finally{Show(true);Object.Destroy(viewGo);}
            if(architecture!=null)yield return new FirstLamentArchitectureAcceptance(world,folder,Require).Run();
            yield return Walk(world.RestPoints[0].transform.position);Require(world.TryRest(world.RestPoints[0],out var error),"Dungeon rest persists "+error);
            yield return Walk(world.Canonical.PortalPosition+Vector3.forward*1.2f);Require(world.Canonical.InteractSpecial(),"Return portal works");yield return World(PhaseSevenScenes.Reference);Require(Object.FindAnyObjectByType<FirstLamentMapIntegration>()==null,"Exterior still has no dungeon kit");Require(Vector4.Distance(RenderSettings.ambientLight,exteriorAmbient)<.001f&&Vector4.Distance(RenderSettings.fogColor,exteriorFog)<.001f,"Exterior ambient and fog restore after leaving the dungeon");
            Require(world.LoadSaved(),"Load existing dungeon rest from exterior");yield return World(PhaseSevenScenes.FirstLament);Require(Object.FindAnyObjectByType<FirstLamentMapIntegration>()?.Placements.Length==33,"Collection survives real save/scene reload");Require(world.Canonical.Facts.Regional.mechanismProgress[0]==3,"Puzzle progress survives");
            File.WriteAllText(folder+"/Scope.txt",architecture!=null?"New architecture through normal campaign entry/return, isolated persistence. Real motor/navigation and unchanged mural/totem/secret interactions. Encounter 1 checkpoint injected ONLY to expose puzzle; real combat verified separately. Eight sites, eight yaws and three pitches; four weapons/four off-screen resolutions. Diagnostic training weapons restored before save. Cutaway hides roof only for an explicitly named diagram, never during gameplay. Performance samples show new architecture only, not a paired before/after benchmark or hardware certification.":"Normal campaign entrance and return, isolated persistence. Real motor/nav traversal and mural/totem/secret interactions. Encounter 1 checkpoint injected ONLY to expose puzzle; no combat approval from this fixture. Complete combat journey tested separately. Before/after toggles only art, same after-state colliders. Camera renders at four resolutions, not OS window resizing. Paired native frame samples are contextual measurements, not hardware certification.");
            Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup menu");
        }
    }
}
