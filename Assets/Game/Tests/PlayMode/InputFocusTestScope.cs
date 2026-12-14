#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Edrath.Tests
{
    // Virtual-device tests must not lose queued keyboard/mouse events when Editor focus changes.
    // Clone settings in memory; never edit the project's InputSettings asset or runtime policy.
    internal sealed class InputFocusTestScope : IDisposable
    {
        private readonly InputSettings original;
        private readonly InputSettings isolated;
        private readonly string previousProfileRoot;

        public InputFocusTestScope()
        {
            previousProfileRoot=Edrath.Character.AppearanceProfileStore.TestRoot;
            Edrath.Character.AppearanceProfileStore.TestRoot=System.IO.Path.GetFullPath("Temp/AppearanceProfiles/"+Guid.NewGuid().ToString("N"));
            original = UnityEngine.InputSystem.InputSystem.settings;
            isolated = UnityEngine.Object.Instantiate(original);
            isolated.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            isolated.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings = isolated;
            Debug.Log("[INPUT-TEST-SCOPE] applicationFocused=" + Application.isFocused +
                " originalBackground=" + original.backgroundBehavior +
                " originalEditorRouting=" + original.editorInputBehaviorInPlayMode);
        }

        public void Dispose()
        {
            Edrath.Character.AppearanceProfileStore.TestRoot=previousProfileRoot;
            UnityEngine.InputSystem.InputSystem.settings = original;
            UnityEngine.Object.Destroy(isolated);
        }
    }
}
#endif
