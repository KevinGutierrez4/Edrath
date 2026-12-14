using UnityEngine;
using UnityEngine.AI;
using Edrath.Enemies;
using Edrath.Inventory;
using System;
namespace Edrath.Veldrath {
 public sealed partial class CanonicalVeldrathDirector {
  public bool RoadThreat(int index,string title,string species,Vector3 center){
   if(index<0||index>4||!Usable||!AutomaticEncounters||ExteriorContent==null||ActiveRegionalEncounter>=0||Host.Arena.State==ArenaState.Fighting)return false;
   string key="veldrath:road:"+index;
   if(Host.Actor.Session.HasClaimed(key))return false;
   var definition=Array.Find(ExteriorContent.Profiles,x=>x.Id=="veldrath:"+species);
   if(!definition)return false;
   var player=Host.Actor.transform.position;
   var pack=new EnemySpawn[index==2||index==4?2:1];int found=0;
   for(int j=0;j<20&&found<pack.Length;j++){
    var at=center+Quaternion.Euler(0,j*137.5f,0)*Vector3.forward*4;
    if(!NavMesh.SamplePosition(at,out var hit,2,NavMesh.AllAreas)||NavMesh.Raycast(player,hit.position,out _,NavMesh.AllAreas)||
     (hit.position-player).sqrMagnitude<16||(hit.position-player).sqrMagnitude>169||
     (found>0&&(pack[0].Position-hit.position).sqrMagnitude<9)||Physics.Linecast(player+Vector3.up,hit.position+Vector3.up,Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))continue;
    pack[found++]=new EnemySpawn{Role=definition.Role,DefinitionId=definition.Id,Position=hit.position,Yaw=Quaternion.LookRotation(player-hit.position).eulerAngles.y};
   }
   if(found!=pack.Length)return false;
   exteriorLegacyCheckpoint=Completed;ActiveRegionalEncounter=ExteriorContent.Zones.Length+9+index;
   int slot=2+ActiveRegionalEncounter;var waves=new ArenaWave[slot+1];Array.Copy(exteriorLegacyWaves,waves,2);
   for(int j=2;j<slot;j++)waves[j]=new ArenaWave{Label="Reserva",Enemies=Array.Empty<EnemySpawn>()};
   waves[slot]=new ArenaWave{Label=title,Enemies=pack};huntClaim=key;
   Host.Arena.Waves=waves;Host.Arena.Profiles=ExteriorContent.Profiles;
   if(Host.Arena.RestoreEncounterCheckpoint(slot)&&Host.Arena.StartNextWave()){World.SetNotice(title);return true;}
   ResetExteriorEncounter();return false;
  }
 }
 public sealed partial class ForestPulse {
  public int CurrentIncident=>incident;
  public Vector3 IncidentPoint=>location;
  SpriteRenderer sceneProp; int incident=-1; Vector3 location;float roadAt;
  readonly string[] alerts={"Caravana asaltada","Un viajero pide ayuda","Emboscada entre zarzas","Campamento invadido","La manada nocturna"};
  readonly string[] hunters={"lobo-corrupto","","acechador-raices","guardian-corteza","lobo-corrupto"};
  readonly string[] responses={"Rescatamos el cargamento. Va a llegar al taller.","Gracias. Creí que no volvería a ver la plaza.","Se abrieron paso por las zarzas. Ahora podemos cruzar.","Recuperamos el campamento. Ya podemos encender la lumbre.","Esta noche, por fin, podremos dormir."};
  readonly string[] jobs={"Sujeto la tabla. Pasame el martillo.","Si llueve otra vez, perdemos la cosecha.","¿Escuchaste ese crujido junto al pozo?","Dejá el carbón al lado de la fragua."};
  public string Prompt=>outside&&incident==1&&sceneProp&&!bag.HasClaimed("veldrath:road:1")&&(transform.position-location).sqrMagnitude<6?"Vendar al viajero":null;
  public bool TryInteract(){
   if(Prompt==null||world.Host.Panel.IsOpen||world.Host.Arena.State==ArenaState.Fighting||Time.timeScale<=0)return false;
   if(!bag.Claim("veldrath:road:1",0,new[]{new ItemStack("material.plant",2)}))return false;
   Say(responses[1]);return true;
  }
  void Streets(){
   if(!town)town=FindAnyObjectByType<UrbanLifeDirector>();
   if(town&&town.Ready&&!porter){
    foreach(var npc in town.Residents)if(npc&&!npc.Definition.Conversing){porter=npc;break;}
    if(porter){
     parcel=Cutout("Entrega del mercado",frames[18],porter.transform.position);
     parcel.sortingOrder=porter.Body.sortingOrder+1;
    }
   }
   if(Time.time>chatAt&&town&&town.Ready&&world.Host.Arena.State!=ArenaState.Fighting){
    foreach(var person in town.Residents){
     if(!person||(person.transform.position-transform.position).sqrMagnitude>20)continue;
     int n=Mathf.Abs(person.Definition.Id.GetHashCode()%4);
     for(int j=0;j<5;j++)if(bag.HasClaimed("veldrath:road:"+j))n=j;
     string msg=bag.HasClaimed("veldrath:road:"+n)?responses[n]:bag.VeldrathFact("d0.boss")?"Trajeron corteza del Vigía. La plaza vuelve a respirar.":Night?"Cerramos los puestos. Cuidado con los lobos.":jobs[n];
     Say(person.Definition.Label+" · "+msg);chatAt=Time.time+23;break;
    }
   }
   if(Time.time<roadAt)return;roadAt=Time.time+1;
   if(incident>=0){
    if(bag.HasClaimed("veldrath:road:"+incident)){
     Say(responses[incident]);if(sceneProp)Destroy(sceneProp.gameObject);incident=-1;roadAt=Time.time+40;return;
    }
    if(world.Host.Arena.State==ArenaState.Fighting)return;
    if((transform.position-location).sqrMagnitude>625){if(sceneProp)Destroy(sceneProp.gameObject);incident=-1;}
    return;
   }
   var q=GetComponent<VeldrathQuestWorld>();
   if(!q||!q.Ready||!story.AutomaticEncounters||story.ActiveRegionalEncounter>=0||world.Host.Arena.State==ArenaState.Fighting)return;
   for(int j=0;j<10;j++){
    var point=q.GatheringPoint(j);if(!point.HasValue)continue;
    float distance=(transform.position-point.Value).magnitude;
    if(distance<6||distance>12)continue;
    int seed=(j+bag.RoadSeed)%4;
    if(Night&&!bag.HasClaimed("veldrath:road:4"))seed=4;
    if(bag.HasClaimed("veldrath:road:"+seed))continue;
    if(!NavMesh.SamplePosition(point.Value+Vector3.right*3,out var hit,3,NavMesh.AllAreas)||NavMesh.Raycast(transform.position,hit.position,out _,NavMesh.AllAreas))continue;
    if(seed!=1&&!story.RoadThreat(seed,alerts[seed],hunters[seed],hit.position))continue;
    incident=seed;location=hit.position;Say(alerts[seed]);ShowIncident();return;
   }
  }
  void ShowIncident(){
   if(incident==0||incident==3)sceneProp=Cutout(alerts[incident],frames[incident==0?12:15],location);
   if(incident==1){
    if(!town||!town.Ready||town.Residents.Count==0){incident=-1;return;}
    var source=town.Residents[0].Body;sceneProp=Cutout(alerts[incident],source.sprite,location);
    float height=1.6f/source.sprite.bounds.size.y;sceneProp.transform.localScale=Vector3.one*height;sceneProp.transform.position=location+Vector3.up*(.04f-source.sprite.bounds.min.y*height);sceneProp.color=new Color(1,.68f,.62f);
   }
  }
 }
}
