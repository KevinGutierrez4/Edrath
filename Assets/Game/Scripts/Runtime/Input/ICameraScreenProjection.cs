using UnityEngine;

namespace Edrath.InputSystem
{
    // Optional presentation adapter. Input still has one reader and one action asset.
    public interface ICameraScreenProjection
    {
        bool TryScreenToCamera(Vector2 screen, out Vector2 cameraPixel);
    }
}
