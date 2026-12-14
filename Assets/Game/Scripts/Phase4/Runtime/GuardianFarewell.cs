using UnityEngine;
using System.Collections.Generic;
namespace Edrath.Enemies {
 public sealed class GuardianFarewell:MonoBehaviour {
  static readonly string[] names={"vigia-corteza","viuda-musgosa","sepulturero-micelar","ciervo-mil-raices"};
  static readonly Color[] tints={new Color(1,.53f,.11f),new Color(.37f,1,.72f),new Color(.8f,.35f,1),new Color(1,.91f,.54f)};
  public static void Begin(EnemyActor actor){
   int k=System.Array.IndexOf(names,actor.Definition.Id.Replace("veldrath:",""));
   if(k<0||!actor.Definition.Id.StartsWith("veldrath:"))return;
   var body=actor.GetComponentInChildren<EnemyPresentation>()?.BodyRenderer;
   if(!body||!body.sprite)return;
   var go=new GameObject("Último aliento · "+names[k]);
   UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,actor.gameObject.scene);
   go.AddComponent<GuardianFarewell>().Init(body,k,actor.GetComponentInChildren<EnemyPresentation>().Direction);
  }
  int kind; float h,age; Transform ghost; SpriteRenderer image; Mesh mesh; Material silk,ash; Light pulse;
  readonly List<Vector3> verts=new(3600);readonly List<int> tris=new(6000);readonly List<Color> colors=new(3600);
  Texture2D sheet; Sprite[] poses;
  public int FrameIndex{get;private set;}=-1;
  void Init(SpriteRenderer original,int k,int direction){
   kind=k; h=Mathf.Max(original.bounds.size.y,1.5f);
   transform.position=original.bounds.center;transform.rotation=original.transform.rotation;
   image=new GameObject("Vestigio").AddComponent<SpriteRenderer>();ghost=image.transform;ghost.SetParent(transform,false);
   ghost.position=original.transform.position;ghost.localScale=original.transform.lossyScale;
   image.sprite=original.sprite;image.flipX=original.flipX;image.flipY=original.flipY;image.sortingOrder=original.sortingOrder;
   var shader=Resources.Load<Shader>("VeldrathFarewell");
   ash=new Material(shader);silk=new Material(shader);silk.SetFloat("_Silk",1);
   ash.SetColor("_Glow",tints[k]);ash.SetFloat("_Form",k);image.sharedMaterial=ash;
   var resource=Resources.Load<TextAsset>("LastBreath/Breath"+k+"_"+direction);
   if(resource){
    sheet=new Texture2D(2,2,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
    if(sheet.LoadImage(resource.bytes,true)&&sheet.width==1344&&sheet.height==896){
     poses=new Sprite[24];
     for(int f=0;f<poses.Length;f++){
      var frame=Sprite.Create(sheet,new Rect(f%6*224,(3-f/6)*224,224,224),new Vector2(.5f,12f/224),original.sprite.pixelsPerUnit,0,SpriteMeshType.FullRect);
      frame.name=names[k]+"_death_dir"+direction+"_"+f;poses[f]=frame;
     }
     image.sprite=poses[0];FrameIndex=0;
    }
   }
   original.forceRenderingOff=true;
   mesh=new Mesh{name="Filamentos del último aliento"};mesh.MarkDynamic();
   gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;gameObject.AddComponent<MeshRenderer>().sharedMaterial=silk;
   pulse=gameObject.AddComponent<Light>();pulse.range=h*2.1f;pulse.color=tints[k];pulse.shadows=LightShadows.None;
  }
  void Thread(Vector3 a,Vector3 b,float width,Color col){
   var side=Vector3.Cross(b-a,Vector3.forward).normalized*width;
   int n=verts.Count;verts.Add((a-side)*h);verts.Add((a+side)*h);verts.Add((b+side*.24f)*h);verts.Add((b-side*.24f)*h);
   for(int i=0;i<4;i++)colors.Add(col);
   tris.Add(n);tris.Add(n+1);tris.Add(n+2);tris.Add(n);tris.Add(n+2);tris.Add(n+3);
  }
  void LateUpdate(){
   age+=Time.deltaTime;float t=age/3.35f;
   if(t>=1){Destroy(gameObject);return;}
   float burn=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.76f,t));
   if(poses!=null){
    int f=Mathf.Min(23,(int)(age*10.5f));
    if(f!=FrameIndex){image.sprite=poses[f];FrameIndex=f;}
    image.enabled=age<2.32f;
   }
   ash.SetFloat("_Burn",poses==null?burn:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f,.72f,t)));
   float beat=Mathf.Pow(Mathf.Sin(Mathf.PI*t),3);
   pulse.intensity=beat*3;
   verts.Clear();tris.Clear();colors.Clear();
   var c=tints[kind];c.a=Mathf.Min(1,t*8)*Mathf.Clamp01((1-t)*3);
   for(int i=0;i<18;i++){
    float angle=i*Mathf.PI/9;
    Vector3 spoke=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
    Vector3 Ring(float a,float r)=>new Vector3(Mathf.Cos(a)*r,-.46f+Mathf.Sin(a)*r*.18f,Mathf.Sin(a)*r);
    if(kind==0){
     // Splintering bark and crooked roots rise from the floor.
     var p=Ring(angle,.39f+t*.44f);
     for(int j=1;j<=6;j++){
      var q=p+new Vector3(.083f*Mathf.Sin(i*7+j*3+t*4),.22f*burn*(.8f+.35f*Mathf.Sin(i)),.04f);
      Thread(p,q,.024f*(1-j*.11f),c);if(j%2==0)Thread(p,q+spoke*.11f,.009f,c);p=q;
     }
    }else if(kind==1){
     float r=.67f*(1-burn)+.025f;
     Thread(spoke*r,spoke*(.96f+burn*.26f),.006f,c);
     for(int j=1;j<=4;j++){
      Vector3 other=Quaternion.Euler(0,0,20)*spoke;
      Thread(spoke*r*j/4,other*r*j/4,.005f,c);
     }
    }else if(kind==2){
     for(int j=0;j<4;j++){
      float r=(.24f+j*.14f)*(.7f+t);
      var a=Ring(angle,r)+Vector3.up*j*burn*.23f;
      var b=Ring(angle+Mathf.PI/9,r)+Vector3.up*j*burn*.23f;
      Thread(a,b,.011f,c);
     }
    }else if(i<2){
     float sign=i==0?1:-1;Vector3 p=Vector3.up*(.1f+burn*.28f);
     for(int j=1;j<=9;j++){
      Vector3 q=p+new Vector3(sign*.104f,.068f+.067f*Mathf.Cos(j*.7f),0)*Mathf.Min(1,t*5);
      Thread(p,q,.031f-j*.0025f,c);if(j%2==1)Thread(q,q+new Vector3(sign*.08f,.23f+j*.019f,0)*burn,.015f,c);p=q;
     }
    }
   }
   for(int n=0;n<148;n++){
    float a=n*2.39996f,u=Mathf.Clamp01((t-.002f*n)*1.48f),r=.13f+.004f*n;
    Vector3 p=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,.14f*Mathf.Sin(n));
    Vector3 drift=kind==0?new Vector3(p.x*1.4f,2.5f-3.1f*u,p.z):kind==1?-p*1.2f:kind==2?new Vector3(.21f*Mathf.Sin(a+u*7),1.32f,p.z):new Vector3(-p.x,1.65f+p.y,0);
    p+=drift*u;
    var glow=Color.Lerp(c,Color.white,n%4*.17f);glow.a=c.a*Mathf.Sin(Mathf.PI*u);
    float w=kind==2?.019f:.01f;
    Thread(p,p+(kind==2?Vector3.up:drift.normalized)*(kind==0?.09f:kind==3?.105f:.03f),w,glow);
   }
   mesh.Clear();for(int n=0;n<verts.Count;n++)verts[n]*=.76f;mesh.SetVertices(verts);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
  }
  void OnDestroy(){if(poses!=null)foreach(var sprite in poses)if(sprite)Destroy(sprite);if(sheet)Destroy(sheet);if(mesh)Destroy(mesh);if(ash)Destroy(ash);if(silk)Destroy(silk);}
 }
}