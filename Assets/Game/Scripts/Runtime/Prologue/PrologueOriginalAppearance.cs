using Edrath.Character;
using UnityEngine;

namespace Edrath.Prologue
{
    // Scene-local wardrobe direction. Never writes the profile or campaign identity.
    [DefaultExecutionOrder(400), RequireComponent(typeof(CharacterAppearance))]
    public sealed class PrologueOriginalAppearance : MonoBehaviour
    {
        void Start()
        {
            var appearance = GetComponent<CharacterAppearance>();
            // Explicit modular choices are authoritative; legacy scene direction remains the fallback.
            if(appearance.Identity.HasWardrobe||!string.IsNullOrEmpty(appearance.Identity.CompleteOutfit))return;
            appearance.Apply(new CharacterIdentity { Name = appearance.Identity.Name, Voice = appearance.Identity.Voice });
            appearance.Present();
        }
    }
}
