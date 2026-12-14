using UnityEngine;
namespace Edrath.Mandate
{
    // Explicit opt-in classification. No existing enemy role is implicitly cursed.
    [DisallowMultipleComponent] public sealed class CursedDamageSource : MonoBehaviour { }
}
