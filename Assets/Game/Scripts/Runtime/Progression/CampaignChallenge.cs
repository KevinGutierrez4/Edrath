using System;using System.IO;using Edrath.Persistence;using UnityEngine;
namespace Edrath.Progression {
 public enum CampaignDifficulty { Intermediate=0, Easy=1, Hard=2, Absolute=3 }
 public static class CampaignChallenge {
  public static string Name(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?"Fácil":d==CampaignDifficulty.Hard?"Difícil":d==CampaignDifficulty.Absolute?"Mandato Absoluto":"Intermedio";
  public static void Validate(CampaignDifficulty d){if(!Enum.IsDefined(typeof(CampaignDifficulty),d))throw new ArgumentException("Dificultad no válida");}
  public static string Description(CampaignDifficulty d)=>d==CampaignDifficulty.Easy?"Más tiempo para leer los ataques, menor daño y recuperaciones más largas. EXP +4% · Coste de nivel −4%.":d==CampaignDifficulty.Hard?"Mayor presión, preparaciones más cortas y menos pausas entre ataques. EXP −4% · Coste de nivel +4%.":d==CampaignDifficulty.Absolute?"EXP −8% · Coste de nivel +8%. Requiere completar la campaña entera; superar Veldrath no lo desbloquea.":"Presión equilibrada y progresión de referencia.";
 }
 // There is no canonical ending authority in the current game. This contract must
 // be implemented by the real ending system, never by a regional-clear adapter.
 public interface ICampaignCompletionAuthority {bool EntireCanonicalCampaignFinished{get;} string CompletionReceipt{get;} }
 public static class CampaignChallengeProfile {
  static SaveStore Store(){var appearance=Edrath.Character.AppearanceProfileStore.Open().FilePath;return new SaveStore(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(appearance)),"Challenge","profile.json"));}
  public static bool AbsoluteUnlocked {get{var r=Store().Load();return r.Success&&r.Data.absoluteUnlocked&&!string.IsNullOrWhiteSpace(r.Data.campaignCompletionReceipt);}}
  public static bool RecordCompletion(ICampaignCompletionAuthority authority){if(authority==null||!authority.EntireCanonicalCampaignFinished||string.IsNullOrWhiteSpace(authority.CompletionReceipt))return false;var data=SaveData.AtRestPoint("challenge-profile","local");data.absoluteUnlocked=true;data.campaignCompletionReceipt=authority.CompletionReceipt;Store().Save(data);return true;}
 }
}
