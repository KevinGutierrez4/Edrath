#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using System.Collections;using System.Collections.Generic;
using Edrath.Core;using Edrath.Character;using Edrath.Inventory;using Edrath.Weapons;using Edrath.InputSystem;using Edrath.SceneFlow;using Edrath.UI;using Edrath.Learning;
using NUnit.Framework;using UnityEngine;using UnityEngine.EventSystems;using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using UnityEngine.SceneManagement;using UnityEngine.TestTools;
using Object=UnityEngine.Object;using Input=UnityEngine.InputSystem.InputSystem;
namespace Edrath.Veldrath.Tests
{
 public sealed class PlayerExperienceJourney
 {
  string root,oldSave,oldAppearance,oldOptions,oldControls;InputSettings priorSettings,settings;Keyboard keyboard;Mouse mouse;Gamepad pad;Bootstrap boot;VeldrathWorldDirector world;
  InputActionAsset ui;InputDevice[] oldDevices;readonly List<string> checks=new List<string>();
  IEnumerator Wait(Func<bool> predicate,string label,float limit=160){float end=Time.realtimeSinceStartup+limit;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
  void Check(bool value,string label){Assert.True(value,label);checks.Add(label);}
  [UnitySetUp]public IEnumerator Setup()
  {
   checks.Clear();
   root=Path.GetFullPath(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")+"/"+TestContext.CurrentContext.Test.Name);Directory.CreateDirectory(root);
   oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;oldOptions=EdrathOptionsSettings.KeyPrefix;oldControls=EdrathControlPreferences.StorageKey;priorSettings=Input.settings;
   Bootstrap.TestPersistenceRoot=AppearanceProfileStore.TestRoot=root+"/Save";EdrathOptionsSettings.KeyPrefix="Edrath.Tests.Experience."+Guid.NewGuid()+".";EdrathControlPreferences.StorageKey=EdrathOptionsSettings.KeyPrefix+"Bindings";
   settings=Object.Instantiate(priorSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Input.settings=settings;
   File.WriteAllLines(root+"/PhysicalDevicesBeforeInjection.txt",Input.devices.Select(d=>d.layout+" / "+d.displayName));keyboard=Input.AddDevice<Keyboard>();mouse=Input.AddDevice<Mouse>();pad=TestContext.CurrentContext.Test.Name=="ControllerShortcuts"?(Gamepad)Input.AddDevice("DualShockGamepad"):Input.AddDevice<Gamepad>();
   Time.timeScale=1;if(Bootstrap.Instance!=null){Object.Destroy(Bootstrap.Instance.gameObject);yield return null;}
   yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
   yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Boot/main menu");boot=Bootstrap.Instance;yield return null;
   var module=Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();ui=module.actionsAsset;oldDevices=ui.devices?.ToArray();ui.devices=new InputDevice[]{keyboard,mouse,pad};
  }
  IEnumerator Key(Key key){Input.QueueStateEvent(keyboard,new KeyboardState(key));yield return null;yield return null;Input.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;}
  IEnumerator Pad(GamepadButton button){Input.QueueStateEvent(pad,new GamepadState().WithButton(button));yield return null;yield return null;Input.QueueStateEvent(pad,new GamepadState());yield return null;yield return null;}
  IEnumerator Click(UnityEngine.UI.Button b)
  {
   Check(b!=null&&b.IsActive()&&b.IsInteractable(),"Interactable mouse target "+b?.name);Canvas.ForceUpdateCanvases();Vector2 at=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)b.transform).TransformPoint(((RectTransform)b.transform).rect.center));
   var hits=new List<UnityEngine.EventSystems.RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=at},hits);File.AppendAllText(root+"/MouseTargets.tsv",b.name+" at "+at+" top="+string.Join(",",hits.Take(4).Select(h=>h.gameObject.name))+"\n");
   Input.QueueStateEvent(mouse,new MouseState{position=at});yield return null;Input.QueueStateEvent(mouse,new MouseState{position=at,buttons=1});yield return null;yield return null;Input.QueueStateEvent(mouse,new MouseState{position=at});yield return null;yield return null;
  }
  static UnityEngine.UI.Button Button(Transform root,string name)=>root.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single(b=>b.name==name&&b.gameObject.activeInHierarchy);
  IEnumerator NavigateTo(UnityEngine.UI.Selectable target)
  {
   for(int attempt=0;attempt<40&&EventSystem.current.currentSelectedGameObject!=target.gameObject;attempt++)
   {
    var start=EventSystem.current.currentSelectedGameObject?.GetComponent<UnityEngine.UI.Selectable>();Assert.NotNull(start,"Navigation starts with focus");
    var queue=new Queue<UnityEngine.UI.Selectable>();var seen=new HashSet<UnityEngine.UI.Selectable>{start};var first=new Dictionary<UnityEngine.UI.Selectable,int>();queue.Enqueue(start);
    while(queue.Count>0&&!seen.Contains(target)){var s=queue.Dequeue();var neighbours=new[]{s.FindSelectableOnUp(),s.FindSelectableOnDown(),s.FindSelectableOnLeft(),s.FindSelectableOnRight()};for(int i=0;i<4;i++){var n=neighbours[i];if(n==null||!n.IsActive()||!n.IsInteractable()||!seen.Add(n))continue;first[n]=s==start?i:first[s];queue.Enqueue(n);}}
    Assert.True(first.ContainsKey(target),"Navigation graph reaches "+target.name+" from "+start.name);string before=EventSystem.current.currentSelectedGameObject.name;int direction=first[target];yield return Pad(new[]{GamepadButton.DpadUp,GamepadButton.DpadDown,GamepadButton.DpadLeft,GamepadButton.DpadRight}[direction]);File.AppendAllText(root+"/Navigation.txt",before+" / "+direction+" -> "+EventSystem.current.currentSelectedGameObject?.name+" target="+target.name+"\n");
   }
   Check(EventSystem.current.currentSelectedGameObject==target.gameObject,"Dpad reaches "+target.name);
  }
  [UnityTest,Timeout(240000)] public IEnumerator ShelterAndStorm()
  {
   yield return Campaign();
   var rain=Object.FindAnyObjectByType<ForestDrizzle>();
   var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   yield return Wait(()=>quests!=null&&quests.Ready&&quests.HollowWays.Count==2&&atlas.Ready,"Ready",15);
   Assert.NotNull(rain);
   var place=quests.HollowWays[0];
   bool Seen()=>atlas.Panel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(text=>text.text.Contains(place.name));
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;Assert.False(Seen());atlas.Panel.Close();yield return null;
   var origin=world.Host.Arena.Player.transform.position;
   world.Host.Arena.Player.Teleport(place.position+Vector3.up*.03f,Quaternion.identity);
   Physics.SyncTransforms();
   yield return Wait(()=>quests.Session.HasClaimed(VeldrathQuestWorld.HollowClaim(place)),"Claimed",8);
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;Assert.True(Seen());
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Refugio",1280,720);atlas.Panel.Close();yield return null;
   world.Host.Arena.Player.Teleport(origin,Quaternion.identity);Physics.SyncTransforms();
   float speed=Time.timeScale;
   try{
    Time.timeScale=3;
    yield return Wait(()=>rain.StormCount>0,"First storm",50);
    yield return Wait(()=>rain.GetComponentsInChildren<AudioSource>().Any(x=>x.clip!=null&&x.clip.name=="Trueno"&&x.isPlaying),"Thunder",8);
    VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,root+"/Lluvia.png",1280,720);
   }finally{Time.timeScale=speed;}
  }
  [UnityTest,Timeout(480000)]public IEnumerator TownGearTrade()
  {
   string fixture=".phase-evidence/VeldrathAdventure_20261211/Checkpoints/ContinuedRun-19/Town-4.json";string original=File.ReadAllText(fixture);var saved=JsonUtility.FromJson<Edrath.Persistence.SaveData>(original);var prior=saved.inventory;
   Directory.CreateDirectory(Path.GetDirectoryName(boot.CampaignSaves.FilePath));File.WriteAllText(boot.CampaignSaves.FilePath,original);Check(boot.ContinueCampaign(),"Continue migrates the unchanged genuine historical campaign through SaveStore.Load");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Historical campaign loaded");yield return null;yield return null;
   var owner=world.Host.Actor;var bag=owner.Session;Check(bag.Level==prior.level&&bag.Experience==prior.experience,"Historical level and XP preserved");for(int i=0;i<4;i++)Check(bag.Attribute(i)>=prior.attributes[i],"Legacy investment preserved "+i);Check(prior.questFlags.All(id=>bag.State.questFlags.Contains(id)),"Every historical quest fact preserved");Check(world.Host.Arena.PlayerVitals.Health.Maximum==world.Host.Arena.PlayerVitals.Profile.MaximumHealth+3*bag.Attribute(0),"Historical actual resource maxima");

   var avatar=owner.GetComponent<CharacterAppearance>();
   string chosen=avatar.VisibleIdentity.CompleteOutfit;
   var merchant=world.Host.Sources.First(x=>x!=null&&x.Kind==Edrath.Phase6.ResourceSourceKind.Merchant&&x.PersistentId.StartsWith("campaign:f9:town0:",StringComparison.Ordinal));
   var station=world.Host.Stations;
   world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.UsePreviousMode();
   yield return Wait(()=>Time.timeScale>0&&!world.Host.Arena.Player.InputSuspended,"Ready to trade",20);
   for(int i=0;i<24&&!merchant.InReach(owner);i++){
    var pos=merchant.transform.position+Quaternion.Euler(0,i*30,0)*Vector3.back*(i<12?1.5f:.9f);
    world.Host.Arena.Player.Teleport(pos,Quaternion.identity);
    Physics.SyncTransforms();yield return null;
   }
   Assert.True(merchant.InReach(owner),"Merchant in reach "+merchant.PersistentId+" "+owner.transform.position+" "+merchant.transform.position);
   Assert.True(station.Open(merchant),"Station opens");
   yield return null;
   int funds=bag.Count("material.coins");
   foreach(string id in new[]{"gear.helm","gear.gloves","gear.greaves","gear.boots","gear.signet","gear.echo","gear.heart","relic.bud"}){
    station.Select(id);yield return null;yield return null;
    if(id=="relic.bud")yield return Shot(station.Canvas,"Reliquia",1280,720);
    yield return Click(Button(station.Canvas.transform,"BuyProduct"));
    funds-=ItemCatalogue.Get(id).Price;
    Check(bag.Count(id)==1&&bag.Count("material.coins")==funds,"Purchased "+id+" remaining "+funds);
    Assert.False(bag.Buy(id,1));
   }
   station.Close();yield return null;
   foreach(string id in new[]{"armor.travel","gear.helm","gear.gloves","gear.greaves","gear.boots","gear.signet","gear.echo","gear.heart","relic.bud"})
    Assert.True(bag.IsWorn(id)||bag.ToggleGear(id),id);
   var gear=bag.Capture();
   var rest=world.RestPoints.Single(p=>p.Id=="veldrath-town-plaza");world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.UsePreviousMode();world.Host.Arena.Player.Teleport(rest.transform.position+Vector3.forward*.8f+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Historical rest input ready");Check(world.TryRest(rest,out var error),"Historical campaign saved: "+error);
   Check(boot.Scenes.TryLoadMenu(),"Return through normal menu flow");yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu after save");Check(boot.ContinueCampaign(),"Continue new full appearance");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Second world load");yield return null;

   var restored=world.Host.Actor.Session;
   foreach(var slot in Gear.Slots)Assert.AreEqual(gear.Worn(slot),restored.Worn(slot));
   Check(restored.Count("material.coins")==funds,"Balance preserved after Continue");
   Check(world.Host.Actor.GetComponent<CharacterAppearance>().VisibleIdentity.CompleteOutfit==chosen,"Appearance unchanged after Continue");
   Check(original==File.ReadAllText(fixture),"Source unchanged");
   File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(360000)]public IEnumerator TradeHunts()
  {
   yield return Campaign();
   var q=world.Host.Actor.GetComponent<VeldrathQuestWorld>();
   var arena=world.Host.Arena;
   yield return Wait(()=>q.Ready&&q.GatheringPoint(14).HasValue,"All sites",20);
   Assert.AreEqual(10,q.TradeMap().Count());
   var origin=world.Host.Actor.transform.position;
   IEnumerator Visit(int index){
    var site=q.GatheringPoint(index);
    Assert.True(site.HasValue,"Missing "+index);
    arena.Player.Teleport(site.Value+new Vector3(0,.05f,-1.6f),Quaternion.identity);
    Physics.SyncTransforms();
    yield return new WaitForSeconds(.75f);yield return Wait(()=>q.Prompt!=null,"Interaction "+index,6);
    File.AppendAllText(root+"/Sites.txt",index+" "+site.Value+" "+q.Prompt+"\n");
   }
   yield return Visit(10);Assert.True(q.TryInteract());Assert.AreEqual(-1,world.Canonical.ActiveRegionalEncounter);
   for(int n=5;n<10;n++){
    yield return Visit(n);Assert.True(q.TryInteract());Assert.IsFalse(q.TryInteract());
   }
   Assert.AreEqual(15,q.TradeMap().Count());
   arena.Player.Teleport(origin,Quaternion.identity);Physics.SyncTransforms();yield return null;
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Mapa",1280,720);
   var chart=atlas.Panel.GetComponentsInChildren<UnityEngine.UI.RawImage>().Single(x=>x.name=="Relieve");
   var tex=(Texture2D)chart.texture;var pixels=tex.GetPixels32();
   int pix=Array.FindIndex(pixels,c=>c.r==248&&c.g==100&&c.b==98);
   Assert.GreaterOrEqual(pix,0,"Hunt icon");
   var rect=chart.rectTransform;
   var local=rect.rect.min+Vector2.Scale(rect.rect.size,new Vector2((pix%tex.width+.5f)/tex.width,(pix/tex.width+.5f)/tex.height));
   var pointer=RectTransformUtility.WorldToScreenPoint(atlas.Panel.GetComponent<Canvas>().worldCamera,rect.TransformPoint(local));
   Input.QueueStateEvent(mouse,new MouseState{position=pointer});yield return null;
   Input.QueueStateEvent(mouse,new MouseState{position=pointer,buttons=1});yield return null;
   Input.QueueStateEvent(mouse,new MouseState{position=pointer});yield return null;
   Assert.True(atlas.Panel.Description.text.Contains("Nv."),atlas.Panel.Description.text);
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Detalle",1280,720);
   atlas.Panel.Close();yield return null;
   Assert.True(q.OpenJournal());yield return null;
   var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");
   yield return Click(Button(canvas.transform,"Filter4"));
   yield return Click(Button(canvas.transform,"NextQuests"));
   yield return Shot(canvas,"Pistas",1280,720);
   yield return Click(Button(canvas.transform,"NextQuests"));
   Assert.True(q.DisplayedText.Contains("Colmillo"));
   yield return Shot(canvas,"Cacerias",1280,720);
   world.Host.Panel.Close();yield return null;
   int prior=world.Canonical.Completed;
   for(int n=10;n<15;n++){
    yield return Visit(n);Assert.True(q.TryInteract());
    Assert.AreEqual(Edrath.Enemies.ArenaState.Fighting,arena.State);
    var foe=arena.Actors.Single();
    Assert.AreEqual(Edrath.Enemies.EnemyCategory.Miniboss,foe.Definition.Category);
    File.AppendAllText(root+"/Sites.txt",foe.Definition.DisplayName+" Nv. "+foe.Definition.Level+"\n");
    Assert.AreEqual(n-5,Edrath.Enemies.HuntBestiary.Seal(foe.Definition.Id));
    Assert.True(foe.Definition.DirectionalArt.Complete);
    var sheet=foe.Definition.DirectionalArt;
    Assert.AreEqual(64,sheet.Frames.Distinct().Count());
    foreach(var frame in sheet.Frames){
     Assert.AreEqual(FilterMode.Point,frame.texture.filterMode);
     Assert.Greater(frame.vertices.Length,2);
    }
    File.WriteAllBytes(root+"/Bosque"+n+".png",sheet.Frames[0].texture.EncodeToPNG());
    var hud=arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
    var bar=hud.transform.Find("Boss/BossLabel").GetComponent<UnityEngine.UI.Text>();
    var fx=foe.GetComponent<Edrath.Enemies.EnemyAbilityVfx>();
    Assert.True(fx.Ready);
    int releases=0;
    foe.Attack.Executed+=cast=>{releases++;File.AppendAllText(root+"/Sites.txt",cast.Current.Label+" released\n");};
    yield return Wait(()=>foe.Attack.Stage==Edrath.Enemies.EnemyAttackStage.Windup,"windup "+n,10);
    Assert.True(bar.gameObject.activeInHierarchy&&bar.text.Contains(foe.Definition.DisplayName),bar.text);
    Assert.Greater(bar.color.g,.54f);
    yield return Shot(hud,"Barra"+n,1280,720);
    yield return Wait(()=>releases>0,"cast "+n,6);
    yield return null;
    Assert.True(fx.LiveMeshParticles>0,"Particles "+n);
    var forest=foe.GetComponent<Edrath.Enemies.EnemyAttackArt3D>();
    Assert.Greater(forest.ForestParticles,0);Assert.False(forest.ForestOverflow);
    var view=arena.Binding.CameraRig.Output;
    var eye=view.transform.position;var facing=view.transform.rotation;
    try{
     var sprite=foe.GetComponent<Edrath.Enemies.EnemyPresentation>().BodyRenderer;
     Assert.NotNull(sprite.sprite);Assert.True(sprite.enabled);
     var target=sprite.bounds.center;
     var back=Quaternion.Euler(0,34,0)*foe.transform.forward;
     view.transform.position=target+back*3.8f+Vector3.up*.65f;
     view.transform.LookAt(target);
     foe.GetComponent<Edrath.Enemies.EnemyPresentation>().SendMessage("LateUpdate");
     foe.GetComponentInChildren<Edrath.ArtTests.SpriteYBillboard>().FaceCamera();
     VeldrathCapture.RenderInteger(view,root+"/Caza"+n+".png",1280,720);
    }finally{view.transform.SetPositionAndRotation(eye,facing);}
    // Let AI open freely, then drive remaining VFX through the same cast controller against an empty aim point.
    var first=foe.Attack.Current;
    foe.Brain.enabled=false;
    int index=0;
    foreach(var move in foe.Definition.Attacks){
     index++;
     if(move==first)continue;
     yield return Wait(()=>foe.Attack.Ready,"ready "+move.Label,15);
     var aim=foe.transform.position+foe.transform.forward*1.6f;
     int before=releases;
     yield return Wait(()=>foe.Attack.TryBegin(move,aim),"reserve "+move.Label,10);
     float limit=Time.time+5;
     while(releases==before&&Time.time<limit){foe.Attack.Tick();yield return null;}
     Assert.AreEqual(before+1,releases,move.Label);
     Assert.Greater(fx.LiveMeshParticles,0,move.Label);
     Assert.Greater(forest.ForestParticles,0,move.Label);Assert.False(forest.ForestOverflow);
     Assert.False(fx.GeometryOverflowed);
     try{
      var target=foe.transform.position+Vector3.up*foe.Definition.Height*.54f+foe.transform.forward*.65f;
      view.transform.position=target+Quaternion.Euler(0,48,0)*foe.transform.forward*4.1f+Vector3.up*.8f;
      view.transform.LookAt(target);
      foe.GetComponent<Edrath.Enemies.EnemyPresentation>().SendMessage("LateUpdate");
      foe.GetComponentInChildren<Edrath.ArtTests.SpriteYBillboard>().FaceCamera();
      VeldrathCapture.RenderInteger(view,root+"/Arte"+n+"-"+index+".png",1280,720);
     }finally{view.transform.SetPositionAndRotation(eye,facing);}
     while(foe.Attack.Stage!=Edrath.Enemies.EnemyAttackStage.Idle&&Time.time<limit){foe.Attack.Tick();yield return null;}
    }
    Assert.AreEqual(foe.Definition.Attacks.Length,releases);
    foe.Brain.enabled=true;
    foe.Vitals.ReceiveAt(new DamageHit(100000,world.Host.Actor.gameObject,1,(ulong)(300+n)),Time.time);
    yield return Wait(()=>world.Canonical.ActiveRegionalEncounter<0,"Victory "+n,6);
    Assert.False(bar.gameObject.activeInHierarchy);Assert.AreEqual(prior,world.Canonical.Completed);
    Assert.True(q.TryInteract());Assert.IsFalse(q.TryInteract());
    yield return new WaitForSeconds(.65f);
   }
   var bag=q.Session;int after=bag.Count("material.coins");
   bag.Restore(JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture())));
   yield return new WaitForSeconds(1);
   Assert.AreEqual(after,bag.Count("material.coins"));
   Assert.AreEqual(10,q.HarvestedSites().Count());
   Assert.AreEqual(5,q.TradeMap().Count(x=>x.info.StartsWith("Completado")));
  }
  
        [UnityTest,Timeout(300000)]public IEnumerator ForestTrades()
  {
   yield return Campaign();
   var q=world.Host.Actor.GetComponent<VeldrathQuestWorld>();
   yield return Wait(()=>q.Ready&&q.GatheringPoint(4).HasValue,"Five gathering sites",20);
   var bag=q.Session;
   var start=world.Host.Actor.transform.position;
   var products=new[]{"gear.gloves","gear.signet","gear.heart","gear.boots","gear.echo"};
   int coins=bag.Count("material.coins");
   for(int i=0;i<5;i++){
    var site=q.GatheringPoint(i);Assert.True(site.HasValue);
    File.AppendAllText(root+"/Sites.txt",i+" "+site.Value+"\n");
    world.Host.Arena.Player.Teleport(site.Value+new Vector3(-1.25f,.03f,-1.25f),Quaternion.identity);Physics.SyncTransforms();
    yield return Wait(()=>q.Prompt!=null&&q.Prompt.Contains("Recolectar"),"Gather prompt "+i,5);yield return new WaitForSeconds(1.8f);
    yield return null;yield return null;
    var camera=world.Host.Arena.Binding.CameraRig.Output;
    var eye=camera.transform.position;var rotation=camera.transform.rotation;
    try{
     camera.transform.position=site.Value+new Vector3(1.2f,2.4f,-5.2f);camera.transform.LookAt(site.Value+new Vector3(0,.8f,1));
     VeldrathCapture.RenderInteger(camera,root+"/Lugar"+i+".png",1280,720);
    }finally{camera.transform.SetPositionAndRotation(eye,rotation);}
    Assert.True(q.TryInteract());Assert.IsFalse(q.TryInteract());
   }
   world.Host.Arena.Player.Teleport(start,Quaternion.identity);Physics.SyncTransforms();yield return null;
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;
   Assert.True(atlas.Panel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text.Contains("Vergel violeta")));
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Cosechas",1280,720);atlas.Panel.Close();yield return null;
   Assert.True(q.OpenJournal());yield return null;
   var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");
   yield return Click(Button(canvas.transform,"Filter4"));
   Assert.True(q.DisplayedText.Contains("Guantes"));
   yield return Shot(canvas,"Oficios",1280,720);
   world.Host.Panel.Close();yield return null;
   Assert.True(bag.Acquire("material.coins",100));
   int fees=0;
   var bench=world.Host.Sources.First(x=>x!=null&&x.Kind==Edrath.Phase6.ResourceSourceKind.Workbench);
   var station=world.Host.Stations;
   for(int i=0;i<24&&!bench.InReach(world.Host.Actor);i++){
    world.Host.Arena.Player.Teleport(bench.transform.position+Quaternion.Euler(0,30*i,0)*Vector3.back*(i<12?1.5f:.9f),Quaternion.identity);
    Physics.SyncTransforms();yield return null;
   }
   Assert.True(station.Open(bench));yield return null;yield return null;
   foreach(string product in products){
    var recipe=CraftingCatalogue.Get(product);foreach(var c in recipe.Cost)if(c.id=="material.coins")fees+=c.count;
    yield return Click(Button(station.Canvas.transform,"Recipe_"+product));
    Assert.AreEqual(product,station.Selected);if(product=="gear.signet")yield return Shot(station.Canvas,"Taller",1280,720);
    yield return Click(Button(station.Canvas.transform,"CraftRecipe"));
    Assert.True(bag.HasCrafted(product),product);Assert.False(bag.Craft(product));
   }
   foreach(string extra in new[]{"gear.helm","gear.greaves","relic.bud"}){foreach(var c in CraftingCatalogue.Get(extra).Cost)if(c.id=="material.coins")fees+=c.count;Assert.True(bag.Craft(extra),extra);}
   station.Close();yield return new WaitForSeconds(3.5f);
   Assert.AreEqual(coins+100-fees+60,bag.Count("material.coins"));
   var saved=JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture()));
   bag.Restore(saved);
   yield return new WaitForSeconds(1);
   Assert.AreEqual(coins+100-fees+60,bag.Count("material.coins"));
   foreach(var product in products)Assert.True(bag.HasCrafted(product));
  }
  
        [UnityTest,Timeout(300000)]public IEnumerator FullLoadout()
  {
   yield return Campaign();
   var actor=world.Host.Actor;var bag=actor.Session;
   var look=actor.GetComponent<CharacterAppearance>();
   string identity=JsonUtility.ToJson(look.VisibleIdentity);
   var arena=world.Host.Arena;
   float life=arena.PlayerVitals.Health.Maximum;
   var ids=new[]{"armor.travel","gear.helm","gear.gloves","gear.greaves","gear.boots","gear.signet","gear.echo","gear.heart","relic.bud"};
   foreach(var id in ids){
    if(bag.Count(id)==0)Assert.True(bag.Acquire(id,1));
    Assert.NotNull(InkboundArt.Item(id),id);
   }
   var screen=world.Host.Panel;Assert.True(screen.Open());yield return null;
   yield return Click(Button(screen.transform,"Loadout"));
   UnityEngine.UI.Button Cell(int n)=>screen.transform.Find("InventoryPanel/Item"+n).GetComponentInChildren<UnityEngine.UI.Button>();
   Assert.AreEqual(10,screen.transform.GetComponentsInChildren<UnityEngine.UI.Button>().Count(b=>b.name=="SelectItem"));
   foreach(var slot in Gear.Slots){
    if(!bag.IsWorn(ids[(int)slot]))yield return Click(Cell((int)slot+1));
    Assert.AreEqual(ids[(int)slot],bag.Worn(slot));
   }
   Assert.AreEqual(identity,JsonUtility.ToJson(look.VisibleIdentity));
   Assert.AreEqual(life+10,arena.PlayerVitals.Health.Maximum,.001f);
   Assert.AreEqual(14,bag.PhysicalGuard);
   Assert.AreEqual(7500,bag.State.Threshold(10));
   yield return Shot(screen.Canvas,"Equipo",1280,720);
   var snap=JsonUtility.FromJson<InventorySaveState>(JsonUtility.ToJson(bag.Capture()));
   foreach(var slot in Gear.Slots)Assert.True(bag.Wear(slot,""));
   Assert.AreEqual(life,arena.PlayerVitals.Health.Maximum,.001f);
   bag.Restore(snap);
   foreach(var slot in Gear.Slots)Assert.AreEqual(ids[(int)slot],bag.Worn(slot));
   Assert.AreEqual(identity,JsonUtility.ToJson(look.VisibleIdentity));
   yield return Click(Cell(7));Assert.IsFalse(bag.IsWorn("gear.echo"));
   yield return Click(Cell(7));Assert.IsTrue(bag.IsWorn("gear.echo"));
   yield return Click(Button(screen.transform,"AllItems"));world.Host.Panel.Select("gear.echo");yield return null;
   yield return Shot(world.Host.Panel.Canvas,"Anillo",1280,720);
   world.Host.Panel.Close();
  }
  [UnityTest] public IEnumerator CampaignPassContracts()
  {
   foreach(string clip in new[]{"Lamento","Susurros","Polen","Santuario","Combate","Trueno"}){
    var sound=UnityEngine.Resources.Load<UnityEngine.AudioClip>("ForestVoices/"+clip);
    NUnit.Framework.Assert.IsTrue(sound!=null&&sound.length>1,clip);
   }
   var names=new System.Collections.Generic.HashSet<string>();
   foreach(string id in new[]{"vigia-corteza","viuda-musgosa","sepulturero-micelar","ciervo-mil-raices"}){
    var a=Edrath.Enemies.EnemyAbilityCatalogue.Eclipse("veldrath:"+id);
    NUnit.Framework.Assert.IsTrue(a!=null&&a.Ultimate&&names.Add(a.Label),id);
    for(int k=1;k<=2;k++){
     var pt=Edrath.Enemies.EnemyAbilityGeometry.Center(a,Vector3.zero,Vector3.forward,k);
     NUnit.Framework.Assert.Greater(pt.magnitude,2*a.BurstRadius,id);
    }
   }
   yield return null;
  }
  [UnityTest] public IEnumerator ControllerShortcuts()
  {
   yield return Campaign();
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   yield return Wait(()=>atlas!=null&&atlas.Ready,"Atlas ready");
   var reader=(GameplayInputReader)world.Host.Arena.Player.InputSource;
   reader.Initialize(Resources.Load<EdrathControlCatalog>("EdrathControls").Source,world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,mouse,pad});
   Check(reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName).FindAction("Atlas")!=null,"Reinitialize retains map action");
   yield return Pad(GamepadButton.DpadUp);
   Check(atlas.Panel!=null&&atlas.Panel.Opened,"Dpad up opens map");
   atlas.Panel.Close();yield return null;
   yield return Pad(GamepadButton.Select);Check(world.Host.Panel.IsOpen,"Select opens bag");
   yield return Pad(GamepadButton.Select);Check(!world.Host.Panel.IsOpen,"Select closes bag");
   yield return Pad(GamepadButton.West);Check(Object.FindAnyObjectByType<VeldrathQuestWorld>().JournalOpen,"West opens quests");
   world.Host.Panel.Close();yield return null;yield return null;
   var prompts=Object.FindObjectsByType<PadPrompt>(FindObjectsInactive.Include,FindObjectsSortMode.None);
   foreach(var id in new[]{"Atlas","Inventory","QuestJournal","Interact"}){
    var prompt=prompts.First(p=>p.name=="Pad_"+id&&p.gameObject.activeInHierarchy);
    var action=reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName).FindAction(id);
    Check(prompt.Path==action.bindings.First(b=>EdrathControlPreferences.IsDevice(b,true)).effectivePath,"Glyph follows "+id);
   }
   Check(EdrathDeviceUsage.Sony,"DualShock layout detected");
   var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();
   var npc=quests.Catalogue.nodes.First(n=>n.scene=="outside"&&n.npc>=0&&quests.NodeAvailable(n));
   for(int i=0;i<12;i++){
    var point=quests.NodePositions[npc.id]+Quaternion.Euler(0,i*30,0)*Vector3.back*1.3f;
    if(!UnityEngine.AI.NavMesh.SamplePosition(point,out var hit,1.2f,UnityEngine.AI.NavMesh.AllAreas))continue;
    world.Host.Arena.Player.Teleport(hit.position+Vector3.up*.03f,Quaternion.identity);Physics.SyncTransforms();
    for(int frame=0;frame<10;frame++)yield return null;
    if(world.InteractionMarker.Visible)break;
   }
   Check(world.InteractionMarker.Visible,"NPC interaction visible");
   Canvas.ForceUpdateCanvases();
   foreach(var p in prompts.Where(p=>p.isActiveAndEnabled)){
    var mesh=p.canvasRenderer.GetMesh();Check(mesh!=null&&mesh.vertexCount>0,"Rendered "+p.name);
   }
   if(File.Exists(Environment.GetEnvironmentVariable("EDRATH_VIDEO_FFMPEG"))){
    var cam=world.Host.Arena.Binding.CameraRig.Output;
    var movie=cam.gameObject.AddComponent<MissionMovieCapture>();movie.Begin(cam,root);
    try{for(int frame=0;frame<10;frame++)yield return null;movie.Snapshot("DualShock");}
    finally{movie.Finish();Object.Destroy(movie);}
   }
   void Trace(string sample)=>File.AppendAllText(root+"/Cross.txt",sample+" selected="+EventSystem.current.currentSelectedGameObject?.name+" nav="+EventSystem.current.sendNavigationEvents+" blocked="+reader.GameplayBlocked+" suspended="+world.Host.Arena.Player.InputSuspended+" prompt="+world.InteractionMarker.Caption+" quest="+quests.QuestContextOpen+" open="+world.Host.Panel.IsOpen+" atlas="+atlas.Panel.Opened+"\n");
   reader.RuntimeActions.FindActionMap(GameplayInputReader.MapName).FindAction("Interact").performed+=ctx=>Trace("performed");
   Trace("before");yield return Pad(GamepadButton.South);Trace("after");Check(quests.QuestContextOpen,"Cross interacts with NPC");
   world.Host.Panel.Close();yield return null;
   yield return Key(UnityEngine.InputSystem.Key.M);
   Check(atlas.Panel.Opened,"Keyboard M still opens map");
   File.WriteAllLines(root+"/Checks.txt",checks);
   atlas.Panel.Close();
  }
  [UnityTest,Timeout(300000)]public IEnumerator ClearingWithoutPrototype()
  {
   foreach(var scene in new[]{"PrototypeRoom","SampleScene","Phase4CombatDemo","Phase5MandateDemo","Phase6InventoryDemo"})
    Check(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/"+scene+".unity")<0,"Excluded "+scene);
   foreach(var entry in new[]{"Phase4DemoMenuEntry","Phase5MenuEntry","Phase6MenuEntry"})Check(GameObject.Find(entry)==null,"Absent "+entry);
   yield return Campaign();yield return Wait(()=>world.Canonical.RegionalEntrancesReady,"Regional entrances");
   Check(GameObject.Find("PrototypeRoom")==null&&GameObject.Find("TrialOptions")==null,"No prototype room or trial controls");
   var c=world.Canonical;var player=world.Host.Arena.Player;
   yield return new WaitForSeconds(.6f);
   var cam=world.Host.Arena.Binding.CameraRig.Output;
   VeldrathCapture.RenderInteger(cam,root+"/Inicio.png",1280,720);
   var ground=Object.FindAnyObjectByType<VeldrathGround>();
   var view=new GameObject("Clearing audit").AddComponent<Camera>();
   view.CopyFrom(cam);view.enabled=false;view.fieldOfView=60;
   try{
    view.transform.position=new Vector3(4,25,-9);view.transform.LookAt(new Vector3(0,0,15));
    VeldrathCapture.Render(view,root+"/Bosque.png",1280,720);
    var t=ground.Ground.terrainData;var a=t.GetAlphamaps(0,0,t.alphamapWidth,t.alphamapHeight);
    for(int y=0;y<t.alphamapHeight;y++)for(int x=0;x<t.alphamapWidth;x++)if(a[y,x,1]>.001f)Assert.Fail("Old path paint remains");
    Check(GameObject.Find("SanctuaryPassage")==null,"Old entry and colliders gone");
    Check(GameObject.Find("RestStone_0")==null&&GameObject.Find("RestStone_1")==null,"Old grey markers retired");
    for(int i=0;i<4;i++)Check(GameObject.Find("RegionalDungeonEntrance_"+(i+1))!=null&&GameObject.Find("RegionalRestStone_"+(i+1))!=null,"D"+(i+1)+" and rest");
    player.Teleport(c.PortalPosition+Vector3.up*.04f,Quaternion.identity);Physics.SyncTransforms();yield return null;
    Check(!c.Travel()&&c.InteractionLabel()==null,"No old travel or prompt");
    foreach(float z in new[]{-4f,80f}){
     player.Teleport(ground.At(new Vector2(z<0?0:-1,z)),Quaternion.identity);Physics.SyncTransforms();yield return null;
     Check(world.NearestRest()!=null,"Rest preserved "+z);
    }
    var portal=c.RegionalEntrancePosition(0);
    player.Teleport(portal+Vector3.right*1.5f,Quaternion.identity);Physics.SyncTransforms();yield return new WaitForSeconds(.4f);
    view.transform.position=portal+new Vector3(18,4,0);view.transform.LookAt(portal+Vector3.up*2.5f);
    VeldrathCapture.Render(view,root+"/D1.png",1280,720);
    Check(c.InteractionLabel()!=null,"D1 interactable "+c.InteractionLabel());
    File.WriteAllLines(root+"/Checks.txt",checks);
   }finally{Object.Destroy(view.gameObject);}
  }


  [UnityTest,Timeout(300000)] public IEnumerator DiscoveryAndGrip()
  {
   var creator=CharacterCreatorView.Open(boot.Character,()=>{});
   yield return null;
   Assert.IsFalse(creator.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="CyclePreview"));
   Assert.IsFalse(creator.GetComponentsInChildren<UnityEngine.UI.Text>().Any(b=>b.text.Contains("Movimiento")));
   var choose=creator.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="ChoosePreviewWeapon"||b.name=="ChooseWeapon");
   for(int j=0;j<4&&creator.StartingWeapon!=WeaponKind.Bow;j++)choose.onClick.Invoke();
   Assert.AreEqual(WeaponKind.Bow,creator.StartingWeapon);
   for(int direction=0;direction<8;direction++)
   {
    creator.SetPreviewDirection(direction);
    yield return null;yield return null;
    Assert.AreEqual("Bow_"+Edrath.ArtTests.PixelMotionSet.Views[direction]+"_3",creator.PreviewSprite.name);
    foreach(var img in creator.GetComponentsInChildren<UnityEngine.UI.Image>())
     if(img.name=="HeldWeaponPreview"||img.name=="HeldGripPreview")Assert.IsFalse(img.enabled,img.name);
   }
   creator.SetPreviewDirection(0);
   yield return new WaitForSecondsRealtime(.6f);yield return Shot(creator.GetComponentInParent<Canvas>(),"Arco");
   Object.Destroy(creator.gameObject);yield return null;
   yield return Campaign();
   var lessons=PlayerLearningDirector.Current.Binding;
   lessons.Review("move");yield return null;yield return null;Assert.True(lessons.ToastVisible,"lesson");
   yield return Shot(Object.FindObjectsByType<Canvas>().First(x=>x.name=="PlayerLearningHints"),"Aviso");
   yield return Pad(GamepadButton.LeftStick);Assert.AreNotEqual("move",lessons.CurrentLesson,"L3");
   lessons.Review("camera");yield return null;yield return null;yield return Key(UnityEngine.InputSystem.Key.H);Assert.AreNotEqual("camera",lessons.CurrentLesson,"H");
   var map=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   yield return Wait(()=>map!=null&&map.Ready,"atlas");
   Assert.True(map.Open());yield return null;
   yield return Pad(GamepadButton.LeftShoulder);yield return Pad(GamepadButton.RightShoulder);yield return Pad(GamepadButton.North);
   Input.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.right,rightStick=Vector2.up});yield return null;yield return null;Input.QueueStateEvent(pad,new GamepadState());yield return null;
   Assert.IsFalse(map.Panel.transform.Find("RegionTabs").gameObject.activeInHierarchy);
   Assert.IsFalse(map.Panel.Map.gameObject.activeInHierarchy);
   Assert.True(map.Panel.Opened);
   yield return Shot(map.Panel.Canvas,"Descubrimiento",1280,720);
   yield return Pad(GamepadButton.East);Assert.False(map.Panel.Opened);
  }
  [UnityTest,Timeout(180000)] public IEnumerator WardrobeNavigation()
  {
   foreach(bool inGame in new[]{true,false})
   {
    bool cancelled=false;
    var creator=CharacterCreatorView.Open(new CharacterIdentity(),()=>cancelled=true,inGame?(System.Action<CharacterIdentity>)(_=>Assert.Fail("Unexpected save")):null);
    yield return null;
    GameObject Focus()=>EventSystem.current.currentSelectedGameObject;
    Assert.AreEqual("Atuendo",Focus().transform.parent.name);
    yield return Pad(GamepadButton.DpadRight);
    var value=Focus();
    Assert.AreEqual("Select",value.name);
    string Basis()=>CompleteOutfitLibrary.BaseFor(CompleteOutfitLibrary.OutfitFor(creator.Draft));
    var ids=CompleteOutfitLibrary.BaseIds;
    int start=System.Array.IndexOf(ids,Basis());
    Assert.GreaterOrEqual(start,0);
    for(int i=1;i<=ids.Length;i++)
    {
     yield return Pad(GamepadButton.DpadRight);
     Assert.AreSame(value,Focus());
     Assert.AreEqual(ids[(start+i)%ids.Length],Basis());
    }
    yield return Key(UnityEngine.InputSystem.Key.LeftArrow);
    Assert.AreEqual(ids[(start+ids.Length-1)%ids.Length],Basis());
    yield return Key(UnityEngine.InputSystem.Key.RightArrow);
    Assert.AreEqual(ids[start],Basis());
    yield return Pad(GamepadButton.DpadUp);
    Assert.AreEqual("Atuendo",Focus().transform.parent.name);
    foreach(var category in new[]{"Paleta","Identidad"})
    {
     yield return Pad(GamepadButton.DpadDown);
     Assert.AreEqual(category,Focus().transform.parent.name);
     yield return Pad(GamepadButton.DpadRight);
     Assert.AreEqual("Select",Focus().name);
     yield return Pad(GamepadButton.DpadUp);
     Assert.AreEqual(category,Focus().transform.parent.name);
    }
    yield return Pad(GamepadButton.East);
    Assert.IsTrue(cancelled);
    yield return null;
   }
  }
  [UnityTest,Timeout(360000)] public IEnumerator OathDeath()
  {
   yield return Campaign();
   var arena=world.Host.Arena;var rest=world.RestPoints.Single(p=>p.Id=="veldrath-town-plaza");
   arena.Player.Teleport(rest.transform.position+Vector3.forward*.8f+Vector3.up*.035f,Quaternion.identity);
   Physics.SyncTransforms();yield return null;
   Check(world.TryRest(rest,out var error),"Guardado en plaza "+error);
   var file=boot.CampaignSaves.FilePath;var data=File.ReadAllText(file);
   for(int n=0;n<2;n++){
    arena.Player.Teleport(rest.transform.position+Vector3.forward*5,Quaternion.identity);
    yield return new WaitForSeconds(1);
    Check(arena.PlayerVitals.ReceiveAt(new DamageHit(100000,null,2,(ulong)(901+n)),Time.time),"Daño letal");
    yield return Wait(()=>GameObject.Find("Juramento de muerte")!=null,"Pantalla",5);
    var canvas=GameObject.Find("Juramento de muerte").GetComponent<Canvas>();
    var title=canvas.GetComponentsInChildren<TMPro.TMP_Text>().Single(x=>x.name=="MORISTE");
    Check(title.alpha<.1f,"Título oculto en la caída");
    yield return new WaitForSecondsRealtime(.4f);
    var toll=canvas.GetComponentInChildren<AudioSource>();
    Check(toll.isPlaying&&toll.clip.name=="EdrathDeathKnell","Campanada activa");
    yield return Wait(()=>title.alpha>.99f,"Entrada del título",6);
    yield return new WaitForSecondsRealtime(1.2f);
    var text=canvas.GetComponentsInChildren<TMPro.TMP_Text>().Single(x=>x.name=="Eco");
    Check(text.text==""&&!Resources.FindObjectsOfTypeAll<AudioSource>().Any(src=>src.clip!=null&&src.clip.name=="heroDeath"&&src.isPlaying),"Silencio hasta confirmar");
    if(n==0){
     yield return Shot(canvas,"Moriste",1280,720);
     yield return new WaitForSecondsRealtime(10);
     Check(!arena.PlayerVitals.Alive&&File.ReadAllText(file)==data,"Espera confirmación sin modificar partida");
     yield return Pad(GamepadButton.South);
    }else{
     yield return Shot(canvas,"Luto",1280,720);
     yield return Key(UnityEngine.InputSystem.Key.Enter);
    }
    yield return Wait(()=>arena.PlayerVitals.Alive&&!canvas.gameObject.activeSelf,"Retorno "+n,7);
    bool Playing(string id)=>Resources.FindObjectsOfTypeAll<AudioSource>().Any(src=>src.clip!=null&&src.clip.name==id&&src.isPlaying);
    if(n==0){
     yield return Wait(()=>Playing("heroDeath"),"Reacción tras reaparecer",8);
     yield return Wait(()=>Playing("oath"),"Respuesta del Mandato",12);
     yield return Wait(()=>!Playing("oath"),"Fin de respuesta",15);
    }else{yield return new WaitForSecondsRealtime(2);Check(!Playing("heroDeath")&&!boot.PendingResurrection,"Sin repetición");}
    Check(Vector3.Distance(arena.Player.transform.position,rest.transform.position)<1.2f,"Posición de la plaza");
    yield return new WaitForSeconds(.6f);
    Check(world.TryRest(rest,out error)&&boot.CampaignSaves.Load().Data.firstDeathHeard,"Persistencia "+error);
   }
   boot.MandateRetorts=1;
   Check(arena.StartNextWave(),"Encuentro");
   var q=Object.FindAnyObjectByType<VeldrathQuestWorld>();
   float began=Time.time;
   yield return new WaitForSeconds(5);
   Check(!q.MandateSpeaking,"Sin burla temprana");
   yield return Wait(()=>q.LastMurmur=="mock4","Burla",60);
   Check(Time.time-began>=27.95f&&statusOfVoice(),"Tiempo real y clip de burla");
   bool statusOfVoice()=>Resources.FindObjectsOfTypeAll<AudioSource>().Any(src=>src.clip!=null&&src.clip.name=="mock4"&&src.isPlaying);
   var status=arena.PlayerVitals.CombatDebuffs;
   yield return Wait(()=>status.StaminaCostMultiplier>1.17f,"Agotamiento",7);
   yield return new WaitForSeconds(5.5f);
   Check(status.StaminaCostMultiplier==1&&boot.MandateRetorts==2,"Expiración sin acumulación");
  }
  [UnityTest,Timeout(180000)] public IEnumerator PilgrimLookAndBeacon()
  {
   var library=CompleteOutfitLibrary.Load();
   foreach(string id in CompleteOutfitLibrary.Ids.SkipWhile(x=>x!="briar")){
    var look=new CharacterIdentity{CompleteOutfit=id,FullLookVersion=1};
    look.Validate();Assert.AreEqual(id,CompleteOutfitLibrary.OutfitFor(look));
    Assert.True(library.TrySet(id,out var set));Assert.AreEqual(944,set.frames.Length);
    foreach(var page in set.frames.GroupBy(f=>f.page)){
     Assert.True(page.Key.StartsWith("PilgrimWeave/"+id+"-"));
     var texture=page.First().LoadPage();Assert.NotNull(texture,page.Key);
     Assert.True(page.All(f=>f.rect.xMin>=0&&f.rect.yMin>=0&&f.rect.xMax<=texture.width&&f.rect.yMax<=texture.height));
     Resources.UnloadAsset(texture);
    }
    yield return null;
   }
   yield return Campaign();
   foreach(var point in world.RestPoints)Assert.NotNull(point.transform.Find("Hito de savia/Ámbar"),point.Id);
   var plaza=world.RestPoints.Single(x=>x.Id=="veldrath-town-plaza");
   world.Host.Arena.Player.Teleport(plaza.transform.position+Vector3.forward*.85f+Vector3.up*.035f,Quaternion.identity);
   Physics.SyncTransforms();yield return null;
   Assert.AreEqual(plaza,world.NearestRest());
  }
  [UnityTest,Timeout(180000)] public IEnumerator SkipOpeningControl()
  {
   Assert.True(boot.BeginPrologue());
   yield return Wait(()=>Object.FindAnyObjectByType<Edrath.Prologue.PrologueEntryTransition>()!=null&&!boot.Scenes.IsLoading,"Entrada");
   yield return new WaitForSecondsRealtime(1.5f);
   Assert.NotNull(GameObject.Find("Omitir introducción"));
   yield return Key(UnityEngine.InputSystem.Key.Enter);
   yield return Wait(()=>Object.FindAnyObjectByType<Edrath.Prologue.PrologueExplorationBinding>()?.Ready==true&&!boot.Scenes.IsLoading,"Ruinas",50);
   var interaction=Object.FindAnyObjectByType<Edrath.Prologue.PrologueInteractionDirector>();
   yield return Wait(()=>!Edrath.Prologue.PrologueTransitionHost.InProgress,"Fundido",10);
   interaction.Binding.OrbitControl.ApplyApplicationFocus(true);interaction.Binding.OrbitControl.ResumeWorld();
   yield return Wait(()=>interaction.CanControl,"Control al omitir",10);
   var node=interaction.Targets.First(n=>n.Kind==Edrath.Prologue.PrologueInteractionKind.Mechanism);
   Assert.True(Physics.Raycast(node.Approach.position+Vector3.up*4,Vector3.down,out var floor,15,interaction.Binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore));
   var where=floor.point+.05f*Vector3.up;
   interaction.Binding.Player.Teleport(where,Quaternion.LookRotation(Vector3.ProjectOnPlane(node.transform.position-where,Vector3.up)));
   Physics.SyncTransforms();yield return null;
   yield return new WaitForSecondsRealtime(.4f);
   interaction.Rescan();
   var pos=interaction.Binding.Player.transform.position;
   var focus=Edrath.Prologue.PrologueInteractionDirector.FocusPoint(node);
   Physics.Linecast(pos+Vector3.up*1.45f,focus,out var hit,interaction.Binding.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore);
   File.WriteAllText(root+"/Prompt.txt",$"Pos {pos} focus {focus} control {interaction.CanControl} hit {hit.collider} {node.Prompt}");
   yield return Wait(()=>interaction.Selected==node,"Mecanismo",4);
   yield return null;
   var promptView=interaction.GetComponent<Edrath.Prologue.ProloguePromptView>();
   File.AppendAllText(root+"/Prompt.txt"," canvas="+promptView.Canvas+" UI="+string.Join(",",Object.FindObjectsByType<WorldMarkerView>().Select(x=>x.name+" / "+x.Caption+" / "+x.Visible)));
   yield return Wait(()=>promptView.InteractionMarker!=null&&promptView.InteractionMarker.Visible&&promptView.InteractionMarker.Caption.Contains("Interactuar"),"Cartel de interacción",3);
   yield return Shot(promptView.Canvas,"Mecanismo",1280,720);
   yield return Key(UnityEngine.InputSystem.Key.E);
   yield return Wait(()=>interaction.MechanismActivated,"Accionar el mecanismo",5);
   yield return new WaitForSeconds(2);
   var contact=Object.FindAnyObjectByType<Edrath.Prologue.PrologueContactDirector>();
   interaction.Binding.Player.Teleport(contact.Approach.position,Quaternion.identity);
   Physics.SyncTransforms();yield return null;yield return null;
   File.AppendAllText(root+"/Prompt.txt",$" contact {contact.Approach.position} player {interaction.Binding.Player.transform.position} started {contact.Started} ready {interaction.Binding.Ready} gate {interaction.MechanismActivated} time {Time.timeScale}");
   yield return Wait(()=>contact.Started,"Fragmento",5);
   yield return Wait(()=>contact.Clock>=8,"Onda",15);
   VeldrathCapture.Render(interaction.Binding.View,root+"/Contact.png");
  }
  [UnityTest,Timeout(210000)] public IEnumerator RestQuarterAndCooldown()
  {
   yield return Campaign();
   var arena=world.Host.Arena;
   var point=world.RestPoints.Single(x=>x.Id=="veldrath-town-plaza");
   arena.Player.Teleport(point.transform.position+Vector3.forward*.85f+Vector3.up*.035f,Quaternion.identity);
   Physics.SyncTransforms();yield return null;
   var vitals=arena.PlayerVitals;
   var state=vitals.CaptureResources(Time.time);
   state.health=.3f;state.stamina=.55f;state.mana=.95f;
   vitals.RestoreResources(state,Time.time);
   Assert.True(world.TryRest(point,out var err),err);
   Assert.AreEqual(.55f,vitals.Health.Fraction,.001f);Assert.AreEqual(.8f,vitals.Stamina.Fraction,.001f);Assert.AreEqual(1f,vitals.Mana.Fraction,.001f);
   Assert.Greater(vitals.RestRemaining,110);
   Assert.True(world.TryRest(point,out err),err);
   Assert.AreEqual(.55f,vitals.Health.Fraction,.001f);
   var saved=boot.CampaignSaves.Load().Data.mandateResources;
   Assert.Greater(saved.nextRestUtc,DateTime.UtcNow.Ticks);
   Assert.AreEqual(.55f,saved.health,.001f);
   Assert.True(world.LoadSaved());
   Assert.AreEqual(.55f,vitals.Health.Fraction,.001f);
   Assert.False(vitals.PrepareRest(vitals.CaptureResources(Time.time)));
   File.WriteAllText(root+"/Rest.txt","Vida 30 a 55, resistencia 55 a 80, maná 95 a 100. Segundo guardado y carga 55. Espera "+vitals.RestRemaining);
  }
[UnityTest,Timeout(300000)]public IEnumerator FarewellGallery()
  {
   yield return Campaign();
   var a=world.Host.Arena;
   var hud=a.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
   var origin=a.Player.transform.position;
   Assert.True(UnityEngine.AI.NavMesh.SamplePosition(origin+Vector3.forward*13,out var spot,16,UnityEngine.AI.NavMesh.AllAreas));
   foreach(string path in new[]{"Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"}){
    var p=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/"+path+".asset");
    Assert.NotNull(p);
    a.Profiles=new[]{p};a.Waves=new[]{new Edrath.Enemies.ArenaWave{Label=p.DisplayName,Enemies=new[]{new Edrath.Enemies.EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=spot.position}}}};
    Assert.True(a.RestoreEncounterCheckpoint(0));Assert.True(a.StartNextWave());
    var boss=a.Actors[0];yield return null;yield return null;
    Assert.True(System.Array.Exists(boss.Definition.Attacks,m=>m.Label==Edrath.Enemies.EnemyAbilityCatalogue.Eclipse(p.Id).Label),p.Id);
    string id=path.Split('/')[1];
    var rig=a.Binding.CameraRig;
    rig.UseFreeOrbit();rig.SetOrbitAngles(0,12);rig.SnapToTarget();
    yield return new WaitForSeconds(1.2f);
    boss.Vitals.ReceiveAt(new Edrath.Character.DamageHit(100000,world.Host.Actor.gameObject,1,87001UL),Time.time+2);
    yield return null;Assert.False(boss.Vitals.Alive);
    Assert.NotNull(Object.FindAnyObjectByType<Edrath.Enemies.GuardianFarewell>());
    for(int step=0;step<3;step++){
      yield return new WaitForSeconds(step==0?.43f:.66f);
      var cam=rig.Output;var oldPos=cam.transform.position;var oldRot=cam.transform.rotation;
      var target=Object.FindAnyObjectByType<Edrath.Enemies.GuardianFarewell>().transform.position;
      try{
       cam.transform.position=target+new Vector3(1.7f,.9f,-1.2f)*Mathf.Max(p.Height,2.4f);
       cam.transform.LookAt(target+Vector3.up*.25f);
       VeldrathCapture.Render(cam,root+"/"+id+"-"+step+".png");
      }finally{cam.transform.SetPositionAndRotation(oldPos,oldRot);}
    }
    yield return new WaitForSeconds(2);
    Assert.IsNull(Object.FindAnyObjectByType<Edrath.Enemies.GuardianFarewell>());
    a.RestoreEncounterCheckpoint(0);yield return null;yield return null;
    
   }
     }
  [UnityTest,Timeout(300000)]public IEnumerator LivingScenes(){
   yield return Campaign();
   var actor=world.Host.Actor;var bag=actor.Session;
   var pulse=actor.GetComponent<ForestPulse>();Assert.IsNotNull(pulse);
   var a=world.Host.Arena;var rig=a.Binding.CameraRig;
   var hud=a.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
   var q=actor.GetComponent<VeldrathQuestWorld>();
   yield return Wait(()=>q.Ready&&q.GatheringPoint(4).HasValue,"Trade sites",30);
   var market=world.RestPoints.First(x=>x.Id=="veldrath-town-plaza");
   a.Player.Teleport(market.transform.position+Vector3.back,Quaternion.identity);
   rig.UseFreeOrbit();rig.SetOrbitAngles(0,13);rig.SnapToTarget();Physics.SyncTransforms();
   yield return new WaitForSeconds(.8f);
   VeldrathCapture.Render(rig.Output,root+"/Plaza.png");
   var shop=world.Host.Sources.First(x=>x.Kind==Edrath.Phase6.ResourceSourceKind.Merchant);
   Assert.False(shop.ShopClosed);
   bag.AdvanceSky(13*60);yield return new WaitForSeconds(.6f);
   Assert.True(shop.ShopClosed);Assert.True(pulse.Night);
   VeldrathCapture.Render(rig.Output,root+"/Noche.png");
   var effects=actor.GetComponent<Edrath.Enemies.CombatStatusReceiver>();
   Assert.NotNull(effects);effects.ApplyRoot(3);yield return new WaitForSeconds(.25f);
   yield return Shot(hud,"Estados",1280,720);effects.Clear();
   bag.AdvanceSky(11*60);yield return new WaitForSeconds(.3f);Assert.False(shop.ShopClosed);
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;
   yield return Key(UnityEngine.InputSystem.Key.G);yield return Key(UnityEngine.InputSystem.Key.F);
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Filtro",1280,720);
   atlas.Panel.Close();yield return null;
   var station=world.Host.Stations;var smith=world.Host.Sources.First(x=>x.Kind==Edrath.Phase6.ResourceSourceKind.Blacksmith);
   for(int j=0;j<24&&!smith.InReach(actor);j++){
    a.Player.Teleport(smith.transform.position+Quaternion.Euler(0,30*j,0)*Vector3.back*(j<12?1.5f:.9f),Quaternion.identity);Physics.SyncTransforms();yield return null;
   }
   Assert.True(station.Open(smith));yield return null;station.Select("forge.oath");yield return null;
   yield return Shot(station.Canvas,"Anillo",1280,720);station.Close();yield return null;
   for(int j=10;j<15;j++)Assert.True(bag.Claim("veldrath:trade:"+ForestSmith.Parts[j]+":victory",0,Array.Empty<ItemStack>()));
   yield return Wait(()=>bag.Count("trophy.husk")==1,"Proof of five hunts",15);
   for(int j=10;j<15;j++)Assert.AreEqual(1,bag.Count("trophy."+ForestSmith.Parts[j]));
   Assert.False(bag.CanForge("forge.oath"));
   var panel=world.Host.Panel;
   Assert.True(panel.Open());panel.Select("trophy.husk");yield return null;
   yield return Shot(panel.Canvas,"Trofeos",1280,720);panel.Close();yield return null;
   File.WriteAllText(root+"/Checks.txt","Night closure, reopening, timed status, atlas, smith and five unique claims. Incomplete recipe locked.");
  }
  [UnityTest,Timeout(400000)]public IEnumerator RoadAlbum(){
   yield return Campaign();
   var a=world.Host.Arena;var actor=world.Host.Actor;var bag=actor.Session;
   var q=actor.GetComponent<VeldrathQuestWorld>();
   yield return Wait(()=>q.Ready&&q.GatheringPoint(4).HasValue,"Physical sites",20);
   var pulse=actor.GetComponent<ForestPulse>();
   var rig=a.Binding.CameraRig;rig.UseFreeOrbit();
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   var survey=atlas.Session;var point=actor.transform.position;
   for(int i=0;i<4;i++){
    var here=point+Vector3.right*(i*12);survey.Survey(0,here);
    int key=Edrath.Exploration.ExplorationSession.CellKey(0,here);
    Assert.True(survey.TogglePin(key,i));survey.Restore(survey.Capture());Assert.AreEqual(i,survey.PinStyle(key));
   }
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Marcas",1280,720);atlas.Panel.Close();yield return null;
   var plaza=world.RestPoints.First(x=>x.Id=="veldrath-town-plaza");
   a.Player.Teleport(plaza.transform.position+Vector3.back*.8f,Quaternion.identity);Physics.SyncTransforms();
   yield return new WaitForSeconds(.5f);
   Assert.True(world.RestPanel.Open(plaza));yield return null;yield return Shot(world.RestPanel.GetComponent<Canvas>(),"Totem",1280,720);world.RestPanel.Close();yield return null;
   void Frame(Vector3 target,string label,float distance){
    var cam=rig.Output;var before=cam.transform.position;var rotation=cam.transform.rotation;
    try{
     bool lifted=label.StartsWith("Alto");
     cam.transform.position=target+Vector3.back*distance+Vector3.up*(distance*(lifted?.83f:.23f));cam.transform.LookAt(target);
     if(lifted)foreach(var bb in Object.FindObjectsByType<Edrath.ArtTests.SpriteYBillboard>(FindObjectsSortMode.None))if((bb.transform.position-target).sqrMagnitude<20)bb.FaceCamera();
     VeldrathCapture.Render(cam,root+"/"+label+".png");
    }finally{cam.transform.SetPositionAndRotation(before,rotation);}
   }
   foreach(string id in new[]{"Venado","Cuervo","Liebre","Luciérnaga"}){
    if(id=="Luciérnaga")bag.AdvanceSky(13*60);
    yield return new WaitForSeconds(.35f);
    var body=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(r=>r.name==id&&r.enabled).OrderBy(r=>Vector3.Distance(r.transform.position,actor.transform.position)).First();
    Frame(body.bounds.center,id,Mathf.Max(1,body.bounds.size.y*2.4f));
   }
   bag.AdvanceSky(11*60);
   var citizen=Object.FindObjectsByType<UrbanResident>(FindObjectsSortMode.None).FirstOrDefault(x=>!x.Definition.Conversing);
   yield return new WaitForSeconds(.5f);
   var delivery=GameObject.Find("Entrega del mercado");
   if(delivery){
    citizen=Object.FindObjectsByType<UrbanResident>(FindObjectsSortMode.None).OrderBy(x=>Vector3.Distance(x.transform.position,delivery.transform.position)).First();
    if(UnityEngine.AI.NavMesh.SamplePosition(citizen.transform.position+Vector3.back*3,out var near,2,UnityEngine.AI.NavMesh.AllAreas))a.Player.Teleport(near.position+Vector3.up*.05f,Quaternion.identity);
    yield return new WaitForSeconds(.4f);
    Frame(citizen.transform.position+Vector3.up*.85f,"Oficio",2.6f);
    Frame(citizen.transform.position+Vector3.up*.85f,"AltoOficio",2.4f);
   }
   for(int k=0;k<5;k++){
    if(k==4)bag.AdvanceSky(13*60);
    int j=k==4?5:(k-bag.RoadSeed+8)%4;
    var center=q.GatheringPoint(j).Value;
    bool started=false;
    for(int attempt=0;attempt<12&&!started;attempt++){
     if(!UnityEngine.AI.NavMesh.SamplePosition(center+Quaternion.Euler(0,attempt*30,0)*Vector3.back*8,out var spot,2,UnityEngine.AI.NavMesh.AllAreas))continue;
     a.Player.Teleport(spot.position+Vector3.up*.05f,Quaternion.identity);Physics.SyncTransforms();
     world.Canonical.AutomaticEncounters=true;yield return new WaitForSeconds(1.18f);
     started=pulse.CurrentIncident==k;
     if(!started&&a.State==Edrath.Enemies.ArenaState.Fighting)break;
    }
    world.Canonical.AutomaticEncounters=false;
    File.AppendAllText(root+"/Road.txt",k+" stage="+pulse.CurrentIncident+" active="+world.Canonical.ActiveRegionalEncounter+"\n");
    Assert.True(started,"Road "+k);
    yield return new WaitForSeconds(.5f);
    if(k==2||k==4){
     var body=a.Actors[0].GetComponentInChildren<Edrath.Enemies.EnemyPresentation>().BodyRenderer;
     Frame(body.bounds.center,"Alto"+k,Mathf.Max(1.95f,body.bounds.size.y*1.55f));
     var camera=rig.Output;var eye=camera.transform.position;var aim=camera.transform.rotation;
     try{
      for(int turn=0;turn<4;turn++){
       var target=body.bounds.center;
       camera.transform.position=target+Quaternion.Euler(0,turn*90,0)*new Vector3(.35f,.6f,-1)*Mathf.Max(2f,body.bounds.size.y*1.75f);
       camera.transform.LookAt(target);
       a.Actors[0].GetComponentInChildren<Edrath.ArtTests.SpriteYBillboard>()?.FaceCamera();
       VeldrathCapture.Render(camera,root+"/Ronda"+k+turn+".png");
      }
     }finally{camera.transform.SetPositionAndRotation(eye,aim);}
    }else Frame(pulse.IncidentPoint+Vector3.up*.75f,"Alto"+k,k==1?2.2f:4);
    Frame(k==2||k==4?a.Actors[0].transform.position+Vector3.up*.8f:pulse.IncidentPoint+Vector3.up*.85f,"Encuentro"+k,k==1?3.3f:k==2||k==4?4.3f:6.8f);
    if(k==4){
     var wolf=a.Actors[0];
     a.Player.Teleport(wolf.transform.position+Vector3.back*1.5f,Quaternion.identity);
     float end=Time.time+6;
     while(Time.time<end&&wolf.Attack.Stage!=Edrath.Enemies.EnemyAttackStage.Windup)yield return null;
     if(wolf.Attack.Stage==Edrath.Enemies.EnemyAttackStage.Windup){
      var eye=new GameObject("ReverseView").AddComponent<Camera>();eye.enabled=false;
      eye.transform.position=a.Player.transform.position+Vector3.up;
      eye.transform.forward=(eye.transform.position-wolf.Muzzle).normalized;
      pulse.enabled=false;
      try{pulse.ReadWarning(eye);yield return Shot(a.GetComponent<Edrath.Enemies.ArenaHud>().Canvas,"Aviso",1280,720);}
      finally{pulse.enabled=true;Object.Destroy(eye.gameObject);}
     }
    }
    if(k==1){
     a.Player.Teleport(pulse.IncidentPoint+Vector3.up*.05f,Quaternion.identity);yield return null;
     Assert.True(pulse.TryInteract());Assert.False(pulse.TryInteract());
    }else{
     foreach(var enemy in a.Actors.ToArray())enemy.Vitals.ReceiveAt(new DamageHit(100000,actor.gameObject,1,(ulong)(781+enemy.SpawnId)),Time.time+1);
    }
    yield return Wait(()=>bag.HasClaimed("veldrath:road:"+k)&&pulse.CurrentIncident<0,"Resolved "+k,15);
    if(k!=4){float speed=Time.timeScale;try{Time.timeScale=8;yield return new WaitForSeconds(40.5f);}finally{Time.timeScale=speed;}}
   }
  }
  [UnityTest,Timeout(300000)]public IEnumerator ForgeAlbum(){
   yield return Campaign();
   var actor=world.Host.Actor;var bag=actor.Session;var panel=world.Host.Panel;
   var q=actor.GetComponent<VeldrathQuestWorld>();yield return Wait(()=>q.Ready,"sites");
   var gear=ForestSmith.Drop(6,3,0);
   Assert.True(bag.Claim("review:equipment",0,new[]{new ItemStack(gear,1),new ItemStack("trophy.marrow",1),new ItemStack("material.coins",150)}));
   Assert.False(bag.CanForge("forge.oath"));
   foreach(var id in new[]{"garden","quarry","oak","trail","vein","apiary","kiln","spring","watch","bell","fang","thorn","shield","ash","husk"}){
     Assert.True(bag.Claim("veldrath:trade:"+id,0,Array.Empty<ItemStack>()));
   }
   for(int k=10;k<15;k++)Assert.True(bag.Claim("veldrath:trade:"+ForestSmith.Parts[k]+":victory",0,Array.Empty<ItemStack>()));
   yield return Wait(()=>bag.Count("trophy.husk")==1,"relics",20);
   Assert.AreEqual(15,bag.ExploredTrades);Assert.True(bag.CanForge("forge.oath"));
   Assert.True(bag.Craft("forge.oath"));Assert.False(bag.Craft("forge.oath"));
   Assert.True(bag.Wear(GearSlot.LeftRing,"forge.oath"));Assert.GreaterOrEqual(bag.ManaBonus,18);
   Assert.False(bag.Recycle("forge.oath"));Assert.True(panel.Open());panel.Select(gear);yield return null;
   yield return Click(Button(panel.Canvas.transform,"CompareSelected"));
   yield return Shot(panel.Canvas,"Comparacion",1280,720);
   yield return Click(Button(panel.transform,"DiscardSelected"));yield return Shot(panel.Canvas,"Reciclaje",1280,720);
   panel.Close();yield return null;
   int count=bag.Count("trophy.shard");Assert.True(bag.Recycle(gear));Assert.AreEqual(count+4,bag.Count("trophy.shard"));
   Assert.False(bag.Recycle(gear));
   var kit=new[]{GearSlot.Chest,GearSlot.Head,GearSlot.Gloves,GearSlot.Legs,GearSlot.Boots,GearSlot.RightRing};
   int prior=0;
   for(int n=0;n<6;n++){
    string id=ForestSmith.Forged[n];Assert.True(bag.Claim("review:kit:"+n,0,new[]{new ItemStack(id,1)}));
    prior=bag.PhysicalGuard;Assert.True(bag.Wear(kit[n],id));
   }
   Assert.AreEqual(6,bag.ForestSet);Assert.AreEqual(prior+5,bag.PhysicalGuard);
   Assert.True(panel.Open());panel.Select("forge.oath");yield return null;yield return Shot(panel.Canvas,"Conjunto",1280,720);panel.Close();
   yield return new WaitForSeconds(1.6f);Assert.AreEqual(0,bag.Count("trophy.husk"));
  }
  [UnityTest,Timeout(300000)] public IEnumerator BakeLastBreath(){
   const int cell=224,width=1344;
   int k=0;
   foreach(string path in new[]{"Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"}){
    var def=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/"+path+".asset");
    var art=def.DirectionalArt;
    var tex=new Texture2D(2,2);Assert.True(tex.LoadImage(File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(art.Frame(0,0).texture))));
    var input=tex.GetPixels32();
    Color32 glow=new Color32[]{new(255,179,68,255),new(115,255,213,255),new(237,152,255,255),new(255,239,175,255)}[k];
    for(int d=0;d<8;d++){
     var atlas=new Texture2D(width,cell*4,TextureFormat.RGBA32,false);
     var dst=new Color32[width*cell*4];
     for(int f=0;f<24;f++){
      float u=Mathf.Clamp01((f-3)/20f);
      int baseX=f%6*cell,baseY=(3-f/6)*cell;
      var pose=art.Frame(f<2?6:f<(k==3?11:6)?0:7,d);
      var rect=pose.rect;
      int w=(int)rect.width,h=(int)rect.height;
      Assert.LessOrEqual(rect.xMax,tex.width);
      int drawn=0;
      for(int y=0;y<h;y++)for(int x=0;x<w;x++){
       Color32 col=input[(y+(int)rect.y)*tex.width+x+(int)rect.x];if(col.a<32)continue;
       float px=x-pose.pivot.x,py=y-pose.pivot.y;
       float level=Mathf.Clamp01(py/137),side=Mathf.Sign(px);
       int seed=((x/8)*613+(y/9)*193+(x/8)*(y/9)*67)%97;
       float r=seed/97f;
       float split=Mathf.Clamp01((u-.2f-r*.17f)*1.6f);
       float z=0;
       if(f<5)py+=level*(f==1?7:3);
       if(k==0){
        float fall=Mathf.Clamp01(split*1.4f);
        px+=side*fall*(5+21*r+level*12);
        py=Mathf.Max(r*6,py+split*(38*r-120*split));z=split*(r-.5f)*42;
       }else if(k==1){
        float web=Mathf.SmoothStep(0,1,u);
        float angle=web*(1.5f+r*.6f);
        float ax=px,ay=py-48;
        px=(ax*Mathf.Cos(angle)-ay*Mathf.Sin(angle))*(1-web*.94f);
        py=48+(ax*Mathf.Sin(angle)+ay*Mathf.Cos(angle))*(1-web*.94f)+web*20;
        z=web*(r-.5f)*35;
       }else if(k==2){
        float lift=Mathf.Clamp01((u-.1f-r*.36f)*1.5f);
        px+=lift*(Mathf.Sin(6*r+u*5)*21+side*9);
        py+=lift*(26+45*r);z=lift*20*Mathf.Cos(r*6);
       }else{
        float up=Mathf.Clamp01(u*1.7f);
        py+=up*level*14+split*(22+22*r);
        px=px*(1-.65f*split*(1-level))+split*Mathf.Sin(9*r)*6;
       }
       float fade=Mathf.Clamp01((u-.44f-r*.28f)*3.45f);
       if(fade>=1)continue;
       if(split>0&&((x+seed)%8==0||y%9==0||k==3&&level>.7f))col=Color32.Lerp(col,glow,split);
       col.a=(byte)(col.a*(1-fade));
       int xx=Mathf.RoundToInt(112+px*300/(300+z)),yy=Mathf.RoundToInt(12+py);
       if(xx<0||xx>=cell||yy<0||yy>=cell)continue;
       dst[baseX+xx+(baseY+yy)*width]=col;drawn++;
      }
      Assert.Greater(drawn,10,def.Id+" "+d+" "+f);
     }
     atlas.SetPixels32(dst);atlas.Apply();
     File.WriteAllBytes(root+"/Breath"+k+"_"+d+".png",atlas.EncodeToPNG());
     Object.Destroy(atlas);yield return null;
    }
    Object.Destroy(tex);k++;
   }
  }
  [UnityTest,Timeout(900000)] public IEnumerator LastBreathFilm(){
   yield return Campaign();
   var a=world.Host.Arena;var rig=a.Binding.CameraRig;rig.UseFreeOrbit();
   Assert.True(UnityEngine.AI.NavMesh.SamplePosition(a.Player.transform.position+Vector3.forward*13,out var spot,16,UnityEngine.AI.NavMesh.AllAreas));
   int old=Time.captureFramerate,k=0;
   try{
    Time.captureFramerate=24;
    foreach(string path in new[]{"Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"}){
     var p=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/"+path+".asset");
     a.Profiles=new[]{p};a.Waves=new[]{new Edrath.Enemies.ArenaWave{Label=p.DisplayName,Enemies=new[]{new Edrath.Enemies.EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=spot.position}}}};
     Assert.True(a.RestoreEncounterCheckpoint(0));Assert.True(a.StartNextWave());
     var boss=a.Actors[0];boss.Brain.enabled=false;
     yield return null;yield return null;
     var pres=boss.GetComponentInChildren<Edrath.Enemies.EnemyPresentation>();
     var cam=rig.Output;
     var seen=new HashSet<int>();
     var target=pres.BodyRenderer.bounds.center;
     float size=Mathf.Max(2.4f,p.Height);
     for(int frame=0;frame<108;frame++){
      if(frame==22){
       boss.Vitals.ReceiveAt(new DamageHit(100000,world.Host.Actor.gameObject,1,87001UL),Time.time+2);
       Assert.False(boss.Vitals.Alive);
      }
      yield return null;
      var fx=Object.FindAnyObjectByType<Edrath.Enemies.GuardianFarewell>();
      if(fx)seen.Add(fx.FrameIndex);
      var save=cam.transform.position;var rot=cam.transform.rotation;
      try{
       float u=Mathf.SmoothStep(0,1,frame/105f);
       cam.transform.position=target+new Vector3(.18f+.14f*u,.38f,-1)*size*(1.96f+u*.64f);
       cam.transform.LookAt(target+Vector3.up*(.09f+.28f*u));
       VeldrathCapture.Render(cam,root+"/"+(k*108+frame).ToString("D4")+".png",1280,720);
      }finally{cam.transform.SetPositionAndRotation(save,rot);}
     }
     File.AppendAllText(root+"/Frames.txt",p.Id+" "+seen.Count+" poses\n");
     Assert.AreEqual(24,seen.Count);Assert.False(seen.Contains(-1));
     Assert.IsNull(Object.FindAnyObjectByType<Edrath.Enemies.GuardianFarewell>());
     a.RestoreEncounterCheckpoint(0);yield return null;yield return null;k++;
    }
   }finally{Time.captureFramerate=old;}
  }
  [UnityTest,Timeout(360000)] public IEnumerator LoadingPages(){
   var live=Object.FindAnyObjectByType<LoadingOverlay>();Assert.NotNull(live);
   var group=live.GetComponent<CanvasGroup>();
   Assert.True(boot.BeginCampaign());yield return null;
   float last=0;int count=0;
   while(boot.Scenes.IsLoading){
    Assert.GreaterOrEqual(boot.Scenes.Progress,last);
    last=boot.Scenes.Progress;
    if(group.blocksRaycasts&&group.alpha==1&&live.transform.Find("LoadingIdentity").gameObject.activeInHierarchy)count++;
    yield return null;
   }
   yield return null;yield return null;Assert.Greater(count,0);Assert.AreEqual(1,boot.Scenes.Progress);
   Assert.False(group.blocksRaycasts);Assert.AreEqual(0,group.alpha);
   Assert.False(live.transform.Find("LoadingIdentity").gameObject.activeSelf);
   var obj=new GameObject("LoadingReview",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
   try{
    var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
    var review=obj.AddComponent<EdrathLoadingPresentation>();review.enabled=false;
    var pages=new[]{PhaseOneScenes.MainMenu,Edrath.Prologue.PrologueScenes.Village,Edrath.Prologue.PrologueScenes.Ruins,PhaseSevenScenes.Reference,PhaseSevenScenes.FirstLament,PhaseSevenScenes.WhisperGrove,PhaseSevenScenes.BlackPollen,PhaseSevenScenes.Sanctuary};
    for(int n=0;n<pages.Length;n++){
     review.InspectPage(pages[n],(n+1)*.115f);
     yield return Shot(canvas,"Viaje"+n,n==2?1024:n==5?1920:1280,n==2?768:n==5?810:720);
     var painting=obj.GetComponentInChildren<UnityEngine.UI.RawImage>().texture;
     Assert.NotNull(painting);
     if(n>=4){
      Assert.AreEqual(new[]{"FirstLament","WhisperGrove","BlackPollen","Sanctuary"}[n-4],painting.name);
      Assert.AreEqual(16f/9,painting.width/(float)painting.height,.015f);
      yield return Shot(canvas,"ViajeHD"+n,1920,1080);
      yield return Shot(canvas,"Viaje43_"+n,1024,768);
      yield return Shot(canvas,"ViajeWide"+n,1920,810);
     }
     Assert.Greater(obj.GetComponentInChildren<JourneyInk>().canvasRenderer.GetMesh().vertexCount,200);
    }
   }finally{Object.Destroy(obj);}
  }
  [UnityTest,Timeout(320000)]public IEnumerator TravelReview(){
   var difficulty=CampaignDifficultyView.Open(Edrath.Progression.CampaignDifficulty.Intermediate,_=>{},()=>{});
   yield return new WaitForSecondsRealtime(.4f);
   yield return Shot(difficulty.GetComponent<Canvas>(),"Dificultad",1600,900);
   EventSystem.current.SetSelectedGameObject(Button(difficulty.transform,"DifficultyHard").gameObject);
   yield return new WaitForSecondsRealtime(.35f);
   yield return Shot(difficulty.GetComponent<Canvas>(),"Dificil",1024,768);
   Button(difficulty.transform,"Cancel").onClick.Invoke();yield return null;
   yield return Campaign();
   var a=world.Host.Arena;
   yield return Shot(a.GetComponent<Edrath.Enemies.ArenaHud>().Canvas,"Vitales",1280,720);
   var panel=world.Host.Panel;world.Host.Actor.Session.Acquire("potion.health",2);
   Assert.True(panel.Open());panel.Select("potion.health");yield return new WaitForSecondsRealtime(.4f);
   yield return Shot(panel.Canvas,"Mochila",1600,900);
   panel.Close();yield return null;yield return null;
   Assert.False(panel.Canvas.transform.Find("Travel_Desk").GetComponent<UnityEngine.UI.RawImage>().enabled);
   var atlas=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   Assert.True(atlas.Open());atlas.Panel.ShowField(true);yield return null;
   yield return Shot(atlas.Panel.GetComponent<Canvas>(),"Mapa",1600,900);
   atlas.Panel.Close();yield return null;
   a.Binding.OrbitControl.PauseWorld();yield return new WaitForSecondsRealtime(.4f);
   var pause=Object.FindAnyObjectByType<CameraPauseView>();Assert.NotNull(pause);
   yield return Shot(pause.GetComponent<Canvas>(),"Pausa",1600,900);
   Button(pause.transform,"MainMenu").onClick.Invoke();yield return null;
   yield return Shot(pause.GetComponent<Canvas>(),"Salir",1280,720);
   Button(pause.transform,"Stay").onClick.Invoke();yield return null;
  }
  [UnityTest,Timeout(320000)]public IEnumerator CodexLook(){
   yield return Campaign();
   var a=world.Host.Arena;
   var q=world.Host.Actor.GetComponent<VeldrathQuestWorld>();yield return Wait(()=>q.Ready,"Journal");
   Assert.True(q.OpenJournal());yield return new WaitForSecondsRealtime(.45f);
   var canvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");
   yield return Shot(canvas,"Diario",1600,900);
   yield return Click(Button(canvas.transform,"Filter4"));
   yield return Shot(canvas,"Oficios",1600,900);
   world.Host.Panel.Close();yield return null;yield return null;
   Assert.False(q.JournalOpen);
   a.Binding.OrbitControl.PauseWorld();yield return new WaitForSecondsRealtime(.5f);
   var pause=Object.FindAnyObjectByType<CameraPauseView>();Assert.NotNull(pause);
   yield return Shot(pause.GetComponent<Canvas>(),"Pausa",1600,900);
   Button(pause.transform,"OpenBestiary").onClick.Invoke();yield return null;
   var g=PlayerGuideView.FindOpen();Assert.AreEqual(5,g.Section);
   var book=g.GetComponent<Canvas>();
   yield return Shot(book,"Inicio",1280,720);
   foreach(var p in a.Profiles.Where(p=>p&&p.DirectionalArt&&p.DirectionalArt.Complete).Take(5))
     PlayerLearningDirector.Current.Progress.Discover("enemy:"+p.Id,"Bestiario",p.DisplayName,"Has avistado esta criatura en el mundo.\n\nObserva su preparación, el momento del impacto y su recuperación. El registro no anticipa ataques ni fases que aún no has visto."+Edrath.Inventory.ForestSmith.Bestiary(p.Id,0));
   g.SelectSection(5);yield return null;
   yield return Shot(book,"Bestiario",1600,900);
   g.ShowDetail(0);yield return null;
   yield return Shot(book,"Ficha",1280,720);
   Assert.IsTrue(book.GetComponentsInChildren<UnityEngine.UI.Image>().Any(im=>im.name=="Creature"&&im.sprite));
   g.Close();yield return null;yield return null;
   Button(pause.transform,"GameOptions").onClick.Invoke();yield return new WaitForSecondsRealtime(.75f);
   var o=Object.FindAnyObjectByType<EdrathOptionsView>();Assert.NotNull(o);
   foreach(int index in new[]{0,1,3,4}){
    o.SelectSection(index);yield return new WaitForSecondsRealtime(.3f);
    yield return Shot(o.GetComponent<Canvas>(),new[]{"Juego","Sonido","Teclado","Mando","Lectura"}[index],1600,1000);
   }
   o.Close();yield return null;
  }
  IEnumerator Campaign()
  {
   Assert.True(boot.BeginCampaign());yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&PlayerLearningDirector.Current?.Binding!=null&&!boot.Scenes.IsLoading;},"Campaign");
   world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.UsePreviousMode(false);orbit.ResumeWorld();
   var reader=world.Host.Arena.Player.InputSource as GameplayInputReader;reader.Initialize(Resources.Load<EdrathControlCatalog>("EdrathControls").Source,world.Host.Actor.transform,world.Host.Arena.Binding.CameraRig.Output,new InputDevice[]{keyboard,mouse,pad});world.Host.Arena.Player.BindInput(reader,world.Host.Arena.Binding.CameraRig.Output.transform);
   yield return Wait(()=>!world.Host.Arena.Player.InputSuspended&&!reader.GameplayBlocked,"Campaign input lease");yield return null;
  }
  IEnumerator Shot(Canvas canvas,string name,int width=1920,int height=1080)
  {
   var mode=canvas.renderMode;var camera=canvas.worldCamera;float plane=canvas.planeDistance;var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();var sizing=scaler.uiScaleMode;float scale=scaler.scaleFactor;
   var nodes=canvas.GetComponentsInChildren<Transform>(true);var layers=nodes.Select(t=>t.gameObject.layer).ToArray();foreach(var t in nodes)t.gameObject.layer=30;
   var go=new GameObject("ExperienceEvidenceCamera");var view=go.AddComponent<Camera>();view.transform.position=new Vector3(0,0,-10000);view.orthographic=true;view.orthographicSize=height*.5f;view.nearClipPlane=.1f;view.farClipPlane=20;view.cullingMask=1<<30;view.enabled=false;view.backgroundColor=new Color(.02f,.03f,.03f);view.clearFlags=CameraClearFlags.SolidColor;var rt=new RenderTexture(width,height,24);rt.Create();view.targetTexture=rt;
   try{canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view;canvas.planeDistance=10;scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=canvas.name=="EdrathOptions"?Mathf.Min(width/1600f,height/1000f):(name=="Menu"||name.StartsWith("Viaje"))?Mathf.Min(width/1920f,height/1080f):Mathf.Min(width/900f,height/720f);for(int i=0;i<3;i++)yield return null;if(name=="Luto"){
    var owner=Object.FindAnyObjectByType<VeldrathQuestWorld>();
    var present=typeof(VeldrathQuestWorld).GetMethod("PresentDeath",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
    var background=world.Host.Arena.Binding.CameraRig.Output;
    var priorTarget=background.targetTexture;
    var scene=new RenderTexture(width,height,24);scene.Create();
    try{
     background.targetTexture=scene;background.Render();background.targetTexture=priorTarget;
     var back=PrototypeUiFactory.Rect("Paisaje",canvas.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
     back.gameObject.layer=30;back.SetAsFirstSibling();back.gameObject.AddComponent<UnityEngine.UI.RawImage>().texture=scene;
     var oldActive=RenderTexture.active;
     var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
     try{
      for(int i=0;i<=96;i++){
       present.Invoke(owner,new object[]{i/24f});Canvas.ForceUpdateCanvases();
       view.Render();RenderTexture.active=rt;
       frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply();
       if(i==75){
        var graphic=canvas.GetComponentInChildren<DeathSealGraphic>();
        var m=graphic.canvasRenderer.GetMesh();
        File.WriteAllText(root+"/Sello.txt",graphic.rectTransform.rect+" vertices="+(m!=null?m.vertexCount:0)+" cull="+graphic.canvasRenderer.cull+" active="+graphic.isActiveAndEnabled+" color="+graphic.canvasRenderer.GetColor()+" center="+frame.GetPixel(633,360));
       }
       File.WriteAllBytes(root+"/Luto"+i.ToString("D3")+".jpg",frame.EncodeToJPG(94));
      }
     }finally{back.gameObject.SetActive(false);Object.Destroy(back.gameObject);RenderTexture.active=oldActive;Object.Destroy(frame);}
    }finally{background.targetTexture=priorTarget;scene.Release();Object.Destroy(scene);view.clearFlags=CameraClearFlags.SolidColor;}
   }
   Canvas.ForceUpdateCanvases();view.Render();var active=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);try{image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(root+"/"+name+".png",image.EncodeToPNG());}finally{RenderTexture.active=active;Object.Destroy(image);}}
   finally{canvas.renderMode=mode;canvas.worldCamera=camera;canvas.planeDistance=plane;scaler.uiScaleMode=sizing;scaler.scaleFactor=scale;for(int i=0;i<nodes.Length;i++)if(nodes[i]!=null)nodes[i].gameObject.layer=layers[i];view.targetTexture=null;rt.Release();Object.Destroy(rt);Object.Destroy(go);}yield return null;
  }
  [UnityTest,Timeout(480000)]public IEnumerator CreatorDevicesVirtualNameAndWholeLooks()
  {
   yield return Key(UnityEngine.InputSystem.Key.DownArrow);Check(!EdrathMenuInputHints.UsesGamepad,"Keyboard startup");var menu=Object.FindAnyObjectByType<MainMenuView>();yield return Shot(menu.BeginButton.GetComponentInParent<Canvas>(),"Menu",1600,900);yield return Click(menu.BeginButton);yield return null;yield return Click(Button(Object.FindAnyObjectByType<CampaignDifficultyView>().transform,"DifficultyIntermediate"));var creator=Object.FindAnyObjectByType<CharacterCreatorView>();Check(creator!=null,"New game opens real creator");
   // Clear the initial suggested name; every following character is entered with the gamepad.
   creator.NameInput.text="";yield return Pad(GamepadButton.DpadDown);Check(EdrathMenuInputHints.UsesGamepad,"Gamepad detected in creator");
   yield return NavigateTo(Button(creator.transform,"EditNameWithController"));yield return Pad(GamepadButton.South);var keys=Object.FindAnyObjectByType<CreatorNameKeyboard>();Check(keys!=null,"Gamepad opens virtual keyboard");
   Canvas.ForceUpdateCanvases();var keyboardButtons=keys.GetComponentsInChildren<UnityEngine.UI.Button>();for(int a=0;a<keyboardButtons.Length;a++)for(int b=a+1;b<keyboardButtons.Length;b++){var aa=new Vector3[4];var bb=new Vector3[4];((RectTransform)keyboardButtons[a].transform).GetWorldCorners(aa);((RectTransform)keyboardButtons[b].transform).GetWorldCorners(bb);var ar=new Rect(aa[0],aa[2]-aa[0]);var br=new Rect(bb[0],bb[2]-bb[0]);Assert.False(ar.Overlaps(br),"Keyboard buttons overlap: "+keyboardButtons[a].name+" / "+keyboardButtons[b].name);}Check(true,"Virtual keyboard controls do not overlap");
   yield return Pad(GamepadButton.South);Check(keys.Value=="A","A entered with gamepad");yield return NavigateTo(Button(keys.transform,"Key1"));yield return Pad(GamepadButton.South);Check(keys.Value=="AB","Second letter follows dpad focus");yield return Shot(creator.GetComponent<Canvas>(),"VirtualKeyboard");
   yield return NavigateTo(Button(keys.transform,"Space"));yield return Pad(GamepadButton.South);yield return NavigateTo(Button(keys.transform,"Key14"));yield return Pad(GamepadButton.South);Check(keys.Value=="AB Ñ","Spaces and accented alphabet");
   yield return NavigateTo(Button(keys.transform,"Delete"));yield return Pad(GamepadButton.South);yield return NavigateTo(Button(keys.transform,"Key2"));yield return Pad(GamepadButton.South);yield return NavigateTo(Button(keys.transform,"ConfirmName"));yield return Pad(GamepadButton.South);
   Check(creator.NameInput.text=="AB C"&&creator.Draft.Name=="AB C","Virtual name accepted into creator");
   creator.OpenNameKeyboard();yield return null;keys=Object.FindAnyObjectByType<CreatorNameKeyboard>();keys.Add('Z');yield return Pad(GamepadButton.East);Check(creator.NameInput.text=="AB C","Cancel keeps confirmed name");
   yield return Key(UnityEngine.InputSystem.Key.Tab);Check(!EdrathMenuInputHints.UsesGamepad,"Gamepad to keyboard switch");
   creator.OpenNameKeyboard();yield return null;keys=Object.FindAnyObjectByType<CreatorNameKeyboard>();foreach(char c in " León")Input.QueueTextEvent(keyboard,c);yield return null;yield return null;Check(keys.Value=="AB C León","Physical keyboard text and accents are accepted");keys.Accept();yield return null;
   foreach(string id in CompleteOutfitLibrary.Ids){creator.SelectCompleteOutfit(id);for(int direction=0;direction<8;direction++){creator.SetPreviewDirection(direction);creator.SetPreviewMode(direction%10);yield return null;Check(creator.PreviewSprite!=null,id+" direction "+direction);}if(id.EndsWith("-silver")||id=="forest-ash"||id=="slate-copper"||new[]{"ember","tide","iris"}.Contains(CompleteOutfitLibrary.BaseFor(id))){
      creator.SetPreviewDirection(0);creator.SetPreviewMode(0);yield return null;
      yield return Shot(creator.GetComponent<Canvas>(),"Creator-"+id);
    }}
   // Confirm through the same actual creator API using an existing actor customization callback.
   Object.Destroy(creator.gameObject);yield return null;CharacterIdentity selected=null;creator=CharacterCreatorView.Open(new CharacterIdentity{Name="AB C",CompleteOutfit="forest-ash"},()=>{},identity=>{selected=identity;boot.SetCharacter(identity);});yield return null;yield return Click(creator.ConfirmButton);Check(selected?.CompleteOutfit=="forest-ash"&&AppearanceProfileStore.Load().Name=="AB C","Name and full look persist in profile");
   yield return Campaign();var appearance=world.Host.Arena.Player.GetComponent<CharacterAppearance>();Check(appearance.Identity.CompleteOutfit=="forest-ash"&&appearance.Identity.Name=="AB C","Campaign receives identity");Check(!appearance.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Appearance_")),"No clothing overlay objects");
   File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(120000)]public IEnumerator GamepadStartupNoiseAndConsoleFamilies()
  {
   yield return Pad(GamepadButton.DpadDown);Check(EdrathMenuInputHints.UsesGamepad,"Menu can start with gamepad");
   for(int i=0;i<8;i++){Input.QueueDeltaStateEvent(mouse.delta,new Vector2(1,0));yield return null;}Check(EdrathMenuInputHints.UsesGamepad,"Subthreshold mouse noise does not steal device");
   yield return Key(UnityEngine.InputSystem.Key.LeftShift);Check(!EdrathMenuInputHints.UsesGamepad,"Unbound keyboard key changes global family");
   yield return Pad(GamepadButton.DpadUp);Input.QueueDeltaStateEvent(mouse.delta,new Vector2(15,0));yield return null;yield return null;Check(!EdrathMenuInputHints.UsesGamepad,"Deliberate pointer movement changes family");
   var sony=(Gamepad)Input.AddDevice("DualShockGamepad");try{Input.QueueStateEvent(sony,new GamepadState().WithButton(GamepadButton.South));yield return null;yield return null;Check(EdrathDeviceUsage.Sony,"PlayStation layout recognized");Check(EdrathDeviceUsage.PadButton("<Gamepad>/buttonSouth")=="Equis","PlayStation button label");Input.QueueStateEvent(sony,new GamepadState());yield return null;}finally{Input.RemoveDevice(sony);}
   File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(300000)]public IEnumerator NewGameConfirmationStartsExistingPrologueWithSavedIdentity()
  {
   var menu=Object.FindAnyObjectByType<MainMenuView>();yield return Click(menu.BeginButton);yield return null;yield return Click(Button(Object.FindAnyObjectByType<CampaignDifficultyView>().transform,"DifficultyIntermediate"));var creator=Object.FindAnyObjectByType<CharacterCreatorView>();if(creator==null){var remaining=Object.FindAnyObjectByType<CampaignDifficultyView>();if(remaining!=null)yield return Shot(remaining.GetComponent<Canvas>(),"Difficulty-mouse-failure");}Check(creator!=null&&creator.LaunchCampaign,"Normal new-game campaign creator");
   creator.NameInput.text="León del Bosque";creator.SelectCompleteOutfit("slate-copper");yield return Click(creator.ConfirmButton);
   yield return Wait(()=>boot.IsPrologue&&!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<Edrath.Prologue.PrologueExplorationBinding>()?.Ready==true,"Existing prologue starts after creator");
   Check(boot.Character.Name=="León del Bosque"&&boot.Character.CompleteOutfit=="slate-copper","New-game identity reaches Bootstrap");Check(AppearanceProfileStore.Load().Name=="León del Bosque","New-game name saved in existing appearance profile");
   var appearance=Object.FindAnyObjectByType<CharacterAppearance>();yield return null;Check(appearance!=null&&appearance.CompositeSprite!=null,"Full appearance renders in actual prologue");File.WriteAllLines(root+"/Checks.txt",checks);
  }

  [UnityTest,Timeout(300000)]public IEnumerator WeaponContinuity()
  {
   yield return Campaign();
   var player=world.Host.Arena.Player;
   var hand=player.GetComponent<WeaponHandSockets>();
   var avatar=player.GetComponent<Edrath.ArtTests.PixelMotionAvatar>();
   var direction=typeof(Edrath.ArtTests.PixelMotionAvatar).GetProperty("DirectionIndex");
   var set=Resources.Load<WeaponVisualSet>("WeaponVisualSet");
   Assert.NotNull(set);
   var stage=new GameObject("Transient pose inspection");
   stage.transform.position=Vector3.down*1000;
   var cameraObject=new GameObject("Inspection camera");
   cameraObject.transform.SetParent(stage.transform,false);
   var cam=cameraObject.AddComponent<Camera>();
   cam.enabled=false;
   cam.orthographic=true;
   cam.cullingMask=1<<30;
   cam.clearFlags=CameraClearFlags.SolidColor;
   cam.backgroundColor=new Color(.15f,.19f,.20f);
   cam.farClipPlane=20;
   var target=RenderTexture.GetTemporary(320,256,24);
   var pixels=new Texture2D(320,256,TextureFormat.RGB24,false);
   var material=new Material(Shader.Find("Sprites/Default"));
   var originals=new[]{avatar.Portrait,hand.WeaponRenderer,hand.HandOccluder};
   var copies=originals.Select(src=>{
    var go=new GameObject(src.name);
    go.layer=30;
    go.transform.SetParent(stage.transform,false);
    var copy=go.AddComponent<SpriteRenderer>();
    copy.sharedMaterial=material;
    return copy;
   }).ToArray();
   try
   {
    cam.targetTexture=target;
    foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
     world.Host.Actor.Session.Acquire(InventoryRuntimeBinding.WeaponId(kind),1);
     Assert.True(world.Host.Actor.EquipWeapon(kind));
     yield return null;
     for(int d=0;d<8;d++){
      direction.SetValue(avatar,d);
      var idle=avatar.Motion.Frame(Edrath.ArtTests.PixelGait.Idle,d,0);
      cam.orthographicSize=128f/idle.pixelsPerUnit;
      cameraObject.transform.localPosition=new Vector3(0,64f/idle.pixelsPerUnit,-10);
      for(int k=0;k<=8;k++){
       avatar.Portrait.sprite=k==0?idle:set.Pose(kind,d,k-1);
       Assert.NotNull(avatar.Portrait.sprite);
       hand.Present();
       Assert.AreEqual(k!=0,hand.Embedded,avatar.Portrait.sprite.name);
       Assert.AreEqual(k==0,hand.WeaponRenderer.enabled);
       Assert.AreEqual(k==0,hand.HandOccluder.enabled);
       if(k==0)Assert.AreEqual(hand.CurrentBinding.Scale*WeaponHandSockets.CarrySize(kind),hand.WeaponRenderer.transform.localScale.x,.0001f);
       for(int i=0;i<copies.Length;i++){
        var src=originals[i];var dst=copies[i];
        dst.enabled=i==0||src.enabled;
        dst.sprite=src.sprite;
        dst.flipX=src.flipX;
        dst.sortingOrder=src.sortingOrder;
        var anchor=avatar.Portrait.transform;
        dst.transform.localPosition=anchor.InverseTransformPoint(src.transform.position);
        dst.transform.localRotation=Quaternion.Inverse(anchor.rotation)*src.transform.rotation;
        dst.transform.localScale=i==0?Vector3.one:src.transform.localScale;
       }
       var previous=RenderTexture.active;
       try{
        cam.Render();
        RenderTexture.active=target;
        pixels.ReadPixels(new Rect(0,0,320,256),0,0);
        pixels.Apply();
       }finally{RenderTexture.active=previous;}
       var png=pixels.EncodeToPNG();
       Assert.Greater(png.Length,1500,"Empty pose "+avatar.Portrait.sprite.name);
       File.WriteAllBytes(root+"/"+kind+"_"+d+"_"+k+".png",png);
      }
     }
    }
   }finally{
    cam.targetTexture=null;
    RenderTexture.ReleaseTemporary(target);
    Object.Destroy(stage);Object.Destroy(material);Object.Destroy(pixels);
   }
  }

  [UnityTest,Timeout(300000)]public IEnumerator CodexHandAndEquipment()
  {
   yield return Campaign();
   var arena=world.Host.Arena;
   var hand=arena.Player.GetComponent<WeaponHandSockets>();
   var avatar=arena.Player.GetComponent<Edrath.ArtTests.PixelMotionAvatar>();
   var index=typeof(Edrath.ArtTests.PixelMotionAvatar).GetProperty("DirectionIndex");
   var rows=new List<string>{"kind,direction,gait,frame,error"};
   foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
    world.Host.Actor.Session.Acquire(InventoryRuntimeBinding.WeaponId(kind),1);
    Check(world.Host.Actor.EquipWeapon(kind),"Fixture equip "+kind);
    yield return null;
    for(int d=0;d<8;d++){
     index.SetValue(avatar,d);
     for(int gait=0;gait<3;gait++)for(int i=0;i<8;i++){
      avatar.Portrait.sprite=avatar.Motion.Frame((Edrath.ArtTests.PixelGait)gait,d,i);
      hand.Present();
      Assert.True(hand.WeaponRenderer.enabled);
      Assert.AreEqual(kind+"_"+d,hand.WeaponRenderer.sprite.name);
      var grip=hand.CurrentBinding;
      Assert.AreEqual(1f,hand.WeaponRenderer.sprite.texture.GetPixel((int)grip.Grip.x,(int)grip.Grip.y).a);
      float delta=Vector3.Distance(hand.GripWorldPosition(),(grip.LeftHand?hand.LeftHand:hand.RightHand).position);
      Assert.Less(delta,.001f);
      rows.Add(kind+","+d+","+gait+","+i+","+delta.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
     }
    }
   }
   File.WriteAllLines(root+"/Carry.csv",rows);
   yield return null;
   var orbit=arena.Binding.OrbitControl;

   for(int i=0;i<3;i++){
    orbit.PauseWorld();yield return null;yield return null;
    var pause=Object.FindAnyObjectByType<CameraPauseView>();
    var tab=Button(pause.transform,"CampaignPage"+i);
    yield return NavigateTo(tab);yield return Pad(GamepadButton.South);
    Check(world.Host.Panel.IsOpen&&Time.timeScale>0,"Transferred to "+i);
    if(i==2)world.Host.Actor.GetComponent<Edrath.Atlas.AtlasSceneBinding>().Panel.Close();
    else if(i==0)world.Host.Panel.Close();
    else yield return Pad(GamepadButton.East);
    yield return null;yield return null;yield return null;
    Check(!world.Host.Panel.IsOpen,"Released "+i);
   }
   orbit.PauseWorld();yield return null;yield return null;
   yield return NavigateTo(Button(Object.FindAnyObjectByType<CameraPauseView>().transform,"CampaignPage0"));yield return Pad(GamepadButton.South);
   yield return NavigateTo(Button(world.Host.Panel.transform,"Loadout"));yield return Pad(GamepadButton.South);
   Assert.AreEqual("Item0",EventSystem.current.currentSelectedGameObject.transform.parent.name);
   yield return Shot(world.Host.Panel.Canvas,"Equipment",1280,720);
   var weapon=world.Host.Actor.GetComponent<WeaponCombat>();var beforeWeapon=weapon.Equipped;
   yield return Pad(GamepadButton.South);
   Assert.AreNotEqual(beforeWeapon,weapon.Equipped);
  }
  [UnityTest,Timeout(300000)]public IEnumerator UxBossCaptures()
  {
   yield return Campaign();
   var a=world.Host.Arena;
   var hud=a.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
   var origin=a.Player.transform.position;
   Assert.True(UnityEngine.AI.NavMesh.SamplePosition(origin+Vector3.forward*6,out var spot,16,UnityEngine.AI.NavMesh.AllAreas));
   foreach(string path in new[]{"Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"}){
    var p=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/"+path+".asset");
    Assert.NotNull(p);
    a.Profiles=new[]{p};a.Waves=new[]{new Edrath.Enemies.ArenaWave{Label=p.DisplayName,Enemies=new[]{new Edrath.Enemies.EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=spot.position}}}};
    Assert.True(a.RestoreEncounterCheckpoint(0));Assert.True(a.StartNextWave());
    var boss=a.Actors[0];yield return null;yield return null;
    Assert.True(System.Array.Exists(boss.Definition.Attacks,m=>m.Label==Edrath.Enemies.EnemyAbilityCatalogue.Eclipse(p.Id).Label),p.Id);
    string id=path.Split('/')[1];
    var bar=hud.transform.Find("Boss");Assert.True(bar.gameObject.activeInHierarchy);
    yield return new WaitForSeconds(.7f);yield return Shot(hud,id+"-1",1280,720);
    boss.Vitals.Health.Drain(boss.Vitals.Health.Maximum*.7f,Time.time);
    boss.Brain.Tick();yield return new WaitForSeconds(1.15f);
    yield return Shot(hud,id+"-2",1280,720);
    Check(boss.Brain.Phase==2,id+" phase two");
    a.RestoreEncounterCheckpoint(0);yield return null;yield return null;
    Check(!bar.gameObject.activeInHierarchy,id+" hidden after reset");
   }
   yield return Shot(hud,"Reset",1280,720);File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(300000)]public IEnumerator FocusAndFieldInputs()
  {
   var menu=Object.FindAnyObjectByType<MainMenuView>();
   yield return new WaitForSecondsRealtime(1);
   yield return Shot(menu.BeginButton.GetComponentInParent<Canvas>(),"Menu",1920,1080);
   yield return Campaign();
   var arena=world.Host.Arena;
   var reader=(GameplayInputReader)arena.Player.InputSource;
   var view=arena.Binding.CameraRig.Output;
   var facing=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
   var origin=arena.Player.transform.position;
   var p=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/Phase9Veldrath/VigiaP0.asset");
   var spawns=new Edrath.Enemies.EnemySpawn[2];
   for(int i=0;i<2;i++)
   {
    Assert.True(UnityEngine.AI.NavMesh.SamplePosition(origin+facing*5+view.transform.right*(i==0?-1.7f:1.7f),out var hit,3,UnityEngine.AI.NavMesh.AllAreas));
    spawns[i]=new Edrath.Enemies.EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=hit.position};
   }
   arena.Profiles=new[]{p};arena.Waves=new[]{new Edrath.Enemies.ArenaWave{Label=p.DisplayName,Enemies=spawns}};
   Assert.True(arena.RestoreEncounterCheckpoint(0));Assert.True(arena.StartNextWave());
   yield return null;yield return null;
   yield return Pad(GamepadButton.RightStick);
   var initial=reader.FocusTarget;
   Assert.IsNotNull(initial,"R3 acquires clear target");
   Assert.True(reader.Frame.HasAim);
   Input.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.right});yield return null;yield return null;
   Assert.IsNotNull(reader.FocusTarget);Assert.AreNotSame(initial,reader.FocusTarget,"flick changes target");
   Input.QueueStateEvent(pad,new GamepadState());yield return null;
   yield return Pad(GamepadButton.RightStick);Assert.IsTrue(reader.FocusTarget==null);
   yield return Pad(GamepadButton.RightStick);Assert.IsNotNull(reader.FocusTarget);
   arena.RestoreEncounterCheckpoint(0);yield return null;yield return null;Assert.True(reader.FocusTarget==null);
   Assert.AreEqual(Vector2.right,EdrathOptionsSettings.Stick(Vector2.right,true));
   EdrathOptionsSettings.Cycle("ExtraZone",5);Assert.AreEqual(Vector2.zero,EdrathOptionsSettings.Stick(Vector2.right*.03f,true));
   EdrathOptionsSettings.Cycle("LookX",5,2);Assert.Greater(EdrathOptionsSettings.Stick(Vector2.right,true).x,1);
  }
  [UnityTest,Timeout(600000)]public IEnumerator HollowWalkReview()
  {
   yield return Campaign();
   var quests=Object.FindAnyObjectByType<VeldrathQuestWorld>();
   yield return Wait(()=>quests!=null&&quests.Ready&&quests.HollowWays.Count>0,"Hollows available",12);
   var view=new GameObject("Vista de revisión").AddComponent<Camera>();
   view.CopyFrom(world.Host.Arena.Binding.CameraRig.Output);view.enabled=false;view.fieldOfView=58;
   view.cullingMask&=~(1<<5);
   var movie=view.gameObject.AddComponent<MissionMovieCapture>();
   movie.IncludeUI=false;movie.Begin(view,root);
   var results=new List<string>();
   try{
    int i=0;
    foreach(var place in quests.HollowWays){
     var centre=place.position;
     Assert.IsNull(place.parent);
     int before=quests.Session.Count("material.coins");
     world.Host.Arena.Player.Teleport(centre+Vector3.up*.03f,Quaternion.identity);
     Physics.SyncTransforms();
     yield return Wait(()=>quests.Session.Count("material.coins")==before+3,"Three coins",6);
     Assert.AreEqual(centre,place.position);
     bool clear=!UnityEngine.AI.NavMesh.Raycast(centre-Vector3.forward*6,centre+Vector3.forward*6,out _,UnityEngine.AI.NavMesh.AllAreas);
     results.Add(place.name+" "+centre+" clear="+clear);
     for(int k=0;k<80;k++){
      float u=k/79f;
      view.transform.position=centre+new Vector3(1.9f*(1-u)*Mathf.Cos(u*3),2.1f,-17+12*u);
      view.transform.LookAt(centre+Vector3.up*(3.3f-1.6f*u));
      yield return null;if(k==18)movie.Snapshot("Refugio"+i);
     }
     Assert.True(clear);Assert.AreEqual(before+3,quests.Session.Count("material.coins"));
     i++;
    }
    Assert.AreEqual(2,i);
    var town=Resources.Load<VeldrathSettlementContent>("F9Settlements");
    var shop=town.Services.First(s=>s.Kind==Edrath.Phase6.ResourceSourceKind.Merchant).Position;
    world.Host.Arena.Player.Teleport(shop+Vector3.up*.1f+Vector3.forward*2,Quaternion.identity);yield return null;
    for(int k=0;k<96;k++){
     float t=k/96f;
     view.transform.position=shop+new Vector3(9*Mathf.Cos(t*1.6f),7-t*3,-12+t*3);
     view.transform.LookAt(shop+Vector3.up*2);
     yield return null;if(k==36)movie.Snapshot("Comercio");
    }
    var opt=EdrathOptionsView.Open();opt.SelectSection(4);yield return null;
    yield return Shot(opt.GetComponent<Canvas>(),"Accesibilidad",1280,720);opt.Close();
   }finally{File.WriteAllLines(root+"/Review.txt",results);movie.Finish();Object.Destroy(view.gameObject);}
  }
  [UnityTest,Timeout(900000)]public IEnumerator LivingForestFilm()
  {
   yield return Campaign();yield return new WaitForSeconds(.7f);
   var arena=world.Host.Arena;
   var cam=arena.Binding.CameraRig.Output;
   var movie=cam.gameObject.AddComponent<MissionMovieCapture>();
   movie.Begin(cam,root);
   IEnumerator Hold(string label,int frames)
   {
    int start=movie.Frames;
    for(int i=0;i<frames;i++){yield return null;Assert.IsNull(movie.Failure);if(i==frames*2/3)movie.Snapshot(label);}
    Assert.Greater(movie.Frames,start);
   }
   try{
    yield return Hold("Bosque",48);
    yield return Key(UnityEngine.InputSystem.Key.I);
    Assert.True(world.Host.Panel.InventoryVisible);
    yield return Hold("Inventario",58);
    world.Host.Panel.Close();yield return null;
    var map=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
    var sources=Object.FindObjectsByType<Edrath.Phase6.InventoryWorldSource>();
    foreach(var service in sources)if(service.Kind==Edrath.Phase6.ResourceSourceKind.Merchant){
      var at=service.transform.position;
      for(int x=-27;x<=27;x++)for(int z=-27;z<=27;z++)map.Session.Survey(0,at+new Vector3(x,0,z));}
    Assert.True(map.Open());yield return null;map.Panel.ShowField(true);
    yield return Hold("Cartografia",65);map.Panel.Close();yield return null;
    Assert.True(UnityEngine.AI.NavMesh.SamplePosition(arena.Player.transform.position+Vector3.forward*6,out var spot,16,UnityEngine.AI.NavMesh.AllAreas));
    foreach(string path in new[]{"Phase9Veldrath/VigiaP0","Phase9Veldrath/ViudaP0","Phase9Veldrath/SepultureroP0","Phase7Canonical/ciervo-mil-raices"}){
     var p=UnityEditor.AssetDatabase.LoadAssetAtPath<Edrath.Enemies.EnemyDefinition>("Assets/Game/Data/"+path+".asset");
     arena.Profiles=new[]{p};arena.Waves=new[]{new Edrath.Enemies.ArenaWave{Label=p.DisplayName,Enemies=new[]{new Edrath.Enemies.EnemySpawn{DefinitionId=p.Id,Role=p.Role,Position=spot.position}}}};
     Assert.True(arena.RestoreEncounterCheckpoint(0));Assert.True(arena.StartNextWave());
     var boss=arena.Actors[0];yield return Hold(p.Id.Split(':')[1]+"-inicio",23);
     boss.Vitals.Health.Drain(boss.Vitals.Health.Maximum*.7f,Time.time);boss.Brain.Tick();
     yield return Hold(p.Id.Split(':')[1],32);
     Assert.AreEqual(2,boss.Brain.Phase);
     yield return Hold(p.Id.Split(':')[1]+"-combate",36);
     arena.RestoreEncounterCheckpoint(0);yield return null;yield return null;
    }
   }finally{movie.Finish();Object.Destroy(movie);}
  }
  [UnityTest,Timeout(300000)]public IEnumerator ForestServicesReview()
  {
   yield return Campaign();
   yield return new WaitForSeconds(.6f);
   var binding=Object.FindAnyObjectByType<Edrath.Atlas.AtlasSceneBinding>();
   var sources=Object.FindObjectsByType<Edrath.Phase6.InventoryWorldSource>()
    .Where(x=>x.gameObject.scene==world.gameObject.scene&&x.isActiveAndEnabled&&
     (x.Kind==Edrath.Phase6.ResourceSourceKind.Merchant||x.Kind==Edrath.Phase6.ResourceSourceKind.Workbench||x.Kind==Edrath.Phase6.ResourceSourceKind.Blacksmith)).ToArray();
   Assert.IsNotEmpty(sources);
   var leaves=Object.FindAnyObjectByType<ForestDrizzle>().GetComponentsInChildren<ParticleSystem>().Single(p=>p.name=="Hojarasca de Veldrath");
   Assert.AreEqual(24,leaves.main.maxParticles);
   Assert.AreEqual(ParticleSystemSimulationSpace.World,leaves.main.simulationSpace);
   // Survey synthetic positions only in this isolated session.
   Assert.True(binding.Open());yield return null;
   var panel=binding.Panel;
   var list=panel.GetType().GetField("shops",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
   panel.ShowField(true);
   int before=((IList)list.GetValue(panel)).Count;
   Assert.Less(before,sources.Length);
   foreach(var service in sources)
   {
    Vector3 a=service.transform.position;
    for(int x=-7;x<=7;x++)for(int z=-7;z<=7;z++)binding.Session.Survey(0,a+new Vector3(x,0,z));
   }
   panel.ShowField(true);yield return null;
   Assert.AreEqual(sources.Length,((IList)list.GetValue(panel)).Count);
   var icons=(List<Vector2Int>)panel.GetType().GetField("serviceIcons",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(panel);
   Assert.AreEqual(sources.Length,icons.Count);
   for(int i=0;i<icons.Count;i++)for(int j=0;j<i;j++)Assert.GreaterOrEqual((icons[i]-icons[j]).sqrMagnitude,576);
   File.WriteAllText(root+"/Services.txt","Initial "+before+" / explored "+sources.Length+" / leaves "+leaves.particleCount);
   yield return Shot(panel.GetComponent<Canvas>(),"Servicios",1280,720);
   void Discover(Vector2 p,int r){
    for(int x=-r;x<=r;x++)for(int z=-r;z<=r;z++)binding.Session.Survey(0,new Vector3(p.x+x,2,p.y+z));}
   var network=Object.FindAnyObjectByType<VeldrathGround>().RegionalSurface.RiverTerrain;
   foreach(var bridge in network.Bridges.Take(2))Discover(bridge.CentreXZ,19);
   Discover(VeldrathRegionalLocations.ExteriorXZ(0),10);
   panel.ShowField(true);yield return null;
   Assert.Greater(((IList)list.GetValue(panel)).Count,sources.Length);
   yield return Shot(panel.GetComponent<Canvas>(),"Rutas",1280,720);
  }
  [UnityTest,Timeout(300000)]public IEnumerator FieldReview()
  {
   var session=new Edrath.Exploration.ExplorationSession();
   for(int i=0;i<5;i++){
    var p=new Vector3(i*4,3,-22);session.Survey(i,p);
    int key=Edrath.Exploration.ExplorationSession.CellKey(i,p);
    Assert.AreEqual(i,Edrath.Exploration.ExplorationSession.Zone(key));
    Assert.True(session.TogglePin(key));
   }
   var loaded=new Edrath.Exploration.ExplorationSession();
   loaded.Restore(JsonUtility.FromJson<Edrath.Exploration.ExplorationSaveState>(JsonUtility.ToJson(session.Capture())));
   Assert.AreEqual(5,loaded.Pins.Count);Assert.AreEqual(5,loaded.Trail.Count);
   Assert.False(loaded.TogglePin(124));
   yield return Campaign();yield return new WaitForSeconds(.6f);
   VeldrathCapture.RenderInteger(world.Host.Arena.Binding.CameraRig.Output,root+"/Exterior.png",1280,720);
   var binding=Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(b=>b.GetType().Name=="AtlasSceneBinding");
   Assert.True((bool)binding.GetType().GetMethod("Open").Invoke(binding,null));
   yield return null;
   var panel=(MonoBehaviour)binding.GetType().GetProperty("Panel").GetValue(binding);
   yield return Shot(panel.GetComponent<Canvas>(),"Atlas",1280,720);
   yield return Key(UnityEngine.InputSystem.Key.L);yield return null;
   Assert.True(panel.GetComponentsInChildren<Transform>().Any(t=>t.name=="Cuaderno de campo"));
   yield return Key(UnityEngine.InputSystem.Key.P);
   var live=(Edrath.Exploration.ExplorationSession)binding.GetType().GetProperty("Session").GetValue(binding);
   Assert.AreEqual(1,live.Pins.Count);
   yield return Shot(panel.GetComponent<Canvas>(),"Plano",1280,720);
   var buttons=panel.GetComponentsInChildren<UnityEngine.UI.Button>();
   buttons.First(t=>t.name=="AtlasAction0").onClick.Invoke();yield return null;
   Assert.True(panel.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text.StartsWith("×1")&&!t.text.StartsWith("×1.0")&&!t.text.StartsWith("×1,0")&&t.text.Contains("Norte arriba")));
   yield return Shot(panel.GetComponent<Canvas>(),"PlanoZoom",1280,720);
   buttons.First(t=>t.name=="AtlasAction2").onClick.Invoke();
   buttons.First(t=>t.name=="AtlasAction3").onClick.Invoke();yield return null;
   yield return Key(UnityEngine.InputSystem.Key.P);Assert.AreEqual(0,live.Pins.Count);
   yield return Key(UnityEngine.InputSystem.Key.L);
   panel.GetType().GetMethod("Close").Invoke(panel,null);
  }
  [UnityTest,Timeout(300000)]public IEnumerator UxMenuCaptures()
  {
   var difficulty=CampaignDifficultyView.Open(Edrath.Progression.CampaignDifficulty.Intermediate,_=>{},()=>{});
   foreach(string mode in new[]{"Easy","Intermediate","Hard"}){
    EventSystem.current.SetSelectedGameObject(Button(difficulty.transform,"Difficulty"+mode).gameObject);
    yield return new WaitForSecondsRealtime(.3f);yield return Shot(difficulty.GetComponent<Canvas>(),mode,1280,720);
   }
   Button(difficulty.transform,"Cancel").onClick.Invoke();yield return null;
   yield return Campaign();
   var panel=world.Host.Panel;var bag=world.Host.Actor.Session;
   bag.Acquire("potion.health",2);bag.Acquire("potion.mana",1);
   world.Host.Arena.PlayerVitals.Health.Drain(65,Time.time);
   yield return null;yield return null;
   yield return Shot(panel.Canvas,"Health",1280,720);
   yield return Pad(GamepadButton.DpadRight);yield return Shot(panel.Canvas,"Next",1280,720);
   yield return Key(UnityEngine.InputSystem.Key.Z);yield return Key(UnityEngine.InputSystem.Key.C);
   yield return Shot(panel.Canvas,"Using",1280,720);
   yield return new WaitForSecondsRealtime(1.1f);
   bag.Consume("potion.health",bag.Count("potion.health"));yield return null;
   yield return Shot(panel.Canvas,"Empty",1280,720);
   foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))bag.Acquire(InventoryRuntimeBinding.WeaponId(kind),1);
   foreach(var d in ItemCatalogue.All)if(d.Id.StartsWith("potion.")&&bag.Count(d.Id)==0)bag.Acquire(d.Id,1);
   panel.Open();yield return null;
   Button(panel.transform,"Category0").onClick.Invoke();yield return null;
   foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind))){
    panel.Select(InventoryRuntimeBinding.WeaponId(kind));yield return null;
    yield return new WaitForSecondsRealtime(.3f);yield return Shot(panel.Canvas,"Weapon"+kind,1600,900);
   }
   Button(panel.transform,"Category2").onClick.Invoke();yield return null;
   foreach(string id in new[]{"health","mana","stamina","thermal","focus","antidote","purifier"}){
    panel.Select("potion."+id);yield return null;
    yield return new WaitForSecondsRealtime(.3f);yield return Shot(panel.Canvas,"Flask"+id,1600,900);
   }
   yield return Key(UnityEngine.InputSystem.Key.F);yield return Shot(panel.Canvas,"Inventory",1280,720);yield return Key(UnityEngine.InputSystem.Key.F);panel.Close();yield return null;
   world.Host.Arena.Binding.OrbitControl.PauseWorld();yield return null;
   var pause=Object.FindAnyObjectByType<CameraPauseView>();
   Button(pause.transform,"MainMenu").onClick.Invoke();yield return null;
   yield return Shot(pause.GetComponent<Canvas>(),"Confirm",1280,720);
   Button(pause.transform,"Stay").onClick.Invoke();yield return null;
   var opts=EdrathOptionsView.Open();yield return new WaitForSecondsRealtime(.6f);
   opts.SelectSection(0);yield return null;yield return Shot(opts.GetComponent<Canvas>(),"Orientacion",1600,900);
   opts.SelectSection(4);yield return null;yield return Shot(opts.GetComponent<Canvas>(),"Lectura",1600,900);
   for(int tab=2;tab<=3;tab++){
    opts.SelectSection(tab);yield return null;
    Button(opts.transform,"PreviousBindings").onClick.Invoke();yield return null;
    yield return Shot(opts.GetComponent<Canvas>(),"Bindings"+tab,1600,900);
    Button(opts.transform,"PreviousBindings").onClick.Invoke();yield return null;
    yield return Shot(opts.GetComponent<Canvas>(),"Prior"+tab,1600,900);
   }
   opts.Close();yield return null;
   var guide=PlayerGuideView.Open();guide.SelectSection(0);
   for(int i=0;i<6;i++){
    var next=Button(guide.transform,"NextGuidePage");if(!next.interactable)break;
    next.onClick.Invoke();yield return null;
   }
   var equipment=guide.GetComponentsInChildren<UnityEngine.UI.Text>().First(t=>t.text=="Menús y equipo");
   equipment.GetComponentInParent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
   yield return Shot(guide.GetComponent<Canvas>(),"Guide",1600,900);guide.Close();
   yield return null;world.Host.Arena.Binding.OrbitControl.ResumeWorld();
   yield return new WaitForSecondsRealtime(.5f);
   var atlas=world.Host.Actor.GetComponent<Edrath.Atlas.AtlasSceneBinding>();
   Assert.True(atlas!=null&&atlas.Ready&&atlas.Open(),"Atlas opens after guide");
   yield return null;
   yield return Edrath.Atlas.AtlasCapture.Render(atlas.Panel,root+"/Atlas.png",1600,900);
   atlas.Panel.Close();
  }
  [UnityTest,Timeout(240000)]public IEnumerator BeltAndPause()
  {
   yield return Campaign();
   var actor=world.Host.Actor;var bag=actor.Session;
   bag.Acquire("potion.health",2);bag.Acquire("potion.mana",1);
   var arena=world.Host.Arena;arena.PlayerVitals.Health.Drain(60,Time.time);
   yield return null;yield return null;
   var panel=world.Host.Panel;
   var belt=panel.transform.Find("ConsumableBelt");
   string Selected()=>belt.Find("SelectedItem/Text").GetComponent<UnityEngine.UI.Text>().text;
   Check(belt.gameObject.activeInHierarchy,"Belt available");
   var initial=Selected();yield return Pad(GamepadButton.DpadRight);Check(Selected()!=initial,"Pad cycle");
   yield return Key(UnityEngine.InputSystem.Key.Z);Check(Selected()==initial,"Keyboard reverse");
   for(int k=0;k<30&&Selected()!=ItemCatalogue.Get("potion.health").Name;k++)yield return Key(UnityEngine.InputSystem.Key.X);
   string Commands()=>belt.Find("Commands/Text").GetComponent<UnityEngine.UI.Text>().text;
   Check(Commands().Contains("Usar"),"Injured player can use a flask");
   int count=bag.Count("potion.health");yield return Pad(GamepadButton.DpadDown);yield return new WaitForSeconds(1f);
   Check(bag.Count("potion.health")==count-1,"One real item spent");
   yield return Shot(panel.Canvas,"Belt",1280,720);
   var hud=arena.GetComponent<Edrath.Enemies.ArenaHud>().Canvas;
   yield return Shot(hud,"Resources",1024,768);
   var notice=hud.transform.Find("Rewards").GetComponent<CanvasGroup>();
   Check(notice!=null&&!notice.blocksRaycasts,"Reward display never consumes clicks");
   yield return new WaitForSeconds(4.1f);
   Check(notice.alpha==0,"Reward display cleared");
   yield return Shot(hud,"Quiet",1024,768);
   var oldXp=bag.Experience;
   Check(bag.Claim("test:notice",1,Array.Empty<ItemStack>()),"Controlled XP notification");
   yield return null;yield return null;
   Check(notice.alpha==1&&notice.GetComponentInChildren<UnityEngine.UI.Text>().text.Contains("EXP "+bag.Experience)&&bag.Experience>oldXp,"XP change restores authoritative readout");
   yield return Shot(hud,"Changed",1024,768);
   arena.Binding.OrbitControl.PauseWorld();yield return null;yield return null;
   var pause=Object.FindAnyObjectByType<CameraPauseView>();
   var buttons=pause.GetComponentsInChildren<UnityEngine.UI.Button>();
   Check(!buttons.Any(b=>b.name=="LegacyCamera")&&!buttons.Any(b=>b.name=="OpenArsenal")&&buttons.Any(b=>b.name=="CampaignPage0"),"Equipment inside backpack");
   yield return Shot(pause.GetComponent<Canvas>(),"Pause",1680,720);
   buttons.Single(b=>b.name=="MainMenu").onClick.Invoke();yield return null;
   Check(EventSystem.current.currentSelectedGameObject.name=="Stay","Safe exit focus");
   yield return Pad(GamepadButton.South);Check(pause.transform.Find("PausePanel").gameObject.activeSelf,"Cancel exit");
   arena.Binding.OrbitControl.ResumeWorld();
   File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(240000)]public IEnumerator BowReserveHudTracksRealShotAndWeaponChange()
  {
   yield return Campaign();var arena=world.Host.Arena;var original=arena.PlayerCombat.Equipped;world.Host.Actor.Session.Acquire("weapon.bow",1);Check(world.Host.Actor.EquipWeapon(WeaponKind.Bow),"Owned Bow equipped in component fixture");yield return null;yield return null;
   var hud=arena.GetComponent<Edrath.Enemies.ArenaHud>();var label=hud.Canvas.transform.Find("ArrowReserve").GetComponentInChildren<UnityEngine.UI.Text>();int before=arena.PlayerCombat.Ammunition.Count;Check(label.gameObject.activeInHierarchy&&!label.raycastTarget,"Bow ammunition visible without intercepting pointer");
   Check(arena.PlayerCombat.TryUse(WeaponMove.Basic,Vector3.forward,Time.time),"Normal paid Bow attack commits");yield return null;yield return null;Check(arena.PlayerCombat.Ammunition.Count==before-1&&label.text.Contains((before-1)+"/"),"HUD follows actual ammunition payment");
   Canvas.ForceUpdateCanvases();
   var reserveBox=(RectTransform)label.transform.parent;
   var objectiveBox=(RectTransform)world.Canonical.QuestJournalView.transform.parent;
   var corners=new Vector3[4];
   float Edge(RectTransform rect,int index){
    rect.GetWorldCorners(corners);
    return RectTransformUtility.WorldToScreenPoint(null,corners[index]).y;
   }
   Check(Edge(reserveBox,0)>Edge(objectiveBox,1),"Bow reserve clears quest heading");
   Check(Edge((RectTransform)hud.Canvas.transform.Find("PlayerResources"),0)>Edge(reserveBox,1),"Mana clears bow reserve");
   yield return Shot(hud.Canvas,"Bow-Arrows",1280,720);yield return Wait(()=>!arena.Player.GetComponent<CharacterActions>().Busy,"Attack recovers",10);Check(world.Host.Actor.EquipWeapon(original),"Original owned weapon restored");yield return null;yield return null;Check(!label.gameObject.activeInHierarchy,"Bow-only counter hides for another weapon");File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(240000)]public IEnumerator InventoryShortcutRecoversAfterTemporaryInputReplacement()
  {
   yield return Campaign();var player=world.Host.Arena.Player;var reader=player.InputSource;var camera=world.Host.Arena.Binding.CameraRig.Output.transform;
   var label=world.Host.Panel.transform.Find("InventoryEntry").GetComponentInChildren<UnityEngine.UI.Text>();
   player.BindInput(null,camera);yield return null;yield return null;Check(label.text=="Mochila","Compact fallback while gameplay reader is temporarily absent");
   player.BindInput(reader,camera);yield return null;yield return null;Check(label.text.Contains("Mochila")&&label.text!="Mochila"&&!label.text.Contains("Disponible"),"Actual binding returns without changing device family");
   Canvas.ForceUpdateCanvases();Check(label.preferredWidth<=label.rectTransform.rect.width+1,"Keyboard shortcut fits the actual launcher width");
   yield return Shot(world.Host.Panel.Canvas,"Inventory-Shortcut-Recovered",1280,720);File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(480000)]public IEnumerator InventoryJournalLearningAndProgressionUseRealCampaign()
  {
   yield return Campaign();var actor=world.Host.Actor;var panel=world.Host.Panel;var bag=actor.Session;
   foreach(WeaponKind kind in Enum.GetValues(typeof(WeaponKind)))bag.Acquire(InventoryRuntimeBinding.WeaponId(kind),1);bag.Acquire("armor.travel",1);bag.Acquire("potion.health",3);bag.Acquire("material.plant",3);bag.Acquire("quest.proof",1);
   yield return Key(UnityEngine.InputSystem.Key.I);Check(panel.InventoryVisible,"Keyboard inventory opens");yield return Click(Button(panel.transform,"SortItems"));
   panel.Select("weapon.axe");yield return Click(Button(panel.transform,"CompareSelected"));Check(panel.Comparison("weapon.axe").Contains("Daño básico"),"Weapon comparison reads actual rules");yield return Shot(panel.Canvas,"Inventory-Compare");yield return Shot(panel.Canvas,"Inventory-1280x720",1280,720);yield return Shot(panel.Canvas,"Inventory-2560x1080",2560,1080);
   var inspector=panel.GetComponentsInChildren<UnityEngine.UI.ScrollRect>().Single();float scrollBefore=inspector.verticalNormalizedPosition;var selectedBefore=EventSystem.current.currentSelectedGameObject;string inspectedBefore=panel.Selected;var readingTrace=new List<string>{"before="+selectedBefore?.name+" item="+inspectedBefore+" gate="+panel.GetComponentInChildren<EdrathReadingNavigationGate>()?.enabled};Input.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(0,-.8f)});for(int i=0;i<20;i++){yield return null;readingTrace.Add(Time.frameCount+" focus="+EventSystem.current.currentSelectedGameObject?.name+" nav="+EventSystem.current.sendNavigationEvents+" right="+pad.rightStick.ReadValue()+" scroll="+inspector.verticalNormalizedPosition+" item="+panel.Selected);}Input.QueueStateEvent(pad,new GamepadState());for(int i=0;i<3;i++){yield return null;readingTrace.Add("release focus="+EventSystem.current.currentSelectedGameObject?.name+" nav="+EventSystem.current.sendNavigationEvents);}File.WriteAllLines(root+"/ReadingTrace.txt",readingTrace);Check(inspector.verticalNormalizedPosition<scrollBefore-.05f,"Gamepad scrolls the complete item comparison");Check(panel.Selected==inspectedBefore,"Reading stick retains the inspected item");Check(selectedBefore==null||EventSystem.current.currentSelectedGameObject==selectedBefore,"Reading does not move an existing navigation focus");Check(EventSystem.current.currentSelectedGameObject!=null,"Missing mouse focus is restored to the current item action");
   yield return Click(Button(panel.transform,"UseSelected"));Check(world.Host.Arena.PlayerCombat.Equipped==WeaponKind.Axe,"Equipped selected weapon");
   panel.Select("armor.travel");yield return Click(Button(panel.transform,"UseSelected"));Check(bag.EquippedArmor=="armor.travel","Equip armor");yield return Click(Button(panel.transform,"UseSelected"));Check(string.IsNullOrEmpty(bag.EquippedArmor),"Unequip armor");
   panel.Select("quest.proof");Check(!panel.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="DiscardSelected"),"Protected quest has no discard action");Check(!bag.Discard("quest.proof",1,true),"Protected model rejects discard");
   panel.Select("material.plant");yield return Click(Button(panel.transform,"DiscardSelected"));Check(panel.transform.Find("InventoryPanel/DiscardConfirmation").gameObject.activeSelf,"Explicit discard confirmation");yield return Pad(GamepadButton.DpadDown);yield return NavigateTo(Button(panel.transform,"CancelDiscard"));yield return Pad(GamepadButton.South);Check(bag.Count("material.plant")==3,"Cancel discard conserves quantity");
   yield return Click(Button(panel.transform,"DiscardSelected"));yield return Click(Button(panel.transform,"ConfirmDiscard"));Check(bag.Count("material.plant")==2,"Confirm discards exactly one");
   panel.Select("potion.health");world.Host.Arena.PlayerVitals.Health.Drain(60,Time.time);panel.Refresh();int potionBefore=bag.Count("potion.health");var potionRow=panel.transform.Find("InventoryPanel").GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="SelectItem"&&b.GetComponentInChildren<UnityEngine.UI.Text>().text.StartsWith("Poción de vida"));yield return Click(potionRow);yield return Pad(GamepadButton.South);Check(EdrathMenuInputHints.UsesGamepad,"Gamepad takes inventory focus");Check(EventSystem.current.currentSelectedGameObject.name=="UseSelected","Item submit focuses its contextual action");yield return Pad(GamepadButton.South);yield return new WaitForSeconds(1.1f);Check(bag.Count("potion.health")==potionBefore-1,"Gamepad consumed one potion through UI");
   var before=bag.Capture();Check(bag.Claim("experience:multilevel",InventorySaveState.CampaignXP(5),Array.Empty<ItemStack>()),"Multilevel reward");yield return null;Check(bag.Level>=5&&bag.SkillPoints==0,"Automatic attributes in real actor");Check(world.Host.Arena.PlayerVitals.Health.Maximum==world.Host.Arena.PlayerVitals.Profile.MaximumHealth+3*bag.Attribute(0),"Actual health maximum follows attributes");
   var learning=PlayerLearningDirector.Current;learning.Binding.Dismiss();LearningPreferences.SkipTutorials=true;yield return Wait(()=>actor.GetComponent<PlayerExperienceNotices>().CurrentTitle?.StartsWith("NIVEL")==true,"Level notice displayed",90);yield return Shot(Object.FindObjectsByType<Canvas>().Single(c=>c.name=="PlayerExperienceNotices"),"ProgressNotice");LearningPreferences.SkipTutorials=false;
   var journal=actor.GetComponent<VeldrathQuestWorld>();Check(journal.OpenJournal(),"Existing journal opens");var journalCanvas=Object.FindObjectsByType<Canvas>().Single(c=>c.name=="VeldrathCampaignQuests");yield return Click(Button(journalCanvas.transform,"Filter3"));
   Check(!journal.Catalogue.quests.Where(q=>q.type=="Secreto"&&!bag.QuestComplete(q.id)&&!q.objectives.Any(o=>o.events.Any(bag.VeldrathFact))).Any(q=>journalCanvas.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains(q.name))),"Undiscovered secrets are absent even when internally auto-accepted");
   yield return Shot(journalCanvas,"Journal-Secrets");yield return Click(Button(journalCanvas.transform,"Filter1"));Check(journal.DisplayedText.Contains("OBJETIVO ACTUAL")||journal.DisplayedText.Contains("QUÉ DEBES HACER"),"Journal explains current action");yield return Shot(journalCanvas,"Journal-Current");yield return Pad(GamepadButton.East);Check(!journal.JournalOpen,"Gamepad cancel closes journal through existing modal lease");
   var guide=PlayerGuideView.Open();guide.SelectSection(1);yield return null;yield return Shot(guide.GetComponent<Canvas>(),"Learning-Guide",1280,720);guide.Close();
   learning.Binding.ProtectedEncounter=true;learning.Binding.Review("basic");yield return null;Check(!learning.Binding.ToastVisible,"Tutorial cannot interrupt protected boss context");learning.Binding.ProtectedEncounter=false;learning.Binding.Dismiss();
   var rest=world.RestPoints.Single(p=>p.Id=="veldrath-town-plaza");world.Host.Arena.Player.Teleport(rest.transform.position+Vector3.forward*.8f+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;
   File.WriteAllText(root+"/RestContext.txt","time="+Time.timeScale+" suspended="+world.Host.Arena.Player.InputSuspended+" panel="+panel.IsOpen+" arena="+world.Host.Arena.State+" use="+actor.Use.Phase+" busy="+actor.GetComponent<CharacterActions>().Busy+" nearest="+world.NearestRest()?.Id+" at="+actor.transform.position+" rest="+rest.transform.position);
   Check(world.TryRest(rest,out var restError),"Real campaign rest: "+restError);var read=boot.CampaignSaves.Load();Check(read.Success&&read.Data.inventory.level==bag.Level,"Real SaveStore preserves automatic progression");var restored=new InventorySession(_=>0,_=>true,read.Data.inventory);Check(restored.SkillPoints==0&&restored.Attribute(0)==bag.Attribute(0),"Reload does not distribute twice");
   Check(Object.FindObjectsByType<EventSystem>().Length==1,"Single EventSystem retained");
   Check(world.Host.Arena.StartNextWave(),"Real arena fight begins for notification suppression");yield return null;yield return null;var noticeCanvas=Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include).Single(c=>c.name=="PlayerExperienceNotices");Check(!noticeCanvas.transform.Find("Notice").gameObject.activeInHierarchy,"Queued notification remains hidden during the actual combat state");File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(480000)]public IEnumerator HistoricalCampaignColdResumeKeepsQuestsAndNewAppearance()
  {
   yield return VerifyHistoricalLook("forest-copper");
  }
  [UnityTest,Timeout(480000)]public IEnumerator NewCoatSurvivesArmorAndColdResume()
  {
   yield return VerifyHistoricalLook("ember-copper");
  }
  [UnityTest,Timeout(480000)]public IEnumerator SilverKnotColdResume()
  {
   yield return VerifyHistoricalLook("iris-silver");
  }
  IEnumerator VerifyHistoricalLook(string chosen)
  {
   string fixture=".phase-evidence/VeldrathAdventure_20261211/Checkpoints/ContinuedRun-19/Town-4.json";string original=File.ReadAllText(fixture);var saved=JsonUtility.FromJson<Edrath.Persistence.SaveData>(original);var prior=saved.inventory;
   Directory.CreateDirectory(Path.GetDirectoryName(boot.CampaignSaves.FilePath));File.WriteAllText(boot.CampaignSaves.FilePath,original);Check(boot.ContinueCampaign(),"Continue migrates the unchanged genuine historical campaign through SaveStore.Load");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Historical campaign loaded");yield return null;yield return null;
   var owner=world.Host.Actor;var bag=owner.Session;Check(bag.Level==prior.level&&bag.Experience==prior.experience,"Historical level and XP preserved");for(int i=0;i<4;i++)Check(bag.Attribute(i)>=prior.attributes[i],"Legacy investment preserved "+i);Check(prior.questFlags.All(id=>bag.State.questFlags.Contains(id)),"Every historical quest fact preserved");Check(world.Host.Arena.PlayerVitals.Health.Maximum==world.Host.Arena.PlayerVitals.Profile.MaximumHealth+3*bag.Attribute(0),"Historical actual resource maxima");
   var look=owner.GetComponent<CharacterAppearance>();var creator=CharacterCreatorView.Open(boot.Character,()=>{},identity=>{boot.SetCharacter(identity);look.Apply(identity);});yield return null;if(chosen=="iris-silver"){creator.SelectCompleteOutfit("iris");creator.SelectPaletteProfile(3);}else creator.SelectCompleteOutfit(chosen);yield return Click(creator.ConfirmButton);yield return null;Check(look.Identity.CompleteOutfit==chosen,"Existing creator updates complete appearance on historical actor");
   bag.EquipArmor("armor.travel");yield return null;Check(look.VisibleIdentity.CompleteOutfit==chosen&&bag.EquippedArmor=="armor.travel","Armor leaves chosen appearance unchanged");bag.EquipArmor("");yield return null;Check(look.VisibleIdentity.CompleteOutfit==chosen,"Unequip restores chosen full look");
   var rest=world.RestPoints.Single(p=>p.Id=="veldrath-town-plaza");world.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);world.Host.Arena.Binding.OrbitControl.UsePreviousMode();world.Host.Arena.Player.Teleport(rest.transform.position+Vector3.forward*.8f+Vector3.up*.035f,Quaternion.identity);Physics.SyncTransforms();yield return Wait(()=>!world.Host.Arena.Player.InputSuspended,"Historical rest input ready");Check(world.TryRest(rest,out var error),"Historical campaign saved: "+error);
   Check(boot.Scenes.TryLoadMenu(),"Return through normal menu flow");yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<MainMenuView>()!=null,"Menu after save");Check(boot.ContinueCampaign(),"Continue new full appearance");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&!boot.Scenes.IsLoading;},"Second world load");yield return null;
   Check(world.Host.Actor.GetComponent<CharacterAppearance>().Identity.CompleteOutfit==chosen,"Complete appearance survives scene unload and cold Continue");Check(prior.questFlags.All(id=>world.Host.Actor.Session.State.questFlags.Contains(id)),"Historical decisions survive the complete round trip");Check(original==File.ReadAllText(fixture),"Original historical fixture unchanged");File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTest,Timeout(120000)]public IEnumerator OptionsOwnsCancelWhileCapturingAControllerBinding()
  {
   var options=EdrathOptionsView.Open();options.SelectSection(3);yield return null;var rebind=options.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>b.name=="Rebind");yield return Click(rebind);yield return new WaitForSecondsRealtime(.25f);Check(options.IsRebinding,"Existing binding capture started");
   yield return Pad(GamepadButton.East);yield return Wait(()=>!options.IsRebinding,"Binding capture resolved",5);Check(options!=null&&options.gameObject.activeInHierarchy,"Cancel button can be captured without dismissing Options");
   yield return null;yield return null;yield return Pad(GamepadButton.East);yield return null;Check(Object.FindAnyObjectByType<EdrathOptionsView>()==null,"Options handles normal gamepad back after capture");File.WriteAllLines(root+"/Checks.txt",checks);
  }
  [UnityTearDown]public IEnumerator Cleanup()
  {
   if(ui!=null){if(oldDevices==null)ui.devices=null;else ui.devices=oldDevices;}foreach(var d in new InputDevice[]{keyboard,mouse,pad})if(d!=null&&d.added)Input.RemoveDevice(d);Input.settings=priorSettings;if(settings!=null)Object.Destroy(settings);
   Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;EdrathOptionsSettings.KeyPrefix=oldOptions;EdrathControlPreferences.StorageKey=oldControls;Time.timeScale=1;
   if(boot!=null)Object.Destroy(boot.gameObject);yield return null;
  }
 }
}
#endif

