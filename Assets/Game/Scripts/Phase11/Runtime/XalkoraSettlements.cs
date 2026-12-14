using System;
using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Phase6;
using Edrath.Veldrath;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed class XalkoraSettlements:MonoBehaviour
    {
        readonly List<InventoryWorldSource> sources=new List<InventoryWorldSource>();readonly List<UrbanLifeDefinition> lives=new List<UrbanLifeDefinition>();XalkoraFrontier frontier;
        public int Residents{get;private set;}public int Services=>sources.Count;
        public void Initialize(XalkoraFrontier owner)
        {
            frontier=owner;var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var template=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");if(catalogue==null||template==null)throw new InvalidOperationException("Existing resident identities missing");
            for(int island=0;island<4;island++){
                var c=XalkoraArchipelagoLayout.Centers[island];var root=new GameObject("InhabitedIsland_"+island);root.transform.SetParent(transform,false);
                var life=ScriptableObject.CreateInstance<UrbanLifeDefinition>();lives.Add(life);life.Plaza=XalkoraRoutes.Origin+c+new Vector3(0,2,0);life.Streets=new[]{new UrbanLifeDefinition.Street{Label="Paso del asentamiento",Width=5,Points=new[]{life.Plaza+Vector3.back*16,life.Plaza+Vector3.forward*16}}};int count=island==0?7:3;life.Residents=new UrbanLifeDefinition.Resident[count];
                for(int i=0;i<count;i++){var source=template.Residents[i%template.Residents.Length];var p=c+new Vector3((i%2==0?-1:1)*(7+i),0,-12+i*4);var q=p+new Vector3(i%2==0?3:-3,0,8);p.y=XalkoraArchipelagoLayout.Height(island,p);q.y=XalkoraArchipelagoLayout.Height(island,q);life.Residents[i]=new UrbanLifeDefinition.Resident{Id="f11:island:"+island+":resident:"+i,Label="Habitante de Xal’Kora",Idle=source.Idle,Walk=source.Walk,Scale=source.Scale,Speed=.7f+i*.04f,WaitSeconds=5+i,Route=new[]{XalkoraRoutes.Origin+p,XalkoraRoutes.Origin+q}};Residents++;}
                root.AddComponent<UrbanLifeDirector>().Initialize(life,owner.World.Host.Arena.Binding.CameraRig.Output,owner.transform,owner.World.Host.Arena.SpriteMaterial);
                foreach(var type in new[]{ResourceSourceKind.Merchant,ResourceSourceKind.Workbench}){
                    var p=c+new Vector3(type==ResourceSourceKind.Merchant?-7:7,0,-9);p.y=XalkoraArchipelagoLayout.Height(island,p)+.06f;var go=new GameObject(type==ResourceSourceKind.Merchant?"Comerciante de Xal’Kora":"Mesa de antídotos");go.transform.SetParent(root.transform,false);go.transform.position=XalkoraRoutes.Origin+p;var station=go.AddComponent<InventoryWorldSource>();station.PersistentId="campaign:f11:island:"+island+":"+type;station.Label=go.name;station.Kind=type;station.Continent=3;owner.World.Host.Sources.Add(station);sources.Add(station);
                    if(type==ResourceSourceKind.Merchant){var entry=catalogue.Entries[island%catalogue.Entries.Length];var visual=new GameObject("ReusedIndependentPixelResident");visual.transform.SetParent(go.transform,false);visual.transform.localScale=Vector3.one*entry.Scale;var body=visual.AddComponent<SpriteRenderer>();body.sprite=entry.Art.Frame(0,0);body.sharedMaterial=owner.World.Host.Arena.SpriteMaterial;visual.AddComponent<SpriteYBillboard>().Bind(owner.World.Host.Arena.Binding.CameraRig.Output);}
                }
            }
        }
        void OnDisable(){if(frontier!=null&&sources.Contains(frontier.World.Host.Stations.Source))frontier.World.Host.Panel.Close();}
        void OnDestroy(){if(frontier!=null&&frontier.World!=null)foreach(var source in sources)frontier.World.Host.Sources.Remove(source);foreach(var life in lives)if(life!=null)Destroy(life);}
    }
}
