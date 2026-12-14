using System;
namespace Edrath.Persistence
{
    [Serializable]public sealed class ReferenceWorldState
    {
        public const int CurrentVersion=1;
        public int version=CurrentVersion;
        public string sceneId;
        public int completedEncounters;
        public void Validate(){if(version!=CurrentVersion||string.IsNullOrWhiteSpace(sceneId)||completedEncounters<0||completedEncounters>1024)throw new ArgumentException("Invalid reference-world checkpoint");}
    }
}
