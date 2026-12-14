using UnityEngine;
using UnityEngine.InputSystem;
using Edrath.UI;
using Edrath.InputSystem;

namespace Edrath.Prologue
{
    // The cinematic command owner must physically reach the inner threshold first.
    public sealed class PrologueEntryTransition : MonoBehaviour
    {
        [SerializeField] PrologueOpeningPerformance opening;
        bool requested;
        Canvas skipCanvas;
        UnityEngine.UI.Text hint;
        void Start()
        {
            skipCanvas=PrototypeUiFactory.Overlay("Omitir introducción",18000);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(skipCanvas.gameObject,gameObject.scene);
            var box=PrototypeUiFactory.Rect("Omitir",skipCanvas.transform,Vector2.right,Vector2.right,new Vector2(-290,28),new Vector2(-28,76));
            var skip=PrototypeUiFactory.Button(box,"Saltar","Omitir introducción",Cross);
            hint=skip.GetComponentInChildren<UnityEngine.UI.Text>();
            var nav=skip.navigation;nav.mode=UnityEngine.UI.Navigation.Mode.None;skip.navigation=nav;
        }
        void Cross()
        {
            if(requested||opening==null||Time.timeScale<=0||PrologueTransitionHost.InProgress)return;
            requested=true;if(skipCanvas!=null)skipCanvas.gameObject.SetActive(false);
            PrologueTransitionHost.Begin(gameObject.scene);
        }
        public void Configure(PrologueOpeningPerformance value) => opening = value;
        void Update()
        {
            if(requested||opening==null||Time.timeScale<=0)return;
            if(hint!=null)hint.text="Omitir introducción · "+(EdrathDeviceUsage.IsGamepad?(EdrathDeviceUsage.Sony?"X":"A"):"Enter");
            if(opening.Arrivals>=8&&opening.Timeline.time>=77.6||
               opening.Timeline.time>.5&&(Keyboard.current?.enterKey.wasPressedThisFrame==true||Gamepad.current?.buttonSouth.wasPressedThisFrame==true))Cross();
        }
    }
}
