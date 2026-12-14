using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Xalkora
{
    // Acceptance geometry. Deliberately not presented as the final jungle art pass.
    public sealed class XalkoraRoutes:MonoBehaviour
    {
        public static readonly Vector3 Origin=new Vector3(5000,0,0);
        public static Vector3 ExteriorEntry=>XalkoraArchipelagoLayout.Enabled?Origin+new Vector3(8,2.06f,0):Origin+new Vector3(0,.06f,5);
        public static Vector3 Refuge=>XalkoraArchipelagoLayout.Enabled?Origin+new Vector3(-6,2.06f,12):Origin+new Vector3(-7,.06f,14);
        public static Vector3 Entrance(int id)=>XalkoraArchipelagoLayout.Enabled?Origin+XalkoraArchipelagoLayout.Mouth(id)+Vector3.up*.06f:Origin+new Vector3(id%2==0?-24:24,.06f,45+id*42);
        public static Vector3 RoomOrigin(int id)=>Origin+new Vector3((XalkoraArchipelagoLayout.Enabled?1100:240)+id*170,0,0);
        public static readonly Vector3[][] Paths={
            new[]{new Vector3(0,0,0),new Vector3(0,0,16),new Vector3(12,0,30),new Vector3(-10,0,47),new Vector3(10,0,65),new Vector3(0,0,88)},
            new[]{new Vector3(0,0,0),new Vector3(-14,0,18),new Vector3(-19,0,40),new Vector3(0,0,52),new Vector3(19,0,40),new Vector3(14,0,18),new Vector3(0,0,0)},
            new[]{new Vector3(0,0,0),new Vector3(-13,0,17),new Vector3(-18,0,37),new Vector3(0,0,51),new Vector3(18,0,37),new Vector3(13,0,17),new Vector3(0,0,0)},
            new[]{new Vector3(0,0,0),new Vector3(-16,0,20),new Vector3(-22,0,46),new Vector3(0,0,66),new Vector3(22,0,46),new Vector3(16,0,20),new Vector3(0,0,0)}
        };
        public static Vector3 RoomEntry(int id)=>RoomOrigin(id)+Vector3.up*.06f;
        public static Vector3 Mechanism(int id,int index)=>RoomOrigin(id)+Paths[id][index+1]+Vector3.up*.06f;
        public static Vector3 Guardian(int id)=>RoomOrigin(id)+(id==0?Paths[0][5]:id==1?new Vector3(0,0,34):id==2?new Vector3(0,0,36):new Vector3(0,0,46))+Vector3.up*.06f;
        readonly List<Mesh> meshes=new List<Mesh>();Material material;NavMeshData data;NavMeshDataInstance instance;
        public void Build(Transform actor=null,bool dress=false)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="F11_AcceptanceGeometry_ReplaceWithArtAfterWalk"};material.color=new Color(.19f,.29f,.23f);
            if(!XalkoraArchipelagoLayout.Enabled)Slab("Exterior",new Vector3(0,-.2f,110),new Vector3(140,.4f,230),Quaternion.identity);
            for(int id=0;id<4;id++)
            {
                if(!Edrath.Core.CampaignRegions.Includes(gameObject.scene.path,3,id))continue;
                var root=RoomOrigin(id)-Origin;var points=Paths[id];for(int i=1;i<points.Length;i++)WalkSegment(root+points[i-1],root+points[i],7);
                // Hub crossings are intentional for deposits/dream comparison, not repeated rectangular rooms.
                if(id>0){WalkSegment(root+points[2],root+Guardian(id)-RoomOrigin(id),7);WalkSegment(root+points[4],root+Guardian(id)-RoomOrigin(id),7);}
                Disk("GuardianArena_"+id,Guardian(id)-Origin,10);
                Disk("EntryApron_"+id,root,8);
                for(int node=0;node<3;node++)Disk("MechanismApron_"+id+"_"+node,root+points[node+1],id==2?9.2f:6.5f);
            }
            if(dress||XalkoraArchipelagoLayout.Enabled)gameObject.AddComponent<XalkoraMapArt>().Build(actor);Bake();
        }
        void WalkSegment(Vector3 a,Vector3 b,float width)
        {
            var delta=b-a;Slab("Route",(a+b)*.5f-Vector3.up*.2f,new Vector3(width,.4f,delta.magnitude+width*.4f),Quaternion.LookRotation(delta));Disk("RoundedJoint",a,width*.6f);Disk("RoundedJoint",b,width*.6f);
        }
        void Slab(string label,Vector3 local,Vector3 scale,Quaternion rotation)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(transform,false);go.transform.localPosition=local;go.transform.localRotation=rotation;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=material;
        }
        void Disk(string label,Vector3 at,float radius)
        {
            const int sides=32;var vertices=new Vector3[sides+1];var triangles=new int[sides*3];for(int i=0;i<sides;i++){float angle=i*Mathf.PI*2/sides;vertices[i+1]=new Vector3(Mathf.Sin(angle)*radius,0,Mathf.Cos(angle)*radius);triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=(i+1)%sides+1;}
            var mesh=new Mesh{name=label};mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();meshes.Add(mesh);var go=new GameObject(label);go.transform.SetParent(transform,false);go.transform.localPosition=at;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        void Bake()
        {
            Physics.SyncTransforms();var sources=new List<NavMeshBuildSource>();foreach(var c in GetComponentsInChildren<Collider>())
            {
                if(!c.enabled||c.isTrigger)continue;
                // The safety backfill and cave roof are physical support/enclosure, not shortcuts.
                // Navigation in dungeons follows the proven route slabs, combat arenas and interaction clearings.
                if(c.transform.position.x>=RoomOrigin(0).x-80&&c.name!="Route"&&c.name!="RoundedJoint"&&!c.name.StartsWith("GuardianArena_",StringComparison.Ordinal)&&!c.name.StartsWith("EntryApron_",StringComparison.Ordinal)&&!c.name.StartsWith("MechanismApron_",StringComparison.Ordinal))continue;
                if(c is BoxCollider b)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=b.size,transform=b.transform.localToWorldMatrix*Matrix4x4.Translate(b.center)});
                else if(c is MeshCollider m)sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,sourceObject=m.sharedMesh,transform=m.transform.localToWorldMatrix});
            }
            data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,new Bounds(Origin+new Vector3(600,35,430),new Vector3(2400,140,1600)),Vector3.zero,Quaternion.identity);if(data==null)throw new InvalidOperationException("Xal'Kora route bake failed");instance=NavMesh.AddNavMeshData(data);
        }
        void OnDestroy(){if(instance.valid)instance.Remove();if(data!=null)Destroy(data);foreach(var mesh in meshes)if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
