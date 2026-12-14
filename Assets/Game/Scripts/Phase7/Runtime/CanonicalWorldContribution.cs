using Edrath.Persistence;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class CanonicalWorldContribution:MonoBehaviour,ISaveSnapshotContributor
    {
        public CanonicalVeldrathDirector World;
        public void CaptureInto(SaveData data)=>World.CaptureInto(data);
        public void ValidateRestore(SaveData data){if(!World.CanRestoreSnapshot(data))throw new System.IO.InvalidDataException("Canonical scene/facts/checkpoint mismatch.");}
        public void RestoreFrom(SaveData data)=>World.RestoreFacts(data);
    }
}
