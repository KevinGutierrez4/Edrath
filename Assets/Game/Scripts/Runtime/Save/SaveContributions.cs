using UnityEngine;
namespace Edrath.Persistence
{
    // Optional actor-bound extensions compose through the existing atomic SaveStore.
    public interface ISaveSnapshotContributor
    {void CaptureInto(SaveData data);void ValidateRestore(SaveData data);void RestoreFrom(SaveData data);}
    public static class SaveContributions
    {
        public static void Capture(GameObject actor,SaveData data){if(actor==null)return;if(Edrath.SceneFlow.Bootstrap.Instance!=null)data.difficulty=Edrath.SceneFlow.Bootstrap.Instance.Difficulty;if(Edrath.SceneFlow.Bootstrap.Instance?.PrologueState!=null)data.prologue=Edrath.SceneFlow.Bootstrap.Instance.PrologueState.Copy();foreach(var c in actor.GetComponents<ISaveSnapshotContributor>())c.CaptureInto(data);}
        public static void ValidateRestore(GameObject actor,SaveData data){if(actor==null)return;foreach(var c in actor.GetComponents<ISaveSnapshotContributor>())c.ValidateRestore(data);}
        public static void Restore(GameObject actor,SaveData data){if(actor==null)return;if(Edrath.SceneFlow.Bootstrap.Instance?.IsWorldCampaign==true)Edrath.SceneFlow.Bootstrap.Instance.RestoreDifficulty(data);foreach(var c in actor.GetComponents<ISaveSnapshotContributor>())c.RestoreFrom(data);}
    }
}
