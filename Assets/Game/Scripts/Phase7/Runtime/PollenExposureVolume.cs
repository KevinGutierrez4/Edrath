using Edrath.Enemies;
using Edrath.Exploration;
using UnityEngine;

namespace Edrath.Veldrath
{
    // One bounded exposure producer; health and tick cadence remain in the existing status receiver.
    public sealed class PollenExposureVolume:MonoBehaviour
    {
        CanonicalVeldrathDirector world;PollenHazardProfile profile;Bounds area;int ventSector;
        CombatStatusReceiver status;LineRenderer outline;float nextRefresh;
        public bool HazardEnabled=true;
        public int Exposures{get;private set;}
        public bool Toxic=>HazardEnabled&&(ventSector<0||VeldrathDungeonRules.PollenSectorToxic(world.Facts.Regional,ventSector));
        public Bounds Area=>area;
        public void Bind(CanonicalVeldrathDirector owner,PollenHazardProfile rules,Bounds bounds,int sector)
        {
            rules.Validate();if(sector==0||sector>3||sector< -1)throw new System.ArgumentOutOfRangeException(nameof(sector));
            world=owner;profile=rules;area=bounds;ventSector=sector;status=owner.Host.Arena.Player.GetComponent<CombatStatusReceiver>();
            if(status==null)throw new System.InvalidOperationException("The preserved combat status receiver is required.");
            outline=gameObject.AddComponent<LineRenderer>();outline.sharedMaterial=owner.Host.Arena.TelegraphMaterial;
            outline.useWorldSpace=true;outline.loop=true;outline.positionCount=4;outline.widthMultiplier=.065f;
            var min=area.min;var max=area.max;float y=.045f;
            outline.SetPositions(new[]{new Vector3(min.x,y,min.z),new Vector3(max.x,y,min.z),new Vector3(max.x,y,max.z),new Vector3(min.x,y,max.z)});
            RefreshOutline();
        }
        void RefreshOutline(){var color=Toxic?new Color32(157,126,75,220):new Color32(84,143,123,180);outline.startColor=outline.endColor=color;}
        void Update()
        {
            if(world==null||!world.World.Ready)return;
            bool toxic=Toxic;RefreshOutline();
            if(!toxic||Time.timeScale<=0||!world.Host.Arena.PlayerVitals.Alive||!area.Contains(world.Host.Actor.transform.position)||Time.time<nextRefresh)return;
            nextRefresh=Time.time+profile.RefreshSeconds;status.ApplyPoison(gameObject,2,profile.PoisonSeconds,profile.PoisonDamagePerTick);Exposures++;
        }
    }
}
