using System;
using UnityEngine;

namespace Edrath.InputSystem
{
    [Flags]
    public enum InputCommand
    {
        None = 0, AttackBasic = 1, AttackStrong = 2, Dodge = 4, Block = 8,
        Special = 16, UseItem = 32, Interact = 64, Pause = 128, Inventory = 256
    }

    public enum InputDeviceKind { KeyboardMouse, Gamepad }

    public readonly struct GameplayInputFrame
    {
        public readonly Vector2 Move;
        public readonly Vector3 Aim;
        public readonly InputCommand Pressed;
        public readonly InputCommand Held, Released;
        public readonly bool HasAim;
        public GameplayInputFrame(Vector2 move, Vector3 aim, InputCommand pressed,
            InputCommand held = InputCommand.None, InputCommand released = InputCommand.None, bool hasAim = true)
        { Move = move; Aim = aim; Pressed = pressed; Held = held; Released = released; HasAim = hasAim && aim.sqrMagnitude > .0001f; }
    }

    public interface IGameplayInputSource
    {
        GameplayInputFrame Frame { get; }
        InputCommand ConsumePressed();
    }
}
