using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Phase6;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
namespace Edrath.Veldrath.Tests
{
    public sealed class VeldrathGameplayJourneys
    {
        VeldrathWorldDirector world;InventoryDemoHost host;VeldrathGround ground;
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;VeldrathTestWorld.IsolateSave();
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(VeldrathLayout.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(VeldrathLayout.ScenePath);
#endif
            yield return VeldrathTestWorld.Ready();world=UnityEngine.Object.FindAnyObjectByType<VeldrathWorldDirector>();host=world.Host;ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();host.Arena.Player.BindInput(null,null);host.Arena.Binding.OrbitControl.enabled=false;yield return null;
        }
        [UnityTearDown] public IEnumerator Cleanup(){InventoryDemoHost.PersistenceRootOverride=null;Time.timeScale=1;yield return null;}
        void At(Vector3 point){host.Arena.Player.Teleport(point,Quaternion.identity);Physics.SyncTransforms();}
        [UnityTest] public IEnumerator AuthoredSourcesAndApprovedEnemiesAreNavigableAndIsolated()
        {
            Assert.That(host.Scenario.Id,Is.EqualTo(PhaseSevenScenes.ReferenceId));Assert.That(host.Sources.Count,Is.EqualTo(12));Assert.That(host.Scenario.ShowTrialControls,Is.False);Assert.That(host.Actor.Session.Count("material.coins"),Is.Zero);Assert.That(host.Arena.AutoStartAtDemoThreshold,Is.False);
            foreach(var wave in host.Arena.Waves)foreach(var spawn in wave.Enemies){Assert.That(NavMesh.SamplePosition(spawn.Position,out var hit,.5f,NavMesh.AllAreas),Is.True);Assert.That(Array.Exists(host.Arena.Profiles,p=>p.Role==spawn.Role),Is.True);}
            var herb=host.Sources.First(s=>s.Kind==ResourceSourceKind.Plant);Assert.That(herb.GetComponent<InventoryPropView>().Gatherable.GetComponent<VeldrathPlantView>(),Is.Not.Null);Assert.That(herb.transform.Find("Model").gameObject.activeSelf,Is.False);yield return null;
        }
        [UnityTest] public IEnumerator RestModalCommitsInventoryResourcesAmmoAndCheckpointThenLoads()
        {
            var point=world.RestPoints[0];At(point.transform.position+Vector3.back*.7f);host.Arena.PlayerVitals.Health.Drain(30,Time.time);host.Arena.PlayerCombat.Ammunition.TrySpend(3);int arrows=host.Arena.PlayerCombat.Ammunition.Count;
            Assert.That(world.Interact(),Is.True);Assert.That(world.RestPanel.Opened,Is.True);Assert.That(host.Arena.Player.InputSuspended,Is.True);Assert.That(world.TryRest(point,out var error),Is.True,error);Assert.That(host.Arena.PlayerVitals.Health.Fraction,Is.EqualTo(1));Assert.That(host.Arena.PlayerCombat.Ammunition.Count,Is.EqualTo(arrows));
            var saved=host.Saves.Load();Assert.That(saved.Success,Is.True,saved.Detail);Assert.That(saved.Data.referenceWorld.completedEncounters,Is.Zero);Assert.That(saved.Data.restPointId,Is.EqualTo(point.Id));world.RestPanel.Close();
            Assert.That(host.Actor.Session.Consume("potion.health",1),Is.True);At(ground.At(new Vector2(0,78)));host.Arena.PlayerVitals.Health.Drain(25,Time.time);Assert.That(world.LoadSaved(),Is.True);Assert.That(host.Actor.Session.Count("potion.health"),Is.EqualTo(2));Assert.That(host.Arena.PlayerVitals.Health.Fraction,Is.EqualTo(1));Assert.That(Vector3.Distance(host.Actor.transform.position,point.transform.position),Is.LessThan(.1f));Assert.That(host.Arena.Player.InputSuspended,Is.False);yield return null;
        }
        [UnityTest] public IEnumerator GatherSourceDepletesPersistsAndRefusesRepeatWhileContainerUsesExistingModal()
        {
            var herb=host.Sources.First(s=>s.Kind==ResourceSourceKind.Plant);At(herb.transform.position+Vector3.back*.7f);Assert.That(host.Interact(),Is.True);Assert.That(host.Actor.Session.Count("material.plant"),Is.EqualTo(3));Assert.That(host.Interact(),Is.False);yield return new WaitForSeconds(.25f);Assert.That(herb.GetComponent<InventoryPropView>().Gatherable.activeSelf,Is.False);
            At(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);Assert.That(world.LoadSaved(),Is.True);At(herb.transform.position+Vector3.back*.7f);Assert.That(host.Interact(),Is.False);Assert.That(host.Actor.Session.Count("material.plant"),Is.EqualTo(3));
            var chest=host.Sources.Single(s=>s.Kind==ResourceSourceKind.Chest);At(chest.transform.position+Vector3.back*.8f);Assert.That(host.Interact(),Is.True);Assert.That(host.Panel.IsOpen,Is.True);Assert.That(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",20,false),Is.True);Assert.That(host.Actor.Session.Transfer(chest.PersistentId,"material.coins",1,false),Is.False);host.Panel.Close();yield return null;
        }
        [UnityTest] public IEnumerator FailedSaveDoesNotHealChangeCheckpointOrOverwriteExistingData()
        {
            At(world.RestPoints[0].transform.position);host.Arena.PlayerVitals.Health.Drain(30,Time.time);float health=host.Arena.PlayerVitals.Health.Value;string checkpoint=host.CheckpointId;Directory.CreateDirectory(Path.GetDirectoryName(host.Saves.FilePath));const string bad="{";File.WriteAllText(host.Saves.FilePath,bad);
            Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.False);Assert.That(error,Is.Not.Empty);Assert.That(host.CheckpointId,Is.EqualTo(checkpoint));Assert.That(host.Arena.PlayerVitals.Health.Value,Is.EqualTo(health));Assert.That(File.ReadAllText(host.Saves.FilePath),Is.EqualTo(bad));yield return null;
        }
        [UnityTest] public IEnumerator ReferenceNoticeDoesNotCoverCurseHudAndRestUsesSharedPrompt()
        {
            // The regional title is intentionally transient. Exercise an actual active notice.
            world.SetNotice("Descanso recuperado.");
            yield return null;
            var status=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().Single(t=>t.transform.parent!=null&&t.transform.parent.name=="WorldStatus");
            Assert.That(status.text,Is.EqualTo("Descanso recuperado."));var curse=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>().First(t=>t.text.StartsWith("MALDICIÓN"));
            Rect Bounds(RectTransform r){var corners=new Vector3[4];r.GetWorldCorners(corners);return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);}Assert.That(Bounds(status.rectTransform).Overlaps(Bounds(curse.rectTransform)),Is.False);Assert.That(UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Any(b=>b.name=="VeldrathRest"),Is.False,"No duplicate over curse vision control");
            At(world.RestPoints[0].transform.position);yield return null;var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="InteractSelected");Assert.That(button.interactable,Is.True);Assert.That(button.GetComponentInChildren<UnityEngine.UI.Text>().text,Does.Contain("Descanso"));button.onClick.Invoke();Assert.That(world.RestPanel.Opened,Is.True);world.RestPanel.Close();
            host.Actor.Session.Claim("test:hud:coins",0,new[]{new ItemStack("material.coins",7)});yield return null;var reward=host.Arena.GetComponent<ArenaHud>().Canvas.transform.Find("Rewards/SessionRewards").GetComponent<UnityEngine.UI.Text>();Assert.That(reward.text,Does.Contain("PROGRESIÓN"));Assert.That(reward.text,Does.Contain("Monedas 7"),"Authoritative inventory, not the separate arena reward accumulator");
        }
        [UnityTest] public IEnumerator RealEncounterDeathsPersistIndependentlyOfRewardClaims()
        {
            At(ground.At(new Vector2(8,21)));Assert.That(host.Arena.StartNextWave(),Is.True);Assert.That(host.Arena.Actors.Count,Is.EqualTo(2));Assert.That(world.TryRest(world.RestPoints[0],out _),Is.False);
            foreach(var enemy in host.Arena.Actors){enemy.Brain.enabled=false;enemy.Vitals.ReceiveAt(new DamageHit(10000,host.Actor.gameObject,1),Time.time);}
            yield return null;Assert.That(host.Arena.State,Is.EqualTo(ArenaState.Intermission));Assert.That(world.CompletedEncounters,Is.EqualTo(1));At(world.RestPoints[0].transform.position);Assert.That(world.TryRest(world.RestPoints[0],out var error),Is.True,error);host.Arena.RestoreEncounterCheckpoint(0);Assert.That(world.LoadSaved(),Is.True);Assert.That(world.CompletedEncounters,Is.EqualTo(1));Assert.That(host.Arena.WaveIndex,Is.Zero);Assert.That(host.Arena.StartNextWave(),Is.True);Assert.That(host.Arena.WaveIndex,Is.EqualTo(1));yield return null;
        }
        [UnityTest] public IEnumerator TreeTrunkBlocksMotorWithColliderNegativeControl()
        {
            host.Arena.Player.enabled=false;host.Arena.Player.GetComponent<CharacterActions>().enabled=false;
            var tree=UnityEngine.Object.FindObjectsByType<VeldrathPlantView>().First(p=>p.GetComponent<CapsuleCollider>()!=null&&p.transform.position.x>10);var collider=tree.GetComponent<Collider>();
            var center=tree.transform.position;float combined=((CapsuleCollider)collider).radius*tree.transform.lossyScale.x+host.Arena.Player.Motor.Capsule.radius;At(ground.At(new Vector2(center.x,center.z-2))+.035f*Vector3.up);float closest=float.PositiveInfinity;int sides=0;for(int i=0;i<90;i++){host.Arena.Player.Step(Vector2.up,1/60f);closest=Mathf.Min(closest,Vector2.Distance(new Vector2(center.x,center.z),new Vector2(host.Actor.transform.position.x,host.Actor.transform.position.z)));if((host.Arena.Player.Motor.Collisions&CollisionFlags.Sides)!=0)sides++;}Assert.That(sides,Is.GreaterThan(0),"Actual motor contacts obstacle");Assert.That(closest,Is.GreaterThan(combined-.13f),"Motor must remain outside trunk even when sliding around it");
            collider.enabled=false;At(ground.At(new Vector2(center.x,center.z-2))+.035f*Vector3.up);closest=float.PositiveInfinity;for(int i=0;i<90;i++){host.Arena.Player.Step(Vector2.up,1/60f);closest=Mathf.Min(closest,Vector2.Distance(new Vector2(center.x,center.z),new Vector2(host.Actor.transform.position.x,host.Actor.transform.position.z)));}collider.enabled=true;Assert.That(closest,Is.LessThan(combined*.7f),"Negative control crosses the occupied trunk footprint");yield return null;
        }
        [UnityTest] public IEnumerator MossRockProxyBlocksSweepWithColliderNegativeControl()
        {
            var rock=UnityEngine.Object.FindObjectsByType<MeshRenderer>().First(r=>r.name.StartsWith("MossRock")&&r.GetComponent<BoxCollider>()!=null);var collider=rock.GetComponent<BoxCollider>();var bounds=collider.bounds;var origin=bounds.center-Vector3.forward*(bounds.extents.z+1);float distance=bounds.size.z+2;
            Assert.That(Physics.SphereCastAll(origin,.2f,Vector3.forward,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider==collider),Is.True,"Rock blocks physical sweep");collider.enabled=false;Physics.SyncTransforms();Assert.That(Physics.SphereCastAll(origin,.2f,Vector3.forward,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>h.collider==collider),Is.False,"Disabled rock negative control");collider.enabled=true;yield return null;
        }
    }
}
