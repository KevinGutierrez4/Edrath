namespace Edrath.Prologue
{
    public static class PrologueScenes
    {
        public const string Village = "Assets/Scenes/Prologue_OriginVillage.unity";
        public const string Ruins = "Assets/Scenes/Prologue_ForbiddenRuins.unity";
        public static bool Contains(string path) => path == Village || path == Ruins;
    }
}
