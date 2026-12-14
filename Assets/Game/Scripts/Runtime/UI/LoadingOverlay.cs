using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LoadingOverlay : MonoBehaviour
    {
        private CanvasGroup group;
        private void Awake() { group = GetComponent<CanvasGroup>(); if(GetComponent<EdrathLoadingPresentation>()==null)gameObject.AddComponent<EdrathLoadingPresentation>(); }
        private void Update()
        {
            bool loading = Bootstrap.Instance != null && Bootstrap.Instance.State.Phase == GamePhase.Loading;
            group.alpha = loading ? 1 : 0;
            group.blocksRaycasts = loading;
        }
    }
}
