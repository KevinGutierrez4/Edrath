using Edrath.Core;
using Edrath.Player;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Mandate
{
    [DisallowMultipleComponent] public sealed class MandateSceneAdapter : MonoBehaviour
    {
        Bootstrap boot;
        public void Initialize(Bootstrap owner)
        { boot = owner; boot.Mandate.SetAvailable(false); boot.Scenes.ContentChanged += Bind; }
        void Bind()
        {
            boot.Mandate.SetAvailable(false);
            // Both combat demonstrations are sandboxes, not the saved campaign.
            if (boot.Scenes.CurrentContentPath != PhaseOneScenes.PrototypeRoom) return;
            var scene = SceneManager.GetSceneByPath(PhaseOneScenes.PrototypeRoom);
            foreach (var root in scene.GetRootGameObjects())
            {
                var player = root.GetComponentInChildren<ProtagonistController>(); if (player == null) continue;
                var binding = player.GetComponent<MandateActorBinding>() ?? player.gameObject.AddComponent<MandateActorBinding>();
                binding.Configure(boot.Mandate);
                if (boot.PendingMandateResources != null)
                { binding.Vitals.RestoreResources(boot.PendingMandateResources, Time.time); boot.PendingMandateResources = null; }
                return;
            }
        }
        void OnDestroy() { if (boot != null && boot.Scenes != null) boot.Scenes.ContentChanged -= Bind; }
    }
    public static class PhaseFiveScenes
    { public const string Demo = "Assets/Scenes/Phase5MandateDemo.unity"; }
}
