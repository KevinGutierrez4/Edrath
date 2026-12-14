using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.EventSystems;
using Edrath.Persistence;

namespace Edrath.UI
{
    public sealed class PrototypeRoomView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button restButton;
        [SerializeField] private UnityEngine.UI.Text status;
        [SerializeField] private RestPoint restPoint;
        public UnityEngine.UI.Button BackButton => backButton;
        public UnityEngine.UI.Button RestButton => restButton;
        private void Start()
        {
            backButton.onClick.AddListener(Back);
            restButton.onClick.AddListener(Rest);
            restButton.interactable = restPoint != null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restButton.gameObject);
        }
        private void Back() { if (Bootstrap.Instance != null) Bootstrap.Instance.Scenes.TryLoadMenu(); }
        private void Rest()
        {
            status.text = restPoint != null && restPoint.TryRest(out _)
                ? "Partida guardada en el punto de descanso."
                : "No se pudo guardar. El archivo anterior se conserva.";
        }
        private void OnDestroy()
        {
            backButton.onClick.RemoveListener(Back);
            restButton.onClick.RemoveListener(Rest);
        }
    }
}
