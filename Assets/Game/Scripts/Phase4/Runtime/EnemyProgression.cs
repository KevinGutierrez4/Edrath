using System;using Edrath.Progression;using UnityEngine;
namespace Edrath.Enemies {
 public enum EnemyCategory { Automatic=0,Normal=1,Strong=2,Elite=3,Miniboss=4,Boss=5 }
 public static class EnemyProgression {
  public static int ReferenceLevel(string id){switch(id){
   // Preserve the encounter economy of the original five hunt templates.
   case "veldrath:colmillo-hollin":return 1;case "veldrath:desollarramas":return 3;case "veldrath:coraza-ambar":return 4;
   case "veldrath:tejedor-bruma":return 5;case "veldrath:quebrantacampanas":return 6;
   case "veldrath:lobo-corrupto":return 1;case "veldrath:espora-saltarina":return 2;case "veldrath:acechador-raices":return 3;case "veldrath:guardian-corteza":return 4;case "veldrath:druida-marchito":return 5;case "veldrath:bestia-savia":return 6;
   case "veldrath:vigia-corteza":return 3;case "veldrath:viuda-musgosa":return 6;case "veldrath:sepulturero-micelar":return 8;case "veldrath:ciervo-mil-raices":return 10;
   case "nivoria:lobo-escarcha":return 11;case "nivoria:caballero-sepultado":return 13;case "nivoria:espectro-glacial":return 14;case "nivoria:gusano-hielo":return 15;case "nivoria:sacerdote-nieve":return 16;case "nivoria:coloso-permafrost":return 18;
   case "nivoria:capitan-escarchado":return 13;case "nivoria:astronoma-ciega":return 16;case "nivoria:gusano-abismo-blanco":return 18;case "nivoria:reina-invierno-hueco":return 20;
   case "xalkora:cazador-lianas":return 21;case "xalkora:insecto-acido":return 22;case "xalkora:mimico-vegetal":return 23;case "xalkora:sacerdote-esporas":return 24;case "xalkora:quimera-jungla":return 27;case "xalkora:heraldo-micotico":return 28;
   case "xalkora:devorarramas":return 23;case "xalkora:matriarca-prismatica":return 26;case "xalkora:oraculo-esporal":return 28;case "xalkora:madre-esporas":return 30;default:return id.StartsWith("ignaroth:")?31:1;
  }}
  public static int Level(EnemyDefinition d)=>d.Level>0?d.Level:ReferenceLevel(d.Id);
  public static EnemyCategory Category(EnemyDefinition d)=>d.Category!=EnemyCategory.Automatic?d.Category:d.Role==EnemyRole.Boss?EnemyCategory.Boss:d.Role==EnemyRole.Elite?EnemyCategory.Elite:d.Role==EnemyRole.Armored?EnemyCategory.Strong:EnemyCategory.Normal;
  public static string CategoryName(EnemyCategory c)=>c==EnemyCategory.Boss?"Jefe":c==EnemyCategory.Miniboss?"Minijefe":c==EnemyCategory.Elite?"Élite":c==EnemyCategory.Strong?"Fuerte":"Normal";
  public static float HealthFactor(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?.94f:d==CampaignDifficulty.Hard?1.32f:d==CampaignDifficulty.Absolute?1.48f:1.12f;
  public static float DamageFactor(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?1.08f:d==CampaignDifficulty.Hard?1.92f:d==CampaignDifficulty.Absolute?2.18f:1.57f;
  public static float WindupFactor(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?1.13f:d==CampaignDifficulty.Hard?.86f:d==CampaignDifficulty.Absolute?.81f:.96f;
  public static float RecoveryFactor(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?1.08f:d==CampaignDifficulty.Hard?.77f:d==CampaignDifficulty.Absolute?.68f:.91f;
  // Existing authored stats are anchors at ReferenceLevel. Moving an authored spawn
  // above/below that anchor changes real stats; it never follows the player's level.
  // Each member owns an equal share. Scale once from the authored budget,
  // then round the sum once. InventorySession owns campaign difficulty.
  public static int ScaleBaseExperience(int budget,int delta)
  {
   if(budget<=0)return 0;
   return Mathf.Max(1,Mathf.RoundToInt(budget*Mathf.Pow(1.045f,delta)));
  }
  public static int PairExperience(int budget, EnemyDefinition first, EnemyDefinition second)
  {
   if (budget < 0) throw new System.ArgumentOutOfRangeException(nameof(budget));
   if (first == null || second == null || !first.ExperienceIsEncounterBudget || !second.ExperienceIsEncounterBudget)
    throw new System.ArgumentException("Expected two shared-budget defenders");
   if (budget == 0) return 0;
   float a = Mathf.Pow(1.045f, Level(first) - ReferenceLevel(first.Id));
   float b = Mathf.Pow(1.045f, Level(second) - ReferenceLevel(second.Id));
   return Mathf.Max(1, Mathf.RoundToInt(budget * ((a+b)*.5f)));
  }
  // Fraction removed from post-hit downtime. Never accelerate the active hit or telegraph.
  static float TempoReduction(string id, CampaignDifficulty difficulty)
  {
   float amount=id switch {
    "veldrath:lobo-corrupto"=>.27f, "veldrath:colmillo-hollin"=>.24f,
    "veldrath:acechador-raices"=>.23f, "veldrath:desollarramas"=>.21f,
    "veldrath:espora-saltarina"=>.16f, "veldrath:druida-marchito"=>.15f,
    "veldrath:bestia-savia"=>.17f, "veldrath:tejedor-bruma"=>.17f,
    "veldrath:guardian-corteza"=>.10f, "veldrath:coraza-ambar"=>.11f,
    "veldrath:quebrantacampanas"=>.12f, "veldrath:vigia-corteza"=>.12f,
    "veldrath:viuda-musgosa"=>.18f, "veldrath:sepulturero-micelar"=>.13f,
    "veldrath:ciervo-mil-raices"=>.15f, _=>0f
   };
   return amount*(difficulty switch {
    CampaignDifficulty.Easy=>.55f, CampaignDifficulty.Hard=>1.1f,
    CampaignDifficulty.Absolute=>1.2f, _=>1f
   });
  }
  static void ApplyTempo(EnemyAttackDefinition a,float reduction,bool boss)
  {
   if(reduction<=0||a.Ultimate||a.Delivery==EnemyDelivery.HealAllies||a.Damage<=0)return;
   float factor=1-reduction;
   a.FollowupDelay=.65f*factor;
   // Never lengthen a short authored pause. Leave choreography tails intact.
   if(a.Delivery!=EnemyDelivery.Choreography)
    a.Recovery=Mathf.Max(Mathf.Min(a.Recovery,boss?.62f:.38f),a.Recovery*factor);
   a.Cooldown=Mathf.Max(Mathf.Min(a.Cooldown,.32f),a.Cooldown*factor);
  }
  public static void PrepareContactAttacks(EnemyDefinition p){
   // Contact predators never inherit ranged or ground-cast abilities from their template.
   if(p.Id=="veldrath:lobo-corrupto"||p.Id=="veldrath:bestia-savia"||HuntBestiary.Seal(p.Id) is 5 or 6 or 7){
    p.PreferredDistance=0;
    bool wolf=p.Id=="veldrath:lobo-corrupto"||HuntBestiary.Seal(p.Id)==5;
    for(int i=0;i<p.Attacks.Length;i++){
     var old=p.Attacks[i];
     if(old.Delivery==EnemyDelivery.Melee&&!old.Vocal){
      old.Kind=Edrath.Character.DamageKind.Physical;old.Range=Mathf.Min(old.Range,wolf?2.2f:2.85f);old.MinimumRange=0;continue;
     }
     bool sweep=i%2==1;
     p.Attacks[i]=new EnemyAttackDefinition{
      Label=wolf?(sweep?"Zarpazo lateral":"Presa de garganta"):(sweep?"Barrido de flanco":"Embestida corta"),
      Damage=Mathf.Clamp(old.Damage,wolf?9:13,wolf?14:21),DefenseDamage=wolf?5:12,
      Delivery=EnemyDelivery.Melee,Range=wolf?1.95f:2.65f,ArcDegrees=sweep?130:70,
      SelectionWeight=.23f,Windup=(wolf?.55f:.79f)+(sweep?.16f:0),ActiveSeconds=.2f,Recovery=wolf?.8f:1.1f,Cooldown=1.6f};
    }
   }
  }
  public static void Apply(EnemyDefinition p,CampaignDifficulty difficulty){
   PrepareContactAttacks(p);
   int delta=Level(p)-ReferenceLevel(p.Id);float life=Mathf.Pow(1.065f,delta),damage=Mathf.Pow(1.04f,delta);p.Level=Level(p);p.Category=Category(p);
   int oldXp=p.Experience>0?p.Experience:p.Role==EnemyRole.Boss?200:30+(int)p.Role*8;p.Experience=p.ExperienceIsEncounterBudget?0:ScaleBaseExperience(oldXp,delta);
   p.Vitals.MaximumHealth*=life*HealthFactor(difficulty);p.MaximumDefense*=life;p.Coins=Mathf.Max(0,Mathf.RoundToInt(p.Coins*Mathf.Pow(1.025f,delta)));
   // Do not double-price tactical roles; their baseline defenses/rewards already exist.
   float tempo=TempoReduction(p.Id,difficulty);
   foreach(var a in p.Attacks){a.Damage*=damage*DamageFactor(difficulty);a.StatusDamage*=damage*DamageFactor(difficulty);a.Windup=Mathf.Max(.1f,a.Windup*WindupFactor(difficulty));a.Recovery=Mathf.Max(.1f,a.Recovery*RecoveryFactor(difficulty));a.Cooldown*=RecoveryFactor(difficulty);ApplyTempo(a,tempo,p.Role==EnemyRole.Boss);a.ProjectileSpeed*=difficulty==CampaignDifficulty.Easy?.88f:difficulty==CampaignDifficulty.Hard?1.08f:difficulty==CampaignDifficulty.Absolute?1.14f:1;}
   p.ReactionSeconds*=difficulty==CampaignDifficulty.Easy?1.3f:difficulty==CampaignDifficulty.Hard?.85f:difficulty==CampaignDifficulty.Absolute?.75f:1;
   p.ControlDurationMultiplier*=difficulty==CampaignDifficulty.Easy?1:difficulty==CampaignDifficulty.Hard?.9f:difficulty==CampaignDifficulty.Absolute?.85f:1;
  }
 }
}
