using Edrath.Exploration;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Edrath.Atlas
{
    public sealed class AtlasWorldRig:MonoBehaviour
    {
        public const int Layer=29;public static readonly Vector3 Origin=new Vector3(18000,-4000,18000);
        public Camera View{get;private set;}public RenderTexture Target{get;private set;}public int RegionIndex{get;private set;}=-1;
        public float Zoom=>View.orthographicSize;public Vector2 Centre=>centre;public int TriangleCount{get;private set;}
        public float RelativeZoom=>referenceSize/View.orthographicSize;
        Material material,moduleMaterial;AtlasCatalogue catalogue;Vector2 centre;float referenceSize=110;int width=0,height=0;
        public void Build(AtlasCatalogue data)
        {
            catalogue=data;transform.position=Origin;material=new Material(Resources.Load<Shader>("AtlasCartography")){name="AtlasCartography_owned"};
            var ocean=new AtlasGeometry();ocean.Box(new Vector3(0,.25f,0),new Vector3(1500,1,1500),AtlasRelief.Hex("193239"));ocean.Finish("AtlasOcean",transform,material,Layer);
            for(int i=0;i<4;i++)AtlasRelief.Build(data.regions[i],i,transform,material,Layer);
            var modules=Resources.Load<Texture2D>("AtlasModulesG2");if(modules!=null){moduleMaterial=new Material(Resources.Load<Shader>("AtlasIllustratedModule")){name="AtlasModules_owned"};moduleMaterial.SetTexture("_BaseMap",modules);AtlasModuleBatch.Build(data,transform,moduleMaterial,modules);foreach(Transform child in transform)if(child.name.EndsWith("_vegetation",System.StringComparison.Ordinal)||child.name.EndsWith("_settlements_and_ruins",System.StringComparison.Ordinal))child.gameObject.SetActive(false);}
            var cameraObject=new GameObject("AtlasCamera",typeof(Camera));cameraObject.layer=Layer;cameraObject.transform.SetParent(transform,false);View=cameraObject.GetComponent<Camera>();View.orthographic=true;View.clearFlags=CameraClearFlags.SolidColor;View.backgroundColor=AtlasRelief.Hex("0d1c25");View.cullingMask=1<<Layer;View.nearClipPlane=.1f;View.farClipPlane=800;View.allowHDR=false;View.allowMSAA=false;View.depth=-40;
            var urp=cameraObject.AddComponent<UniversalAdditionalCameraData>();urp.renderPostProcessing=false;urp.renderShadows=false;View.enabled=false;
            foreach(var filter in GetComponentsInChildren<MeshFilter>())TriangleCount+=filter.sharedMesh.triangles.Length/3;
            SetSize(1200,800);Frame(-1);
        }
        public void SetSize(int w,int h)
        {
            float fit=Mathf.Min(1,Mathf.Min(2560f/Mathf.Max(1,w),1600f/Mathf.Max(1,h)));w=Mathf.Max(1,Mathf.RoundToInt(w*fit));h=Mathf.Max(1,Mathf.RoundToInt(h*fit));if(width==w&&height==h)return;width=w;height=h;
            if(Target!=null){View.targetTexture=null;Target.Release();Destroy(Target);}Target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){name="Atlas_owned_render",antiAliasing=1,filterMode=FilterMode.Bilinear};Target.Create();View.targetTexture=Target;View.aspect=w/(float)h;Frame(RegionIndex);
        }
        public void Frame(int index)
        {
            RegionIndex=index;centre=index<0?Vector2.zero:catalogue.regions[index].worldCentre;
            foreach(Transform child in transform)foreach(var r in catalogue.regions)if(child.name.StartsWith(r.id+"_",System.StringComparison.Ordinal))child.gameObject.SetActive((moduleMaterial==null||!child.name.EndsWith("_vegetation",System.StringComparison.Ordinal)&&!child.name.EndsWith("_settlements_and_ruins",System.StringComparison.Ordinal))&&(index<0||catalogue.regions[index].id==r.id));
            // Fit active relief AND tall illustration modules, including the top row's labels.
            float left=float.PositiveInfinity,right=float.NegativeInfinity,bottom=float.PositiveInfinity,top=float.NegativeInfinity;var up=Quaternion.Euler(55.713f,0,0)*Vector3.up;
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>()){
                if(renderer.name=="AtlasOcean")continue;var bounds=renderer.bounds;
                for(int c=0;c<8;c++){var p=new Vector3((c&1)==0?bounds.min.x:bounds.max.x,(c&2)==0?bounds.min.y:bounds.max.y,(c&4)==0?bounds.min.z:bounds.max.z)-Origin;float y=Vector3.Dot(up,p);left=Mathf.Min(left,p.x);right=Mathf.Max(right,p.x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
            }
            centre=new Vector2((left+right)*.5f,(bottom+top)*.5f/Mathf.Sin(55.713f*Mathf.Deg2Rad));referenceSize=Mathf.Max((top-bottom)*.5f+9,((right-left)*.5f+8)/Mathf.Max(.3f,View.aspect));View.orthographicSize=referenceSize;Apply();
        }
        public void Pan(Vector2 delta)
        {
            centre+=delta;var anchor=RegionIndex<0?Vector2.zero:catalogue.regions[RegionIndex].worldCentre;float bound=RegionIndex<0?155:63;centre.x=Mathf.Clamp(centre.x,anchor.x-bound,anchor.x+bound);centre.y=Mathf.Clamp(centre.y,anchor.y-bound*.7f,anchor.y+bound*.7f);Apply();
        }
        public void ZoomAt(float factor,Vector2 viewport)
        {
            var before=GroundAt(viewport);View.orthographicSize=Mathf.Clamp(View.orthographicSize*factor,RegionIndex<0?22:9,referenceSize*1.45f);Apply();var after=GroundAt(viewport);Pan(before-after);
        }
        Vector2 GroundAt(Vector2 uv)
        {var ray=View.ViewportPointToRay(uv);var plane=new Plane(Vector3.up,Origin);if(!plane.Raycast(ray,out float enter))return centre;var p=ray.GetPoint(enter)-Origin;return new Vector2(p.x,p.z);}
        public int RegionAt(Vector2 viewport)
        {
            var p=GroundAt(viewport);for(int i=0;i<4;i++){var r=catalogue.regions[i];var uv=new Vector2((p.x-r.worldCentre.x)/AtlasRelief.Width+.5f,(p.y-r.worldCentre.y)/AtlasRelief.Depth+.5f);if(AtlasRelief.Inside(r,uv))return i;}return -1;
        }
        public Vector3 Project(int index,Vector2 uv)=>View.WorldToViewportPoint(Origin+AtlasRelief.Point(catalogue.regions[index],index,uv,2));
        void Apply(){View.transform.position=Origin+new Vector3(centre.x,220,centre.y-150);View.transform.rotation=Quaternion.Euler(55.713f,0,0);}
        public void Draw(){View.Render();}
        void OnDestroy()
        {
            if(View!=null)View.targetTexture=null;if(Target!=null){Target.Release();Destroy(Target);}foreach(var filter in GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh!=null)Destroy(filter.sharedMesh);if(material!=null)Destroy(material);if(moduleMaterial!=null)Destroy(moduleMaterial);
        }
    }
}
