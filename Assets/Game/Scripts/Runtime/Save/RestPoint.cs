using System;
using Edrath.Core;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Persistence
{
    public interface IRestPointContext{bool TryRest(RestPoint point,out string error);}
    public sealed class RestPoint : MonoBehaviour
    {
        [SerializeField] private string restPointId = PhaseOneScenes.RestPointId;
        public string Id => restPointId;
        private IRestPointContext context;
        public void BindContext(string id,IRestPointContext handler){if(string.IsNullOrWhiteSpace(id)||handler==null)throw new ArgumentException("Rest context and identity required");restPointId=id;context=handler;}
        public void UnbindContext(IRestPointContext owner){if(ReferenceEquals(context,owner))context=null;}
        public bool TryRest(out string error)
        {
            error = null;
            if(context!=null)return context.TryRest(this,out error);
            var boot = Bootstrap.Instance;
            if (boot == null || boot.State.Phase != GamePhase.PrototypeRoom ||
                gameObject.scene.path != PhaseOneScenes.PrototypeRoom || boot.Scenes.IsLoading)
            { error = "Rest point is not in the active, ready scene."; return false; }
            try {
                var player = FindAnyObjectByType<Edrath.Player.ProtagonistController>();
                var saved = SaveData.AtRestPoint(PhaseOneScenes.PrototypeId, restPointId); saved.character = boot.Character.Copy();
                saved.weapons = player != null ? player.GetComponent<Edrath.Weapons.WeaponCombat>()?.CaptureState(Time.time) ?? boot.WeaponState.Copy() : boot.WeaponState.Copy();
                saved.mandate = boot.Mandate?.Capture();
                saved.inventory=player!=null?player.GetComponent<Edrath.Inventory.InventoryRuntimeBinding>()?.Session?.Capture()??boot.InventoryState:boot.InventoryState;
                boot.Saves.Save(saved);
                player?.GetComponent<Edrath.Character.CharacterVitals>()?.RestoreAtRest(); return true;
            }
            catch (Exception exception) when (exception is System.IO.IOException || exception is UnauthorizedAccessException)
            { error = exception.Message; return false; }
        }
    }
}
