using UnityEngine;

namespace Edrath.Veldrath
{
    // Collision remains behind a carved gate until revealed; no walkable invisible shortcut.
    public sealed class GroveHiddenPath : MonoBehaviour
    {
        public int Crossing;
        Renderer[] renderers;bool? applied;
        public void SetRevealed(bool value)
        {if(applied==value)return;if(renderers==null)renderers=GetComponentsInChildren<Renderer>(true);foreach(var renderer in renderers)renderer.enabled=value;applied=value;}
    }
}
