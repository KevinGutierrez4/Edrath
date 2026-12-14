using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using System.Collections.Generic;
using Edrath.UI;
using Edrath.Phase6;
using Edrath.Enemies;
using Edrath.Inventory;
namespace Edrath.Veldrath {
 public sealed partial class ForestPulse:MonoBehaviour,Edrath.Exploration.ICampaignInteraction {
  VeldrathWorldDirector world;
  CanonicalVeldrathDirector story=>world.Canonical;
  InventorySession bag=>world.Host.Actor.Session;
  bool outside;
  Light sun;Color daylight,sky,fog;float power;
  readonly List<Light> lights=new();
  Text clock,warning,timers,talk;
  CombatStatusReceiver effects;
  float next,chatAt;
  string line;float lineUntil;
  UrbanLifeDirector town;
  public bool Night=>bag.ForestHour<6||bag.ForestHour>=21;
  public string RegionHeading=>null;
  public void Bind(VeldrathWorldDirector w){
   world=w;outside=world.gameObject.scene.path==Edrath.Core.PhaseSevenScenes.Reference;
   var hud=w.Host.Arena.GetComponent<ArenaHud>().Canvas;
   Text Label(string name,Vector2 anchor,float y,int size,Color color){
    var box=PrototypeUiFactory.Rect(name,hud.transform,anchor,anchor,new Vector2(-320,y-19),new Vector2(320,y+19));
    var txt=PrototypeUiFactory.Label(box,name,"",size);txt.alignment=TextAnchor.MiddleCenter;
    txt.raycastTarget=false;txt.color=color;txt.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
    return txt;
   }
   warning=Label("Peligro lateral",new Vector2(.5f,1),-112,21,new Color(1,.52f,.32f));
   timers=Label("Efectos activos",new Vector2(.5f,1),-145,17,new Color(1,.83f,.59f));
   talk=Label("Voces cercanas",new Vector2(.5f,0),140,18,new Color(1,.93f,.77f));
   effects=GetComponent<CombatStatusReceiver>();
   if(!outside)return;
   clock=Label("Turno del bosque",new Vector2(.5f,1),-68,15,new Color(.91f,.86f,.68f));
   sun=RenderSettings.sun;
   if(!sun)foreach(var l in FindObjectsByType<Light>(FindObjectsSortMode.None))if(l.type==LightType.Directional&&l.enabled){sun=l;break;}
   if(sun){daylight=sun.color;power=sun.intensity;}
   sky=RenderSettings.ambientLight;fog=RenderSettings.fogColor;
   town=FindAnyObjectByType<UrbanLifeDirector>();
   foreach(var s in w.Host.Sources)if(s&&(s.Kind==ResourceSourceKind.Merchant||s.Kind==ResourceSourceKind.Blacksmith)){
    Lamp(s.transform.position+Vector3.up*2.45f);
   }
   foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)){
    if(lights.Count>28)break;
    string name=r.name.ToLowerInvariant();
    if(!(name.Contains("house")||name.Contains("vivienda")||name.Contains("casa")||name.Contains("window")))continue;
    var b=r.bounds;if(b.extents.magnitude>20||b.extents.magnitude<.35f)continue;
    Lamp(b.center+Vector3.back*(b.extents.z+.3f));
   }
   BeginLife();Sky();
  }
  void Lamp(Vector3 point){
   foreach(var old in lights)if((old.transform.position-point).sqrMagnitude<16)return;
   var lamp=new GameObject("Lumbre de ventana").AddComponent<Light>();lamp.transform.SetParent(world.transform,false);
   lamp.transform.position=point;lamp.range=8;lamp.color=new Color(1,.53f,.21f);lamp.intensity=0;lights.Add(lamp);
  }
  void Sky(){
   float hour=bag.ForestHour;
   float day=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.34f,.34f,Mathf.Cos((hour-13)*Mathf.PI/12)));
   var tint=Color.Lerp(new Color(.36f,.53f,.93f),Color.white,day);
   var dusk=Color.Lerp(tint,new Color(1,.59f,.35f),4*day*(1-day)*.68f);
   if(sun){sun.color=daylight*dusk;sun.intensity=power*Mathf.Lerp(.43f,1,day);}
   RenderSettings.ambientLight=sky*tint;
   RenderSettings.fogColor=fog*dusk;
   foreach(var l in lights)if(l)l.intensity=(1-day)*(3.5f+.2f*Mathf.Sin(Time.time*3+l.transform.position.x));
   foreach(var s in world.Host.Sources)if(s&&s.Kind==ResourceSourceKind.Merchant)s.ShopClosed=Night;
   clock.text=(Night?"Noche":day<.78f?"Crepúsculo":"Día")+"  ·  "+((int)hour).ToString("00")+":"+((int)(hour*60)%60).ToString("00");
  }
  void Say(string s,float delay=4){line=s;lineUntil=Time.time+delay;}
  static readonly string[] debuffs={"Expuesto","Lentitud","Agotamiento","Fragilidad","Silencio","Frío"};
  void Update(){
   if(!world||!world.Ready)return;
   if(outside&&Time.timeScale>0)bag.AdvanceSky(Time.deltaTime);
   bool show=world.Host.Arena.PlayerVitals.Alive&&!world.Host.Panel.IsOpen&&Time.timeScale>0&&!world.Host.Arena.Player.InputSuspended;
   warning.enabled=timers.enabled=talk.enabled=show;if(clock)clock.enabled=show&&world.Host.Arena.State!=ArenaState.Fighting;
   if(outside)MoveLife();
   if(Time.time<next)return;next=Time.time+.09f;
   if(outside){Sky();if(show)Streets();}
   if(!show)return;
   string text="";
   void Timer(string name,float remaining){if(remaining>0)text+=name+" "+Mathf.CeilToInt(remaining)+" s    ";}
   if(effects){
    Timer("Veneno",effects.PoisonedUntil-Time.time);Timer("Raíces",effects.RootedUntil-Time.time);Timer("Hielo",effects.FrozenUntil-Time.time);Timer("Aturdido",effects.StaggeredUntil-Time.time);
    for(int j=0;j<6;j++)Timer(debuffs[j],effects.Remaining((CombatDebuffKind)j));
   }
   timers.text=text;warning.text="";talk.text=Time.time<lineUntil?line:"";
   ReadWarning(world.Host.Arena.Binding.CameraRig.Output);
  }
  public void ReadWarning(Camera camera){
   warning.text="";
   foreach(var enemy in world.Host.Arena.Actors){
    if(!enemy||!enemy.Vitals.Alive||enemy.Attack.Stage!=EnemyAttackStage.Windup)continue;
    var p=camera.WorldToViewportPoint(enemy.Muzzle);
    if(p.z>0&&p.x>.01f&&p.x<.99f&&p.y>0&&p.y<1)continue;
    var gap=enemy.transform.position-transform.position;
    if(gap.sqrMagnitude>625||enemy.Attack.Current.Damage<=0)continue;
    float side=Vector3.Dot(camera.transform.right,gap.normalized);
    warning.text=(Mathf.Abs(side)<.35f?(p.z<0?"Detrás":"Al frente"):side<0?"◀ Izquierda":"Derecha ▶")+"  ·  "+enemy.Attack.Current.Label;break;
   }
  }
  void OnDestroy(){
   if(!outside)return;
   if(sun){sun.color=daylight;sun.intensity=power;}
   if(world&&gameObject.scene==UnityEngine.SceneManagement.SceneManager.GetActiveScene()){RenderSettings.ambientLight=sky;RenderSettings.fogColor=fog;}
   foreach(var frame in frames)if(frame){Destroy(frame.texture);Destroy(frame);}
  }
 }
}
