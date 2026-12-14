using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public static class NivoriaSpatialRoutes
    {
        // Diagnostic driver only: observes a route and feeds the existing motor, never writes its transform.
        public static System.Collections.IEnumerator Traverse(Func<Vector3> position,Action<Vector2,float> step,Vector3 target,Action heartbeat=null){
            var path=new UnityEngine.AI.NavMeshPath();bool ready=false;int attempts=0;
            while(!ready&&attempts++<180){ready=UnityEngine.AI.NavMesh.SamplePosition(position(),out var a,2.5f,UnityEngine.AI.NavMesh.AllAreas)&&UnityEngine.AI.NavMesh.SamplePosition(target,out var b,2.5f,UnityEngine.AI.NavMesh.AllAreas)&&UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,UnityEngine.AI.NavMesh.AllAreas,path)&&path.status==UnityEngine.AI.NavMeshPathStatus.PathComplete;if(!ready)yield return null;}
            if(!ready)throw new InvalidOperationException("No complete navigation route: "+position()+" -> "+target);
            int ticks=0;foreach(var corner in path.corners){while(Vector3.ProjectOnPlane(corner-position(),Vector3.up).magnitude>.45f){if(++ticks>9000)throw new InvalidOperationException("Physical motor blocked: "+position()+" -> "+corner+" final "+target);var d=corner-position();step(new Vector2(d.x,d.z).normalized,1f/30);heartbeat?.Invoke();if(ticks%8==0)yield return null;}}
            if(Vector3.ProjectOnPlane(target-position(),Vector3.up).magnitude>2)throw new InvalidOperationException("Navigation ended away from requested point: "+position()+" -> "+target);
        }
        public static Vector3[] LocalRoute(int id,Vector3 from,Vector3 to){
            var origin=NivoriaFrontier.DungeonInteriorOrigin(id);var route=new UnityEngine.AI.NavMeshPath();
            if(!UnityEngine.AI.NavMesh.SamplePosition(origin+from,out var a,2.5f,UnityEngine.AI.NavMesh.AllAreas)||!UnityEngine.AI.NavMesh.SamplePosition(origin+to,out var b,2.5f,UnityEngine.AI.NavMesh.AllAreas)||!UnityEngine.AI.NavMesh.CalculatePath(a.position,b.position,UnityEngine.AI.NavMesh.AllAreas,route)||route.status!=UnityEngine.AI.NavMeshPathStatus.PathComplete)throw new InvalidOperationException("Incomplete authored dungeon route "+id+": "+from+" -> "+to);
            var result=new Vector3[route.corners.Length];for(int i=0;i<result.Length;i++)result[i]=route.corners[i]-origin;return result;
        }
    }
    // Authored room graph only. Campaign progression and rewards stay in NivoriaFrontier.
    public static class NivoriaSpatialPlans
    {
        [Serializable]public sealed class Catalogue{public int schema;public Plan[] plans;}
        [Serializable]public sealed class Node{public string key,label,shape,role;public Vector3 position;public float radiusX,radiusZ;}
        [Serializable]public sealed class Passage{public string a,b,kind;public int gate;public float width;}
        [Serializable]public sealed class Plan{
            public int id;public string name,style,entry,boss,cache;public string[] mechanisms;public Node[] rooms,wing;public Passage[] links,shortcuts;
            public Node Room(string key){foreach(var n in rooms)if(n.key==key)return n;throw new InvalidOperationException("Missing room "+key);}
            public float MinimumY{get{float y=0;foreach(var n in rooms)y=Mathf.Min(y,n.position.y);foreach(var n in wing)y=Mathf.Min(y,n.position.y);return y;}}
            public bool InBounds(Vector3 p){var min=new Vector3(float.MaxValue,MinimumY-5,float.MaxValue);var max=new Vector3(float.MinValue,40,float.MinValue);foreach(var n in AllRooms()){min.x=Mathf.Min(min.x,n.position.x-n.radiusX-8);max.x=Mathf.Max(max.x,n.position.x+n.radiusX+8);min.z=Mathf.Min(min.z,n.position.z-n.radiusZ-8);max.z=Mathf.Max(max.z,n.position.z+n.radiusZ+8);}return p.x>=min.x&&p.x<=max.x&&p.z>=min.z&&p.z<=max.z&&p.y>=min.y&&p.y<=max.y;}
            IEnumerable<Node> AllRooms(){foreach(var n in rooms)yield return n;foreach(var n in wing)yield return n;}
            public Passage BossPassage{get{foreach(var e in links)if(e.b==boss&&e.kind!="optional")return e;throw new InvalidOperationException("Missing boss passage");}}
        }
        static Catalogue cache;
        public static Plan Get(int id){if(cache==null){var asset=Resources.Load<TextAsset>("Nivoria/DungeonPlans/SpatialPlans_v2");if(asset==null)throw new InvalidOperationException("Spatial dungeon definitions missing");cache=JsonUtility.FromJson<Catalogue>(asset.text);Validate(cache);}foreach(var p in cache.plans)if(p.id==id)return p;throw new ArgumentOutOfRangeException(nameof(id));}
        public static void Validate(Catalogue c){
            if(c==null||c.schema!=2||c.plans==null||c.plans.Length!=4)throw new InvalidOperationException("Four authored plans required");
            var ids=new HashSet<int>();foreach(var p in c.plans){if(!ids.Add(p.id)||p.id<0||p.id>3||p.wing==null||p.wing.Length!=3||p.mechanisms==null||p.mechanisms.Length!=3)throw new InvalidOperationException("Invalid plan identities");var keys=new HashSet<string>();foreach(var n in p.rooms){if(!keys.Add(n.key)||n.radiusX<4||n.radiusZ<4)throw new InvalidOperationException("Invalid room metrics");}p.Room(p.entry);p.Room(p.boss);p.Room(p.cache);foreach(var k in p.mechanisms)p.Room(k);var reach=new HashSet<string>{p.entry};bool changed;do{changed=false;foreach(var edge in p.links){p.Room(edge.a);p.Room(edge.b);if(edge.width<6)throw new InvalidOperationException("Passage clearance");if(reach.Contains(edge.a))changed|=reach.Add(edge.b);if(reach.Contains(edge.b))changed|=reach.Add(edge.a);}}while(changed);if(reach.Count!=p.rooms.Length)throw new InvalidOperationException("Disconnected dungeon");}
        }
        public static Vector3 Mechanism(int id,int i)=>Get(id).Room(Get(id).mechanisms[i]).position+new Vector3(id==0?-5:0,.05f,-3);
        public static Vector3 Drain(int i)=>Get(0).Room(Get(0).mechanisms[i]).position+new Vector3(5,.05f,-3);
        public static Vector3 Entry(int id)=>Get(id).Room(Get(id).entry).position+Vector3.up*.05f;
        public static Vector3 Hearth(int id)=>Get(id).Room(Get(id).entry).position+new Vector3(-7,.05f,3);
        public static Vector3 Boss(int id)=>Get(id).Room(Get(id).boss).position+new Vector3(0,.05f,-4);
        public static Vector3 Reward(int id)=>Get(id).Room(Get(id).boss).position+new Vector3(0,.05f,5);
        public static Vector3 CachePoint(int id)=>Get(id).Room(Get(id).cache).position+new Vector3(8,.05f,3);
        public static Vector3 MirrorReceiver(int index){
            var plan=Get(1);var node=plan.Room(plan.mechanisms[index]);var choices=new[]{Vector3.back,Vector3.right,Vector3.left,Vector3.forward,new Vector3(-1,0,-1).normalized,new Vector3(1,0,-1).normalized,new Vector3(1,0,1).normalized,new Vector3(-1,0,1).normalized};
            foreach(var direction in choices){bool free=true;foreach(var edge in plan.links){Vector3 exit;if(edge.a==node.key)exit=plan.Room(edge.b).position-node.position;else if(edge.b==node.key)exit=plan.Room(edge.a).position-node.position;else continue;if(Vector3.Dot(direction,exit.normalized)>.85f){free=false;break;}}if(free)return node.position+direction*(BoundaryDistance(node,direction)-1.2f)+Vector3.up*2;}
            throw new InvalidOperationException("Mirror receiver needs a solid wall sector");
        }
        public static Vector3 Feature(int id){var p=Get(id);return id==1?p.Room("hub").position+Vector3.up*2.4f:p.Room(p.boss).position+(id==2?new Vector3(7.5f,0,5):new Vector3(0,0,10));}
        public static Vector3 LegacyPoint(int id,Vector3 old){
            var p=Get(id);if(id==0){if(old.z<10)return p.Room(p.entry).position+old-new Vector3(0,0,3);int slot=old.z<25?0:old.z<47?1:old.z<69?2:3;float z=slot==0?9:slot==1?38:slot==2?56:79;return p.Room(slot==3?p.boss:p.mechanisms[slot]).position+old-Vector3.forward*z;}
            int i=Mathf.Abs(old.z-12)<Mathf.Abs(old.z-40)?0:1;if(Mathf.Abs(old.z-76)<Mathf.Abs(old.z-(i==0?12:40)))i=2;return p.Room(i==2?p.boss:p.mechanisms[i]).position+old-Vector3.forward*(i==0?12:i==1?40:76);
        }
        public static Vector3 Gate(int id){var p=Get(id);var e=p.BossPassage;return(p.Room(e.a).position+p.Room(e.b).position)*.5f;}
        public static Vector3[] Polygon(Node n){
            int sides=n.shape=="round"?64:n.shape=="ice"?20:n.shape=="boat"?8:4;var result=new Vector3[sides];
            if(n.shape=="crypt"){result[0]=new Vector3(-n.radiusX,0,-n.radiusZ);result[1]=new Vector3(n.radiusX,0,-n.radiusZ);result[2]=new Vector3(n.radiusX,0,n.radiusZ);result[3]=new Vector3(-n.radiusX,0,n.radiusZ);return result;}
            if(n.shape=="boat"){var points=new[]{new Vector2(-.65f,-1),new Vector2(.65f,-1),new Vector2(1,-.6f),new Vector2(1,.6f),new Vector2(.65f,1),new Vector2(-.65f,1),new Vector2(-1,.6f),new Vector2(-1,-.6f)};for(int i=0;i<sides;i++)result[i]=new Vector3(points[i].x*n.radiusX,0,points[i].y*n.radiusZ);return result;}
            for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,noise=n.shape=="ice"?1+.08f*Mathf.Sin(i*2.1f+n.position.x*.1f):1;result[i]=new Vector3(Mathf.Cos(a)*n.radiusX*noise,0,Mathf.Sin(a)*n.radiusZ*noise);}return result;
        }
        public static bool WetFootprint(Vector3 point){
            var plan=Get(0);foreach(var n in plan.rooms){var q=point-n.position;var polygon=Polygon(n);bool inside=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){var a=polygon[i];var b=polygon[j];if((a.z>q.z)!=(b.z>q.z)&&q.x<(b.x-a.x)*(q.z-a.z)/(b.z-a.z)+a.x)inside=!inside;}if(inside)return true;}
            foreach(var edge in plan.links){var a=plan.Room(edge.a).position;var b=plan.Room(edge.b).position;var d=Vector3.ProjectOnPlane(b-a,Vector3.up);var q=Vector3.ProjectOnPlane(point-a,Vector3.up);float t=Mathf.Clamp01(Vector3.Dot(q,d)/d.sqrMagnitude);if((q-d*t).sqrMagnitude<edge.width*edge.width*.25f)return true;}return false;
        }
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
        public static float BoundaryDistance(Node n,Vector3 direction){var poly=Polygon(n);float best=float.MaxValue;for(int i=0;i<poly.Length;i++){var a=poly[i];var edge=poly[(i+1)%poly.Length]-a;float d=Cross(direction,edge);if(Mathf.Abs(d)<.00001f)continue;float t=Cross(a,edge)/d,u=Cross(a,direction)/d;if(t>0&&u>=0&&u<=1)best=Mathf.Min(best,t);}if(best==float.MaxValue)throw new InvalidOperationException("Room boundary intersection failed");return best;}
    }
}
