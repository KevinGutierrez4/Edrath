using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using Edrath.Enemies;
namespace Edrath.Veldrath {
 public sealed partial class ForestPulse {
  readonly Sprite[] frames=new Sprite[19];
  class Wild { public SpriteRenderer body; public int kind; public Vector3 home,at,to; public float until; }
  readonly List<Wild> animals=new();
  Sprite Paint(int type,int frame){
   const int w=64;
   var t=new Texture2D(w,w,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
   var pixels=new Color32[w*w];
   Color32 ink=new(23,21,31,255),gold=new(250,210,132,255),cream=new(249,235,195,255),hide=new(157,89,49,255),shade=new(80,47,40,255),light=new(206,135,74,255);
   void Dot(int x,int y,Color32 color){if(x>=0&&x<w&&y>=0&&y<w)pixels[y*w+x]=color;}
   void Egg(int x,int y,int a,int b,Color32 col){
    for(int i=-a;i<=a;i++)for(int j=-b;j<=b;j++)if(i*i*b*b+j*j*a*a<=a*a*b*b)Dot(x+i,y+j,col);
   }
   void Pen(int x,int y,int a,int b,int thick,Color32 col){
    int n=1+Mathf.Max(Mathf.Abs(x-a),Mathf.Abs(y-b));
    for(int i=0;i<=n;i++)Egg(x+(a-x)*i/n,y+(b-y)*i/n,thick,thick,col);
   }
   int step=frame==0?0:frame==1?3:-3;
   if(type==0){
    for(int j=0;j<4;j++){int x=j<2?18+4*j:35+4*(j-2),s=j%2==0?step:-step;
     Pen(x,24,x+s-2,13,2,shade);Pen(x+s-2,14,x+s*2,2,1,j%2==0?hide:shade);Egg(x+s*2+1,2,2,1,ink);}
    Egg(29,25,17,9,shade);Egg(28,27,16,7,hide);Egg(21,29,7,5,light);Pen(14,27,10,32,2,cream);
    Pen(38,25,46,43,5,hide);Pen(42,23,49,40,2,gold);
    Egg(48,43,7,5,light);Pen(49,42,56,39,3,hide);Egg(58,39,2,1,ink);Egg(50,44,1,1,ink);
    Pen(44,45,36,49,2,hide);Pen(45,46,38,55,1,gold);Pen(38,55,31,59,1,gold);Pen(38,55,39,62,1,gold);Pen(45,47,46,59,1,gold);Pen(46,54,51,59,1,gold);
    for(int i=0;i<6;i++)Dot(17+3*i,28+i%2*2,cream);
   }else if(type==1){
    Egg(28,14,17,12,shade);Egg(26,16,15,11,light);Egg(12,14,5,5,cream);Egg(25,11,9,8,hide);
    Pen(40,27,33-step,48,3,light);Pen(44,26,45-step,45,3,hide);Pen(40,27,33-step,47,1,shade);
    Egg(43,23,10,9,gold);Egg(47,20,6,4,cream);Egg(46,26,2,2,ink);Dot(47,27,cream);
    Egg(29-step,4,9,2,cream);Egg(42+step,5,5,2,cream);
   }else if(type==2){
    Color32 blue=new(49,60,86,255),gloss=new(97,128,152,255);
    Pen(31,15,28,2,1,ink);Pen(39,16,41,2,1,ink);
    Pen(28,18,7,11,4,ink);Egg(33,20,15,10,ink);Egg(46,29,8,8,ink);Pen(50,30,58,29,2,blue);Egg(48,31,1,1,gold);
    for(int j=0;j<6;j++)Pen(36,22,13+j*2,(frame==0?18:frame==1?52:8)-j,2,j==0?gloss:blue);
   }else if(type==3){
    for(int i=17;i>0;i--)Egg(32,32,i,i,new Color32(207,255,92,(byte)(180f/(i+1))));
    Egg(32,32,4,4,cream);
   }else if(type==4){
    for(int y=19;y<42;y+=5)Pen(6,y,57,y,2,y%2==0?hide:shade);
    for(int x=10;x<58;x+=19)Pen(x,16,x,43,2,light);
    Egg(30,43,22,12,shade);Egg(30,44,20,10,gold);Pen(21,38,21,53,1,hide);Pen(41,38,41,53,1,hide);
    for(int x=17;x<=47;x+=30){Egg(x,14,12,12,ink);Egg(x,14,10,10,hide);Egg(x,14,8,8,shade);for(int j=0;j<8;j++)Pen(x,14,x+Mathf.RoundToInt(9*Mathf.Cos(j*.785f)),14+Mathf.RoundToInt(9*Mathf.Sin(j*.785f)),1,light);Egg(x,14,3,3,ink);}
   }else if(type==6){
    for(int x=8;x<56;x++)for(int y=3;y<39;y++)Dot(x,y,y%8==0?ink:y%8==1?light:hide);
    Pen(10,6,53,36,2,shade);Pen(10,36,53,6,2,shade);
    for(int i=0;i<2;i++)Pen(12+i*39,3,12+i*39,38,2,gold);
    Egg(32,21,5,5,ink);Egg(32,21,3,3,light);
   }else{
    for(int y=2;y<=43;y++){int a=(44-y)*2/3;for(int x=-a;x<=a;x++)Dot(x+32,y,x<0?hide:x<6?shade:light);}
    Pen(3,2,34,48,1,ink);Pen(60,2,30,48,1,ink);Pen(32,41,32,57,1,shade);Pen(33,56,46,53,2,gold);
   }
   var final=(Color32[])pixels.Clone();
   if(type!=3)for(int i=w+1;i<w*w-w-1;i++)if(pixels[i].a==0&&(pixels[i-1].a+pixels[i+1].a+pixels[i-w].a+pixels[i+w].a>0))final[i]=ink;
   t.SetPixels32(final);t.Apply(false,true);
   return Sprite.Create(t,new Rect(0,0,w,w),new Vector2(.5f,0),new[]{31f,91f,68f,245f,22f,18f,92f}[type],0,SpriteMeshType.FullRect);
  }
  SpriteRenderer Cutout(string title,Sprite sprite,Vector3 pos){
   var b=new GameObject(title).AddComponent<SpriteRenderer>();b.sprite=sprite;
   b.transform.SetParent(world.transform,false);b.transform.position=pos;return b;
  }
  void BeginLife(){
   for(int i=0;i<frames.Length;i++)frames[i]=i>9&&i%3!=0?null:Paint(i/3,i%3);
   
   for(int j=0;j<39;j++){
    int k=j==0?0:j<7?1+j%2:3;
    var animal=new Wild{kind=k,body=Cutout(new[]{"Venado","Liebre","Cuervo","Luciérnaga"}[k],frames[k*3],transform.position)};
    animals.Add(animal);Settle(animal,j);
   }
   
  }
  UrbanResident porter;SpriteRenderer parcel;
  void Settle(Wild a,int j){
   var target=transform.position+Quaternion.Euler(0,j*137.5f,0)*Vector3.forward*(7+j%16);
   if(!NavMesh.SamplePosition(target,out var hit,5,NavMesh.AllAreas)){a.body.enabled=false;a.at=target+Vector3.down*55;return;}
   a.at=a.to=a.home=hit.position;a.until=0;a.body.enabled=true;
  }
  void MoveLife(){
   if(Time.timeScale<=0)return;
   var cam=world.Host.Arena.Binding.CameraRig.Output;float time=Time.time;
   for(int j=0;j<animals.Count;j++){
    Wild a=animals[j];var diff=a.at-transform.position;float dist=diff.magnitude;
    if(dist>40){Settle(a,j);continue;}
    if(a.kind!=3){a.body.enabled=world.Host.Arena.State!=Edrath.Enemies.ArenaState.Fighting;if(!a.body.enabled)continue;}
    var obj=a.body.transform;obj.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
    a.body.color=Night?new Color(.52f,.64f,.87f):new Color(.85f,.87f,.83f);
    if(a.kind==3){
     a.body.enabled=Night;
     obj.position=a.home+new Vector3(Mathf.Sin(time+j),1+.56f*Mathf.Cos(time*.7f+j),Mathf.Cos(time*.53f+j))+diff.normalized*Mathf.Max(0,3-dist);
     a.body.color=new Color(1,1,1,.65f+.35f*Mathf.Sin(time*3+j));continue;
    }
    if(time>a.until){
     bool flee=dist<5;
     var goal=a.at+(flee?diff.normalized*8:Quaternion.Euler(0,time*67+j*51,0)*Vector3.forward*2);
     if(NavMesh.SamplePosition(goal,out var h,2,NavMesh.AllAreas)&&!NavMesh.Raycast(a.at,h.position,out _,NavMesh.AllAreas)&&!Physics.Linecast(a.at+Vector3.up*.6f,h.position+Vector3.up*.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))a.to=h.position;
     a.until=time+(flee?1.3f:2+j%5);
    }
    if(dist<4)a.until=Mathf.Min(a.until,time+.15f);
    bool walking=(a.to-a.at).sqrMagnitude>.01f;
    if(walking)a.body.flipX=Vector3.Dot(cam.transform.right,a.to-a.at)<0;
    var nextPos=Vector3.MoveTowards(a.at,a.to,Time.deltaTime*(dist<7?4.6f:1.35f));
    if(NavMesh.SamplePosition(nextPos,out var ground,.7f,NavMesh.AllAreas))a.at=ground.position;
    float hop=walking?Mathf.Abs(Mathf.Sin(time*9))*(a.kind==1?.24f:.055f):0;
    a.body.sprite=frames[a.kind*3+(walking?1+((int)(time*8)%2):0)];
    obj.position=a.at+Vector3.up*(walking&&a.kind==2?1.35f+hop:hop);
   }
   if(parcel&&porter){
    parcel.enabled=!Night&&porter.CompletedStops%2==0;
    parcel.transform.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
    parcel.transform.position=porter.Body.bounds.center-cam.transform.forward*.15f+Vector3.up*(-.19f+.024f*Mathf.Sin(porter.AnimationPhase*6.28f));
   }
   if(sceneProp)sceneProp.transform.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
  }
 }
}
