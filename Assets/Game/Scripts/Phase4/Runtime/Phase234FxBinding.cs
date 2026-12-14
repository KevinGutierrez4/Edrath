using System.Collections.Generic;
using Edrath.Character;
using Edrath.Inventory;
using Edrath.Player;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    // Supplements missing cues. Existing approved impact/defense/death observers stay in
    // CombatFxActor; no second impact listener or second pool is introduced.
    [DefaultExecutionOrder(475)]public sealed class Phase234FxBinding:MonoBehaviour
    {
        CombatFxDirector director;ArenaDirector arena;ProtagonistController player;WeaponCombat combat;CharacterActions actions;InventoryUseController use;
        readonly List<WeaponWorld> worlds=new List<WeaponWorld>();bool configured,subscribed,grounded;float falling;CharacterAction previous;
        readonly HashSet<GameObject> trails=new HashSet<GameObject>();CharacterVitals playerVitals;
        public int DodgeSignals{get;private set;}public int LandingSignals{get;private set;}public int HealSignals{get;private set;}public int TrailSignals{get;private set;}public int ItemSignals{get;private set;}
        public void Configure(CombatFxDirector owner)
        {
            director=owner;var own=Resources.Load<Phase234FxLibrary>("Phase234Effects");if(own==null)return;
            director.Pool.RegisterPresentationEntries(own.Entries,false);configured=true;
            foreach(var root in gameObject.scene.GetRootGameObjects()){if(player==null)player=root.GetComponentInChildren<ProtagonistController>();if(arena==null)arena=root.GetComponentInChildren<ArenaDirector>();}
            if(player!=null){combat=player.GetComponent<WeaponCombat>();actions=player.GetComponent<CharacterActions>();playerVitals=player.GetComponent<CharacterVitals>();grounded=player.Motor.Grounded;Connect();}
        }
        void OnEnable(){if(configured&&player!=null)Connect();}
        void Connect(){if(subscribed)return;actions.Changed+=ActionChanged;playerVitals.Died+=ClearTrails;if(arena!=null)arena.AllyHealed+=Healed;subscribed=true;}
        void ClearTrails(){if(director!=null&&director.Pool!=null)foreach(var visual in trails)if(visual!=null)director.Pool.CancelOwner(visual);trails.Clear();}
        void ActionChanged(CharacterAction next)
        {
            if(director==null||Time.timeScale<=0)return;
            if(previous==CharacterAction.Charge&&next!=CharacterAction.Charge)director.Pool.CancelAttack(player.gameObject);
            if(next==CharacterAction.Dodge){DodgeSignals++;director.Emit(Phase234FxLibrary.Dodge,player.transform.position+Vector3.up*.1f,player.gameObject,0);}
            if(next==CharacterAction.Charge)director.Emit(Phase234FxLibrary.Charge,combat.Muzzle,player.gameObject,0,attackCue:true);
            previous=next;
        }
        void Healed(EnemyActor target,float amount){if(amount<=0)return;HealSignals++;director.Emit(Phase234FxLibrary.Heal,target.Muzzle,target.gameObject,1);}
        void ItemCommitted(ItemEffect effect)
        {ItemSignals++;director.Emit(effect>=ItemEffect.FireLance?Phase234FxLibrary.Scroll:Phase234FxLibrary.Item,player.transform.position+Vector3.up*.55f,player.gameObject,1);}
        void Visual(GameObject visual,DamageHit hit,WeaponKind kind,bool active)
        {
            if(director==null||visual==null)return;
            if(!active){director.Pool.CancelOwner(visual);trails.Remove(visual);return;}
            if(kind!=WeaponKind.Staff||hit.Source==null||hit.Source.GetComponent<WeaponCombat>()==null)return;
            TrailSignals++;if(director.Pool.PlayFollowing(Phase234FxLibrary.Trail,visual.transform.position,visual,0))trails.Add(visual);
        }
        void BindWorld(WeaponWorld world){if(world==null||worlds.Contains(world))return;worlds.Add(world);world.ProjectileVisualChanged+=Visual;}
        void LateUpdate()
        {
            if(!configured||player==null||director==null)return;BindWorld(combat.World);if(arena!=null)BindWorld(arena.HostileWorld);
            if(use==null){use=player.GetComponent<InventoryUseController>();if(use!=null)use.Committed+=ItemCommitted;}
            if(Time.timeScale<=0||!playerVitals.Alive)return;
            bool now=player.Motor.Grounded;if(!grounded&&now&&falling< -2){LandingSignals++;director.Emit(Phase234FxLibrary.Landing,player.transform.position+Vector3.up*.04f,player.gameObject,0);}grounded=now;falling=player.VerticalVelocity;
        }
        void OnDisable()
        {
            if(subscribed){actions.Changed-=ActionChanged;if(playerVitals!=null)playerVitals.Died-=ClearTrails;if(arena!=null)arena.AllyHealed-=Healed;subscribed=false;}ClearTrails();
            foreach(var world in worlds)if(world!=null)world.ProjectileVisualChanged-=Visual;worlds.Clear();if(use!=null)use.Committed-=ItemCommitted;use=null;
        }
    }
}
