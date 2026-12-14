using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static UnityEngine.Mathf;

namespace Edrath.Veldrath
{
 public sealed partial class DungeonCompositionPresentation
 {
    public PilgrimWing Wing{get;private set;}
    NavMeshData annexData;
    NavMeshDataInstance annexHandle;
    Material masonry;
    void ClosePassages(){
        if(Wing!=null)Destroy(Wing);
        if(annexHandle.valid)annexHandle.Remove();
        if(annexData)Destroy(annexData);
        if(masonry)Destroy(masonry);
    }
    void BuildPassages(Chamber hall){
        var plan=new PilgrimPlan(Dungeon);
        masonry=new Material(Resources.Load<Shader>("PilgrimMasonry"));
        masonry.SetFloat("_Region",Dungeon);
        var floor=hall.Shell(plan,masonry);
        var source=new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=floor,transform=Matrix4x4.identity};
        var settings=NavMesh.GetSettingsByIndex(0);
        var bounds=floor.bounds; bounds.Expand(10);
        var sources=new List<NavMeshBuildSource>{source};
        var markers=hall.Landmarks(plan);
        Physics.SyncTransforms();
        hall.AddObstacles(sources);
        annexData=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
        if(!annexData){Debug.LogError("Pilgrim wing navigation missing");return;}
        annexHandle=NavMesh.AddNavMeshData(annexData);
        
        Physics.SyncTransforms();
        Wing=world.Host.Actor.gameObject.AddComponent<PilgrimWing>();
        Wing.Bind(world,plan,markers);
    }

    sealed partial class Chamber{
        public void NamePassage(Chamber source){root.name="Peregrinación";stock=source.stock;}
        void Quad(Vector3 a,Vector3 b,Vector3 h,Vector3 q,Color col){
            int index=v.Count;
            v.Add(a);v.Add(b);v.Add(h);v.Add(q);
            for(int i=0;i<4;i++)c.Add(col);
            tri.Add(index);tri.Add(index+1);tri.Add(index+2);tri.Add(index);tri.Add(index+2);tri.Add(index+3);
        }
        Mesh Structure(string title,Material material,bool solid){
            Flush(title);
            var renderer=pieces[pieces.Count-1];pieces.RemoveAt(pieces.Count-1);
            renderer.sharedMaterial=material;
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            mesh.RecalculateNormals();
            if(solid)renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            return mesh;
        }
        // Exterior earth skin. Shared corner elevations keep adjacent banks joined.
        void Bank(Vector3 a,Vector3 b,Vector3 normal){
            float Ridge(Vector3 v)=>1.05f+1.14f*PerlinNoise(v.x*.31f,v.z*.27f);
            Vector3 Mid(Vector3 v)=>v+U*Ridge(v);
            Vector3 Last(Vector3 v)=>v+U*.15f+normal*1.5f;
            var prev=a;
            for(int k=1;k<=6;k++){
                var cur=Vector3.Lerp(a,b,k/6f);
                var low=cur-normal*(.24f+.36f*Sin(k*PI/6));
                var last=prev-normal*(.24f+.36f*Sin((k-1)*PI/6));
                Quad(last-U*.13f,low-U*.13f,Mid(cur),Mid(prev),Color.white);
                Quad(Mid(prev),Mid(cur),Last(cur),Last(prev),Color.white);
                prev=cur;
            }
        }
        public void AddObstacles(List<NavMeshBuildSource> sources){
            foreach(var solid in root.GetComponentsInChildren<MeshCollider>()){
                if(!solid.name.EndsWith(" · legado")||!solid.sharedMesh)continue;
                // Baked physics works on non-readable meshes. Runtime navigation needs
                // simple footprints instead, excluding tree crowns and overhead masonry.
                var b=solid.bounds;
                if(b.size.y<.2f||solid.name.StartsWith("FLP_21_MossRock"))continue;
                float width=Min(b.size.x,1.35f),depth=Min(b.size.z,1.35f);
                var center=new Vector3(b.center.x,b.min.y+.8f,b.center.z);
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(width,2,depth),transform=Matrix4x4.Translate(center),area=1});
            }
            foreach(var post in root.GetComponentsInChildren<CapsuleCollider>()){
                if(post.name!="Farol de paso")continue;
                sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=new Vector3(.32f,1.94f,.32f),transform=post.transform.localToWorldMatrix,area=1});
            }
        }
        void Lantern(Vector3 foot,Vector3 side){
            var post=new GameObject("Farol de paso").AddComponent<CapsuleCollider>();
            post.transform.SetParent(root,false);
            post.transform.position=foot+U*.94f;
            post.radius=.16f;post.height=1.94f;
            var p=foot+U*1.86f;
            Tube(wood,.17f,.12f,foot-U*.1f,p);
            Tube(bone,.07f,.18f,p-U*.28f,p-U*.19f);
            Tube(light,.125f,.07f,p-U*.17f,p+U*.12f);
            Tube(light,.07f,.006f,p+U*.12f,p+U*.25f);
            for(int s=-1;s<=1;s+=2)
                Tube(wood,.042f,.014f,p-U*.27f,p+side*.22f*s,p+U*.32f+side*.08f*s);
            for(int i=0;i<9;i++){
                var a=p+side*R(-.32f,.32f)+U*R(.24f,1.14f);
                Tube(light,.014f,.001f,a,a+U*.052f);
            }
        }
        void Vault(Vector3 p,Vector3 axis,float half,float rise){
            var front=Vector3.Cross(U,axis);
            for(int s=-1;s<=1;s+=2){
                var head=p+axis*s*(half+.28f);
                var foot=head-U*(d==4?7.24f:d==3?3.05f:4.48f);
                for(int i=0;i<8;i++){
                    var a=Vector3.Lerp(foot,head,i/8f);
                    var b=Vector3.Lerp(foot,head,(i+1)/8f);
                    float width=i==7||i==0?.52f:.32f;
                    var x=axis*width;var z=front*width;
                    Quad(a-x-z,a+x-z,b+x-z,b-x-z,Color.white);
                    Quad(a+x-z,a+x+z,b+x+z,b+x-z,Color.white);
                    Quad(a-x+z,a+x+z,b+x+z,b-x+z,Color.white);
                    Quad(a-x-z,a-x+z,b-x+z,b-x-z,Color.white);
                    Quad(b-x-z,b+x-z,b+x+z,b-x+z,Color.white);
                    Quad(a-x-z,a+x-z,a+x+z,a-x+z,Color.white);
                }
            }
            for(int i=0;i<15;i++){
                float a=i*PI/15+.006f,b=(i+1)*PI/15-.006f;
                Vector3 At(float t,float h)=>p+axis*(Cos(t)*(half+h))+U*(Sin(t)*(rise+h));
                var q=At(a,0);var r=At(b,0);var l=At(a,.58f);var m=At(b,.58f);
                var n=front*(i==7?.55f:.34f);
                Quad(q+n,r+n,m+n,l+n,Color.white);
                Quad(q-n,r-n,m-n,l-n,Color.white);
                Quad(q-n,q+n,r+n,r-n,Color.white);
                Quad(l-n,l+n,m+n,m-n,Color.white);
                Quad(q-n,q+n,l+n,l-n,Color.white);
                Quad(r-n,r+n,m+n,m-n,Color.white);
            }
        }
        public Mesh Shell(PilgrimPlan map,Material material){
            var dirs=new[]{Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down};
            Vector3 Corner(Vector3 p,float x,float z){
                var b=p+X*x+Z*z;b.y=map.Height(b.z);return b;
            }
            foreach(var cell in map.tiles){
                var p=map.At(cell);
                Quad(Corner(p,-2,-2),Corner(p,-2,2),Corner(p,2,2),Corner(p,2,-2),Color.white);
            }
            var floor=Structure("Solado de peregrinación",material,true);
            float roof=d==4?16:d==3?6:9;
            foreach(var cell in map.tiles){
                var p=map.At(cell);
                if(d!=2)
                    Quad(Corner(p,-2,2)+U*roof,Corner(p,-2,-2)+U*roof,Corner(p,2,-2)+U*roof,Corner(p,2,2)+U*roof,Color.gray);
                foreach(var dir in dirs){
                    if(map.tiles.Contains(cell+dir))continue;
                    var a=Corner(p,2*(dir.x-dir.y),2*(dir.y+dir.x));
                    var b=Corner(p,2*(dir.x+dir.y),2*(dir.y-dir.x));
                    float h=d==2?.94f:roof;
                    // Face the interior. Raised curb also prevents walking off the causeway.
                    Quad(b,a,a+U*h,b+U*h,Color.white);
                    Quad(a,b,b+U*h,a+U*h,Color.white);
                }
            }
            Structure("Muros y bóvedas",material,true);

            if(d==2||d==1){
                float y=d==2?-.38f:-8f;
                Quad(new Vector3(160,y,-100),new Vector3(160,y,300),new Vector3(490,y,300),new Vector3(490,y,-100),Color.gray);
            }
            if(d==2){
                foreach(var cell in map.tiles){
                    var p=map.At(cell);
                    foreach(var dir in dirs){
                        if(map.tiles.Contains(cell+dir))continue;
                        Bank(Corner(p,2*(dir.x-dir.y),2*(dir.y+dir.x)),Corner(p,2*(dir.x+dir.y),2*(dir.y-dir.x)),X*dir.x+Z*dir.y);
                    }
                }
            }else{
                for(int i=0;i<map.rooms.Count;i++){
                    var p=map.Room(i);
                    if(d==1&&i!=7&&i!=4)Vault(p+U*4.24f,X,4.64f,3.1f);
                    if(d==3&&i%2==0)Vault(p+U*2.7f,X,4.12f,2.95f);
                    if(d==4)for(int j=-1;j<=1;j++)Vault(p+U*7+Z*j*3.2f,X,6,7.3f);
                }
            }
            Structure("Fábrica y taludes",material,false);
            int idx=0;
            foreach(var cell in map.tiles){
                foreach(var dir in dirs){
                    if(map.tiles.Contains(cell+dir))continue;
                    var normal=X*dir.x+Z*dir.y;
                    var p=map.At(cell)+normal*2;
                    p.y=map.Height(p.z);
                    float yaw=Atan2(normal.x,normal.z)*Rad2Deg;
                    var side=Vector3.Cross(normal,U);
                    if(d==2){
                        if(idx%3==0)Relic(idx%2==0?"05_TwistedDeadTree":"Reused_TreeBroad",p+normal*2-U*.5f,R(7,13),R(0,360));
                        else Relic("01_RootBankStraight",p+normal*.38f-U*.23f,R(2,3.6f),yaw);
                        for(int k=0;k<6;k++){
                            var a=p+side*R(-2,2)-normal*R(0,.45f);
                            Tube(moss,.08f,.004f,a-U*.28f,a+U*R(.28f,1.6f)-normal*.35f);
                        }
                    }else if(d==3){
                        if(idx%3==0)Relic("07_BurialNiches",p-U*.37f,4.3f,yaw+90);
                        if(idx%7==0)Colony(p-normal*.24f,.72f);
                        if(idx%4==0)Tendril(p-U*.2f,p+U*6.4f,.34f,.32f,wood);
                    }else{
                        bool bridge=d==1&&cell.y>=16&&cell.y<=24;
                        if(bridge){
                            Relic("FLP_21_MossRock",p+normal*4-U*6,6,yaw);
                            Tube(wood,.22f,.22f,p-U*.1f,p+U*1.7f);
                            Tube(wood,.14f,.14f,p-side*2+U*1.1f,p+side*2+U*1.1f);
                        }else if(idx%2==0){
                            Relic(d==1?"FLP_13_Column":"16_RootColumn",p+normal*.38f,d==1?5.4f:7.6f,yaw);
                            var top=p+U*(d==1?4.7f:6.2f);
                            Tendril(top,top-normal*4+U*(d==1?4.6f:10),.5f,.85f,wood);
                        }else if(idx%5==0)Relic(d==1?"FLP_07_RuinWindow":"17_BotanicalRelief",p+normal*.13f,3.6f,yaw);
                    }
                    if(idx%5==2)Lantern(p-normal*.51f,side);
                    if(idx++%8==0)Flush("Orla del muro");
                }
            }
            Flush("Orla del muro");
            return floor;
        }
        public Renderer[] Landmarks(PilgrimPlan map){
            var beacons=new Renderer[4];
            for(int i=0;i<map.rooms.Count;i++){
                var p=map.Room(i);
                int step=System.Array.IndexOf(map.stations,i);
                if(d==2){
                    var edge=p+X*4;
                    Relic("05_TwistedDeadTree",edge,9f,R(0,360));
                    if(i%2==1)Loom(edge+U*4.4f,2);
                    Tendril(edge+U*3,p-X*4+U*6,.33f,.8f,wood);
                }else if(d==3){
                    for(int s=-1;s<=1;s+=2){
                        var q=p+X*s*4.1f;
                        Relic(i%2==0?"08_OpenSarcophagus":"12_CollapsedNiche",q-U*.22f,1.53f,s*15);
                        Tendril(q+U*6,p+U*4.5f,.42f,s*.75f,wood);
                    }
                }else{
                    for(int s=-1;s<=1;s+=2){
                        var q=p+X*s*(d==4?6:4.6f);
                        Relic(d==4?"16_RootColumn":"FLP_08_RuinedPillars",q,d==4?9:4.4f);
                        if(d==4){
                            Tube(bone,.4f,.3f,q+U*7,q+U*10,p+U*13);
                            for(int k=0;k<6;k++)Tube(light,.035f,.012f,q+U*10+Z*k*.22f,q+U*(6+Sin(k))+Z*k*.22f);
                        }
                    }
                    if(d==1&&i%2==0)Rib(p,4.5f);
                }
                Motes(p,3);Flush("Memoria de "+map.titles[i]);
                if(step<0)continue;
                for(int n=0;n<16;n++){
                    float a=n*PI/8;
                    var ray=X*Cos(a)+Z*Sin(a);
                    Tube(light,.06f,.012f,p+ray*1.3f+U*.11f,p+ray*.88f+U*.14f);
                }
                Seal(p+U*1.6f,.72f);
                for(int n=0;n<=step;n++)Tube(light,.1f,.003f,p+U*2.7f+X*(n-step*.5f)*.35f,p+U*3.12f+X*(n-step*.5f)*.35f);
                Flush("Signo de paso "+step);
                beacons[step]=pieces[pieces.Count-1];pieces.RemoveAt(pieces.Count-1);
            }
            return beacons;
        }
    }
 }
}