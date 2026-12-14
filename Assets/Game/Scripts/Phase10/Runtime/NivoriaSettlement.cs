using System.Collections.Generic;
using Edrath.Phase6;
using Edrath.Veldrath;
using Edrath.ArtTests;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed class NivoriaSettlement:MonoBehaviour
    {
        public static Vector3 LegacyServiceLocal(int i){var p=i==0?new Vector3(-12,0,27):i==1?new Vector3(12,0,34):new Vector3(12,0,25);p.y=NivoriaLandscape.Height(p.x,p.z)+.05f;return p;}
        public static Vector3 ServiceLocal(int i){var p=LegacyServiceLocal(i)+Edrath.Exploration.NivoriaAtlasLayout.TownDelta;p.y=NivoriaLandscape.Height(p.x,p.z)+.05f;return p;}
        public static bool Warm(Vector3 local){local-=Edrath.Exploration.NivoriaAtlasLayout.TownDelta;return Mathf.Abs(local.x)<15&&local.z>22&&local.z<42;}
        readonly List<InventoryWorldSource> sources=new List<InventoryWorldSource>();
        NivoriaFrontier frontier;VeldrathWorldDirector world;GameObject people;UrbanLifeDefinition life;
        public IReadOnlyList<InventoryWorldSource> Services=>sources;
        public bool Exterior=>frontier!=null&&frontier.Inside&&!frontier.InGallery&&frontier.CurrentRegionalDungeon==0;
        public string Prompt{get{if(!Exterior)return null;foreach(var source in sources)if(source.InReach(world.Host.Actor))return "Usar "+source.Label;return null;}}
        public bool TryInteract(){if(!Exterior||Time.timeScale<=0||!world.Host.Arena.PlayerVitals.Alive)return false;foreach(var source in sources)if(source.InReach(world.Host.Actor))return world.Host.Interact();return false;}
        public void Configure(NivoriaFrontier region,VeldrathWorldDirector shared)
        {
            frontier=region;world=shared;people=new GameObject("NivoriaSettlementPeopleAndServices");people.transform.SetParent(transform,false);
            var fire=new GameObject("CommunalFire3D");fire.transform.SetParent(people.transform,false);fire.transform.localPosition=Edrath.Exploration.NivoriaAtlasLayout.Town+new Vector3(3,.7f,0);fire.AddComponent<NivoriaSettlementFire>();
            for(int checkpoint=2;checkpoint<=3;checkpoint++){var campFire=new GameObject("RefugeFire3D_"+checkpoint);campFire.transform.SetParent(people.transform,false);campFire.transform.localPosition=NivoriaFrontier.SecondaryHearth(checkpoint)-NivoriaFrontier.Origin+new Vector3(3,.65f,0);campFire.AddComponent<NivoriaSettlementFire>();}
            var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");if(catalogue==null||catalogue.Entries.Length<3)throw new System.InvalidOperationException("Existing NPC identities required");
            for(int i=0;i<3;i++)
            {
                var go=new GameObject(new[]{"Proveedor del refugio","Herrero de expedición","Mesa de preparación"}[i]);go.transform.SetParent(people.transform,false);go.transform.position=NivoriaFrontier.Origin+ServiceLocal(i);
                var source=go.AddComponent<InventoryWorldSource>();source.PersistentId="campaign:f10:settlement:service:"+i;source.Label=go.name;source.Kind=i==0?ResourceSourceKind.Merchant:i==1?ResourceSourceKind.Blacksmith:ResourceSourceKind.Workbench;source.Continent=2;world.Host.Sources.Add(source);sources.Add(source);
                if(i<2)
                {
                    var entry=catalogue.Entries[i];var visual=new GameObject("ExistingIndependentPixelIdentity");visual.transform.SetParent(go.transform,false);visual.transform.localPosition=Vector3.forward*.65f;visual.transform.localScale=Vector3.one*entry.Scale;
                    var body=visual.AddComponent<SpriteRenderer>();body.sharedMaterial=world.Host.Arena.SpriteMaterial;body.sprite=entry.Art.Frame(0,0);visual.AddComponent<SpriteYBillboard>().Bind(world.Host.Arena.Binding.CameraRig.Output);
                    go.AddComponent<SettlementIdleSprite>().Bind(body,entry.Art);
                }
            }
            var original=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");if(original==null)throw new System.InvalidOperationException("Existing resident clips required");
            life=ScriptableObject.CreateInstance<UrbanLifeDefinition>();life.Plaza=NivoriaFrontier.Origin+Edrath.Exploration.NivoriaAtlasLayout.Town;life.Streets=new[]{new UrbanLifeDefinition.Street{Label="Paseo del refugio",Width=4,Points=new[]{life.Plaza+Vector3.back*12,life.Plaza+Vector3.forward*12}}};
            life.Residents=new UrbanLifeDefinition.Resident[4];
            for(int i=0;i<4;i++)
            {
                var from=original.Residents[i%original.Residents.Length];float x=i%2==0?-10:10,z=20+i/2*23;
                life.Residents[i]=new UrbanLifeDefinition.Resident{Id="f10:resident:"+i,Label="Habitante del refugio "+(i+1),Idle=from.Idle,Walk=from.Walk,Scale=from.Scale,Speed=.85f+i*.06f,WaitSeconds=4+i,Route=new[]{new Vector3(x,0,z),new Vector3(x*.5f,0,z),new Vector3(x*.5f,0,z+(z<30?3:-3))}};
                for(int j=0;j<life.Residents[i].Route.Length;j++){var p=life.Residents[i].Route[j]+Edrath.Exploration.NivoriaAtlasLayout.TownDelta;p.y=NivoriaLandscape.Height(p.x,p.z);life.Residents[i].Route[j]=NivoriaFrontier.Origin+p;}
            }
            people.AddComponent<UrbanLifeDirector>().Initialize(life,world.Host.Arena.Binding.CameraRig.Output,world.Host.Actor.transform,world.Host.Arena.SpriteMaterial);
        }
        void Update(){if(people!=null&&people.activeSelf!=Exterior)people.SetActive(Exterior);}
        void OnDisable(){if(world!=null&&world.Host.Stations.Source!=null&&sources.Contains(world.Host.Stations.Source))world.Host.Panel.Close();}
        void OnDestroy(){if(world!=null&&world.Host!=null)foreach(var source in sources)world.Host.Sources.Remove(source);if(life!=null)Destroy(life);}
    }
    sealed class SettlementIdleSprite:MonoBehaviour
    {
        SpriteRenderer body;Edrath.Character.ActorDirectionalArt art;
        public void Bind(SpriteRenderer renderer,Edrath.Character.ActorDirectionalArt source){body=renderer;art=source;}
        void LateUpdate(){if(body!=null&&Time.timeScale>0)body.sprite=art.Frame((int)(Time.time*1.25f)%2,0);}
    }
}
