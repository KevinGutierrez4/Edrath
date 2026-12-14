using System.Collections.Generic;
using Edrath.ArtTests;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Veldrath
{
    public sealed class UrbanLifeDirector:MonoBehaviour
    {
        public bool Ready{get;private set;}
        public IReadOnlyList<UrbanResident> Residents=>residents;
        readonly List<UrbanResident> residents=new List<UrbanResident>();
        UrbanLifeDefinition data;Camera view;Transform player;Material material;
        public void Initialize(UrbanLifeDefinition definition,Camera camera,Transform observer,Material spriteMaterial)
        {if(data!=null)return;data=definition;data.Validate();view=camera;player=observer;material=spriteMaterial;RegisterStreetSolids();}
        // The plaza dressing was added after the navigation bake. Its low benches must
        // carve the same footprint that the real capsule motor and collision use.
        public int StreetObstacles{get;private set;}
        void RegisterStreetSolids()
        {
            foreach(var root in gameObject.scene.GetRootGameObjects())
            foreach(var branch in root.GetComponentsInChildren<Transform>(true))
            {
                if(!branch.name.StartsWith("VeldrathSettlementPolish_",System.StringComparison.Ordinal))continue;
                foreach(var box in branch.GetComponentsInChildren<BoxCollider>())
                {
                    if(!box.enabled||box.isTrigger||box.GetComponentInParent<NavMeshObstacle>()!=null)continue;
                    var nav=box.gameObject.AddComponent<NavMeshObstacle>();nav.shape=NavMeshObstacleShape.Box;
                    nav.center=box.center;nav.size=box.size;nav.carving=true;nav.carveOnlyStationary=true;nav.carvingTimeToStationary=.1f;StreetObstacles++;
                }
            }
        }
        void Update()
        {
            if(Ready||data==null||view==null||player==null)return;
            var starts=new Vector3[data.Residents.Length];
            for(int i=0;i<starts.Length;i++){if(!NavMesh.SamplePosition(data.Residents[i].Route[0],out var start,.7f,NavMesh.AllAreas))return;starts[i]=start.position;}
            for(int i=0;i<data.Residents.Length;i++)
            {
                var d=data.Residents[i];var go=new GameObject(d.Label);go.transform.SetParent(transform,false);go.transform.position=starts[i];
                var agent=go.AddComponent<NavMeshAgent>();agent.radius=.28f;agent.height=1.65f;agent.speed=d.Speed;agent.acceleration=2.6f;agent.angularSpeed=170;agent.stoppingDistance=.16f;agent.autoBraking=true;agent.avoidancePriority=75;
                var plane=new GameObject("ExistingEightViewPixelBody");plane.transform.SetParent(go.transform,false);plane.transform.localScale=Vector3.one*d.Scale;
                var body=plane.AddComponent<SpriteRenderer>();body.sprite=d.Idle.Frame(0,0);body.sharedMaterial=material;plane.AddComponent<SpriteYBillboard>().Bind(view);
                var resident=go.AddComponent<UrbanResident>();resident.Bind(d,agent,body,player,view);residents.Add(resident);
                go.AddComponent<HumanoidVisualGrounding>().Bind(body,d.Idle.Frame(0,0),go.transform);
            }
            Ready=true;
        }
    }
}
