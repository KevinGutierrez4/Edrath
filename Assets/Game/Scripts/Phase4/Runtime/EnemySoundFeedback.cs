using Edrath.Audio;
using Edrath.Character;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemySoundFeedback:MonoBehaviour,ICombatContactAudio
    {
        private EnemyActor actor;private WeaponWorld world;private bool subscribed;
        private float hurtReady;
        private ulong preparedId;
        public int PreparationSounds{get;private set;}
        public string LastAttackClip{get;private set;}
        public static string GestureClip(AttackVfxGesture gesture)
        {
            switch(gesture)
            {
                case AttackVfxGesture.Bite:case AttackVfxGesture.Breath:case AttackVfxGesture.Charge:return "beast-response";
                case AttackVfxGesture.Slam:case AttackVfxGesture.Sweep:return "axe-release";
                case AttackVfxGesture.Pierce:return "rapier-release";
                case AttackVfxGesture.Missile:return "bow-release";
                default:return "staff-release";
            }
        }
        private void Update()
        {
            if(actor==null||!actor.Vitals.Alive||Time.timeScale<=0||actor.Definition.PrototypeOnly)return;
            var attack=actor.Attack;
            if(attack.Stage!=EnemyAttackStage.Windup||attack.AttackId==preparedId||attack.Elapsed<attack.Current.Windup*.48f)return;
            preparedId=attack.AttackId;
            var profile=EnemyAttackVfxProfile.For(actor.Definition.Id,attack.Current);
            string cue=profile.gesture==AttackVfxGesture.Bite||profile.gesture==AttackVfxGesture.Charge?"beast-response":
                profile.gesture==AttackVfxGesture.Missile?"bow-draw":"staff-contact";
            if(world.PlayFeedback(GameAudioBank.Approved(cue),actor.Muzzle,.13f,1.08f))PreparationSounds++;
        }
        public AudioClip ContactClip()
        {
            var attack=actor.Attack.Current;
            if(attack==null||actor.Definition.PrototypeOnly)return null;
            var profile=EnemyAttackVfxProfile.For(actor.Definition.Id,attack);
            string cue=profile.gesture==AttackVfxGesture.Slam||profile.gesture==AttackVfxGesture.Charge?"axe-contact":
                profile.gesture==AttackVfxGesture.Bite||profile.gesture==AttackVfxGesture.Pierce?"rapier-contact":
                profile.gesture==AttackVfxGesture.Sweep?"axe-contact":"staff-contact";
            return GameAudioBank.Approved(cue);
        }
        public void Configure(EnemyActor subject,WeaponWorld pool){Unsubscribe();actor=subject;world=pool;if(isActiveAndEnabled)Subscribe();}
        private void OnEnable(){if(actor!=null)Subscribe();}
        private void Subscribe(){if(subscribed)return;actor.Vitals.Damaged+=Hurt;actor.Vitals.Died+=Death;actor.Attack.Executed+=Attack;subscribed=true;}
        private void Unsubscribe(){if(!subscribed)return;actor.Vitals.Damaged-=Hurt;actor.Vitals.Died-=Death;actor.Attack.Executed-=Attack;subscribed=false;}
        private void Attack(EnemyAttackController attack){if(actor.Vitals.Alive)Play("attack",.55f);}
        private void Hurt(DamageHit hit,float damage){if(damage<=0||Time.time<hurtReady||!actor.Vitals.Alive)return;hurtReady=Time.time+.14f;Play("hurt",.48f);}
        private void Death()=>Play("death",.6f);
        private void Play(string cue,float volume)
        {
            if(world==null||Time.timeScale<=0)return;
            AudioClip clip;
            if(cue=="attack"){
                if(!actor.Definition.PrototypeOnly)
                {
                    var profile=EnemyAttackVfxProfile.For(actor.Definition.Id,actor.Attack.Current);
                    LastAttackClip=GestureClip(profile.gesture);
                    float sizePitch=Mathf.Lerp(1.04f,.84f,Mathf.InverseLerp(1.4f,5f,actor.Definition.Height));
                    world.PlayFeedback(GameAudioBank.Approved(LastAttackClip),actor.Muzzle,volume,sizePitch);
                    return;
                }
                var role=actor.Definition.Role;
                string name=role==EnemyRole.Ranged?"bow-release":role==EnemyRole.Support||role==EnemyRole.Afflicter||role==EnemyRole.Boss?"staff-release":role==EnemyRole.Armored?"axe-release":"rapier-release";
                clip=GameAudioBank.Approved(name);
            }else clip=GameAudioBank.Approved(actor.Definition.Role==EnemyRole.Flying||actor.Definition.Role==EnemyRole.Boss?"beast-response":"hero-effort");
            world.PlayFeedback(clip,actor.Muzzle,volume,1);
        }
        private void OnDisable()=>Unsubscribe();
        private void OnDestroy()=>Unsubscribe();
    }
}
