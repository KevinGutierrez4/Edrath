using UnityEngine;
namespace Edrath.Veldrath
{
    // Small field mechanisms. Their saved cause is the existing quest fact, never a
    // second save or a new dungeon gate. All meshes use the region's materials.
    public sealed class VeldrathQuestWorkView:MonoBehaviour
    {
        Transform moving,liquid,turning,trace;Vector3 start,scale;int kind;Light readingLight;public Transform Reader;
        public float Progress{get;private set;}
        public void Build(int type,Material stone,Material brass,Material vegetation,Material dark,GameObject tablet)
        {
            kind=type;
            Transform Part(string name,PrimitiveType shape,Vector3 at,Vector3 size,Material material)
            {var go=GameObject.CreatePrimitive(shape);go.name=name;go.transform.SetParent(transform,false);go.transform.localPosition=at;go.transform.localScale=size;var collider=go.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}go.GetComponent<Renderer>().sharedMaterial=material;return go.transform;}
            Part("DressedFoundation",PrimitiveType.Cube,new Vector3(0,.10f,0),new Vector3(1.15f,.2f,.95f),stone);
            if(type==2)
            {
                for(int side=-1;side<=1;side+=2)Part("ChannelCheek",PrimitiveType.Cube,new Vector3(side*.48f,.36f,0),new Vector3(.18f,.55f,1.2f),stone);
                liquid=Part("SaviaLevel",PrimitiveType.Cube,new Vector3(0,.43f,0),new Vector3(.75f,.035f,1.0f),vegetation);
                moving=Part("SluiceStone",PrimitiveType.Cube,new Vector3(0,.49f,.32f),new Vector3(.74f,.65f,.12f),stone);
                var axle=Part("Axle",PrimitiveType.Cylinder,new Vector3(.46f,.83f,.36f),new Vector3(.10f,.18f,.10f),brass);axle.localRotation=Quaternion.Euler(0,0,90);
                turning=new GameObject("FourSpokeValve").transform;turning.SetParent(transform,false);turning.localPosition=new Vector3(.61f,.83f,.36f);
                for(int i=0;i<4;i++){var spoke=Part("ValveSpoke",PrimitiveType.Cube,turning.localPosition,new Vector3(.055f,.48f,.055f),brass);spoke.SetParent(turning,true);spoke.localRotation=Quaternion.Euler(i*45,0,0);}
            }
            else if(type==3)
            {
                for(int side=-1;side<=1;side+=2){var post=Part("RootJamb",PrimitiveType.Cylinder,new Vector3(side*.45f,.53f,.16f),new Vector3(.17f,.43f,.19f),vegetation);post.localRotation=Quaternion.Euler(0,0,side*12);}
                Part("RootLintel",PrimitiveType.Cube,new Vector3(0,.98f,.16f),new Vector3(1.1f,.16f,.28f),vegetation);
                moving=Part("SlidingRootCover",PrimitiveType.Cube,new Vector3(0,.55f,.20f),new Vector3(.75f,.76f,.16f),vegetation);
                trace=Part("RecoveredNote",PrimitiveType.Cube,new Vector3(0,.33f,.24f),new Vector3(.33f,.04f,.28f),brass);
            }
            else if(type==4)
            {
                Part("SamplePedestal",PrimitiveType.Cylinder,new Vector3(0,.37f,0),new Vector3(.62f,.23f,.62f),stone);
                Part("CollectionVessel",PrimitiveType.Cylinder,new Vector3(0,.74f,0),new Vector3(.28f,.16f,.28f),brass);
                liquid=Part("PollenSample",PrimitiveType.Sphere,new Vector3(0,.78f,0),new Vector3(.22f,.18f,.22f),vegetation);
                moving=Part("CapsuleLid",PrimitiveType.Cylinder,new Vector3(0,1.08f,0),new Vector3(.34f,.035f,.34f),dark);
                for(int i=0;i<3;i++)Part("SterileSealBand",PrimitiveType.Cube,new Vector3(-.11f+i*.11f,.93f,0),new Vector3(.035f,.06f,.32f),brass);
            }
            else if(type==0||type==5||type==6)
            {
                var shaft=Part("Waystone",PrimitiveType.Cube,new Vector3(0,.55f,0),new Vector3(.40f,.80f,.35f),stone);shaft.localRotation=Quaternion.Euler(0,0,-5);
                moving=Part(type==0?"MossCover":"DirectionPlate",PrimitiveType.Cube,new Vector3(0,.88f,-.24f),new Vector3(.65f,.14f,.16f),type==0?vegetation:brass);
                trace=Part("RouteNotch",PrimitiveType.Cube,new Vector3(.18f,.88f,-.34f),new Vector3(.10f,.09f,.32f),brass);trace.localRotation=Quaternion.Euler(0,45,0);
                if(type==6){Part("LoadBearingJoint",PrimitiveType.Cube,new Vector3(.35f,.42f,.17f),new Vector3(.5f,.10f,.52f),dark);moving.localPosition=new Vector3(.65f,.52f,.10f);moving.localScale=new Vector3(.45f,.14f,.30f);}
            }
            else
            {
                var slab=Part("InscribedSlab",PrimitiveType.Cube,new Vector3(0,.39f,.12f),new Vector3(.98f,.70f,.16f),stone);slab.localRotation=Quaternion.Euler(8,0,0);
                for(int i=0;i<4;i++)Part("IncisedLine",PrimitiveType.Cube,new Vector3(-.20f+i*.13f,.43f,-.005f),new Vector3(.035f,.35f,.025f),dark);
                moving=Part("RubbingSheet",PrimitiveType.Cube,new Vector3(0,.42f,-.04f),new Vector3(.72f,.47f,.025f),brass);trace=moving;
            }
            if(type==0||type==1||type==5||type==6)
            {
                foreach(string name in new[]{"DressedFoundation","Waystone","InscribedSlab"}){var generic=transform.Find(name);if(generic!=null)generic.gameObject.SetActive(false);}
                var art=Instantiate(tablet,transform,false);art.name="CarvedFieldTablet";
                foreach(var collider in art.GetComponentsInChildren<Collider>(true)){collider.enabled=false;Destroy(collider);}
                var renderers=art.GetComponentsInChildren<Renderer>(true);if(renderers.Length>0)
                {
                    var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    art.transform.localScale*=1.03f/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.y));
                    bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                    art.transform.position+=transform.TransformPoint(new Vector3(0,0,.12f))-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                }
                if(type==1)
                {
                    for(int i=0;i<3;i++)
                    {
                        float x=-.21f+i*.21f;Part("FigureHead",PrimitiveType.Sphere,new Vector3(x,.54f,-.08f),Vector3.one*.065f,dark);
                        Part("FigureBody",PrimitiveType.Cube,new Vector3(x,.42f,-.08f),new Vector3(.035f,.15f,.018f),dark);
                        for(int side=-1;side<=1;side+=2){var arm=Part("RaisedArm",PrimitiveType.Cube,new Vector3(x+side*.055f,.47f,-.08f),new Vector3(.025f,.13f,.018f),dark);arm.localRotation=Quaternion.Euler(0,0,-side*35);}
                    }
                }
            }
            Part("CoveredWickBase",PrimitiveType.Cylinder,new Vector3(-.63f,.22f,-.38f),new Vector3(.16f,.04f,.16f),brass);
            Part("WickHousing",PrimitiveType.Cylinder,new Vector3(-.63f,.35f,-.38f),new Vector3(.09f,.10f,.09f),dark);
            var lamp=new GameObject("FieldReadingLight");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new Vector3(-.45f,1.30f,-.55f);readingLight=lamp.AddComponent<Light>();readingLight.type=LightType.Point;readingLight.range=2.8f;readingLight.intensity=2;readingLight.color=new Color(1,.82f,.55f);readingLight.shadows=LightShadows.None;readingLight.renderMode=LightRenderMode.ForcePixel;readingLight.enabled=false;
            start=moving.localPosition;scale=moving.localScale;SetProgress(0);
        }
        void Update(){if(readingLight!=null)readingLight.enabled=Reader!=null&&(Reader.position-transform.position).sqrMagnitude<36;}
        public void SetProgress(float value)
        {
            Progress=Mathf.Clamp01(value);float t=Mathf.SmoothStep(0,1,Progress);if(moving==null)return;
            moving.localPosition=start;moving.localScale=scale;
            if(kind==2){moving.localPosition=start+Vector3.up*t*.64f;if(liquid!=null)liquid.localPosition=new Vector3(0,Mathf.Lerp(.43f,.16f,t),0);if(turning!=null)turning.localRotation=Quaternion.Euler(t*270,0,0);}
            else if(kind==3){moving.localPosition=start+Vector3.right*t*.78f;trace.gameObject.SetActive(t>.4f);}
            else if(kind==4){moving.localPosition=start-Vector3.up*t*.20f;liquid.localScale=Vector3.one*Mathf.Lerp(.22f,.12f,t);}
            else if(kind==0){moving.localPosition=start+new Vector3(-.36f,-.5f,0)*t;moving.gameObject.SetActive(t<.99f);trace.gameObject.SetActive(t>.75f);}
            else if(kind==5){moving.localRotation=Quaternion.Euler(0,Mathf.Lerp(40,0,t),0);trace.gameObject.SetActive(t>.5f);}
            else if(kind==6)moving.localPosition=start+Vector3.left*t*.30f;
            else moving.localScale=new Vector3(scale.x*Mathf.Max(.015f,t),scale.y,scale.z);
        }
    }
}
