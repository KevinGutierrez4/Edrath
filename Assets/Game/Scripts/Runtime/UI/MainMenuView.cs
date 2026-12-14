using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Edrath.UI
{
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button beginButton;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button exitButton;
        [SerializeField] private UnityEngine.UI.Text status;
        public UnityEngine.UI.Button BeginButton => beginButton;
        public UnityEngine.UI.Button ContinueButton => continueButton;
        private bool diagnosticsVisible;
        private void Start()
        {
            beginButton.onClick.AddListener(Begin);
            exitButton.onClick.AddListener(Exit);
            continueButton.onClick.AddListener(Continue);
            var saved = Bootstrap.Instance.CampaignSaves.Load();
            continueButton.interactable = Bootstrap.CanResumeCampaign(saved);
            if (saved.Status == Edrath.Persistence.SaveLoadStatus.BackupRecovered) status.text = "Se ha recuperado la copia del guardado.";
            else if (saved.Status == Edrath.Persistence.SaveLoadStatus.Invalid || saved.Status == Edrath.Persistence.SaveLoadStatus.UnsupportedVersion)
                status.text = "El guardado no se puede leer. Se conserva sin cambios.";
            var presentation=GetComponent<MainMenuPresentation>();
            if(presentation==null)presentation=gameObject.AddComponent<MainMenuPresentation>();
            presentation.Initialize(beginButton,continueButton,exitButton,status,saved,null);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject((continueButton.interactable?continueButton:beginButton).gameObject);
        }
        private void Begin()
        {
            if (Bootstrap.Instance == null || FindAnyObjectByType<CharacterCreatorView>() != null || FindAnyObjectByType<CampaignDifficultyView>() != null) return;
            CampaignDifficultyView.Open(Bootstrap.Instance.Difficulty,mode=>{if(Bootstrap.Instance.SelectNewDifficulty(mode))OpenCreator();},()=>{if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(beginButton.gameObject);});
        }
        private void OpenCreator()
        {
            var creator=CharacterCreatorView.Open(Bootstrap.Instance.Character, () => {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(beginButton.gameObject);
            });
            creator.LaunchCampaign=true;
        }
        private static void Exit() => Application.Quit();
        private void Continue()
        {
            if (Bootstrap.Instance == null || !Bootstrap.Instance.ContinueCampaign()) status.text = "No se pudo continuar la campaña. Los guardados anteriores se conservan.";
        }
        [ContextMenu("Desarrollo/Alternar accesos de diagnóstico")]
        private void ToggleDevelopmentEntries(){diagnosticsVisible=!diagnosticsVisible;UpdateDiagnostics();}
        private void UpdateDiagnostics()
        {
            foreach(var root in gameObject.scene.GetRootGameObjects())
                if(root.name=="Phase4DemoMenuEntry"||root.name=="Phase5MenuEntry"||root.name=="Phase6MenuEntry"||root.name=="VeldrathMenuEntry"||root.name=="AtlasLauncher")
                {var group=root.GetComponent<CanvasGroup>();if(group==null)group=root.AddComponent<CanvasGroup>();group.alpha=diagnosticsVisible?1:0;group.interactable=diagnosticsVisible;group.blocksRaycasts=diagnosticsVisible;}
        }
        private void LateUpdate()=>UpdateDiagnostics();
        private void OnDestroy()
        {
            beginButton.onClick.RemoveListener(Begin);exitButton.onClick.RemoveListener(Exit);continueButton.onClick.RemoveListener(Continue);
        }
    }
}
