using UnityEngine;

namespace Edrath.InputSystem
{
    public readonly struct CameraLookFrame
    {
        public readonly Vector2 MousePixels,Stick;
        public CameraLookFrame(Vector2 mousePixels,Vector2 stick){MousePixels=mousePixels;Stick=stick;}
    }
}
