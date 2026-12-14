using UnityEngine;
using UnityEngine.Rendering;
using Edrath.Enemies;
namespace Edrath.Nivoria
{
    // One reused mesh, scaled clock and no sound or colliders. Existing hearth owns warmth.
    public sealed class NivoriaSettlementFire:MonoBehaviour
    {
        Mesh mesh;Material material;MeshRenderer view;EnemyAbilityGeometry3D geometry;
        public int VertexCount=>mesh!=null?mesh.vertexCount:0;
        public float ShaderClock=>material!=null?material.GetFloat("_Clock"):0;
        void Ensure()
        {
            if(mesh!=null)return;
            mesh=new Mesh{name="NivoriaCommunalFire3D"};mesh.MarkDynamic();geometry=new EnemyAbilityGeometry3D(transform);material=RepertoireSurface.Create("veldrath:bestia-savia");
            var go=new GameObject("VolumetricFlamesAndEmbers_NoBillboards");go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;view=go.AddComponent<MeshRenderer>();view.sharedMaterials=new[]{material,material};view.shadowCastingMode=ShadowCastingMode.Off;view.receiveShadows=false;
        }
        void LateUpdate()
        {
            if(Time.timeScale<=0)return;Ensure();geometry.Clear();float clock=Time.time;
            int flames=Edrath.UI.EdrathUiTheme.ReducedMotion?12:32;
            for(int i=0;i<flames;i++)
            {
                float p=Mathf.Repeat(clock*.65f+i*.618034f,1),angle=i*2.39996f+Mathf.Sin(clock+i)*.13f;
                float radius=(1-p)*.32f;var at=transform.position+new Vector3(Mathf.Cos(angle)*radius,p*.55f,Mathf.Sin(angle)*radius);
                var color=Color.Lerp(new Color(1,.18f,.015f),new Color(1,.82f,.18f),1-p);color.a=Mathf.Sin(p*Mathf.PI);
                var axis=new Vector3(Mathf.Sin(clock*2+i)*.2f,1,Mathf.Cos(clock*1.7f+i)*.2f);
                geometry.Crystal(at,axis,.45f*(1-p)+.15f,.11f*(1-p)+.015f,angle,color);
            }
            int embers=Edrath.UI.EdrathUiTheme.ReducedMotion?8:24;
            for(int i=0;i<embers;i++)
            {
                float p=Mathf.Repeat(clock*.3f+i*.381966f,1),angle=i*2.39996f+clock*.4f;
                var at=transform.position+new Vector3(Mathf.Cos(angle)*(.12f+p*.45f),p*2.4f,Mathf.Sin(angle)*(.12f+p*.45f));
                geometry.Crystal(at,Vector3.up,.04f,.018f,angle,new Color(1,.48f,.06f,Mathf.Sin(p*Mathf.PI)));
            }
            geometry.Apply(mesh);material.SetFloat("_Clock",clock);view.enabled=true;
        }
        void OnDisable(){if(view!=null)view.enabled=false;}
        void OnDestroy(){if(mesh!=null)Destroy(mesh);if(material!=null)Destroy(material);}
    }
}
