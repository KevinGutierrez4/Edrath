#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Phase6;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed class ScrollArtReview
    {
        [UnityTest,Timeout(180000)]
        public IEnumerator MainCampaignBindsBothAttackPresentations()
        {
            string beforeSave=Edrath.SceneFlow.Bootstrap.TestPersistenceRoot;
            string beforeLooks=AppearanceProfileStore.TestRoot;
            string output=Path.Combine(RepertoireCombatJourney.ReviewOutput(),"Campaign");
            Directory.CreateDirectory(output);
            try
            {
                Edrath.SceneFlow.Bootstrap.TestPersistenceRoot=Path.Combine(output,"Save");
                AppearanceProfileStore.TestRoot=Edrath.SceneFlow.Bootstrap.TestPersistenceRoot;
                Time.timeScale=1;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Edrath.Core.PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));
                float until=Time.realtimeSinceStartup+90;
                while(Edrath.SceneFlow.Bootstrap.Instance==null||Edrath.SceneFlow.Bootstrap.Instance.Scenes.IsLoading||
                    Edrath.SceneFlow.Bootstrap.Instance.Scenes.CurrentContentPath!=Edrath.Core.PhaseOneScenes.MainMenu){Assert.Less(Time.realtimeSinceStartup,until);yield return null;}
                Assert.True(Edrath.SceneFlow.Bootstrap.Instance.BeginCampaign());
                VeldrathWorldDirector world=null;
                while(world==null||!world.Ready||world.gameObject.scene.path!=Edrath.Core.PhaseSevenScenes.Reference){
                    world=Object.FindAnyObjectByType<VeldrathWorldDirector>();Assert.Less(Time.realtimeSinceStartup,until);yield return null;}
                var arena=world.Host.Arena;
                arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();
                var combat=arena.PlayerCombat;
                var art=combat.GetComponent<PlayerWeaponArt3D>();Assert.NotNull(art);
                arena.Player.InputSuspended=false;
                combat.UnlockForTraining(Edrath.Weapons.WeaponKind.Rapier);
                Assert.True(combat.TryEquip(Edrath.Weapons.WeaponKind.Rapier),combat.LastMessage);
                Assert.True(combat.TryUse(Edrath.Weapons.WeaponMove.Basic,arena.Player.transform.forward,Time.time),combat.LastMessage);
                while(art.VertexCount==0){Assert.Less(Time.realtimeSinceStartup,until);yield return null;}
                VeldrathCapture.Render(arena.Binding.CameraRig.Output,Path.Combine(output,"Veldrath-Rapier.png"));
                var guid=UnityEditor.AssetDatabase.FindAssets("t:EnemyDefinition",new[]{"Assets/Game/Data/Phase9Veldrath"});
                EnemyDefinition wolf=null;foreach(var g in guid){var d=UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));if(d.Id=="veldrath:lobo-corrupto"){wolf=d;break;}}
                Assert.NotNull(wolf);
                var enemy=arena.Spawn(wolf,arena.Player.transform.position+arena.Player.transform.forward*3,Quaternion.identity);
                Assert.NotNull(enemy.GetComponent<EnemyAttackArt3D>());
                enemy.gameObject.SetActive(false);Object.Destroy(enemy.gameObject);
            }
            finally {Edrath.SceneFlow.Bootstrap.TestPersistenceRoot=beforeSave;AppearanceProfileStore.TestRoot=beforeLooks;}
        }

        [UnityTest,Timeout(180000)]
        public IEnumerator FiveOffensiveScrollsUseCommittedTargets()
        {
            string output=Path.Combine(RepertoireCombatJourney.ReviewOutput(),"Scrolls");
            Directory.CreateDirectory(output);
            string savedRoot=InventoryDemoHost.PersistenceRootOverride;
            float prior=Time.captureDeltaTime, priorScale=Time.timeScale;
            Camera camera=null;
            try
            {
                InventoryDemoHost.PersistenceRootOverride=Path.Combine(output,"Save");
                Time.timeScale=1;Time.captureDeltaTime=1f/60;
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseSixScenes.Demo,new LoadSceneParameters(LoadSceneMode.Single));
                var host=Object.FindAnyObjectByType<InventoryDemoHost>();
                float timeout=Time.realtimeSinceStartup+30;
                while(host==null||!host.Ready){yield return null;host=Object.FindAnyObjectByType<InventoryDemoHost>();Assert.Less(Time.realtimeSinceStartup,timeout);}
                var arena=host.Arena;
                arena.AutoStartAtDemoThreshold=false;arena.Binding.OrbitControl.ApplyApplicationFocus(true);arena.Binding.OrbitControl.ResumeWorld();arena.Binding.OrbitControl.enabled=false;
                arena.Player.BindInput(null,null);arena.Player.InputSuspended=false;
                var art=arena.Player.GetComponent<PlayerWeaponArt3D>();Assert.NotNull(art);
                camera=new GameObject("ScrollReviewCamera").AddComponent<Camera>();
                camera.CopyFrom(arena.Binding.CameraRig.Output);camera.enabled=false;
                foreach(var effect in new[]{ItemEffect.FireLance,ItemEffect.IcePrison,ItemEffect.ArcaneRupture,ItemEffect.Repulsion,ItemEffect.VoidCall})
                {
                    var home=arena.Player.transform.position;
                    var profile=Array.Find(arena.Profiles,p=>p.Role==EnemyRole.Armored);
                    var target=arena.Spawn(profile,home+Vector3.forward*2.4f,Quaternion.Euler(0,180,0));
                    target.Brain.enabled=false;target.Mover.Stop();arena.Player.transform.rotation=Quaternion.identity;
                    yield return null;Physics.SyncTransforms();
                    var center=home+Vector3.forward*1.2f+Vector3.up*1f;
                    camera.transform.position=center+new Vector3(4,2.6f,-2.5f);camera.transform.LookAt(center);
                    if(effect==ItemEffect.VoidCall&&!host.Mandate.Session.FragmentReceived)Assert.True(host.Mandate.ReceiveFragment("art-review:fragment"));
                    float health=target.Vitals.Health.Value;
                    Assert.True(host.Spells.Cast(effect),effect.ToString());
                    yield return new WaitForSeconds(.08f);
                    Assert.Greater(art.VertexCount,0,effect.ToString());Assert.False(art.Overflowed);
                    VeldrathCapture.Render(camera,Path.Combine(output,effect+".png"));
                    yield return new WaitForSeconds(.22f);
                    if(effect==ItemEffect.IcePrison)Assert.True(target.Status.Rooted);
                    if(effect==ItemEffect.ArcaneRupture)Assert.True(target.Defense.MagicShieldWeakened);
                    if(effect==ItemEffect.FireLance||effect==ItemEffect.VoidCall)Assert.Less(target.Vitals.Health.Value,health);
                    if(effect==ItemEffect.Repulsion)Assert.Greater(Vector3.Distance(home,target.transform.position),2.5f);
                    target.gameObject.SetActive(false);Object.Destroy(target.gameObject);
                    yield return new WaitForSeconds(.55f);Assert.AreEqual(0,art.VertexCount);
                }
            }
            finally
            {
                if(camera!=null)Object.Destroy(camera.gameObject);
                Time.captureDeltaTime=prior;Time.timeScale=priorScale;InventoryDemoHost.PersistenceRootOverride=savedRoot;
            }
        }
    }
}
#endif
