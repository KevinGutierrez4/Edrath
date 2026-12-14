using System.Collections.Generic;
using Edrath.ArtTests;
using Edrath.Character;
using Edrath.Exploration;
using Edrath.Veldrath;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Xalkora
{
    // World-built, volumetric props and signals. No screen overlay, camera mutation or damage owner.
    public sealed class XalkoraMechanismArt:MonoBehaviour
    {
        sealed class Piece{public XalkoraDungeonDirector.Node Node;public Transform Root,Pointer,Jaw;public Collider Gate;public NavMeshObstacle Obstacle;public Renderer Light;}
        XalkoraDungeonDirector director;readonly List<Piece> pieces=new List<Piece>();readonly List<Mesh> meshes=new List<Mesh>();Material bark,stone,resin,glow;Transform root;
        public static bool JawsOpen(int index)=>Mathf.Repeat(Time.time+index*1.1f,5)<3;
        public void Initialize(XalkoraDungeonDirector content)
        {
            director=content;bark=Surface("MechanismRootBark",0,new Color(.24f,.22f,.11f),.02f);stone=Surface("MechanismAncientStone",3,new Color(.25f,.29f,.19f),.005f);resin=Surface("MechanismLivingResin",1,new Color(.34f,.48f,.07f),.2f);glow=Surface("MechanismLuminousMycelium",2,new Color(.46f,.68f,.23f),.9f);
        }
        Material Surface(string name,int kind,Color color,float emission){var shader=Resources.Load<Shader>("Phase11/InteriorSurface");if(shader==null)throw new System.InvalidOperationException("Existing authored interior shader missing");var mat=new Material(shader){name=name};mat.SetColor("_BaseColor",color);mat.SetColor("_Accent",new Color(.48f,.78f,.22f));mat.SetFloat("_Kind",kind);mat.SetFloat("_Glow",emission);mat.SetFloat("_Wetness",kind==1?.65f:.3f);mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(kind==0?"Phase11/BarkDetail":"Phase11/TempleStone"));return mat;}
        public void Clear(){if(root!=null)Destroy(root.gameObject);foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);meshes.Clear();pieces.Clear();var go=new GameObject("XalkoraFunctionalOrganicProps");go.transform.SetParent(transform,false);root=go.transform;}
        public void Create(XalkoraDungeonDirector.Node n)
        {
            if(root==null)Clear();var go=new GameObject(n.Kind+"_"+n.Dungeon+"_"+n.Index+"_"+n.Value);go.transform.SetParent(root,false);go.transform.position=n.Point;n.Visual=go;var p=new Piece{Node=n,Root=go.transform};pieces.Add(p);
            if(n.Kind==XalkoraDungeonDirector.Interaction.Guide){var library=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");var entry=library.Entries[0];var body=go.AddComponent<SpriteRenderer>();body.sprite=entry.Art.Frame(0,0);body.sharedMaterial=FindAnyObjectByType<XalkoraFrontier>().World.Host.Arena.SpriteMaterial;go.transform.localScale=Vector3.one*entry.Scale;go.AddComponent<SpriteYBillboard>().Bind(FindAnyObjectByType<XalkoraFrontier>().World.Host.Arena.Binding.CameraRig.Output);return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.GuardianLoot){Coil(go.transform,2.1f,.35f,stone);Tube(go.transform,new[]{new Vector3(0,.2f,0),new Vector3(.2f,.8f,0),new Vector3(0,1.4f,0)},.25f,glow);Spores(go.transform,.8f);return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.Rest){Coil(go.transform,1.6f,.18f,stone);Coil(go.transform,.7f,.3f,bark);Spores(go.transform,.5f);return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.Bait){for(int i=0;i<7;i++){float a=i*2.4f;var top=new Vector3(Mathf.Sin(a)*.6f,.7f+i%3*.2f,Mathf.Cos(a)*.6f);Tube(go.transform,new[]{Vector3.zero,top*.6f,top},.1f,bark);Coil(go.transform,.17f,.11f,resin,top);}return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.Secret){Coil(go.transform,1,.23f,bark);Coil(go.transform,.55f,.23f,stone,Vector3.up*.25f);Spores(go.transform,.4f);return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.Valve){Coil(go.transform,.85f,.16f,stone);var swivel=new GameObject("OrientableLivingConduit");swivel.transform.SetParent(go.transform,false);p.Pointer=swivel.transform;Tube(p.Pointer,new[]{Vector3.up*.4f,new Vector3(0,.9f,.8f),new Vector3(0,.3f,2.7f)},.21f,resin);for(int j=0;j<3;j++){var at=Quaternion.Euler(0,j*120,0)*Vector3.forward*2.7f;Coil(go.transform,.6f,.15f,stone,at);Rune(go.transform,j,at+Vector3.up*.1f,.5f);}return;}
            if(n.Kind==XalkoraDungeonDirector.Interaction.PhysicalClue||n.Kind==XalkoraDungeonDirector.Interaction.DreamClue||n.Kind==XalkoraDungeonDirector.Interaction.Choice){Coil(go.transform,.8f,.16f,n.Kind==XalkoraDungeonDirector.Interaction.DreamClue?bark:stone);int symbol=n.Kind==XalkoraDungeonDirector.Interaction.Choice?n.Value:n.Kind==XalkoraDungeonDirector.Interaction.PhysicalClue?(n.Index+2)%3:n.Index;Rune(go.transform,symbol,Vector3.up*.2f,.9f);if(n.Kind==XalkoraDungeonDirector.Interaction.DreamClue)Spores(go.transform,1);return;}
            if(n.Dungeon==1){Coil(go.transform,1.25f,.3f,stone);Coil(go.transform,.8f,.3f,resin,Vector3.up*.5f);Rune(go.transform,(n.Index+1)%3,Vector3.up*.9f,.6f);for(int k=0;k<4;k++){float a=k*1.57f;Tube(go.transform,new[]{new Vector3(Mathf.Cos(a)*1.2f,0,Mathf.Sin(a)*1.2f),new Vector3(Mathf.Cos(a)*.9f,1.5f,Mathf.Sin(a)*.9f),Vector3.up*1.9f},.16f,bark);}Spores(go.transform,.65f);var collider=go.AddComponent<CapsuleCollider>();collider.radius=.7f;collider.height=1.8f;collider.center=Vector3.up*.9f;var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Capsule;obstacle.radius=.85f;obstacle.height=2;obstacle.center=collider.center;obstacle.carving=true;go.AddComponent<XalkoraAcidDeposit>().Initialize(director,n.Index);return;}
            if(n.Dungeon==2){Coil(go.transform,1,.2f,bark);Spores(go.transform,1.3f);return;}
            var moving=new GameObject(n.Dungeon==0?"PredatoryUpperJaw":"BraidedSealGrowth");moving.transform.SetParent(go.transform,false);p.Jaw=moving.transform;
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Tube(go.transform,new[]{side*1.6f,side*1.1f+Vector3.up*.8f,side*.5f+Vector3.up*.2f},.18f,bark);Tube(moving.transform,new[]{side*1.4f+Vector3.up*.5f,side*1.1f+Vector3.up*1.8f,side*.3f+Vector3.up*1.1f},.16f,bark);}
            Spores(go.transform,.7f);
            if(n.Dungeon==0)go.AddComponent<XalkoraMawHazard>().Initialize(n.Index);
            var gate=new GameObject("RetractingRootBarrier");gate.transform.SetParent(go.transform,false);gate.transform.localPosition=Vector3.forward*4;var tangent=XalkoraRoutes.Paths[n.Dungeon][n.Index+2]-XalkoraRoutes.Paths[n.Dungeon][n.Index];gate.transform.rotation=Quaternion.LookRotation(tangent);
            for(int j=0;j<5;j++)Tube(gate.transform,new[]{new Vector3(-3,.1f,j*.15f),new Vector3(-1,1.1f+j*.3f,.3f),new Vector3(1,1.3f+j*.3f,-.3f),new Vector3(3,.1f,j*.15f)},.17f,bark);
            var box=gate.AddComponent<BoxCollider>();box.center=Vector3.up*1.5f;box.size=new Vector3(6,3,1);p.Gate=box;p.Obstacle=gate.AddComponent<NavMeshObstacle>();p.Obstacle.shape=NavMeshObstacleShape.Box;p.Obstacle.center=box.center;p.Obstacle.size=box.size;p.Obstacle.carving=true;
        }
        void Rune(Transform parent,int symbol,Vector3 at,float scale)
        {
            if(symbol==0){var pts=new Vector3[30];for(int j=0;j<pts.Length;j++){float a=j*.35f,r=(.08f+j*.018f)*scale;pts[j]=at+new Vector3(Mathf.Cos(a)*r,.03f,Mathf.Sin(a)*r);}Tube(parent,pts,.045f,glow);}
            else for(int leaf=0;leaf<symbol+1;leaf++){float x=(leaf-symbol*.5f)*.4f*scale;Tube(parent,new[]{at+new Vector3(x,.03f,-.5f*scale),at+new Vector3(x+.16f*scale,.03f,0),at+new Vector3(x,.03f,.5f*scale)},.05f,glow);}
        }
        void Coil(Transform parent,float radius,float thickness,Material mat,Vector3 at=default){var pts=new Vector3[41];for(int i=0;i<pts.Length;i++){float a=i*Mathf.PI*2/40;pts[i]=at+new Vector3(Mathf.Cos(a)*radius,.13f+Mathf.Sin(a*3)*.03f,Mathf.Sin(a)*radius);}Tube(parent,pts,thickness,mat);}
        void Tube(Transform parent,Vector3[] points,float radius,Material mat)
        {
            const int sides=9;var vertices=new Vector3[points.Length*sides];var triangles=new int[(points.Length-1)*sides*6];
            for(int i=0;i<points.Length;i++){var tangent=points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)];var forward=tangent.sqrMagnitude>.0001f?tangent.normalized:Vector3.up;var axis=Vector3.Cross(forward,Mathf.Abs(forward.y)>.9f?Vector3.right:Vector3.up).normalized;var second=Vector3.Cross(forward,axis);for(int j=0;j<sides;j++){float a=j*Mathf.PI*2/sides;vertices[i*sides+j]=points[i]+(axis*Mathf.Cos(a)+second*Mathf.Sin(a))*radius*(1+.12f*Mathf.Sin(i*3+j));if(i==points.Length-1)continue;int t=(i*sides+j)*6,v=i*sides+j,w=i*sides+(j+1)%sides;triangles[t]=v;triangles[t+1]=v+sides;triangles[t+2]=w;triangles[t+3]=w;triangles[t+4]=v+sides;triangles[t+5]=w+sides;}}
            var mesh=new Mesh{name="SculptedOrganicTube"};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);var go=new GameObject("SculptedOrganicTube");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void Spores(Transform parent,float radius)
        {
            var go=new GameObject("LocalVolumetricSpores");go.transform.SetParent(parent,false);go.transform.localPosition=Vector3.up*.7f;var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.startLifetime=3;main.startSpeed=.2f;main.startSize=new ParticleSystem.MinMaxCurve(.05f,.13f);main.maxParticles=350;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius;var emission=ps.emission;emission.rateOverTime=10;var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=Resources.Load<Mesh>("EnemyAbilities/Debris3D");renderer.sharedMaterial=glow;ps.Play();
        }
        void Update()
        {
            var owner=FindAnyObjectByType<XalkoraFrontier>();if(owner==null||!owner.Inside)return;var state=owner.LiveState;
            foreach(var p in pieces){var n=p.Node;if(n.Kind==XalkoraDungeonDirector.Interaction.GuardianLoot){bool claimed=n.Dungeon==3?state.coreClaimed:owner.World.Host.Actor.Session.HasClaimed(XalkoraProgression.RewardId("guardian-loot",n.Dungeon));p.Root.gameObject.SetActive((state.bossMask&(1<<n.Dungeon))!=0&&!claimed);continue;}
                if(p.Pointer!=null)p.Pointer.localRotation=Quaternion.Euler(0,XalkoraProgression.Outlet(state,n.Index)*120,0);
                if(n.Kind!=XalkoraDungeonDirector.Interaction.Mechanism)continue;bool solved=(XalkoraRules.MechanismMask(state,n.Dungeon)&(1<<n.Index))!=0;
                if(p.Jaw!=null){float phase=Mathf.Repeat(Time.time+n.Index*1.1f,5);float jaw=phase<2.5f?-45:phase<3.25f?Mathf.Lerp(-45,0,(phase-2.5f)/.75f):phase<4.6f?0:Mathf.Lerp(0,-45,(phase-4.6f)/.4f);p.Jaw.localRotation=Quaternion.Euler(solved?-65:n.Dungeon==0?jaw:Mathf.Sin(Time.time*.6f)*4,0,0);}
                if(p.Gate!=null){p.Gate.enabled=!solved;p.Obstacle.enabled=!solved;p.Gate.transform.localScale=new Vector3(1,solved?.12f:1,1);}
            }
        }
        void OnDestroy(){foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);foreach(var mat in new[]{bark,stone,resin,glow})if(mat!=null)Destroy(mat);}
    }
}
