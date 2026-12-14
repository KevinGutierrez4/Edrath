using Edrath.Veldrath;
using UnityEngine;
namespace Edrath.Nivoria
{
    // Offscreen world evidence only. Overlay UI remains in its production mode; it needs
    // native window/human review. Converting every overlay corrupts integer presentation.
    public static class NivoriaDiagnosticCapture
    {
        public static void Render(Camera camera,string path)
        {
            VeldrathCapture.Render(camera,path);
        }
    }
}
