using System;
using Edrath.Persistence;
using Edrath.SceneFlow;
using UnityEngine;
namespace Edrath.Veldrath
{
    public static class CampaignZoneTravel
    {
        public static bool Go(VeldrathWorldDirector world,Action<SaveData> destination,Vector3? arrival=null)
        {
            var boot=Bootstrap.Instance;
            if(world==null||!world.Ready||boot==null||boot.Scenes.IsLoading||Time.timeScale<=0)return false;
            var saved=world.Host.CaptureSnapshot();saved.restPointId="reference-entry";
            destination(saved);
            SaveContributions.ValidateRestore(world.Host.Actor.gameObject,saved);
            if(boot.TravelCampaign(saved,arrival))return true;
            world.SetNotice("No se pudo viajar: "+boot.LastCampaignError);return false;
        }
    }
}
