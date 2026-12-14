using System;
using System.Collections;
using System.IO;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed partial class CanonicalVeldrathDirector
    {
        // A region uses the same campaign services and facts contributor, without
        // constructing Veldrath's city, quests, entrances or encounters in that scene.
        IEnumerator InitializeContinentalScene()
        {
            World.AutomaticEncounters=false;
            Host.Arena.AutoStartAtDemoThreshold=false;
            Host.Arena.RestoreEncounterCheckpoint(0);
            var pending=Bootstrap.Instance.TakeCampaignSnapshot();
            if(pending==null)throw new InvalidDataException("Regional scenes must be entered through the campaign loader.");
            if(!RestoreSnapshot(pending))throw new InvalidDataException("Regional campaign snapshot cannot be restored.");
            Bootstrap.Instance.PendingMandateResources=null;
            Host.SetWorldMessage(PlaceName);
            Objective="Explora la región";
            yield return null;
        }
    }
}
