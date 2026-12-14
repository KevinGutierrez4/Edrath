namespace Edrath.ArtTests
{
    public readonly struct PixelActionPresentation
    {
        public readonly string State;
        public readonly float Progress;
        public PixelActionPresentation(string state, float progress) { State = state; Progress = progress; }
    }
    public interface IPixelActionPresenter
    {
        bool TryPresent(int direction, out PixelActionPresentation presentation);
    }
}
