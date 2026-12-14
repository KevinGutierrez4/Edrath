using UnityEngine;
using UnityEngine.AI;
using Edrath.Exploration;
using Edrath.Enemies;

namespace Edrath.Veldrath
{
    public sealed class PilgrimWing : MonoBehaviour, ICampaignInteraction
    {
        VeldrathWorldDirector world;
        public PilgrimPlan Plan{get;private set;}
        public int Step{get;private set;}
        public bool Inside=>transform.position.x>200;
        public Vector3 Destination=>Plan.Goal(Step);
        Renderer[] marks;
        NavMeshPath path;
        LineRenderer thread;
        Vector3 origin;
        float nextRoute;
        int lastRoom=-1;
        readonly System.Collections.Generic.HashSet<int> visitedPatrols=new();
        void CheckPatrol(Vector3 here)
        {
            var arena=world.Host.Arena;
            if(!CanUse||!world.Canonical.AutomaticEncounters||arena.State!=ArenaState.Ready||
                world.Host.Actor.Session.VeldrathFact(Key+"done"))return;
            for(int i=0;i<4;i++){
                int room=i==0?1:Plan.stations[i-1];
                if(visitedPatrols.Contains(room)||i>0&&Step>=i)continue;
                var center=Plan.Room(room);
                if(Vector3.Distance(here,center)>9f)continue;
                var waves=arena.Waves;
                var team=new System.Collections.Generic.List<EnemySpawn>();
                var away=Vector3.ProjectOnPlane(center-here,Vector3.up).normalized;
                if(away.sqrMagnitude<.1f)away=Vector3.forward;
                var side=Vector3.Cross(Vector3.up,away);
                int count=i==0?1:i==3?3:2;
                for(int k=0;k<count;k++){
                    var line=waves[(i+k)%2].Enemies;
                    var src=line[(i/2+k)%line.Length];
                    if(i==0)src=waves[0].Enemies[0];
                    Vector3 pos=center+away*2.4f+side*((k-(count-1)*.5f)*2.4f);
                    pos.y=Plan.Height(pos.z);
                    if(!NavMesh.SamplePosition(pos,out var hit,1.8f,NavMesh.AllAreas))continue;
                    if(!NavMesh.SamplePosition(here,out var playerSpot,2f,NavMesh.AllAreas))continue;
                    var route=new NavMeshPath();
                    if(!NavMesh.CalculatePath(hit.position,playerSpot.position,NavMesh.AllAreas,route)||route.status!=NavMeshPathStatus.PathComplete)continue;
                    team.Add(new EnemySpawn{Role=src.Role,DefinitionId=src.DefinitionId,Position=hit.position,Yaw=Quaternion.LookRotation(-away).eulerAngles.y});
                }
                if(team.Count>0&&arena.StartPatrol(new ArenaWave{Label=Plan.titles[room],Enemies=team.ToArray()},room))
                    visitedPatrols.Add(room);
                return;
            }
        }
        string Key=>"pilgrim."+Plan.dungeon+".";
        static readonly string[] Verbs={"","Leer la inscripción","Escuchar el eco","Abrir el respiradero","Restituir el recuerdo"};
        bool CanUse=>world!=null&&world.Ready&&Time.timeScale>0&&!world.Host.Panel.IsOpen&&
            !world.Host.Arena.Player.InputSuspended&&world.Host.Arena.PlayerVitals.Alive&&world.Host.Arena.State!=ArenaState.Fighting;
        bool Near(Vector3 p)=>Vector3.Distance(transform.position,p)<2.45f;
        Vector3 SideDoor=>new Vector3(5,0,1);
        public string Prompt{
            get{
                if(!CanUse)return null;
                while(Inside&&Step<3&&world.Host.Actor.Session.VeldrathFact(Key+Step)){marks[Step].enabled=false;Step++;marks[Step].enabled=true;nextRoute=0;}
                if(!Inside)return Vector3.Distance(transform.position,SideDoor)<1.65f?"Recorrer "+Plan.titles[0]:null;
                if(Near(Destination))return Step==3?"Pasar al recinto interior":Verbs[Plan.dungeon]+" · "+(Step+1)+"/3";
                if(Near(Plan.Room(0)))return "Atajo al recinto interior";
                return null;
            }
        }
        public string RegionHeading=>null;
        public void Bind(VeldrathWorldDirector director,PilgrimPlan plan,Renderer[] symbols){
            world=director;Plan=plan;marks=symbols;
            var bag=world.Host.Actor.Session;
            origin=transform.position;
            if(origin.x>30||origin.z>15)origin=new Vector3(0,.1f,3);
            path=new NavMeshPath();
            thread=new GameObject("Senda de savia").AddComponent<LineRenderer>();
            thread.transform.SetParent(marks[0].transform.parent,false);
            thread.useWorldSpace=true;thread.sharedMaterial=marks[0].sharedMaterial;
            thread.startWidth=.135f;thread.endWidth=.04f;thread.positionCount=0;
            var color=new[]{Color.white,new Color(1,.48f,.08f),new Color(.46f,.82f,.13f),new Color(.68f,.23f,.95f),new Color(.16f,.81f,.88f)}[plan.dungeon];
            thread.startColor=thread.endColor=color;
            foreach(var r in marks)r.enabled=false;
            if(bag.VeldrathFact(Key+"entry")&&!bag.VeldrathFact(Key+"done")&&world.Canonical.Completed==0)Begin();
        }
        void Jump(Vector3 pos){
            world.Host.Arena.Player.Teleport(pos+Vector3.up*.085f,Quaternion.identity);
            world.Host.Arena.Binding.CameraRig.SnapToTarget();
            nextRoute=0;
        }
        void Begin(){
            Step=0;lastRoom=-1;
            var bag=world.Host.Actor.Session;
            while(Step<3&&bag.VeldrathFact(Key+Step))Step++;
            Jump(Plan.Room(0));marks[Step].enabled=true;
        }
        public bool TryInteract(){
            if(Prompt==null)return false;
            if(!Inside){origin=transform.position;Begin();return true;}
            marks[Step].enabled=false;
            if(Near(Destination)){
                var session=world.Host.Actor.Session;
                if(Step<3){
                    session.RecordVeldrathFact(Key+Step);Step++;marks[Step].enabled=true;
                    nextRoute=0;world.SetNotice(Step+" / 3 · "+Plan.titles[Plan.stations[Step]]);return true;
                }
                session.RecordVeldrathFact(Key+"done");
            }
            thread.positionCount=0;Jump(origin);return true;
        }
        void LateUpdate(){
            if(world==null||!world.Ready||!Inside||Time.timeScale<=0||Time.time<nextRoute)return;
            nextRoute=Time.time+.26f;
            var here=transform.position;CheckPatrol(here);
            for(int i=0;i<Plan.rooms.Count;i++)if(i!=lastRoom&&Vector3.Distance(here,Plan.Room(i))<5){
                lastRoom=i;world.SetNotice(Plan.titles[i]+" · "+Step+"/3");break;
            }
            thread.positionCount=0;
            if(!NavMesh.SamplePosition(here,out var start,2,NavMesh.AllAreas)||
               !NavMesh.CalculatePath(start.position,Destination,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return;
            var corners=path.corners;
            float distance=0;
            for(int k=1;k<corners.Length&&distance<14;k++){
                var a=corners[k-1];var b=corners[k];float length=Vector3.Distance(a,b);
                for(float s=0;s<length&&distance<14;s+=.44f,distance+=.44f){
                    if(distance<1.65f)continue;
                    var p=Vector3.MoveTowards(a,b,s);
                    p.y=Plan.Height(p.z)+.17f;
                    int j=thread.positionCount;thread.positionCount=j+1;thread.SetPosition(j,p);
                }
            }
        }
    }
}