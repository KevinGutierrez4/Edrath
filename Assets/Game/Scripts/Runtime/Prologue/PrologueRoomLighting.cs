using UnityEngine;

namespace Edrath.Prologue
{
    public sealed class PrologueRoomLighting:MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Light[] keys;
        float next;
        public void Configure(Camera camera,Light[] lights){view=camera;keys=lights;}
        Light bounce;
        Transform hero;
        void Start()
        {
            SelectKeys();
            var binding=GetComponent<PrologueExplorationBinding>();
            if(binding==null||binding.Player==null)return;
            hero=binding.Player.transform;
            var lamp=new GameObject("Ruinas · rebote de luz de la bóveda");
            lamp.transform.SetParent(transform,false);
            bounce=lamp.AddComponent<Light>();
            bounce.type=LightType.Point;bounce.color=new Color(.71f,.83f,1);
            bounce.range=7;bounce.intensity=2.5f;bounce.shadows=LightShadows.None;
            var model=GameObject.Find("Ruinas prohibidas · Siete zonas");
            if(model==null||model.scene!=gameObject.scene)return;
            var architecture=model.GetComponentsInChildren<MeshRenderer>();
            // The production FBX is merged by room and material. Walk points survive
            // the merge and follow the same world transform as the masonry.
            var anchors=model.GetComponentsInChildren<Transform>();
            Transform At(int index)=>System.Array.Find(anchors,t=>t.name=="WalkPoint_"+index.ToString("00"));
            if(At(18)==null||At(19)==null)return;
            Vector3 north=(At(19).position-At(18).position).normalized;
            foreach(var room in new[]{("01 ",0,11f),("03 ",4,13f),("04 ",9,20f),("05 ",14,14f),("07 ",19,21f)})
            {
                var part=System.Array.Find(architecture,m=>m.name.StartsWith(room.Item1)&&m.name.EndsWith("Origin_RuinStone"));
                var anchor=At(room.Item2);
                if(part==null||anchor==null||part.sharedMaterial==null)continue;
                var material=part.sharedMaterial;
                float radius=room.Item3;
                var center=anchor.position;
                if(room.Item2==9)center.y-=.575f;
                if(room.Item2==19)center+=north*5f;
                void Slab(string label,Vector3 position,Vector3 dimensions,Quaternion rotation)
                {
                    var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    var collider=slab.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
                    slab.name=label;slab.transform.SetPositionAndRotation(position,rotation);
                    slab.transform.localScale=dimensions;slab.transform.SetParent(transform,true);
                    slab.GetComponent<Renderer>().sharedMaterial=material;
                }
                for(int i=0;i<32;i++)
                {
                    var rot=Quaternion.Euler(0,(i+.5f)*11.25f,0);
                    var dir=rot*Vector3.forward;
                    var axis=center+dir*(radius+1.7f);
                    float span=2*(radius+2.3f)*Mathf.Tan(Mathf.PI/32)+.08f;
                    Slab("Trasdós de la galería",axis+Vector3.up*19,new Vector3(span,23,1.1f),rot);
                    Slab("Cornisa de piedra",axis+Vector3.up*7.6f,new Vector3(span,.42f,1.42f),rot);
                }
                Slab("Cubierta sobre los anillos",center+Vector3.up*30.6f,new Vector3(radius*2+5,.6f,radius*2+5),Quaternion.identity);
                var glow=new GameObject("Luz del óculo").AddComponent<Light>();
                glow.transform.SetParent(transform,false);glow.transform.position=center+Vector3.up*8;
                glow.type=LightType.Point;glow.color=new Color(.55f,.72f,.86f);
                glow.intensity=34;glow.range=radius+8;glow.shadows=LightShadows.None;
            }
        }
        void LateUpdate()
        {
            if(bounce==null||hero==null||view==null)return;
            bounce.transform.position=hero.position+Vector3.up*2.25f+
                Vector3.ProjectOnPlane(view.transform.position-hero.position,Vector3.up).normalized*1.35f;
        }
        void Update(){if(Time.unscaledTime>=next){next=Time.unscaledTime+.25f;SelectKeys();}}
        void SelectKeys()
        {
            if(view==null||keys==null)return;Light first=null,second=null;float a=float.PositiveInfinity,b=a;
            foreach(var light in keys)
            {if(light==null)continue;float d=(light.transform.position-view.transform.position).sqrMagnitude;if(d<a){second=first;b=a;first=light;a=d;}else if(d<b){second=light;b=d;}}
            foreach(var light in keys)if(light!=null)light.shadows=light==first||light==second?LightShadows.Soft:LightShadows.None;
        }
    }
}
