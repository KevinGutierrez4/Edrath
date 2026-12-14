using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Veldrath
{
    // Dense non-interactive undergrowth: same pixel textures, no per-blade GameObjects.
    [DefaultExecutionOrder(500)]
    public sealed class VeldrathGrassBatch:MonoBehaviour
    {
        [Serializable]public sealed class Batch{public Mesh Mesh;public Material Material;public Matrix4x4[] Matrices;public Bounds Bounds;}
        public Batch[] Batches;
        public float RenderDistance=40;
        public ShadowCastingMode Shadows=ShadowCastingMode.Off;
        public bool IndividualDrawDiagnostic;
        public int SubmittedInstances{get;private set;}
        public int SubmittedBatches{get;private set;}
        public int TotalInstances{get{int n=0;if(Batches!=null)foreach(var b in Batches)n+=b.Matrices.Length;return n;}}
        Matrix4x4[] gust=Array.Empty<Matrix4x4>();
        Camera view;readonly Plane[] planes=new Plane[6];
        public void Bind(Camera camera){view=camera;}
        void LateUpdate()=>Submit(view!=null?view:Camera.main);
        public void Submit(Camera camera)
        {
            view=camera;SubmittedInstances=SubmittedBatches=0;if(view==null||Batches==null)return;
            Shader.SetGlobalVector("_VeldrathViewPosition",view.transform.position);GeometryUtility.CalculateFrustumPlanes(view,planes);
            bool wind=!Edrath.UI.EdrathUiTheme.ReducedMotion&&Edrath.UI.EdrathOptionsSettings.Choice("ForestEffects",3)<2&&gameObject.scene.path==Edrath.Core.PhaseSevenScenes.Reference;
            float strength=Edrath.UI.EdrathOptionsSettings.Choice("ForestEffects",3)==0?.075f:.035f;
            foreach(var batch in Batches)
            {
                if(batch.Bounds.SqrDistance(view.transform.position)>RenderDistance*RenderDistance||!GeometryUtility.TestPlanesAABB(planes,batch.Bounds))continue;
                var draw=new RenderParams(batch.Material){camera=view,worldBounds=batch.Bounds,shadowCastingMode=Shadows,receiveShadows=true,lightProbeUsage=LightProbeUsage.Off};
                bool individual=!SystemInfo.supportsInstancing||((Application.isEditor||Debug.isDebugBuild)&&IndividualDrawDiagnostic);
                var current=batch.Matrices;
                if(wind&&batch.Bounds.SqrDistance(view.transform.position)<625){
                    if(gust.Length<current.Length)Array.Resize(ref gust,current.Length);
                    for(int i=0;i<current.Length;i++){
                        var m=current[i];
                        float wave=Time.time*1.85f+m.m03*.43f+m.m23*.26f;
                        float drift=strength*(Mathf.Sin(wave)+.32f*Mathf.Sin(wave*2.67f));
                        m.m01+=drift*m.m11;m.m21+=.35f*drift*m.m11;
                        gust[i]=m;
                    }
                    current=gust;
                }
                if(individual){for(int j=0;j<batch.Matrices.Length;j++)Graphics.RenderMesh(draw,batch.Mesh,0,current[j]);SubmittedBatches+=batch.Matrices.Length;}
                else{Graphics.RenderMeshInstanced(draw,batch.Mesh,0,current,batch.Matrices.Length);SubmittedBatches++;}
                SubmittedInstances+=batch.Matrices.Length;
            }
        }
    }
}
