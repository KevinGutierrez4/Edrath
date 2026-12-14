using UnityEngine;
namespace Edrath.Enemies
{
    public enum AttackVfxGesture { Sweep, Pierce, Bite, Slam, Charge, Missile, Breath, Weave, Bloom, Pulse, Mend }
    public enum AttackVfxSubstance { Bark, Pollen, Silk, Resin, Ice, Spectral, Acid, Prism }
    // Presentation taxonomy only. Never used for range, timing, targeting or damage.
    public struct EnemyAttackVfxProfile
    {
        public AttackVfxGesture gesture;
        public AttackVfxSubstance substance;
        public Color color,core;
        public int seed;
        internal AttackRelief relief;
        public bool ultimate;
        static bool Has(string text,params string[] words){foreach(var w in words)if(text.Contains(w))return true;return false;}
        public static EnemyAttackVfxProfile For(string id,EnemyAttackDefinition attack)
        {
            string p=attack.RepertoireId??"";var v=new EnemyAttackVfxProfile{seed=17,ultimate=attack.Ultimate||attack.MinimumPhase==2};
            v.relief=AttackRelief.Find(id,attack);
            foreach(char c in id+"/"+p+"/"+attack.Label)v.seed=unchecked(v.seed*31+c);
            v.substance=id.StartsWith("nivoria:")?(Has(id,"espectro","capitan","astronoma")?AttackVfxSubstance.Spectral:AttackVfxSubstance.Ice):
                Has(id,"viuda")?AttackVfxSubstance.Silk:Has(id,"insecto")?AttackVfxSubstance.Acid:Has(p,"resin_shuttle")?AttackVfxSubstance.Resin:Has(id,"matriarca","oraculo")?AttackVfxSubstance.Prism:
                Has(id,"espora","micelar","micotico")?AttackVfxSubstance.Pollen:Has(id,"savia")?AttackVfxSubstance.Resin:AttackVfxSubstance.Bark;
            switch(v.substance)
            {
                case AttackVfxSubstance.Pollen:v.color=new Color(.48f,.66f,.22f);v.core=new Color(.85f,.55f,1.1f);break;
                case AttackVfxSubstance.Silk:v.color=new Color(.61f,.43f,.75f);v.core=new Color(.95f,.83f,1.05f);break;
                case AttackVfxSubstance.Resin:v.color=new Color(.94f,.42f,.08f);v.core=new Color(1.3f,.9f,.35f);break;
                case AttackVfxSubstance.Ice:v.color=new Color(.18f,.56f,.92f);v.core=new Color(.72f,1.1f,1.3f);break;
                case AttackVfxSubstance.Spectral:v.color=new Color(.32f,.37f,.94f);v.core=new Color(.78f,.85f,1.25f);break;
                case AttackVfxSubstance.Acid:v.color=new Color(.32f,.66f,.08f);v.core=new Color(.77f,1.05f,.22f);break;
                case AttackVfxSubstance.Prism:v.color=new Color(.40f,.74f,.37f);v.core=new Color(.95f,.49f,1.1f);break;
                default:v.color=new Color(.45f,.32f,.15f);v.core=new Color(.73f,.78f,.30f);break;
            }
            if(attack.Delivery==EnemyDelivery.HealAllies)v.gesture=AttackVfxGesture.Mend;
            else if(attack.Vocal)v.gesture=AttackVfxGesture.Breath;
            else if(attack.Delivery==EnemyDelivery.Projectile||attack.Delivery==EnemyDelivery.Radial)v.gesture=AttackVfxGesture.Missile;
            else if(attack.Delivery==EnemyDelivery.GroundBurst)v.gesture=AttackVfxGesture.Bloom;
            else if(attack.Delivery==EnemyDelivery.StatusPulse)v.gesture=AttackVfxGesture.Pulse;
            else if(string.IsNullOrEmpty(p)&&attack.Delivery==EnemyDelivery.Melee)
            {
                string label=(attack.Label??"").ToLowerInvariant();
                v.gesture=Has(label,"mord","colmillo","dentell")?AttackVfxGesture.Bite:
                    Has(label,"estoc","punz","lanza")?AttackVfxGesture.Pierce:
                    Has(label,"golpe","pisot","martill","aplast")?AttackVfxGesture.Slam:
                    Has(label,"muro","manos","espejismo")?AttackVfxGesture.Weave:
                    Has(label,"infección","erupción")?AttackVfxGesture.Bloom:AttackVfxGesture.Sweep;
            }
            else if(Has(p,"maul","bite","snap","breach"))v.gesture=AttackVfxGesture.Bite;
            else if(Has(p,"hammer","heel","quake","doublefist","hooves","trample","uppercut","drum","shovel","sceptre","execution","boulder","ceiling","clap"))v.gesture=AttackVfxGesture.Slam;
            else if(Has(p,"shoulder","pounce","zigzag","chainrush","boundstorm","plough","burrow"))v.gesture=AttackVfxGesture.Charge;
            else if(Has(p,"lunge","dive","drill","stabs","anchor","hunter_hook"))v.gesture=AttackVfxGesture.Pierce;
            else if(Has(p,"sweep","claws","whips","scythe","tail","combo","shield","scissors","pinwheel","sabre","blades","hunter_cross","backrake","stag_rake","whirl","censer"))v.gesture=AttackVfxGesture.Sweep;
            else if(Has(p,"curtain","loom","stitch","gates","prison","triangle","cross","graft","staple","pincer"))v.gesture=AttackVfxGesture.Weave;
            else if(Has(p,"silkshots","splinters","log","pod","spray","spit","shards","snowball","antlerbolts","broadside","comet","icebird","shuttle","skip","memory_stitch"))v.gesture=AttackVfxGesture.Missile;
            else if(Has(p,"breath","ray","veil","gill_comb","wail","howl","roar"))v.gesture=AttackVfxGesture.Breath;
            else if(Has(p,"bomb","roothands","fallinggrove","webjump","coffin","tombstones","mushrooms","domino","hail","meteors","ridge","avalanche","throne","petal","lantern","procession","undertow","rose","spiral","rhizome","calyx"))v.gesture=AttackVfxGesture.Bloom;
            else v.gesture=attack.Delivery==EnemyDelivery.Melee?AttackVfxGesture.Sweep:AttackVfxGesture.Pulse;
            int seal=HuntBestiary.Seal(id);
            if(seal>0){
                v.color=GuardianHeraldry.Accent(seal);
                v.core=Color.Lerp(v.color,Color.white,.52f)*1.36f;
                v.substance=seal switch {5=>AttackVfxSubstance.Resin,6=>AttackVfxSubstance.Bark,7=>AttackVfxSubstance.Prism,8=>AttackVfxSubstance.Silk,_=>AttackVfxSubstance.Spectral};
            }
            return v;
        }
    }
}
