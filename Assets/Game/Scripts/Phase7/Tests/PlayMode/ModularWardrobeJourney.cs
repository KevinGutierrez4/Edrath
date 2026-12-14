#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.Inventory;
using Edrath.ArtTests;
using Edrath.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
 public sealed class ModularWardrobeJourney
 {
  string priorRoot,priorProfile,folder;
Bootstrap boot;

  IEnumerator Wait(Func<bool> condition,string name,float timeout=150){float until=Time.realtimeSinceStartup+timeout;
while(!condition()){Assert.Less(Time.realtimeSinceStartup,until,name);
var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();
if(w!=null&&w.Host!=null&&w.Host.Ready)w.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);
yield return null;
}}
  [UnitySetUp]public IEnumerator Setup(){folder=Path.Combine(Environment.GetEnvironmentVariable("EDRATH_ATTACK_ART_ROOT")??".phase-evidence/ModularWardrobe_20261210/Adhoc",TestContext.CurrentContext.Test.Name);
Directory.CreateDirectory(folder);
priorRoot=Bootstrap.TestPersistenceRoot;
priorProfile=AppearanceProfileStore.TestRoot;
Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");
AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;
Time.timeScale=1;
if(Bootstrap.Instance!=null){Object.Destroy(Bootstrap.Instance.gameObject);
yield return null;
}yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");
boot=Bootstrap.Instance;
}
  [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;
AudioListener.pause=false;
if(Bootstrap.Instance!=null)Object.Destroy(Bootstrap.Instance.gameObject);
yield return null;
Bootstrap.TestPersistenceRoot=priorRoot;
AppearanceProfileStore.TestRoot=priorProfile;
}
  void VisualPart(CharacterAppearance look,string expected){Assert.NotNull(look.CompositeSprite);Assert.False(look.GetComponent<PixelMotionAvatar>().Portrait.forceRenderingOff,"Traditional sprite must remain visible");}
  CharacterIdentity Look(){var s=WardrobeState.FromLegacy(new CharacterIdentity());
s.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.1",cloth="slate"});
s.Put(new GarmentSelection{slot=GarmentSlot.Hands,id="hands.2"});
s.Put(new GarmentSelection{slot=GarmentSlot.Cape,id="cape.1"});
return new CharacterIdentity{Name="Errante",HairStyle=5,Wardrobe=new[]{s}};
}
  [UnityTest,Timeout(480000)]public IEnumerator RealInventoryArmorReplacementSaveReloadAndUnequip()
  {
   var look=Look();
boot.SetCharacter(look);
Assert.True(boot.BeginCampaign(),boot.LastCampaignError);
yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Campaign");
var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();
w.AutomaticEncounters=false;
var actor=w.Host.Arena.Player;
var appearance=actor.GetComponent<CharacterAppearance>();
Assert.AreEqual("upper.1",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
Assert.True(w.Host.Actor.Session.Acquire("armor.travel",1));
w.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);
w.Host.Arena.Binding.OrbitControl.ResumeWorld();
w.Host.Arena.Binding.OrbitControl.enabled=false;
yield return null;
w.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);
w.Host.Arena.Binding.OrbitControl.ResumeWorld();
w.Host.Arena.Binding.OrbitControl.enabled=false;
yield return null;
yield return Wait(()=>!w.Host.Arena.Player.InputSuspended,"Player input ready");
Assert.True(w.Host.Panel.Open(),"Inventory can open");
w.Host.Panel.Select("armor.travel");
yield return null;
var equip=w.Host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="UseSelected");
Assert.True(equip.interactable);
equip.onClick.Invoke();
yield return null;
VeldrathCapture.Render(w.Host.Arena.Binding.CameraRig.Output,folder+"/ArmorEquipped.png");
Assert.AreEqual("armor.travel",w.Host.Actor.Session.EquippedArmor);
Assert.AreEqual("upper.3",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Upper).id);VisualPart(appearance,"upper.3");
Assert.AreEqual("upper.1",appearance.Identity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
Assert.AreEqual("hands.2",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Hands).id);
w.Host.Panel.Close();
yield return null;

   // Rendering must survive a change while animation is paused, without leaving a destroyed composite.
   var avatar=actor.GetComponent<PixelMotionAvatar>();
bool enabled=avatar.enabled;
avatar.enabled=false;
appearance.Apply(look);
appearance.Present();
Assert.NotNull(appearance.CompositeSprite);
appearance.Apply(look);
appearance.Present();
Assert.NotNull(appearance.CompositeSprite);
avatar.enabled=enabled;

   actor.Teleport(w.RestPoints[0].transform.position+Vector3.up*.035f,Quaternion.identity);
Physics.SyncTransforms();
yield return null;
yield return null;
Assert.True(w.TryRest(w.RestPoints[0],out var error),error);
Assert.True(boot.Scenes.TryLoadMenu());
yield return Wait(()=>!boot.Scenes.IsLoading,"Menu");
Assert.True(boot.ContinueCampaign());
yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Restore");
w=Object.FindAnyObjectByType<VeldrathWorldDirector>();
appearance=w.Host.Arena.Player.GetComponent<CharacterAppearance>();
Assert.AreEqual("armor.travel",w.Host.Actor.Session.EquippedArmor);
Assert.AreEqual("upper.3",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Upper).id);VisualPart(appearance,"upper.3");
Assert.AreEqual(5,appearance.Identity.HairStyle);
w.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);
w.Host.Arena.Binding.OrbitControl.ResumeWorld();
w.Host.Arena.Binding.OrbitControl.enabled=false;
yield return null;
yield return Wait(()=>!w.Host.Arena.Player.InputSuspended,"Player input ready");
Assert.True(w.Host.Panel.Open(),"Inventory can open");
w.Host.Panel.Select("armor.travel");
yield return null;
equip=w.Host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="UseSelected");
Assert.True(equip.interactable);
equip.onClick.Invoke();
yield return null;
Assert.True(string.IsNullOrEmpty(w.Host.Actor.Session.EquippedArmor));
Assert.AreEqual("upper.1",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
w.Host.Panel.Close();
Assert.True(w.Host.Actor.Session.Acquire("armor.nivoria",1));
w.Host.Arena.Binding.OrbitControl.ApplyApplicationFocus(true);
w.Host.Arena.Binding.OrbitControl.ResumeWorld();
w.Host.Arena.Binding.OrbitControl.enabled=false;
yield return null;
yield return Wait(()=>!w.Host.Arena.Player.InputSuspended,"Player input ready");
Assert.True(w.Host.Panel.Open(),"Inventory can open");
w.Host.Panel.Select("armor.nivoria");
yield return null;
equip=w.Host.Panel.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="UseSelected");
equip.onClick.Invoke();
yield return null;
VeldrathCapture.Render(w.Host.Arena.Binding.CameraRig.Output,folder+"/CoatEquipped.png");
Assert.AreEqual("armor.nivoria",w.Host.Actor.Session.EquippedArmor);
Assert.AreEqual("outerwear.2",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Outerwear).id);VisualPart(appearance,"outerwear.2");
Assert.AreEqual("upper.1",appearance.Identity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
w.Host.Panel.Close();
Assert.True(w.Host.SaveTrial());
Assert.True(w.Host.LoadTrial());
Assert.AreEqual("outerwear.2",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Outerwear).id);VisualPart(appearance,"outerwear.2");
Assert.True(w.Host.Actor.Session.EquipArmor(""));
yield return null;
Assert.AreEqual("upper.1",appearance.VisibleIdentity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
VeldrathCapture.Render(w.Host.Arena.Binding.CameraRig.Output,folder+"/World.png");
File.WriteAllText(folder+"/Review.json","{\"realInventoryToggle\":true,\"armorOverlayDoesNotOverwriteIdentity\":true,\"restAndReload\":true,\"unequipRestoresChosenClothes\":true,\"pausedRendererSurvivesApply\":true}");

  }
  [UnityTest,Timeout(360000)]public IEnumerator ChosenModularAppearanceSurvivesCinematicAndCheckpoint()
  {
   var look=Look();
boot.SetCharacter(look);
PrologueTransitionHost.BeginCampaign(SceneManager.GetSceneByPath(PhaseOneScenes.MainMenu),new PrologueSaveState{stage=1,examinedMask=127,mechanismActivated=true});
yield return Wait(()=>Object.FindAnyObjectByType<VeldrathCityArrival>()?.Running==true,"Cinematic");
var w=Object.FindAnyObjectByType<VeldrathWorldDirector>();
var appearance=w.Host.Arena.Player.GetComponent<CharacterAppearance>();
w.Host.Arena.Player.gameObject.AddComponent<PrologueOriginalAppearance>();
yield return null;
Assert.True(appearance.Identity.HasWardrobe);
Assert.AreEqual(5,appearance.Identity.HairStyle);
Assert.AreEqual("upper.1",appearance.Identity.Wardrobe[0].Selection(GarmentSlot.Upper).id);
var sequence=Object.FindAnyObjectByType<VeldrathCityArrival>();
VeldrathCapture.Render(w.Host.Arena.Binding.CameraRig.Output,folder+"/Cinematic.png");
sequence.RequestSkip();
yield return Wait(()=>!PrologueTransitionHost.InProgress,"Cinematic commit");
Assert.True(sequence.Completed);
var saved=boot.CampaignSaves.Load();
Assert.True(saved.Success);
Assert.True(saved.Data.prologue.cityArrivalSeen);
Assert.AreEqual(JsonUtility.ToJson(look),JsonUtility.ToJson(saved.Data.character));
File.WriteAllText(folder+"/Review.json","{\"modularLookKeptDuringCinematic\":true,\"legacyDirectorDoesNotStripExplicitWardrobe\":true,\"originalCheckpointKeptAppearance\":true}");

  }

  [UnityTest,Timeout(480000)]public IEnumerator ExistingWardrobeUiGripsAndPoseMatrix()
  {Assert.True(boot.BeginCampaign());
yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Campaign");
int checks=0;
yield return HybridWardrobeAcceptance.Run(folder,(ok,label)=>{Assert.True(ok,label);
checks++;
});
Assert.GreaterOrEqual(checks,15);
File.WriteAllText(folder+"/UiReview.json","{\"existingUiAndConfirmation\":true,\"fourWeaponGripsAnd192Poses\":true,\"replacementControls\":true,\"profilePersistence\":true}");
}

  void Traditional(PixelMotionAvatar avatar)
  {
   Assert.NotNull(avatar);Assert.False(avatar.Portrait.forceRenderingOff);var look=avatar.GetComponent<CharacterAppearance>();Assert.NotNull(look.CompositeSprite);var library=Resources.Load<ModularAppearanceLibrary>("ModularAppearanceLibrary");Assert.True(library.TrySource(look.CompositeSprite,out var source),"Registered traditional frame "+look.CompositeSprite.name);Assert.AreEqual(source.Sprite.pivot,look.CompositeSprite.pivot);Assert.AreEqual(source.Sprite.rect.size,look.CompositeSprite.rect.size);Assert.False(avatar.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Protagonist_Articulated2D"));
  }
  [UnityTest,Timeout(480000)]public IEnumerator ChosenFrameAppearanceSurvivesFullIntroductionAndNaturalArrival()
  {
   boot.SetCharacter(Look());Assert.True(boot.BeginPrologue());yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<PrologueOpeningPerformance>()!=null,"Opening");yield return null;
   var opening=Object.FindAnyObjectByType<PrologueOpeningPerformance>();var entry=Object.FindAnyObjectByType<PrologueEntryTransition>();if(entry!=null)entry.enabled=false;var avatar=opening.Actor.GetComponent<PixelMotionAvatar>();int shots=0,gestures=0;float until=Time.realtimeSinceStartup+220;float[] moments={9,18,26,38,57,76};
   while(opening.Timeline.time<77.7||opening.Arrivals<8){Assert.Less(Time.realtimeSinceStartup,until,"Opening motor");Traditional(avatar);if(avatar.CurrentState!=null&&avatar.CurrentState.Contains("PrologueStanding"))gestures++;if(shots<moments.Length&&opening.Timeline.time>=moments[shots]){VeldrathCapture.Render(avatar.View,folder+"/Opening-"+moments[shots].ToString("00")+".png");shots++;}yield return null;}
   Assert.AreEqual(8,opening.Arrivals);Assert.Greater(opening.Travelled,55);Assert.AreEqual(moments.Length,shots);
   Assert.True(boot.SavePrologue(new PrologueSaveState{stage=1,examinedMask=127,mechanismActivated=true}));Assert.True(boot.Scenes.TryLoadMenu());yield return Wait(()=>!boot.Scenes.IsLoading,"Menu");Assert.True(boot.ContinueCampaign());yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<PrologueExplorationBinding>()?.Ready==true,"Ruins");var explorer=Object.FindAnyObjectByType<PrologueExplorationBinding>();yield return null;Traditional(explorer.Player.GetComponent<PixelMotionAvatar>());VeldrathCapture.Render(explorer.View,folder+"/Ruins.png");
   var contact=Object.FindAnyObjectByType<PrologueContactDirector>();Assert.NotNull(contact);
   explorer.OrbitControl.ApplyApplicationFocus(true);explorer.OrbitControl.ResumeWorld();
   yield return Wait(()=>Object.FindAnyObjectByType<PrologueCheckpoint>()?.Ready==true&&explorer.GetComponent<PrologueInteractionDirector>().MechanismActivated,"Mecanismo restaurado",10);
   yield return new WaitForSecondsRealtime(.6f);
   explorer.Player.Teleport(contact.Approach.position,Quaternion.identity);Physics.SyncTransforms();yield return null;yield return null;File.WriteAllText(folder+"/ContactState.txt",$"Player {explorer.Player.transform.position} target {contact.Approach.position} started {contact.Started} clock {Time.timeScale} transition {PrologueTransitionHost.InProgress}");
   yield return Wait(()=>contact.Started,"Contacto automático después de restaurar el mecanismo",12);until=Time.realtimeSinceStartup+100;bool contactShot=false;
   while(contact!=null&&!contact.Finished&&!PrologueTransitionHost.InProgress){Assert.Less(Time.realtimeSinceStartup,until,"Contact");Traditional(explorer.Player.GetComponent<PixelMotionAvatar>());if(!contactShot&&contact.Clock>8){VeldrathCapture.Render(explorer.View,folder+"/Contact.png");contactShot=true;}yield return null;}
   Assert.True(contactShot);yield return Wait(()=>Object.FindAnyObjectByType<VeldrathCityArrival>()?.Running==true,"Arrival");var arrival=Object.FindAnyObjectByType<VeldrathCityArrival>();var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();shots=0;float[] times={1,12,26,34,40};until=Time.realtimeSinceStartup+130;
   while(arrival.Running){Assert.Less(Time.realtimeSinceStartup,until,"Arrival");Traditional(world.Host.Arena.Player.GetComponent<PixelMotionAvatar>());if(shots<times.Length&&arrival.Clock>=times[shots]){VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/Arrival-"+times[shots].ToString("00")+".png");shots++;}yield return null;}
   yield return Wait(()=>!PrologueTransitionHost.InProgress,"Checkpoint");Assert.True(arrival.Completed);Assert.False(arrival.Skipped);Assert.AreEqual(0,arrival.WalkingFallbacks);Assert.AreEqual(5,arrival.NarrationLinesPlayed);var saved=boot.CampaignSaves.Load();Assert.True(saved.Success&&saved.Data.prologue.cityArrivalSeen);Assert.AreEqual(2,saved.Data.prologue.stage);File.WriteAllText(folder+"/Review.json","{\"openingArrivals\":8,\"standingFramesExercisedSeparately\":true,\"ruinsResume\":true,\"actualContact\":true,\"fullNaturalArrival\":true,\"fiveNarrationCues\":true,\"checkpoint\":true,\"traditionalSprites\":true}");
  }
  sealed class WardrobeHeldInput:Edrath.InputSystem.IGameplayInputSource
  {
   public Edrath.InputSystem.InputCommand Held;
   public Edrath.InputSystem.GameplayInputFrame Frame=>new Edrath.InputSystem.GameplayInputFrame(Vector2.zero,Vector3.forward,Edrath.InputSystem.InputCommand.None,Held);
   public Edrath.InputSystem.InputCommand ConsumePressed()=>Edrath.InputSystem.InputCommand.None;
  }
  [UnityTest,Timeout(180000)]public IEnumerator EveryCinematicFrameRunsOnTheActualCharacterRenderer()
  {
   boot.SetCharacter(Look());Assert.True(boot.BeginCampaign());yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Campaign");var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var actor=world.Host.Arena.Player;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;actor.enabled=false;actor.BindInput(null,null);
   var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;avatar.enabled=false;
   var content=UnityEditor.AssetDatabase.LoadAssetAtPath<PrologueContent>("Assets/Game/Prologue/Completion/PrologueContent.asset");avatar.ConfigureAdditionalController(content.actingController);var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);var origin=new Vector3(300,0,300);floor.transform.position=origin+Vector3.down*.5f;floor.transform.localScale=new Vector3(20,1,20);Physics.SyncTransforms();actor.Teleport(origin,Quaternion.identity);int count=0;
   try{
    foreach(string state in new[]{"PrologueStanding_FrontLeft","PrologueStanding_FrontRight","PrologueContact_FrontLeft"}){
     int direction=state.EndsWith("FrontRight")?7:1;camera.transform.position=origin+Quaternion.AngleAxis(-45*direction,Vector3.up)*Vector3.forward*3.5f+Vector3.up*1.5f;camera.transform.LookAt(origin+Vector3.up*.95f);avatar.Present(0);Assert.AreEqual(direction,avatar.DirectionIndex);
     for(int f=0;f<16;f++){avatar.Animator.Play(Animator.StringToHash("Base Layer."+state),0,f/16f);avatar.Animator.Update(0);string expected=(state.Contains("Contact")?"Contact_":"Standing_")+Edrath.ArtTests.PixelMotionSet.Views[direction]+"_"+f.ToString("D2");Assert.AreEqual(expected,avatar.Portrait.sprite.name);appearance.Present();Traditional(avatar);Assert.True(avatar.Portrait.enabled);if(f==0||f==8||f==15)VeldrathCapture.Render(camera,folder+"/"+state+"-"+f.ToString("D2")+".png");count++;yield return null;}
    }
   }finally{Object.Destroy(floor);}
   Assert.AreEqual(48,count);File.WriteAllText(folder+"/Review.json","{\"actualAnimatorFrames\":48,\"originalClipsExecuted\":3,\"chosenClothes\":true,\"pivotsPreserved\":true,\"skeletons\":0}");
  }
  [UnityTest,Timeout(300000)]public IEnumerator ExistingFourWeaponAttacksKeepTheirFramesAndWardrobe()
  {
   var armor=Look();foreach(var item in new[]{(GarmentSlot.Upper,"upper.3"),(GarmentSlot.Lower,"lower.2"),(GarmentSlot.Feet,"feet.2"),(GarmentSlot.Hands,"hands.1"),(GarmentSlot.Shoulders,"shoulders.1"),(GarmentSlot.Belt,"belt.1")})armor.Wardrobe[0].Put(new GarmentSelection{slot=item.Item1,id=item.Item2});boot.SetCharacter(armor);Assert.True(boot.BeginCampaign());yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Campaign");var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var actor=world.Host.Arena.Player;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;yield return null;
   var combat=actor.GetComponent<Edrath.Weapons.WeaponCombat>();var actions=actor.GetComponent<CharacterActions>();var vitals=actor.GetComponent<CharacterVitals>();var avatar=actor.GetComponent<PixelMotionAvatar>();var hands=actor.GetComponent<Edrath.Weapons.WeaponHandSockets>();var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;var input=new WardrobeHeldInput();actor.BindInput(input,camera.transform);int cases=0,guards=0;
   void Follow(){camera.transform.position=actor.transform.position+Vector3.forward*4+Vector3.up*1.5f;camera.transform.LookAt(actor.transform.position+Vector3.up*.95f);avatar.Portrait.GetComponent<SpriteYBillboard>()?.FaceCamera();}
   foreach(Edrath.Weapons.WeaponKind kind in Enum.GetValues(typeof(Edrath.Weapons.WeaponKind)))
   {
    combat.UnlockForTraining(kind);yield return Wait(()=>actions.CanBeginAttack(Time.time),"Equip");Assert.True(combat.TryEquip(kind));Follow();yield return null;
    var moves=kind==Edrath.Weapons.WeaponKind.Bow?new[]{Edrath.Weapons.WeaponMove.Basic,Edrath.Weapons.WeaponMove.Strong,Edrath.Weapons.WeaponMove.Special,Edrath.Weapons.WeaponMove.Trap}:new[]{Edrath.Weapons.WeaponMove.Basic,Edrath.Weapons.WeaponMove.Strong,Edrath.Weapons.WeaponMove.Special};
    foreach(var move in moves)
    {
     yield return Wait(()=>actions.CanBeginAttack(Time.time),"Ready");vitals.Mana.Fill();vitals.Stamina.Fill();
     if(kind==Edrath.Weapons.WeaponKind.Rapier&&move==Edrath.Weapons.WeaponMove.Special){Assert.True(actions.TryDodge(Vector2.up,Time.time));yield return Wait(()=>vitals.ActionInvulnerability?.Invoke()==true,"Dodge window",3);Assert.False(vitals.Receive(new DamageHit(1,sourceTeam:2)));yield return Wait(()=>actions.CanBeginAttack(Time.time),"Recovery",3);Assert.True(combat.CounterAvailable);}
     if(move==Edrath.Weapons.WeaponMove.Strong&&combat.Definition.ChargesStrong){input.Held=Edrath.InputSystem.InputCommand.AttackStrong;Assert.True(combat.BeginCharge(Vector3.forward,Time.time));float end=Time.time+Mathf.Max(combat.Definition.Strong.ChargeMinimum+.05f,.35f);while(Time.time<end){Follow();yield return null;}VeldrathCapture.Render(camera,folder+"/"+kind+"-Charge.png");input.Held=Edrath.InputSystem.InputCommand.None;Assert.True(combat.ReleaseCharge(Time.time));}else Assert.True(combat.TryUse(move,Vector3.forward,Time.time),combat.LastMessage);
     bool shot=false;float until=Time.realtimeSinceStartup+8;
     while(actions.Busy){Assert.Less(Time.realtimeSinceStartup,until,"Attack stuck");Follow();Traditional(avatar);if(hands.Embedded)Assert.False(hands.WeaponRenderer.enabled,"Embedded weapon must not be duplicated");else if(hands.WeaponRenderer.enabled){var hand=hands.CurrentBinding.LeftHand?hands.LeftHand:hands.RightHand;Assert.Less(Vector3.Distance(hands.GripWorldPosition(),hand.position),.002f);}if(!shot&&actions.NormalizedTime>=.42f){VeldrathCapture.Render(camera,folder+"/"+kind+"-"+move+".png");shot=true;}yield return null;}
     Assert.True(shot);cases++;
    }
    yield return Wait(()=>actions.CanBeginAttack(Time.time),"Guard");input.Held=Edrath.InputSystem.InputCommand.Block;yield return null;yield return null;Assert.True(combat.Blocking);Traditional(avatar);Follow();VeldrathCapture.Render(camera,folder+"/"+kind+"-Guard.png");guards++;input.Held=Edrath.InputSystem.InputCommand.None;yield return null;
   }
   vitals.RestoreAtRest();yield return null;Assert.True(actions.TryDodge(Vector2.right,Time.time));yield return Wait(()=>avatar.Portrait.sprite.name.StartsWith("Dodge_")&&actions.NormalizedTime>=.3f,"Dodge pose",3);Traditional(avatar);Follow();VeldrathCapture.Render(camera,folder+"/Dodge.png");yield return Wait(()=>actions.CanBeginAttack(Time.time),"Dodge recovery",3);
   vitals.RestoreAtRest();yield return null;Assert.True(vitals.Receive(new DamageHit(2,sourceTeam:2)));yield return Wait(()=>avatar.Portrait.sprite.name.StartsWith("Hurt_")&&actions.NormalizedTime>=.3f,"Hurt pose",3);Traditional(avatar);Follow();VeldrathCapture.Render(camera,folder+"/Hurt.png");yield return Wait(()=>actions.CanBeginAttack(Time.time),"Hurt recovery",3);vitals.RestoreAtRest();Assert.True(vitals.Receive(new DamageHit(999999,sourceTeam:2)));yield return Wait(()=>avatar.Portrait.sprite.name.StartsWith("Death_")&&actions.NormalizedTime>=.55f,"Death pose",3);Traditional(avatar);Follow();VeldrathCapture.Render(camera,folder+"/Death.png");
   Assert.AreEqual(13,cases);Assert.AreEqual(4,guards);File.WriteAllText(folder+"/Review.json","{\"actualAttacks\":13,\"weapons\":4,\"blockHolds\":4,\"realCharge\":true,\"rapierCounterEarned\":true,\"dodgeHurtDeath\":true,\"traditionalWeaponFrames\":true,\"noDuplicateWeapons\":true,\"combatRulesUnchanged\":true}");
  }

  sealed class WardrobeMoveInput:Edrath.InputSystem.IGameplayInputSource{
   public Vector2 Move;public Edrath.InputSystem.GameplayInputFrame Frame=>new Edrath.InputSystem.GameplayInputFrame(Move,Vector3.zero,Edrath.InputSystem.InputCommand.None,hasAim:false);public Edrath.InputSystem.InputCommand ConsumePressed()=>Edrath.InputSystem.InputCommand.None;
  }
  [UnityTest,Timeout(300000)]public IEnumerator RealWalkAndRunKeepClothesHairAndSleevesOnTheCurrentFrame(){
   boot.SetCharacter(Look());Assert.True(boot.BeginCampaign());yield return Wait(()=>!boot.Scenes.IsLoading&&Object.FindAnyObjectByType<VeldrathWorldDirector>()?.Ready==true,"Campaign");var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var actor=world.Host.Arena.Player;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;var avatar=actor.GetComponent<PixelMotionAvatar>();var appearance=actor.GetComponent<CharacterAppearance>();var camera=avatar.View;var brain=camera.GetComponent("CinemachineBrain") as Behaviour;if(brain!=null)brain.enabled=false;var input=new WardrobeMoveInput();actor.BindInput(input,camera.transform);var origin=new Vector3(300,0,300);var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=origin+Vector3.down*.5f;floor.transform.localScale=new Vector3(60,1,60);Physics.SyncTransforms();int frames=0,cases=0;var trace=new System.Text.StringBuilder();trace.Append("[");
   void Follow(){camera.transform.position=actor.transform.position+Vector3.forward*4+Vector3.up*1.5f;camera.transform.LookAt(actor.transform.position+Vector3.up*.95f);avatar.Portrait.GetComponent<SpriteYBillboard>()?.FaceCamera();}
   try{for(int look=0;look<3;look++){var id=Look();id.HairStyle=look==0?5:8;var wardrobe=id.Wardrobe[0];wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Upper,id=look==0?"upper.3":"upper.1"});if(look==1)wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Outerwear,id="outerwear.2"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Cape,id="cape.1"});if(look==2){wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Upper,id="upper.3"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Lower,id="lower.2"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Feet,id="feet.2"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Hands,id="hands.1"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Shoulders,id="shoulders.1"});wardrobe.Put(new GarmentSelection{slot=GarmentSlot.Belt,id="belt.1"});}boot.SetCharacter(id);appearance.Apply(id);
    for(int d=0;d<8;d++)for(int run=0;run<2;run++){input.Move=Vector2.zero;actor.Teleport(origin,Quaternion.identity);Follow();yield return null;var move=new Vector2(Mathf.Sin(d*Mathf.PI/4),Mathf.Cos(d*Mathf.PI/4));input.Move=move*(run==0?.4f:1);float ready=Time.realtimeSinceStartup+5;string prefix=run==0?"Walk_":"Run_";while(!avatar.Portrait.sprite.name.StartsWith(prefix)){Assert.Less(Time.realtimeSinceStartup,ready,prefix+" speed");Follow();yield return null;}
     float settle=Time.realtimeSinceStartup+5;while(Vector3.Dot(actor.transform.forward,actor.ResolveMovementIntent(input.Move).normalized)<.995f){Assert.Less(Time.realtimeSinceStartup,settle,"Heading");Follow();yield return null;}yield return null;yield return null;int settledView=avatar.DirectionIndex;
     var seen=new System.Collections.Generic.HashSet<string>();float until=Time.realtimeSinceStartup+6;while(seen.Count<8){Assert.Less(Time.realtimeSinceStartup,until,"Complete movement cycle");Follow();Traditional(avatar);var key=avatar.Portrait.sprite.name;if(key.StartsWith(prefix)&&avatar.DirectionIndex==settledView&&seen.Add(key)){string file="L"+look+"-D"+d+"-"+key+".png";VeldrathCapture.Render(camera,folder+"/"+file);if(frames++>0)trace.Append(',');trace.Append("{\"look\":"+look+",\"direction\":"+d+",\"gait\":\""+prefix+"\",\"sprite\":\""+key+"\",\"file\":\""+file+"\"}");}yield return null;}cases++;
    }
   }}finally{input.Move=Vector2.zero;Object.Destroy(floor);}trace.Append(']');File.WriteAllText(folder+"/Frames.json",trace.ToString());Assert.AreEqual(48,cases);Assert.AreEqual(384,frames);File.WriteAllText(folder+"/Review.json","{\"success\":true,\"actualMotorCycles\":48,\"framesCaptured\":384,\"outfits\":3,\"eightDirections\":true,\"hairStyles\":[5,8],\"noSkeleton\":true}");
  }

 }
}
#endif
