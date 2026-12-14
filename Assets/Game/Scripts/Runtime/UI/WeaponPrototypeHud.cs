using Edrath.Character;
using Edrath.Player;
using Edrath.Weapons;
using UnityEngine;

namespace Edrath.UI
{
    public sealed class WeaponPrototypeHud : MonoBehaviour
    {
        private WeaponCombat combat;
        private ProtagonistSceneBinding binding;
        private UnityEngine.UI.Text values;
        private UnityEngine.UI.Text controlHints;
        private WeaponTrainingArena arena;
        public WeaponTrainingArena Arena => arena;
        public void Initialize(Canvas canvas, ProtagonistSceneBinding scene)
        {
            binding = scene; combat = scene.Player.GetComponent<WeaponCombat>(); if (combat == null) { enabled = false; return; }
            arena = gameObject.AddComponent<WeaponTrainingArena>(); arena.Initialize(scene);
            var help = PrototypeUiFactory.Rect("WeaponControls", canvas.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-326, -104), new Vector2(-16, -16));
            help.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(17, 21, 29, 235);
            var controls = PrototypeUiFactory.Label(help, "Text", "ARMAS · P0 · Esc/Start: pausa\nClic/RT: básico · derecho/LT: fuerte\nQ/RB: especial · R/Y: trampa\nEspacio/B: esquiva\nMayús/LB: parada", 14);
            controlHints=controls;
            controls.rectTransform.offsetMin = new Vector2(8, 2); controls.rectTransform.offsetMax = new Vector2(-8, -2);
            var panel = PrototypeUiFactory.Rect("WeaponP0", canvas.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -426), new Vector2(326, -182));
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color32(17, 21, 29, 235);
            var text = PrototypeUiFactory.Rect("Stats", panel, new Vector2(0, .42f), Vector2.one, new Vector2(12, 0), new Vector2(-12, -4));
            values = PrototypeUiFactory.Label(text, "Values", "", 18);
            var arsenal = PrototypeUiFactory.Rect("Arsenal", panel, new Vector2(0, .21f), new Vector2(1, .4f), new Vector2(8, 0), new Vector2(-8, 0));
            PrototypeUiFactory.Button(arsenal, "OpenArsenal", "Arsenal de ensayo", OpenArsenal);
            var strike = PrototypeUiFactory.Rect("Strike", panel, Vector2.zero, new Vector2(1, .19f), new Vector2(8, 4), new Vector2(-8, 0));
            PrototypeUiFactory.Button(strike, "StrikeFixture", "Ensayar parada (0,65 s)", () => arena.RequestStrike());
        }
        public void OpenArsenal()
        {
            if (FindAnyObjectByType<WeaponArsenalView>() != null || FindAnyObjectByType<CharacterCreatorView>() != null || binding.Player.InputSuspended ||
                !binding.Player.GetComponent<CharacterVitals>().Alive || binding.Player.GetComponent<CharacterActions>().Busy) return;
            WeaponArsenalView.Open(binding, combat, arena);
        }
        private void Update()
        {
            if (values == null) return;
            if(controlHints!=null)controlHints.text=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;
            var basic = combat.Progression.Resolve(combat.Definition, WeaponMove.Basic);
            values.text = $"{combat.Definition.DisplayName} · P0\nBásico {basic.Damage:0.#} / {basic.Duration:0.00} s\nFlechas {combat.Ammunition.Count}/{combat.Ammunition.Maximum}\nEspecial {combat.SpecialRemaining(Time.time):0.0} s\n{(combat.IsCharging ? "Carga " + (combat.ChargeRatio * 100).ToString("0") + "%" : combat.Blocking ? "Bloqueando" : combat.LastMessage)}";
        }
    }
}
