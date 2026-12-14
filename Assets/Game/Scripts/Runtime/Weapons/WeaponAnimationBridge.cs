using Edrath.ArtTests;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Weapons
{
    [DefaultExecutionOrder(325), DisallowMultipleComponent]
    public sealed class WeaponAnimationBridge : MonoBehaviour, IPixelActionPresenter
    {
        [SerializeField] private WeaponVisualSet visuals;
        private WeaponCombat combat; private CharacterActions actions; private PixelMotionAvatar avatar;
        private WeaponPresentationLibrary presentationLibrary;
        private RuntimeAnimatorController ownedController;
        public WeaponVisualSet Visuals => visuals;
        private void Awake()
        {
            avatar = GetComponent<PixelMotionAvatar>(); combat = GetComponent<WeaponCombat>(); actions = GetComponent<CharacterActions>();
            // Archived art probes intentionally remove the inherited root avatar. Never re-add it.
            if (avatar == null || combat == null || visuals == null) { enabled = false; return; }
            visuals.RegisterLandmarks(); avatar.ConfigureAdditionalController(visuals.Controller);
            ownedController = visuals.Controller;
            presentationLibrary = WeaponPresentationLibrary.Load();
            if (presentationLibrary != null) presentationLibrary.RegisterLandmarks();
        }
        private void OnEnable() { if (avatar != null) avatar.ActionPresenter = this; }
        private void OnDisable()
        {
            if (avatar == null) return;
            if (ReferenceEquals(avatar.ActionPresenter, this)) avatar.ActionPresenter = null;
            if (visuals != null && presentationLibrary != null && avatar.EffectiveController == ownedController && ownedController != visuals.Controller)
                avatar.ConfigureAdditionalController(visuals.Controller);
            if (visuals != null) ownedController = visuals.Controller;
        }
        public bool TryPresent(int direction, out PixelActionPresentation presentation)
        {
            presentation = default;
            bool armed = isActiveAndEnabled && combat != null && combat.isActiveAndEnabled;
            var controller = armed && presentationLibrary != null ? presentationLibrary.ControllerFor(combat.Equipped) : null;
            if (presentationLibrary != null && avatar != null && visuals != null)
            {
                // An art probe or another explicit presenter may own the controller. Yield to it.
                if (avatar.EffectiveController != ownedController) return false;
                var desired = controller != null ? controller : visuals.Controller;
                if (ownedController != desired) { avatar.ConfigureAdditionalController(desired); ownedController = desired; }
            }
            if (!armed) return false;
            if (combat.IsCharging) { presentation = new PixelActionPresentation(WeaponVisualSet.ChargeState(combat.Equipped, direction), 0); return true; }
            if (combat.Blocking && actions.Action == CharacterAction.None && presentationLibrary != null)
            {
                string guard = presentationLibrary.GuardState(combat.Equipped, direction);
                if (!string.IsNullOrEmpty(guard)) { presentation = new PixelActionPresentation(guard, avatar.Phase); return true; }
            }
            if (!combat.ActiveAttack || actions.Action != CharacterAction.Attack) return false;
            string state = combat.Move == WeaponMove.Trap ? PixelActionSet.State(CharacterAction.Dodge, direction) : WeaponVisualSet.State(combat.Equipped, combat.Move, direction);
            presentation = new PixelActionPresentation(state, actions.NormalizedTime); return true;
        }
    }
}
