using Edrath.Core;
using Edrath.Persistence;
using Edrath.UI;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        private static void ConfigureSave()
        {
            ConfigureScene(PhaseOneScenes.PrototypeRoom, scene =>
            {
                var marker = FindNamed(scene, "RestPointMarker");
                var point = marker.GetComponent<RestPoint>();
                if (point == null) point = marker.AddComponent<RestPoint>();
                Assign(FindComponent<PrototypeRoomView>(scene), "restPoint", point);
            });
        }
    }
}
