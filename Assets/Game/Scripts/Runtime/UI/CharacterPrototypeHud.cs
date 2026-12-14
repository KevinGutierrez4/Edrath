using Edrath.Character;
using Edrath.Player;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.UI
{
    // Prototype affordances only: explicit damage/rest controls make acceptance review repeatable.
    [RequireComponent(typeof(ProtagonistSceneBinding))]
    public sealed class CharacterPrototypeHud : MonoBehaviour
    {
        private Canvas canvas;
        private CharacterVitals vitals;
        private CharacterActions actions;
        private ProtagonistController subject;
        private UnityEngine.UI.Text values;
        private void Start()
        {
            var actor = GetComponent<ProtagonistSceneBinding>().Player;
            subject = actor;
            vitals = actor.GetComponent<CharacterVitals>(); actions = actor.GetComponent<CharacterActions>(); if (vitals == null) return;
            canvas = PrototypeUiFactory.Overlay("CharacterPrototypeHud", 20);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject, gameObject.scene);
            var box = PrototypeUiFactory.Rect("Vitals", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -172), new Vector2(326, -16));
            box.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(17, 21, 29, 235);
            values = PrototypeUiFactory.Label(box, "Values", "", 21); values.rectTransform.offsetMin = new Vector2(12, 6); values.rectTransform.offsetMax = new Vector2(-12, -6);
            var controls = PrototypeUiFactory.Rect("TrialControls", canvas.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-326, 20), new Vector2(-16, 174));
            Button(controls, 0, "Personalizar", OpenAppearance);
            Button(controls, 1, "Recibir daño (25)", () => vitals.Receive(new DamageHit(25)));
            Button(controls, 2, "Consumir maná (15)", () => { if (vitals.Alive) vitals.Mana.TrySpend(15, Time.time); });
            gameObject.AddComponent<WeaponPrototypeHud>().Initialize(canvas, GetComponent<ProtagonistSceneBinding>());
        }
        public void OpenAppearance()
        {
            var actor=subject;if(actor==null||FindAnyObjectByType<CharacterCreatorView>()!=null||actions.Busy||!vitals.Alive)return;
            var appearance=actor.GetComponent<CharacterAppearance>();actor.InputSuspended=true;actor.ResetIntent();
            CharacterCreatorView.Open(appearance.Identity,()=>{actor.InputSuspended=false;actor.ResetIntent();},identity=>{
                appearance.Apply(identity);Bootstrap.Instance?.SetCharacter(identity);actor.InputSuspended=false;actor.ResetIntent();
            });
        }
        private static void Button(Transform parent, int index, string name, UnityEngine.Events.UnityAction click)
        {
            var r = PrototypeUiFactory.Rect(name, parent, new Vector2(0, 1), Vector2.one, new Vector2(0, -index * 50 - 44), new Vector2(0, -index * 50));
            PrototypeUiFactory.Button(r, "Button", name, click);
        }
        private void Update()
        {
            if (canvas != null && subject != null) canvas.gameObject.SetActive(subject.gameObject.activeInHierarchy);
            if (values == null || vitals.Health == null) return;
            values.text = $"VIDA {vitals.Health.Value:0}/{vitals.Health.Maximum:0}\nRESISTENCIA {vitals.Stamina.Value:0}/{vitals.Stamina.Maximum:0}\nMANÁ {vitals.Mana.Value:0}/{vitals.Mana.Maximum:0}\n{actions.Action} · perfil P0";
        }
        private void OnDestroy() { if (canvas != null) Destroy(canvas.gameObject); }
    }
}
