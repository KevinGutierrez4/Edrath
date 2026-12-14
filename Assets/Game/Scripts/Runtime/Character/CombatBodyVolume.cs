using UnityEngine;
namespace Edrath.Character
{
    // A solid locomotion volume is not a damage surface. The receiver still resolves
    // for line-of-sight/obstacle tests; combat queries use its separate trigger child.
    [DisallowMultipleComponent] public sealed class CombatBodyVolume:MonoBehaviour { }
}
