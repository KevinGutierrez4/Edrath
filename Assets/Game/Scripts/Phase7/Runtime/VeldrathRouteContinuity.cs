using System.Collections.Generic;
using System.Linq;
using Edrath.Core;
using UnityEngine;

namespace Edrath.Veldrath
{
    public sealed class VeldrathRouteContinuity
    {
        public sealed class Placement{public int Layer;public float Distance;public Vector3 Position;}
        readonly List<Placement> placements=new List<Placement>();
        public IReadOnlyList<Placement> Placements=>placements;
        public GameObject Root{get;private set;}
        public VeldrathGrassBatch Draw{get;private set;}
        public int Rejected{get;private set;}
        public string Error{get;private set;}
        public void Build(VeldrathLandscapeFinish owner,VeldrathWorldDirector world)
        {
            if(Root!=null)return;
            var assets=Resources.Load<RouteContinuityAssets>("F9RouteContinuity");
            if(assets==null){Error="Continuity configuration not authored.";return;}assets.Validate();
            var route=owner.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FirstLamentRoute>()).Single();
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var towns=Resources.Load<VeldrathSettlementContent>("F9Settlements");
            var polish=Object.FindAnyObjectByType<EnvironmentPolish>();
            var matrices=new List<(int layer,Matrix4x4 matrix)>();
            foreach(var detail in RouteContinuityPlan.Create(VeldrathWayfindingPlan.Length(route.Path)))
            {
                var sample=VeldrathWayfindingPlan.At(route.Path,detail.Distance);var p=sample.Position+Vector3.Cross(Vector3.up,sample.Forward)*detail.Lateral;
                p=ground.At(new Vector2(p.x,p.z));
                bool town=Vector3.ProjectOnPlane(p-roads.Routes[0].Points[0],Vector3.up).magnitude<towns.FirstBoundaryRadius+2;
                bool road=roads.Routes.Any(r=>VeldrathWayfindingPlan.Project(r.Points,p).LateralDistance<r.Width*.5f+1);
                bool encounter=world.Canonical.ExteriorContent.Zones.Any(z=>Vector3.ProjectOnPlane(p-z.Centre,Vector3.up).sqrMagnitude<18*18);
                bool interaction=world.Host.Sources.Any(s=>s!=null&&Vector3.ProjectOnPlane(p-s.transform.position,Vector3.up).sqrMagnitude<4*4);
                bool lateralPath=owner.Loops.Any(loop=>VeldrathWayfindingPlan.Project(loop.Points,p).LateralDistance<2.8f);
                bool clearing=owner.Vistas.Any(v=>Vector3.ProjectOnPlane(p-v,Vector3.up).sqrMagnitude<4*4);
                if(polish!=null&&polish.ReliefCenters!=null)for(int i=0;i<polish.ReliefCenters.Length;i++)if(Vector3.ProjectOnPlane(p-polish.ReliefCenters[i],Vector3.up).magnitude<polish.ReliefRadii[i]+1)clearing=true;
                var river=ground.RegionalSurface.RiverTerrain;
                bool wet=river.Nearest(new Vector2(p.x,p.z),out _,out float gap)&&gap<river.WaterHalfWidth+2;
                if(town||road||encounter||interaction||lateralPath||clearing||wet||Physics.CheckCapsule(p+Vector3.up*.7f,p+Vector3.up*1.5f,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)){Rejected++;continue;}
                var layer=assets.Layers[detail.Layer];
                var scale=detail.Layer==3?new Vector3(detail.Scale,.22f,detail.Scale*.7f):Vector3.one*detail.Scale;
                matrices.Add((detail.Layer,Matrix4x4.TRS(p+Vector3.up*.025f,Quaternion.Euler(layer.Ground?90:0,detail.Yaw,0),scale)));
                placements.Add(new Placement{Layer=detail.Layer,Distance=detail.Distance,Position=p});
            }
            // Sibling scene root: original LandscapeFinish counters continue to describe
            // their two authored foliage batches. This root retains the same lifecycle owner.
            Root=new GameObject("FirstLamentRouteContinuity_v001");Root.SetActive(false);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(Root,owner.gameObject.scene);
            Draw=Root.AddComponent<VeldrathGrassBatch>();Draw.RenderDistance=44;
            Draw.Batches=matrices.GroupBy(v=>(v.layer,Mathf.FloorToInt(v.matrix.m03/16),Mathf.FloorToInt(v.matrix.m23/16))).Select(group=>{
                var layer=assets.Layers[group.Key.layer];var list=group.Select(v=>v.matrix).ToArray();var bounds=new Bounds((Vector3)list[0].GetColumn(3),Vector3.one*5);
                foreach(var matrix in list){var p=(Vector3)matrix.GetColumn(3);bounds.Encapsulate(p+Vector3.one*2);bounds.Encapsulate(p-Vector3.one*2);}
                return new VeldrathGrassBatch.Batch{Mesh=layer.Mesh,Material=layer.Material,Matrices=list,Bounds=bounds};
            }).ToArray();
            Draw.Bind(world.Host.Arena.Binding.CameraRig.Output);Root.SetActive(owner.isActiveAndEnabled);
        }
        public void SetActive(bool active){if(Root!=null)Root.SetActive(active);}
        public void Dispose(){if(Root!=null)Object.Destroy(Root);Root=null;}
    }
}
