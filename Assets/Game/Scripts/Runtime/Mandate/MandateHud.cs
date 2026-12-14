using System.Text;
using Edrath.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Edrath.Mandate
{
    public sealed class MandateHud : MonoBehaviour
    {
        MandateActorBinding actor;
        UnityEngine.UI.Text values, voice, order, comfortText;
        UnityEngine.UI.Button obey, resist;
        CanvasGroup group;
        FracturedVisionGraphic fracture;
        bool demo;
        float visualStrength = 1;
        float nextRefresh;
        public static MandateHud Create(MandateActorBinding binding, bool technicalDemo)
        {
            var canvas = PrototypeUiFactory.Overlay("MandateHud", 100); SceneManager.MoveGameObjectToScene(canvas.gameObject, binding.gameObject.scene);
            var hud = canvas.gameObject.AddComponent<MandateHud>(); hud.actor = binding; hud.demo = technicalDemo; hud.Build(); return hud;
        }
        void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            var visual = PrototypeUiFactory.Rect("BrokenVision", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            visual.gameObject.AddComponent<CanvasRenderer>(); fracture = visual.gameObject.AddComponent<FracturedVisionGraphic>(); fracture.raycastTarget = false;
            var panel = PrototypeUiFactory.Rect("CurseIndicator", transform, new Vector2(1,0), new Vector2(1,0), new Vector2(-252,18), new Vector2(-12,210));
            panel.gameObject.SetActive(demo); // Campaign keeps the voice and decisions, without the diagnostic corner panel.
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(27,12,36,232);
            values = PrototypeUiFactory.Label(panel, "Status", "", 15); values.rectTransform.offsetMin = new Vector2(10,35); values.rectTransform.offsetMax = new Vector2(-8,-5);
            var comfort=PrototypeUiFactory.Rect("VisualComfort",panel,Vector2.zero,new Vector2(1,0),new Vector2(6,4),new Vector2(-6,30));
            var comfortable=PrototypeUiFactory.Button(comfort,"ReduceVisionIntensity","Visión: intensidad normal",()=>{visualStrength=visualStrength==1?.5f:1;});
            comfortText=comfortable.GetComponentInChildren<UnityEngine.UI.Text>();comfortText.fontSize=12;
            var subtitle = PrototypeUiFactory.Rect("MandateVoice", transform, new Vector2(.5f,1), new Vector2(.5f,1), new Vector2(-230,-148), new Vector2(230,-106));
            voice = PrototypeUiFactory.Label(subtitle,"Subtitles","",17); voice.alignment = TextAnchor.MiddleCenter;
            var choice = PrototypeUiFactory.Rect("MandateDecision",transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-190,16),new Vector2(190,166));
            choice.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(27,12,36,232);
            order = PrototypeUiFactory.Label(choice,"Order","",15); order.rectTransform.anchorMin = new Vector2(0,.35f); order.rectTransform.offsetMin = new Vector2(8,0); order.rectTransform.offsetMax = new Vector2(-8,-4);
            obey = PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Obey",choice,Vector2.zero,new Vector2(.5f,.42f),new Vector2(6,6),new Vector2(-3,-2)),"ObeyMandate","Obedecer",()=>actor.Decide(MandateChoice.Obey));
            resist = PrototypeUiFactory.Button(PrototypeUiFactory.Rect("Resist",choice,new Vector2(.5f,0),new Vector2(1,.42f),new Vector2(3,6),new Vector2(-6,-2)),"ResistMandate","Resistir",()=>actor.Decide(MandateChoice.Resist));
            Update();
        }
        void Update()
        {
            if (actor == null || actor.Session == null) return;
            var session = actor.Session; bool visible = demo || session.FragmentReceived;
            group.alpha = visible ? 1 : 0; group.interactable = visible; group.blocksRaycasts = visible;
            fracture.Intensity = actor.Vitals.Alive ? session.VisionIntensity * visualStrength : 0; fracture.Clock = session.Clock;
            if(comfortText!=null)comfortText.text=visualStrength==1?"Visión: intensidad normal":"Visión: intensidad atenuada";
            if (Time.unscaledTime < nextRefresh) return; nextRefresh = Time.unscaledTime + .1f;
            var text = new StringBuilder().Append("MALDICIÓN  ").Append(session.Accumulation.ToString("0.#")).Append(" / ").Append(session.Rules.Maximum.ToString("0.#"));
            if (session.Rules.Provisional) text.Append(" · P0");
            text.Append("\n");
            foreach (CurseEffect e in System.Enum.GetValues(typeof(CurseEffect))) if (session.Has(e)) text.Append(MandateRules.Label(e)).Append("  ").Append(session.Remaining(e).ToString("0.0")).Append(" s\n");
            if (!actor.Vitals.Alive) text.Append("Efectos suspendidos · protagonista muerto");
            values.text = text.ToString(); voice.text = session.CurrentMessage?.Text ?? "";
            var pending = session.PendingOrder; order.transform.parent.gameObject.SetActive(pending != null);
            if (pending != null) { order.text = (pending.Technical ? "ENSAYO · " : "") + pending.Prompt + (session.AlreadyResisted ? "\nLa orden sigue pendiente." : ""); obey.interactable = actor.CanAct; resist.interactable = actor.CanAct && !session.AlreadyResisted; }
        }
    }

}
