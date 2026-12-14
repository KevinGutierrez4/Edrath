using System;
using System.IO;
using System.Linq;
using System.Collections;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using Edrath.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class PurposefulEncounterJourney
    {
        sealed class Driver:IGameplayInputSource{public GameplayInputFrame Frame=>new GameplayInputFrame(Vector2.zero,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        string oldSave,oldAppearance;InputSettings oldSettings,settings;
        IEnumerator Wait(Func<bool> ready,string label,float seconds=80){float end=Time.realtimeSinceStartup+seconds;while(!ready()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        static Vector3 Ground(VeldrathGround ground,Vector3 p)=>ground.At(new Vector2(p.x,p.z));
        [UnityTest,Timeout(240000)]public IEnumerator FlanksCoverPerceptionProjectilesPauseAndRewardsUseRealCampaignSystems()
        {
            var folder="Docs/Phase9/PurposefulEncounters_20261201_01/Play/"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(folder);
            oldSave=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder);AppearanceProfileStore.TestRoot=Path.GetFullPath(folder);
            oldSettings=UnityEngine.InputSystem.InputSystem.settings;settings=Object.Instantiate(oldSettings);settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=settings;
            Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new LoadSceneParameters(LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.IsTrue(Bootstrap.Instance.BeginCampaign());
            VeldrathWorldDirector world=null;yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"Campaign");
            world.AutomaticEncounters=false;world.Canonical.AutomaticEncounters=false;var arena=world.Host.Arena;var actor=arena.Player;var orbit=arena.Binding.OrbitControl;orbit.UseFreeMode();orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;actor.BindInput(new Driver(),null);yield return Wait(()=>!actor.InputSuspended,"Input");
            yield return PurposefulEncounterAcceptance.Run(world,folder,(ok,label)=>Assert.IsTrue(ok,label));
            var staging=Object.FindAnyObjectByType<PurposefulEncounters>();var site=staging.Sites.Single(s=>s.ZoneIndex==3);var zone=world.Canonical.ExteriorContent.Zones[3];var ground=Object.FindAnyObjectByType<VeldrathGround>();actor.Teleport(zone.Centre+Vector3.up*.04f,Quaternion.identity);Assert.IsTrue(world.Canonical.TryStartRegionalEncounter(3));
            var caster=arena.Actors.Single(a=>a.Definition.Role==EnemyRole.Support);
            // Freeze decisions only for the controlled sight/projectile probe. Definitions, senses,
            // actual player receiver, WeaponWorld and scenery collision remain production instances.
            foreach(var enemy in arena.Actors){enemy.Brain.enabled=false;enemy.Mover.Stop();}
            var direction=Vector3.ProjectOnPlane(site.Cover.transform.position-caster.transform.position,Vector3.up).normalized;
            var blocked=Ground(ground,site.Cover.transform.position+direction*2.4f);actor.Teleport(blocked+Vector3.up*.04f,Quaternion.identity);caster.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(actor.transform.position-caster.transform.position,Vector3.up));Physics.SyncTransforms();
            caster.Senses.Forget();yield return new WaitForSeconds(caster.Definition.DecisionInterval+.15f);caster.Senses.Sample(caster.Home);Assert.IsFalse(caster.Senses.Visible);Assert.That(caster.Senses.SightReason,Is.EqualTo("Occluded"));
            var attack=caster.Definition.Attacks.Single(a=>a.Delivery==EnemyDelivery.Projectile);Assert.IsFalse(caster.Attack.CanUse(attack,actor.transform.position),"Cover blocks attack authorization, not just a visual ray");
            var hostile=arena.HostileWorld;int launched=hostile.Launched,impacts=hostile.Impacts,accepted=hostile.AcceptedHits;float hp=arena.PlayerVitals.Health.Value;bool struckCover=false;
            Action<DamageHit,WeaponKind> impact=(hit,kind)=>{if(Vector3.Distance(hit.Point,site.Cover.ClosestPoint(hit.Point))<.25f)struckCover=true;};hostile.SurfaceImpacted+=impact;
            try
            {
                float duration=attack.Windup+attack.ActiveSeconds+attack.Recovery;var rules=new WeaponAttackRules{Damage=attack.Damage,DefenseDamage=attack.DefenseDamage,Range=attack.ProjectileRange,ArcDegrees=attack.ArcDegrees,Duration=duration,Windup=attack.Windup/duration,ActiveEnd=(attack.Windup+attack.ActiveSeconds)/duration,Radius=attack.ProjectileRadius,ProjectileSpeed=attack.ProjectileSpeed};
                var aim=actor.transform.position+Vector3.up-caster.Muzzle;Assert.IsTrue(hostile.Launch(caster.Muzzle,aim.normalized,rules,new DamageHit(attack.Damage,caster.gameObject,2,900001,aim.normalized,caster.Muzzle,attack.DefenseDamage,attack.Kind|DamageKind.Projectile),WeaponKind.Staff));Assert.That(hostile.Launched,Is.EqualTo(launched+1));Assert.That(hostile.ActiveShots,Is.EqualTo(1));
                Time.timeScale=0;int casts=caster.Senses.Casts;for(int i=0;i<8;i++)yield return null;caster.Senses.Sample(caster.Home);Assert.That(caster.Senses.Casts,Is.EqualTo(casts));Assert.That(hostile.ActiveShots,Is.EqualTo(1));Assert.That(hostile.Impacts,Is.EqualTo(impacts));Time.timeScale=1;
                yield return Wait(()=>hostile.ActiveShots==0,"Projectile meets actual cover",4);Assert.IsTrue(struckCover);Assert.That(hostile.Impacts,Is.EqualTo(impacts+1));Assert.That(hostile.AcceptedHits,Is.EqualTo(accepted));Assert.That(arena.PlayerVitals.Health.Value,Is.EqualTo(hp));
            }
            finally{Time.timeScale=1;hostile.SurfaceImpacted-=impact;}
            var side=Vector3.Cross(Vector3.up,site.Forward);float sign=Mathf.Sign(Vector3.Dot(site.Cover.transform.position-zone.Centre,side));var open=Ground(ground,zone.Centre+site.Forward*8+side*sign);
            actor.Teleport(open+Vector3.up*.04f,Quaternion.identity);caster.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(actor.transform.position-caster.transform.position,Vector3.up));Physics.SyncTransforms();caster.Senses.Forget();yield return new WaitForSeconds(caster.Definition.DecisionInterval+.15f);caster.Senses.Sample(caster.Home);Assert.IsTrue(caster.Senses.Visible,caster.Senses.SightReason);Assert.IsTrue(caster.Attack.CanUse(attack,actor.transform.position),"Open flank restores the existing attack opportunity");
            var ally=arena.Actors.Single(a=>a!=caster);Assert.IsTrue(ally.Vitals.ReceiveAt(new DamageHit(ally.Definition.Vitals.MaximumHealth*.4f,world.Host.Actor.gameObject,1,900003),Time.time));float injured=ally.Vitals.Health.Value;int heals=0;
            Action<EnemyAttackController> healed=current=>{if(current.Current.Delivery==EnemyDelivery.HealAllies)heals++;};caster.Attack.Executed+=healed;
            try
            {
                actor.Teleport(Ground(ground,zone.Centre+site.Forward*4+side*sign)+Vector3.up*.04f,Quaternion.identity);Physics.SyncTransforms();caster.Brain.enabled=true;
                yield return Wait(()=>ally.Vitals.Health.Value>injured,"Existing support AI heals its wounded ally through the authored clear lane",10);Assert.That(heals,Is.GreaterThan(0));
            }
            finally{caster.Brain.enabled=false;caster.Mover.Stop();caster.Attack.Cancel();caster.Attack.Executed-=healed;}
            var rig=arena.Binding.CameraRig;rig.UseFreeOrbit();rig.SnapToTarget();var toward=site.Cover.transform.position-actor.transform.position;rig.SetOrbitAngles(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,15);for(int i=0;i<4;i++)yield return null;VeldrathCapture.RenderInteger(rig.Output,folder+"/LiveSupportCover.png",1600,900);
            int xp=world.Host.Actor.Session.Experience;foreach(var enemy in arena.Actors.ToArray())enemy.Vitals.ReceiveAt(new DamageHit(100000,world.Host.Actor.gameObject,1,900002),Time.time);int afterKillRewards=world.Host.Actor.Session.Experience;Assert.That(afterKillRewards,Is.GreaterThan(xp),"Existing per-kill experience is retained");yield return Wait(()=>world.Canonical.ActiveRegionalEncounter<0,"Fixture lethal cleanup and one-time reward");Assert.That(world.Host.Actor.Session.Experience,Is.EqualTo(afterKillRewards+zone.CompletionExperience));Assert.IsTrue(world.Host.Actor.Session.HasClaimed(zone.Id+":cleared"));int resolved=world.Host.Actor.Session.Experience;Assert.IsFalse(world.Canonical.TryStartRegionalEncounter(3));Assert.That(world.Host.Actor.Session.Experience,Is.EqualTo(resolved));
            File.WriteAllText(folder+"/Scope.txt","Fresh cumulative campaign. Sixteen flanks walked with real motor after explicit setup teleports; actual enemy perception, attack guards, live hostile projectile impact and pause. AI decisions temporarily frozen only for controlled probe; projectile launch and lethal cleanup are injected fixtures, not human combat wins. Isolated save, offscreen production camera, no OS foreground changes.");
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}if(oldSettings!=null)UnityEngine.InputSystem.InputSystem.settings=oldSettings;if(settings!=null)Object.Destroy(settings);Bootstrap.TestPersistenceRoot=oldSave;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
