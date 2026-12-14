using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Atlas;
using Edrath.Exploration;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Phase6;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class RegionalApothecaryJourney
    {
        sealed class Driver:IGameplayInputSource
        {public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class Sample{public float time;public Vector3 position;public string stage;public int experience;public bool accepted,complete;}
        [Serializable]sealed class Timeline{public List<Sample> samples;}
        [Serializable]sealed class ViewSample{public int targetDirection;public float rootYaw;public Vector3 camera;public string sprite;}
        [Serializable]sealed class ViewTrace{public List<ViewSample> views;}
        readonly List<Sample> samples=new List<Sample>();readonly Driver driver=new Driver();string root,priorRoot,priorAppearance,stage;
        Bootstrap boot;VeldrathWorldDirector world;VeldrathApothecaryDefinition data;Keyboard keyboard;InputSettings previousSettings,settings;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=45){float until=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),label);yield return null;}}
        IEnumerator Ready()
        {
            yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&world.Canonical.SceneId==PhaseSevenScenes.ReferenceId&&!boot.Scenes.IsLoading;},"Cumulative Reference ready");
            world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.UsePreviousMode(false);orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(driver,null);yield return null;
        }
        [UnitySetUp]public IEnumerator Setup()
        {
            samples.Clear();driver.Move=Vector2.zero;world=null;priorRoot=Bootstrap.TestPersistenceRoot;priorAppearance=AppearanceProfileStore.TestRoot;
            root=Path.GetFullPath("Docs/Phase9/Evidence/Apothecary/"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);Bootstrap.TestPersistenceRoot=root;AppearanceProfileStore.TestRoot=root;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");boot=Bootstrap.Instance;
            Assert.That(boot.BeginCampaign(),Is.True);yield return Ready();data=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");data.Validate();
            previousSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(previousSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;UnityEngine.InputSystem.InputSystem.settings=settings;keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>();
            File.WriteAllText(root+"/scope.txt","Cumulative NPC/quest fixture: setup teleports between regional approach areas, actual last-metres motor/E/UI, real item-source claims and item delivery, rest/menu/Continue. Eight NPC views sampled by temporary actor yaw (restored), no camera/controller changes. No forced damage, combat victory or reward fixture in the quest journey. Not a complete regional campaign, human art approval or native F9 build.");
        }
        IEnumerator Walk(Vector3 goal)
        {
            var player=world.Host.Arena.Player;player.BindInput(driver,null);var path=new NavMeshPath();yield return Wait(()=>NavMesh.CalculatePath(player.transform.position,goal,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete&&path.corners.Length>0,"Approach route");float until=Time.realtimeSinceStartup+20;
            foreach(var p in path.corners.Skip(1))while(Vector3.ProjectOnPlane(p-player.transform.position,Vector3.up).sqrMagnitude>.16f)
            {
                Assert.That(Time.realtimeSinceStartup,Is.LessThan(until),"Physical NPC/source/rest approach "+player.transform.position);var d=p-player.transform.position;driver.Move=new Vector2(d.x,d.z).normalized;
                samples.Add(new Sample{time=Time.time,position=player.transform.position,stage=stage,experience=world.Host.Actor.Session.Experience,accepted=world.Host.Actor.Session.QuestAccepted(CanonicalVeldrathDirector.ApothecaryQuest),complete=world.Host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest)});yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Release movement");
        }
        IEnumerator Approach(Vector3 position)
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var oldStart=ground.At(new Vector2(position.x,position.z-6));var oldGoal=position+Vector3.back*1.4f;var oldPath=new NavMeshPath();NavMesh.CalculatePath(oldStart,oldGoal,NavMesh.AllAreas,oldPath);
            File.AppendAllText(root+"/approach-setup.txt",stage+" requested="+position+" formerStart="+oldStart+" formerGoal="+oldGoal+" formerStatus="+oldPath.status+"\n");
            Vector3 start=default,goal=default;bool found=false;
            foreach(var direction in new[]{Vector3.back,Vector3.forward,Vector3.left,Vector3.right,new Vector3(-1,0,-1).normalized,new Vector3(1,0,-1).normalized})
            {
                bool targetFound=NavMesh.SamplePosition(position+direction*1.4f,out var target,3,NavMesh.AllAreas),originFound=NavMesh.SamplePosition(position+direction*6,out var origin,3,NavMesh.AllAreas);
                File.AppendAllText(root+"/approach-setup.txt","direction="+direction+" targetFound="+targetFound+" target="+target.position+" originFound="+originFound+" origin="+origin.position+"\n");
                if(!targetFound||Vector3.Distance(target.position,position)>3.5f||!originFound)continue;
                var surfaces=Physics.RaycastAll(origin.position+Vector3.up*.6f,Vector3.down,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.6f&&!h.collider.transform.IsChildOf(world.Host.Arena.Player.transform)).ToArray();
                if(surfaces.Length==0||Mathf.Abs(origin.position.y-surfaces.Max(h=>h.point.y))>.3f)continue;
                var path=new NavMeshPath();if(!NavMesh.CalculatePath(origin.position,target.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                start=origin.position;goal=target.position;found=true;break;
            }
            Assert.IsTrue(found,"A supported complete local setup path must exist near "+position);
            File.AppendAllText(root+"/approach-setup.txt","chosenStart="+start+" chosenGoal="+goal+"\n");
            world.Host.Arena.Player.Teleport(start+Vector3.up*.04f,Quaternion.identity);yield return null;yield return Walk(goal);
            var player=world.Host.Arena.Player;player.BindInput(driver,null);float until=Time.realtimeSinceStartup+5;
            File.AppendAllText(root+"/approach-setup.txt","target blockers="+string.Join(";",Physics.OverlapSphere(position+Vector3.up,.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(c=>!c.transform.IsChildOf(player.transform)).Select(c=>c.name+" bounds="+c.bounds+" scale="+c.transform.lossyScale))+"\n");
            while(Vector3.ProjectOnPlane(player.transform.position-position,Vector3.up).magnitude>2.05f)
            {
                Assert.Less(Time.realtimeSinceStartup,until,"Physical final approach blocked near "+position+" from "+player.transform.position);
                var delta=position-player.transform.position;driver.Move=new Vector2(delta.x,delta.z).normalized;
                samples.Add(new Sample{time=Time.time,position=player.transform.position,stage=stage+"-physical-final",experience=world.Host.Actor.Session.Experience,accepted=world.Host.Actor.Session.QuestAccepted(CanonicalVeldrathDirector.ApothecaryQuest),complete=world.Host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest)});yield return null;
            }
            driver.Move=Vector2.zero;yield return Wait(()=>player.RequestedPlanarVelocity.sqrMagnitude<.02f,"Final approach released");
        }
        IEnumerator E()
        {
            var reader=Object.FindAnyObjectByType<GameplayInputReader>();var player=world.Host.Arena.Player;reader.Initialize(UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"),player.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard});player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;yield return null;UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
        }
        IEnumerator Shot(string name)
        {
            world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return VeldrathCapture.WaitForCaptureFrame();var image=VeldrathCapture.CaptureWindowOrCamera();File.WriteAllBytes(root+"/"+name+(Application.isBatchMode?"-camera-batch.png":"-window.png"),image.EncodeToPNG());Object.Destroy(image);VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,root+"/"+name+"-world.png");
        }
        void Click(string name){var button=Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name==name);Assert.That(button.interactable,Is.True);button.onClick.Invoke();}
        IEnumerator ClosePanel(){world.Host.Panel.Close();yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Modal releases existing input lease");}
        IEnumerator CheckQuestMap(int missing,bool capture,string name)
        {
            AtlasSceneBinding atlas=null;yield return Wait(()=>{atlas=Object.FindAnyObjectByType<AtlasSceneBinding>();return atlas!=null&&atlas.Ready;},"Existing atlas ready");
            int discoveries=atlas.Session.DiscoveredCount;string inventory=JsonUtility.ToJson(world.Host.Actor.Session.Capture());Assert.That(atlas.ApothecaryMarker(0,out var npcUV,out _,out _),Is.True);Assert.That(npcUV,Is.EqualTo(AtlasCatalogue.ReferenceToUV(VeldrathRegionalLocations.ApothecaryXZ)));
            Assert.That(atlas.Open(),Is.True);atlas.Panel.ShowRegion(0);yield return null;yield return VeldrathCapture.WaitForCaptureFrame();int available=0;
            for(int i=1;i<4;i++)if(atlas.ApothecaryMarker(i,out var uv,out _,out _)){available++;Assert.That(uv,Is.EqualTo(AtlasCatalogue.ReferenceToUV(VeldrathRegionalLocations.ApothecaryIngredientXZ(i-1))));}
            Assert.That(available,Is.EqualTo(missing));Assert.That(atlas.Panel.GetComponentsInChildren<RectTransform>(true).Count(t=>t.name.StartsWith("ApothecaryMarker",StringComparison.Ordinal)&&t.gameObject.activeSelf),Is.EqualTo(missing+1),"Only NPC and outstanding quest targets are visible");
            atlas.Panel.SelectApothecary(missing>0?1:0);Assert.That(atlas.Panel.Description.text,Does.Contain("BOTICARIO"));
            if(capture)foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})yield return AtlasCapture.Render(atlas.Panel,root+"/"+name+"-"+size.x+"x"+size.y+".png",size.x,size.y);
            Assert.That(atlas.Session.DiscoveredCount,Is.EqualTo(discoveries),"Quest guidance does not discover remote sites");Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(inventory),"Looking at targets grants/consumes nothing");atlas.Panel.Close();yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Map releases input");
        }
        [UnityTest]public IEnumerator RealSourcesDeliveryViewsAndCheckpointPersistWithoutDuplicateRewards()
        {
            yield return Wait(()=>Object.FindAnyObjectByType<VeldrathLandscapeFinish>()?.Signs?.Bindings.Count>0,"Route sign registration");
            Assert.That(Object.FindObjectsByType<VeldrathApothecaryView>().Length,Is.EqualTo(1));Assert.That(world.Host.Sources.Count(s=>s.Kind!=ResourceSourceKind.Sign),Is.EqualTo(17+Resources.Load<VeldrathSettlementContent>("F9Settlements").Services.Length+Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters").Resources.Length));Assert.That(world.Host.Sources.Select(s=>s.PersistentId).Distinct().Count(),Is.EqualTo(world.Host.Sources.Count),"Cumulative additions keep unique source IDs");
            yield return CheckQuestMap(0,false,"before-quest-map");
            stage="before-quest";yield return Approach(world.Canonical.ApothecaryIngredientPosition(0));yield return E();Assert.That(world.Host.Actor.Session.HasClaimed(CanonicalVeldrathDirector.ApothecarySourceId(0)),Is.False);Assert.That(world.Host.Actor.Session.Count(data.IngredientItems[0]),Is.Zero);
            stage="accept-quest";yield return Approach(world.Canonical.ApothecaryPosition);Assert.That(world.Canonical.InteractionLabel(),Is.EqualTo("Hablar con el boticario"));yield return E();Assert.That(world.Canonical.ApothecaryTalking&&world.Host.Panel.IsOpen,Is.True);yield return Shot("01-quest-offer");Click("AcceptApothecaryQuest");Assert.That(world.Host.Actor.Session.QuestAccepted(CanonicalVeldrathDirector.ApothecaryQuest),Is.True);yield return ClosePanel();
            yield return CheckQuestMap(3,true,"quest-targets");
            stage="visual-step-aside";yield return Walk(world.Canonical.ApothecaryPosition+new Vector3(-1.7f,0,-1.3f));
            var view=Object.FindAnyObjectByType<VeldrathApothecaryView>();var rotation=view.transform.rotation;var sprites=new HashSet<Sprite>();var pixels=data.Art.Frames[0].texture.GetPixels32();int textureWidth=data.Art.Frames[0].texture.width;var viewSamples=new List<ViewSample>();
            for(int i=0;i<8;i++)
            {
                world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;
                var toward=Vector3.ProjectOnPlane(world.Host.Arena.Binding.CameraRig.Output.transform.position-view.transform.position,Vector3.up).normalized;
                // Sample the centres of the eight sectors. Fixed world yaws can lie on a
                // camera-relative boundary where the production hysteresis correctly holds.
                view.transform.rotation=Quaternion.LookRotation(Quaternion.Euler(0,-i*45,0)*toward,Vector3.up);yield return Shot("view-"+i);
                var sprite=view.Body.sprite;sprites.Add(sprite);viewSamples.Add(new ViewSample{targetDirection=i,rootYaw=view.transform.eulerAngles.y,camera=world.Host.Arena.Binding.CameraRig.Output.transform.position,sprite=sprite.name});File.WriteAllText(root+"/view-trace.json",JsonUtility.ToJson(new ViewTrace{views=viewSamples},true));var rect=sprite.rect;int bottom=int.MaxValue;
                for(int y=(int)rect.y;y<rect.yMax;y++)for(int x=(int)rect.x;x<rect.xMax;x++)if(pixels[y*textureWidth+x].a>=128)bottom=Mathf.Min(bottom,y);
                float foot=view.Body.transform.TransformPoint(Vector3.up*((bottom-rect.y-sprite.pivot.y)/sprite.pixelsPerUnit)).y;
                var supports=Physics.RaycastAll(view.transform.position+Vector3.up*.25f,Vector3.down,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.normal.y>.6f&&!h.collider.transform.IsChildOf(view.transform)).ToArray();
                Assert.That(supports.Length,Is.GreaterThan(0),"NPC has a physical support surface");
                float contact=supports.Max(h=>h.point.y)+.014f; // Existing HumanoidVisualGrounding visual lift, runtime unchanged.
                Assert.That(Mathf.Abs(foot-contact),Is.LessThan(.01f),"Opaque foot ink stays within 1 cm of its physical support plus the existing visual lift");
            }
            view.transform.rotation=rotation;Assert.That(sprites.Count,Is.EqualTo(8));
            for(int i=0;i<3;i++)
            {
                stage="ingredient-"+(i+1);yield return Approach(world.Canonical.ApothecaryIngredientPosition(i));yield return E();Assert.That(world.Host.Actor.Session.Count(data.IngredientItems[i]),Is.EqualTo(1));Assert.That(world.Host.Actor.Session.HasClaimed(CanonicalVeldrathDirector.ApothecarySourceId(i)),Is.True);yield return Shot("02-source-"+(i+1));yield return E();Assert.That(world.Host.Actor.Session.Count(data.IngredientItems[i]),Is.EqualTo(1),"No repeated source award");
                Assert.That(Object.FindAnyObjectByType<AtlasSceneBinding>().ApothecaryMarker(i+1,out _,out _,out _),Is.False,"Collected ingredient marker disappears");
            }
            Assert.That(world.Host.Actor.Session.Experience,Is.Zero,"Quest sources grant no repeatable XP");var rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(2));stage="save-ingredients";yield return Walk(rest.transform.position);Assert.That(world.TryRest(rest,out var error),Is.True,error);Assert.That(boot.CampaignSaves.Load().Data.canonicalVeldrath.Regional.ingredientSourceMask,Is.EqualTo(7));
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu with ingredients");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready();foreach(string id in data.IngredientItems)Assert.That(world.Host.Actor.Session.Count(id),Is.EqualTo(1));
            yield return CheckQuestMap(0,false,"all-ingredients-map");
            stage="deliver";yield return Approach(world.Canonical.ApothecaryPosition);yield return E();var beforeRewards=data.Reward.ToDictionary(r=>r.id,r=>world.Host.Actor.Session.Count(r.id));Click("DeliverApothecaryIngredients");Assert.That(world.Host.Actor.Session.QuestComplete(CanonicalVeldrathDirector.ApothecaryQuest),Is.True);Assert.That(world.Host.Actor.Session.Experience,Is.EqualTo(data.Experience));foreach(string id in data.IngredientItems)Assert.That(world.Host.Actor.Session.Count(id),Is.Zero);foreach(var r in data.Reward)Assert.That(world.Host.Actor.Session.Count(r.id),Is.EqualTo(beforeRewards[r.id]+r.count),"Keep the normal campaign's pre-existing consumables");yield return Shot("03-delivery-complete");string inventory=JsonUtility.ToJson(world.Host.Actor.Session.Capture());Assert.That(world.Canonical.DeliverApothecaryIngredients(),Is.False);Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(inventory));yield return ClosePanel();
            rest=world.RestPoints.Single(r=>r.Id==VeldrathRegionalLocations.EntranceRestId(0));stage="save-delivery";yield return Approach(rest.transform.position);Assert.That(world.TryRest(rest,out error),Is.True,error);
            Assert.That(boot.Scenes.TryLoadMenu(),Is.True);yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Delivery menu");Assert.That(boot.ContinueCampaign(),Is.True);yield return Ready();Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(inventory));Assert.That(world.Canonical.Facts.PreviousDungeonsCompleted,Is.Zero);Assert.That(world.Canonical.Facts.coreClaimed,Is.False);
            stage="repeat-after-continue";yield return Approach(world.Canonical.ApothecaryPosition);yield return E();Assert.That(world.Canonical.DeliverApothecaryIngredients(),Is.False);Assert.That(JsonUtility.ToJson(world.Host.Actor.Session.Capture()),Is.EqualTo(inventory));yield return Shot("04-completed-after-continue");yield return ClosePanel();
            yield return CheckQuestMap(0,true,"completed-quest-map");
            File.WriteAllText(root+"/result.json","{\"passed\":true,\"scope\":\"Actual E/source claims/one item delivery, eight actor views, rest-menu-Continue before and after delivery, no duplicated XP/items or invented dungeon wins. Setup teleports isolate approach areas; not full regional traversal or native build.\"}");
        }
        [UnityTearDown]public IEnumerator Cleanup()
        {
            File.WriteAllText(root+"/timeline.json",JsonUtility.ToJson(new Timeline{samples=samples},true));driver.Move=Vector2.zero;Time.timeScale=1;
            if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}if(keyboard!=null)UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);if(previousSettings!=null)UnityEngine.InputSystem.InputSystem.settings=previousSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=priorRoot;AppearanceProfileStore.TestRoot=priorAppearance;
        }
    }
}
