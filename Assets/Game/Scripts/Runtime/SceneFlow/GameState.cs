using System;

namespace Edrath.SceneFlow
{
    public enum GamePhase { Boot, Loading, MainMenu, PrototypeRoom }
    public sealed class GameState
    {
        public GamePhase Phase { get; private set; } = GamePhase.Boot;
        public event Action<GamePhase> Changed;
        internal void Set(GamePhase value)
        {
            if (Phase == value) return;
            Phase = value;
            Changed?.Invoke(value);
        }
    }
}
