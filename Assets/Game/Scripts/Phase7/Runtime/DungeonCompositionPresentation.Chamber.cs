using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Edrath.Veldrath
{
 public sealed partial class DungeonCompositionPresentation
 {
    // Replayable, session-local post-victory route. No economy or persistence authority.
    Renderer[] echoes;
    Light secretLamp;
    int nextEcho;
    float elapsed,best,resetAt;
    bool introShown;
    public int EchoCount=>nextEcho;
    public Vector3 EchoPoint(int index)=>echoes[index].transform.position;
    void TickEchoes(){
        var host=world.Host;
        bool open=world.Canonical!=null&&world.Canonical.CompletedDungeonExitAvailable&&
            host.Arena.State!=Edrath.Enemies.ArenaState.Fighting&&host.Arena.PlayerVitals.Alive;
        if(!open){
            if(nextEcho!=0)nextEcho=0;
            foreach(var e in echoes)if(e.enabled)e.enabled=false;
            return;
        }
        if(Time.timeScale<=0||host.Panel.IsOpen||host.Arena.Player.InputSuspended)return;
        if(nextEcho==3){
            if(Time.time<resetAt)return;
            nextEcho=0;
        }
        if(nextEcho>0){
            elapsed+=Time.deltaTime;
            if(elapsed>=12){nextEcho=0;world.SetNotice("El eco se desvaneció. Volvé a la primera runa para reintentar.");}
        }
        var delta=host.Actor.transform.position-EchoPoint(nextEcho);
        if(nextEcho==0&&!introShown&&delta.sqrMagnitude<16){
            world.SetNotice("Desafío opcional · atravesá las tres runas en 12 segundos.");
            introShown=true;
        }
        if(delta.sqrMagnitude<1.35f*1.35f){
            if(nextEcho==0)elapsed=0;
            nextEcho++;
            if(nextEcho==3){
                best=best<=0?elapsed:Min(best,elapsed);
                resetAt=Time.time+4;
                world.SetNotice($"Tres ecos · {elapsed:0.0} s · Mejor en esta visita {best:0.0} s");
            }else world.SetNotice($"Ecos {nextEcho}/3 · seguí la luz · {12-elapsed:0.0} s");
        }
        for(int n=0;n<3;n++)echoes[n].enabled=nextEcho==3||n==nextEcho;
    }

    Transform[] blossoms;
    Renderer clue;
    float season;
    void Respond(float wake){
        var state=world.Canonical;
        if(clue!=null&&state!=null){
            var region=state.Facts.Regional;
            bool reveal=region!=null&&(Dungeon==4?
                state.Completed>=2&&state.Facts.totemMask==7&&!region.sanctuaryMemoryRevealed:
                region.mechanismProgress[Dungeon-1]==3&&!state.LocalSecretRecovered);
            if(clue.enabled!=reveal)clue.enabled=reveal;
            secretLamp.enabled=reveal;
        }
        TickEchoes();
        if(season==wake)return;
        season=Edrath.UI.EdrathUiTheme.ReducedMotion?wake:MoveTowards(season,wake,Time.deltaTime*.72f);
        float extent=SmoothStep(0,1,season);
        foreach(var branch in blossoms){
            if(branch.gameObject.activeSelf!=(extent>.015f))branch.gameObject.SetActive(extent>.015f);
            branch.localScale=new Vector3(1,Max(.01f,extent),1);
            branch.localPosition=Vector3.up*(Dungeon==2?6.4f*(1-extent):0);
        }
    }

    Material relics;
    void WakeRelics(){
        if(!relics)return;
        float wake=0;
        foreach(var actor in world.Host.Arena.Actors)
            if(actor!=null && actor.Category==Edrath.Enemies.EnemyCategory.Boss && actor.Vitals.Alive && actor.Brain.Phase>=2)wake=1;
        Respond(wake);relics.SetFloat("_Wake",MoveTowards(relics.GetFloat("_Wake"),wake,Time.deltaTime*.75f));
        relics.SetFloat("_Clock",Edrath.UI.EdrathUiTheme.ReducedMotion?0:Time.time);
    }
    void DressChamber(){
        var shader=Resources.Load<Shader>("RelicCanopy");
        if(!shader||Dungeon<1||Dungeon>4)return;
        relics=new Material(shader);
        var hall=new Chamber(transform,relics,Dungeon);
        hall.Build();
        var shrine=Dungeon==4?world.Canonical.SanctuaryMemoryPosition:VeldrathDungeonDefinition.Load(Dungeon-1).SecretPosition;
        hall.Pilgrimage(shrine);
        echoes=hall.Circuit(world.Host.Arena.Waves[2].Enemies[0].Position);
        var lamp=new GameObject("Lumbre del secreto");
        lamp.transform.SetParent(transform,false);
        lamp.transform.position=shrine+Vector3.up*1.62f;
        secretLamp=lamp.AddComponent<Light>();secretLamp.enabled=false;
        secretLamp.type=LightType.Point;secretLamp.range=4.8f;secretLamp.intensity=3.8f;
        secretLamp.color=Dungeon==4?new Color(.4f,.85f,1):new Color(1,.75f,.36f);
        if(Dungeon==2){
            // The pre-existing canopy straddles the approach. Include it in camera cutaway.
            foreach(var go in gameObject.scene.GetRootGameObjects())
            foreach(var r in go.GetComponentsInChildren<MeshRenderer>())
                if(r.transform.parent!=null&&r.transform.parent.name=="03_RootCanopyArch"&&
                   (r.bounds.center-shrine).sqrMagnitude<80)hall.pieces.Add(r);
        }
        blossoms=hall.blooms.ToArray();clue=hall.whisper;clue.enabled=false;
        var passage=new Chamber(transform,relics,Dungeon);
        passage.NamePassage(hall);
        BuildPassages(passage);
        hall.pieces.AddRange(passage.pieces);
        Cutaway=Cutaway.Concat(hall.pieces).Distinct().ToArray();
    }

    sealed partial class Chamber{
        readonly Transform root;
        readonly Material mat;
        readonly int d;
        readonly System.Random rng;
        readonly List<Vector3> v=new();
        readonly List<Color> c=new();
        readonly List<int> tri=new();
        internal readonly List<Renderer> pieces=new();
        readonly CanonicalGeometryLifetime lifetime;
        float R(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        static readonly Vector3 U=Vector3.up,X=Vector3.right,Z=Vector3.forward;
        static Color Tint(int rgb,float glow=0){
            Color t=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            t=t.linear;t.a=glow;return t;
        }
        readonly Color wood=Tint(0x493525),moss=Tint(0x454e2b),bone=Tint(0xb9aa84);
        readonly Color light;
        public Chamber(Transform parent,Material material,int dungeon){
            root=new GameObject("Cámara del guardián").transform;root.SetParent(parent,false);
            lifetime=root.gameObject.AddComponent<CanonicalGeometryLifetime>();
            d=dungeon;mat=material;rng=new System.Random(d*1223);
            light=Tint(new[]{0,0xffaa39,0xbede85,0xa852d1,0x61e6ff}[d],1.2f);
        }
        void Flush(string name){
            if(v.Count==0)return;
            var m=new Mesh{name=name};
            if(v.Count>65534)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v);m.SetColors(c);m.SetTriangles(tri,0);m.RecalculateBounds();
            var b=m.bounds;b.Expand(1.2f);m.bounds=b;lifetime.Track(m);
            var node=new GameObject(name);node.transform.SetParent(root,false);
            node.AddComponent<MeshFilter>().sharedMesh=m;
            var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;pieces.Add(renderer);
            v.Clear();c.Clear();tri.Clear();
        }
        void Tube(Color color,float start,float end,params Vector3[] path){
            Vector3 side=Vector3.forward;
            const int sides=8;
            for(int j=0;j<path.Length;j++){
                var dir=(path[Min(j+1,path.Length-1)]-path[Max(j-1,0)]).normalized;
                if(Abs(Vector3.Dot(dir,side))>.97f)side=Abs(dir.y)<.8f?U:X;
                var across=Vector3.Cross(dir,side).normalized;side=Vector3.Cross(across,dir);
                float r=Lerp(start,end,(float)j/(path.Length-1));
                int index=v.Count;
                for(int k=0;k<sides;k++){
                    float a=k*2*PI/sides;
                    v.Add(path[j]+(side*Cos(a)+across*Sin(a))*r);c.Add(color);
                    if(j==0)continue;
                    int l=index+k,h=index+(k+1)%sides;
                    tri.Add(l);tri.Add(h);tri.Add(l-sides);tri.Add(h);tri.Add(h-sides);tri.Add(l-sides);
                }
            }
        }
        void Motes(Vector3 center,float width){
            Color col=light;col.a=5;
            for(int i=0;i<40;i++){
                var p=center+X*R(-width,width)+U*R(.6f,4.2f)+Z*R(-.7f,.7f);
                float s=R(.009f,.037f);
                Tube(col,s,.001f,p-U*s,p+U*s);
            }
        }
        Dictionary<string,MeshRenderer> stock;
        void Relic(string id,Vector3 foot,float height,float yaw=0){
            if(!stock.TryGetValue(id,out var source))return;
            var node=new GameObject(id+" · legado");node.transform.SetParent(root,false);
            node.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
            var r=node.AddComponent<MeshRenderer>();r.sharedMaterials=source.sharedMaterials;
            node.transform.rotation=Quaternion.Euler(0,yaw,0)*source.transform.rotation;
            node.transform.localScale=source.transform.lossyScale*(height/source.bounds.size.y);
            var b=r.bounds;node.transform.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
            // Static relics use their actual surface, leaving openings and branches traversable.
            if(node.GetComponent<MeshFilter>().sharedMesh!=null){
                var shape=node.AddComponent<MeshCollider>();shape.sharedMesh=node.GetComponent<MeshFilter>().sharedMesh;
            }
            pieces.Add(r);
        }
        void Tendril(Vector3 from,Vector3 to,float r,float bend,Color color){
            var path=new Vector3[14];var dir=(to-from).normalized;
            var n=Vector3.Cross(dir,Z).normalized;
            for(int j=0;j<14;j++){
                float t=j/13f;
                path[j]=Vector3.Lerp(from,to,t)+Sin(PI*t)*(n*(bend+Sin(t*11)*r*.53f)+Z*(r*Cos(t*14)));
            }
            Tube(color,r,.009f,path);
            if(r<.1f)return;
            for(int k=0;k<4;k++){
                var p=new Vector3[14];
                for(int j=0;j<14;j++){
                    float a=j*.48f+k*1.57f;
                    p[j]=path[j]+(n*Cos(a)+Z*Sin(a))*r*(1-j/14f);
                }
                Tube(k==0?moss:k==1?Tint(0x372b24):wood,r*.26f,.004f,p);
            }
            for(int i=3;i<10;i+=3)Tendril(path[i],path[i+3]+n*R(-1,1)-U*R(.3f,1),r*.13f,R(-.25f,.25f),moss);
        }
        void Crown(Vector3 p,float scale){
            for(int k=0;k<10;k++){
                float a=k*PI/5;
                var radial=new Vector3(Cos(a),0,Sin(a));
                var basePt=p+radial*scale*.86f;
                Tube(k%3==0?moss:wood,scale*.61f,scale*.25f,basePt-U*.2f,basePt+U*scale,p+U*3+radial*scale*.54f,p+U*5+radial*scale*.88f,p+U*8+radial*scale*2);
                Tendril(basePt+U*2,p+radial*scale*R(2,3.2f)-U*.12f,.38f,.38f,wood);
            }
            for(int k=-1;k<=1;k+=2)
                for(int j=0;j<7;j++)
                    Tendril(p+U*R(2.4f,5.5f),p+X*k*R(3,9)+U*R(5,8)-Z*R(.5f,2.5f),R(.29f,.65f),-k*R(.3f,1.7f),wood);
        }
        void Colony(Vector3 p,float scale){
            for(int i=0;i<13;i++){
                float h=scale*(i==0?2.7f:R(.3f,1.75f)),r=h*R(.29f,.56f);
                var q=p+X*R(-1.1f,1.1f)+Z*R(-.55f,.55f);
                var cap=q+U*h+X*R(-.38f,.38f);
                Tube(Tint(0x775c67),r*.2f,r*.08f,q-U*.26f,q+U*h*.35f+X*(.13f*h),cap-U*h*.3f,cap);
                Tube(light,r*.09f,r,cap-U*r*.25f,cap);
                Tube(Tint(0x3b223e),r,.71f*r,cap,cap+U*r*.39f);
                Tube(Tint(0x653650),r*.71f,.001f,cap+U*r*.39f,cap+U*r*.66f);
                for(int j=0;j<9;j++){
                    float a=j*PI*2/9;
                    var dir=new Vector3(Cos(a),0,Sin(a));
                    Tube(bone,r*.036f,.006f,cap-U*r*.25f,cap+dir*r);
                    var sp=cap+dir*r*.81f+U*r*.26f;
                    Tube(light,r*.052f,.003f,sp,sp+U*r*.09f);
                }
            }
            Motes(p,1.6f);Flush("Micelio y esporas");
        }
        void Loom(Vector3 p,float r,bool lateral=false){
            Color silk=Tint(0x798576,.09f);
            for(int j=0;j<13;j++){
                Vector3 Ray(float k){
                    float a=k*PI*2/13;
                    return (lateral?Z:X)*Cos(a)+U*Sin(a)+(lateral?X:Z)*.15f*Sin(3*a);
                }
                Tube(silk,.017f,.008f,p,p+Ray(j)*r*1.52f);
                for(int i=1;i<8;i++){
                    float t=r*i/8;
                    Tube(silk,.012f,.009f,p+Ray(j)*t,p+Ray(j+.5f)*t*.85f,p+Ray(j+1)*t);
                }
            }
            for(int k=0;k<4;k++){
                var q=p+(lateral?Z:X)*R(-2,2)-Z*.28f-U*R(.6f,1.9f);
                Tube(silk,.02f,.03f,q+U*4,q);
                Tube(silk,.015f,.28f,q,q-U*.62f);
                Tube(Tint(0x818c73),.28f,.01f,q-U*.62f,q-U*1.04f);
                for(int i=0;i<6;i++)Tube(silk,.02f,.013f,q-U*(.3f+i*.09f)-X*.19f,q-U*(.38f+i*.09f)-Z*.28f,q-U*(.46f+i*.09f)+X*.18f);
            }
            Motes(p-U*3,2);Flush("Velo de la Viuda");
        }
        void Seal(Vector3 p,float radius){
            for(int i=0;i<48;i++){
                Vector3 Arc(float j)=>p+radius*(X*Cos(PI*j/24)+U*Sin(PI*j/24));
                Tube(light,.025f,.025f,Arc(i),Arc(i+1));
                if(i%3==0)Tube(light,.053f,.002f,Arc(i),Vector3.LerpUnclamped(p,Arc(i),i%6==0?1.36f:1.18f));
            }
            Tube(light,.065f,.01f,p+U*radius*.76f,p+X*radius*.33f,p-U*radius*.76f,p-X*radius*.33f,p+U*radius*.76f);
        }
        internal readonly List<Transform> blooms=new();
        internal Renderer whisper;

        // Suspended ribs end above the player's head, never across an interactive gate.
        void Rib(Vector3 p,float half){
            for(int i=-1;i<=1;i+=2){
                var origin=p+X*i*half;
                for(int j=0;j<4;j++){
                    var a=origin+U*R(6.9f,7.8f)+Z*R(-.7f,.7f);
                    var b=p+U*R(4.4f,5.1f)+Z*R(-.55f,.55f)-X*i*.5f;
                    Tendril(a,b,R(.2f,.4f),i*R(.7f,1.55f),j==2?moss:wood);
                }
                for(int k=0;k<7;k++){
                    float x=R(.27f,.95f);
                    var a=p+X*i*half*x+U*7.8f+Z*R(-.4f,.4f);
                    var b=a-U*R(3.35f,4.45f);
                    Tube(d==2?bone:moss,.036f,.009f,a,b);
                    if(d==3){
                        var lip=b-U*R(.15f,.52f);
                        Tube(Tint(0x603653),.04f,.19f,b,lip);
                        Tube(light,.19f,.01f,lip,lip-U*.13f);
                    }else if(k%2==0){
                        Tube(light,.012f,.082f,b,b-U*.17f);
                        Tube(light,.082f,.001f,b-U*.17f,b-U*.26f);
                    }
                }
                Flush("Nervaduras del paso");
            }
            if(d==2){
                for(int i=-1;i<=1;i+=2){
                    var a=p+X*i*half;
                    Tendril(a-U*.1f,a+U*6.9f,.48f,.45f*i,wood);
                    Tendril(a+U*5,p+U*5.7f,.39f,-i*.85f,wood);
                    Flush("Pórtico vivo");
                }
            }
        }
        void Sanctuary(Vector3 p){
            // Open on both sides so the same routes remain viable after discovery.
            for(int i=-1;i<=1;i+=2){
                var foot=p+X*i*2.18f+Z*.85f;
                if(d==3)foot=p+Z*i*2.38f+X*1.26f;
                if(d==1)Relic("FLP_11_BrokenPillar",foot,2.55f,15*i);
                if(d==2)Relic("06_RootStump",foot,1.52f,55*i);
                if(d==3)Relic("07_BurialNiches",foot,2.45f,i*40);
                if(d==4)Relic("16_RootColumn",foot,4.1f);
                for(int k=0;k<5;k++){
                    var a=foot+X*R(-.32f,.32f)+Z*R(-.48f,.48f)-U*.18f;
                    var b=p+U*R(3.8f,4.6f)+(d==3?X*1.3f-Z*i*R(.4f,1.6f):Z*.88f-X*i*R(.4f,1.6f));
                    Tendril(a,b,R(.16f,.32f),-i*R(.78f,1.33f),k==3?moss:wood);
                }
                if(d==3)Colony(foot-Z*.42f,.53f);
                if(d==2)Loom(foot+U*2.7f,1.18f);
                for(int k=0;k<19;k++){
                    var a=foot+X*R(-.5f,.5f)+Z*R(-1.3f,.38f);
                    var b=a+U*R(.17f,.77f)+X*R(-.48f,.48f);
                    Tube(moss,.015f,.082f,a,Vector3.Lerp(a,b,.5f)+U*.1f);
                    Tube(Tint(0x83854a),.082f,.001f,Vector3.Lerp(a,b,.5f)+U*.1f,b);
                }
                Flush("Refugio lateral");
            }
            var lamp=p+U*2.98f+(d==3?X*.8f:Z*.65f);
            Tube(wood,.076f,.035f,lamp+U*1.22f,lamp);
            Flush("Raíz votiva");
            Seal(lamp,.55f);Motes(p+Z*.6f,1.35f);
            Flush("Eco disponible");
            whisper=pieces[pieces.Count-1];
        }

        void SecondSeason(Vector3 back){
            for(int i=-1;i<=1;i+=2){
                var p=back+X*i*(d==2?3.2f:5.1f)-Z*(d==4?4:2.65f);
                if(d==1){
                    // Amber breaks through the outer bark.
                    for(int j=0;j<17;j++){
                        var a=p+X*R(-1,1)+Z*R(-.6f,.6f);
                        var b=a+U*R(1.5f,5)+X*i*R(.25f,2.15f);
                        Tendril(a,b,R(.19f,.38f),R(-.75f,.75f),wood);
                        Tube(light,.085f,.001f,b-U*.08f,b+U*R(.24f,1.1f)+X*i*.28f);
                    }
                }else if(d==2){
                    for(int j=0;j<13;j++){
                        var a=p+X*R(-1.4f,1.4f)+U*6.4f+Z*R(-1,1);
                        var b=a-U*R(2,5.7f)+X*i*R(.1f,1.7f);
                        Tube(Tint(0xc0d7ac,.3f),.023f,.01f,a,b);
                        Tube(light,.01f,.155f,b,b-U*.29f);
                        Tube(moss,.155f,.01f,b-U*.29f,b-U*.52f);
                        Tube(Tint(0x9aac86,.23f),.015f,.009f,b,a+X*i*2.7f);
                    }
                }else if(d==3){
                    for(int j=0;j<25;j++){
                        var a=p+X*R(-1.35f,1.35f)+Z*R(-.7f,.7f);
                        var b=a+X*i*R(.2f,2.1f)+U*R(.75f,4.8f);
                        Tube(Tint(0x653057),.085f,.041f,a,Vector3.Lerp(a,b,.46f)-X*i*.45f,b);
                        Tube(light,.018f,.27f,b-U*.22f,b);
                        Tube(Tint(0x943d87,.16f),.27f,.002f,b,b+U*.41f);
                    }
                }else{
                    // The two antlers rise from the altar, with curved tines of unequal length.
                    var foot=p-X*i*2.25f+Z*.75f;
                    Vector3 Fork(float x,float y,float z=0)=>foot+X*i*x+U*y+Z*z;
                    Color jade=Tint(0x458278,.22f);
                    var spine=new[]{foot,Fork(.16f,.92f),Fork(-.13f,1.78f),Fork(.38f,2.47f),
                        Fork(1.45f,2.91f),Fork(2.08f,3.55f),Fork(2.27f,4.44f),Fork(2.11f,5.22f)};
                    Tube(jade,.33f,.008f,spine);
                    for(int k=2;k<=6;k++){
                        var a=spine[k];
                        var direction=X*i*(k%2==0?-1:1);
                        float span=k==3?1.85f:k==5?1.3f:.63f;
                        var fork=a+direction*span+U*(k==3?.14f:.53f)+Z*R(-.25f,.25f);
                        var tip=fork+direction*.22f+U*R(.59f,1.35f);
                        Tube(jade,.135f,.012f,a,fork,Vector3.Lerp(fork,tip,.48f)+direction*.15f,tip);
                        Tube(light,.038f,.001f,tip-U*.09f,tip+U*.49f-direction*.19f);
                        var tine=fork-direction*.12f+U*.48f;
                        Tube(light,.044f,.001f,fork,tine,tine+U*.32f-direction*.3f);
                    }
                    for(int k=0;k<3;k++)Motes(foot+U*k*.65f,1.28f);
                }
                Flush("Segunda estación");
                var branch=pieces[pieces.Count-1].transform;
                blooms.Add(branch);
                branch.gameObject.SetActive(false);
            }
        }
        internal Renderer[] Circuit(Vector3 spawn){
            var nodes=new Renderer[3];
            float side=d%2==1?-1:1;
            for(int n=0;n<3;n++){
                var pos=spawn+new Vector3(n==0?side*4:n==1?-side*4:0,0,n==0?-2:n==1?1:5);
                if(UnityEngine.AI.NavMesh.SamplePosition(pos,out var floor,1.5f,UnityEngine.AI.NavMesh.AllAreas))pos=floor.position;
                for(int k=0;k<24;k++){
                    Vector3 Edge(float step)=>new Vector3(Cos(step*PI/12),.065f,Sin(step*PI/12))*.91f;
                    if(k%6<5)Tube(light,.032f,.022f,Edge(k),Edge(k+1));
                }
                for(int k=0;k<12;k++){
                    float a=k*PI/6;
                    var radial=new Vector3(Cos(a),0,Sin(a));
                    Tube(light,.017f,.001f,radial*.83f+U*.09f,radial*.75f+U*(k%3==0?.8f:.32f));
                }
                for(int k=0;k<=n;k++){
                    var p=U*(1.45f+k*.43f);
                    Tube(light,.017f,.18f,p-U*.2f,p);
                    Tube(light,.18f,.001f,p,p+U*.2f);
                }
                Flush("Eco "+(n+1));
                var r=pieces[pieces.Count-1];r.transform.position=pos;r.enabled=false;
                pieces.RemoveAt(pieces.Count-1);nodes[n]=r;
            }
            return nodes;
        }

        internal void Pilgrimage(Vector3 shrine){
            var routes=d switch{
                1=>new[]{new Vector3(1,0,16),new Vector3(1,0,47),new Vector3(-1,0,76)},
                2=>new[]{new Vector3(0,0,17),new Vector3(16,0,49),new Vector3(12,0,80),new Vector3(12,0,113)},
                3=>new[]{new Vector3(0,0,24),new Vector3(0,0,54),new Vector3(0,0,82),new Vector3(0,0,109)},
                _=>new[]{new Vector3(0,0,19),new Vector3(0,0,32),new Vector3(0,0,53)}
            };
            foreach(var point in routes)Rib(point,d==2?5.6f:3.54f);
            Sanctuary(shrine);
        }

        public void Build(){
            root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            stock=root.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>())
              .Where(m=>m.name=="Model"&&m.transform.parent!=null&&m.bounds.size.y>.1f&&m.GetComponent<MeshFilter>()!=null)
              .GroupBy(m=>m.transform.parent.name).ToDictionary(g=>g.Key,g=>g.First());
            var back=new Vector3(d==2?16:0,0,new[]{0,105,141,136,77}[d]);
            if(d==4){
                Crown(back,1.7f);Flush("El árbol de los recuerdos");
                var heart=back+U*3.65f-Z*2.6f;
                Seal(heart,1.12f);
                for(int s=-1;s<=1;s+=2){
                    for(int i=0;i<5;i++){
                        float h=i*.43f;
                        var a=heart+X*s*(1.12f+h*.68f)+U*(h-.55f);
                        Tendril(heart-U*1.45f+Z*.33f,a,.19f,-s*.45f,wood);
                        Tube(light,.048f,.001f,a,a+U*.67f+X*s*.17f);
                    }
                }Motes(back-Z*3,3);Flush("Memoria del Núcleo");
            }
            for(int sign=-1;sign<=1;sign+=2){
                var side=sign*X;
                var q=back+side*(d==2?4:5.4f);
                switch(d){
                    case 1:
                        Relic("FLP_08_RuinedPillars",q+side*4,4.7f,sign*14);
                        Relic("FLP_13_Column",q,5.6f);
                        Relic("FLP_16_Runestone",q-Z*1.25f,2.3f);
                        Crown(q+side*2.2f,1.12f);
                        Seal(q+U*3.4f-Z*1.42f,.58f);
                        Motes(q-Z*1.7f,2);Flush("Columnas del lamento");
                        break;
                    case 2:
                        Relic("05_TwistedDeadTree",q+Z*1.9f,10,sign*33);
                        Loom(q-Z*1.4f+U*3.5f,3.25f);
                        break;
                    case 3:
                        for(int j=0;j<3;j++)Relic("07_BurialNiches",q+side*j*3.1f,R(3.8f,5.3f),90);
                        Relic("08_OpenSarcophagus",q+side*2-Z*1.6f,1.45f,sign*23);
                        Colony(q-Z*1.7f,1.18f);Colony(q+side*5-Z*1.8f,.69f);
                        break;
                    case 4:
                        Relic("16_RootColumn",q,6.9f);
                        Relic("Reused_Runestone",q-Z*1.2f,2);
                        Motes(q-Z,1.8f);Flush("Luces votivas");
                        break;
                }
                for(int j=0;j<3;j++){
                    var wall=back+side*(d==4?10.85f:13.32f)-Z*(5+j*6);
                    if(d==3){
                        Relic(j==1?"12_CollapsedNiche":"07_BurialNiches",wall,R(3.1f,4.9f));
                        Colony(wall-side*.85f,R(.46f,.88f));
                    }else if(d==2)Loom(wall+U*3.4f,2.2f,true);
                    else {
                        Relic("16_RootColumn",wall,5.8f);
                        var joint=wall-side*.61f+U*2.4f;
                        for(int k=0;k<5;k++)
                            Tendril(joint,wall+Z*R(-2,2)-side*R(.2f,1.35f)-U*.38f,.37f,R(-.4f,.4f),wood);
                        Tendril(joint,wall-side*5+U*7,.54f,-sign*.8f,wood);
                        Motes(wall-side,1);Flush("Contrafuertes");
                    }
                }
                // Ground the outer banks, keeping the middle and the exit clear.
                for(int j=0;j<5;j++){
                    var p=back+side*(d==4?10.35f:12.2f)-Z*(4+j*3.1f);
                    for(int k=0;k<6;k++){
                        var path=new Vector3[12];
                        float span=R(1.2f,4.8f),slope=R(-1.7f,1.7f);
                        for(int n=0;n<12;n++){
                            float t=n/11f;
                            path[n]=p-side*(span*t)+Z*(slope*t+.21f*Sin(12*t+k))+
                              U*(.02f+.06f*Sin(t*9+k)-.14f*t);
                        }
                        Tube(k%3==0?moss:wood,.14f,.01f,path);
                    }
                }
                Flush("Raíces rasantes");
            }
            SecondSeason(back);
            // Echo the final chamber in earlier rooms, above the passage.
            var halls=d switch{
                1=>new[]{new Vector3(0,0,29),new Vector3(0,0,63)},
                2=>new[]{new Vector3(0,0,12),new Vector3(24,0,62)},
                3=>new[]{new Vector3(0,0,12),new Vector3(-4,0,40),new Vector3(4,0,68),new Vector3(-4,0,96)},
                _=>new[]{new Vector3(0,0,13),new Vector3(0,0,36)}
            };
            foreach(var center in halls)foreach(int s in new[]{-1,1}){
                var top=center+X*s*5.7f+U*6.9f;
                if(d==2)Loom(top-U*1.5f,1.85f);
                else{
                    for(int i=0;i<6;i++){
                        var start=top+Z*R(-2,2)+U;
                        var end=top-X*s*R(1,5.4f)+Z*R(-2,2)-U*R(.2f,1);
                        Tendril(start,end,R(.15f,.38f),s*R(.38f,1.12f),wood);
                        Tube(light,.042f,.002f,end,end-U*R(.42f,1.12f));
                    }
                    Motes(top-U*4,1.8f);Flush("Raíces suspendidas");
                }
            }
        }
    }
 }
}
