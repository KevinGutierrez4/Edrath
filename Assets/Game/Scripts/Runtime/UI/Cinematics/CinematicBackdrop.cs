using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Edrath.UI
{
    [DefaultExecutionOrder(900)]
    public sealed class CinematicBackdrop : MonoBehaviour
    {
        sealed class Pair {public Texture2D Normal,Ruin;public ResourceRequest NormalLoad,RuinLoad;public readonly Texture2D[] Masks=new Texture2D[4];}
        static readonly List<CinematicBackdrop> stages=new List<CinematicBackdrop>();
        static readonly Dictionary<int,Pair> pairs=new Dictionary<int,Pair>();
        static readonly List<int> retire=new List<int>(4);
        static double epoch;static int generation;static float interfaceZoom=1;
        public float InterfaceZoom=>interfaceZoom;
        float TargetZoom=>GetComponentInParent<EdrathOptionsView>()!=null?1.035f:GetComponentInParent<CharacterCreatorView>()!=null?1.02f:1;
        public bool TransitionSettled=>EdrathUiTheme.ReducedMotion||Mathf.Abs(interfaceZoom-TargetZoom)<.001f;
        CinematicMenuLibrary library;CinematicPlateGraphic plate;CinematicAtmosphereGraphic atmosphere;
        Vector2 pointer;double? diagnosticTime;float? diagnosticVision;int loadedRegion=-1;
        public CinematicFrame Frame {get;private set;}
        public bool Ready=>loadedRegion==Frame.Region&&plate!=null&&plate.Normal!=null&&plate.Ruin!=null;
        public int LoadedRegion=>loadedRegion;
        public CinematicMenuLibrary Library=>library;
        public RectTransform PictureRect=>plate.rectTransform;
        public Vector2 CameraPan=>Frame.Pan+(EdrathUiTheme.ReducedMotion?Vector2.zero:pointer*.007f);
        public static int ResidentPairs=>pairs.Count;
        public bool IsFrontmost=>Front()==this;
        public double PlaybackSeconds=>diagnosticTime??Math.Max(0,Time.realtimeSinceStartupAsDouble-epoch);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession(){stages.Clear();pairs.Clear();epoch=0;interfaceZoom=1;generation++;}
        public void Initialize()
        {
            library=Resources.Load<CinematicMenuLibrary>("UICinematic/CinematicMenuLibrary");if(library==null)throw new InvalidOperationException("Cinematic menu library must be prepared in Editor");library.Validate();
            if(stages.Count==0){epoch=Time.realtimeSinceStartupAsDouble;interfaceZoom=1;}stages.Add(this);
            var rect=EdrathUiTheme.Fill(transform,"CinematicWorld");plate=rect.gameObject.AddComponent<CinematicPlateGraphic>();plate.raycastTarget=false;plate.Initialize();
            atmosphere=EdrathUiTheme.Fill(transform,"RegionalAtmosphere").gameObject.AddComponent<CinematicAtmosphereGraphic>();atmosphere.raycastTarget=false;
            gameObject.AddComponent<CinematicMenuAudio>().Bind(this);
            Step();
        }
        static CinematicBackdrop Front()
        {
            CinematicBackdrop result=null;int order=int.MinValue;
            foreach(var stage in stages)if(stage!=null&&stage.isActiveAndEnabled&&stage.gameObject.activeInHierarchy)
            {var canvas=stage.GetComponentInParent<Canvas>();int next=canvas!=null?canvas.rootCanvas.sortingOrder:0;if(next>=order){result=stage;order=next;}}
            return result;
        }
        public void ShowForReview(int region,float localTime,float? vision=null){diagnosticTime=region*library.SecondsPerRegion+localTime;diagnosticVision=vision;Step();}
        public void EndReview(){diagnosticTime=null;diagnosticVision=null;}
        void LateUpdate()=>Step();
        public void Step()
        {
            if(library==null||plate==null)return;bool top=IsFrontmost;
            plate.enabled=atmosphere.enabled=top;if(!top)return;
            bool reduced=EdrathUiTheme.ReducedMotion;
            var p=Mouse.current?.position.ReadValue()??new Vector2(Screen.width*.5f,Screen.height*.5f);
            var target=new Vector2(Mathf.Clamp01(p.x/Mathf.Max(1,Screen.width))-.5f,Mathf.Clamp01(p.y/Mathf.Max(1,Screen.height))-.5f);
            pointer=reduced?Vector2.zero:Vector2.Lerp(pointer,target,1-Mathf.Exp(-3*Time.unscaledDeltaTime));
            var sampled=CinematicTimeline.Sample(library,PlaybackSeconds,reduced,CinematicPreferences.VisionMode);
            Frame=diagnosticVision.HasValue?new CinematicFrame(sampled.Region,sampled.LocalTime,Mathf.Clamp01(diagnosticVision.Value),sampled.Curtain,sampled.Zoom,sampled.Pan,sampled.Caption):sampled;
            var pair=Request(Frame.Region);bool ready=pair.Normal!=null&&pair.Ruin!=null;
            if(ready)
            {
                interfaceZoom=reduced?1:Mathf.Lerp(interfaceZoom,TargetZoom,1-Mathf.Exp(-6*Time.unscaledDeltaTime));
                var rendered=new CinematicFrame(Frame.Region,Frame.LocalTime,Frame.Vision,Frame.Curtain,Frame.Zoom*interfaceZoom,Frame.Pan,Frame.Caption);
                loadedRegion=Frame.Region;plate.SetPair(pair.Normal,pair.Ruin);plate.SetMotionMaps(pair.Masks);plate.SetFrame(rendered,CameraPan,library.Regions[Frame.Region],reduced,(float)PlaybackSeconds);
                atmosphere.SetFrame(Frame,library.Regions[Frame.Region],reduced,(float)PlaybackSeconds,pointer);
            }
            else plate.SetCurtain(1);
            // Preload only the following pair under the transition, then retire all other
            // owned regional textures. The shared original Veldrath painting is retained.
            int next=(Frame.Region+1)%library.Regions.Length;
            if(Frame.LocalTime>library.SecondsPerRegion-4)Request(next);
            retire.Clear();foreach(var entry in pairs)if(entry.Value.NormalLoad.isDone&&entry.Value.RuinLoad.isDone&&entry.Key!=Frame.Region&&(Frame.LocalTime<library.SecondsPerRegion-4||entry.Key!=next))retire.Add(entry.Key);
            foreach(int key in retire){Unload(pairs[key]);pairs.Remove(key);}
        }
        Pair Request(int index)
        {
            if(pairs.TryGetValue(index,out var pair))return pair;
            pair=new Pair();pairs.Add(index,pair);int currentGeneration=generation;
            var names=new[]{"Veldrath","Nivoria","XalKora","Ignaroth"};
            for(int m=0;m<4;m++){string suffix=(m<2?"normal":"mandato")+"_"+(m%2==0?"mask":"flow");pair.Masks[m]=Resources.Load<Texture2D>("UICinematic/ImportedMasks/"+names[index]+"_"+suffix);if(pair.Masks[m]==null)Debug.LogError("Missing imported motion map: "+names[index]+"_"+suffix);}
            var entry=library.Regions[index];pair.NormalLoad=Resources.LoadAsync<Texture2D>(entry.NormalResource);pair.RuinLoad=Resources.LoadAsync<Texture2D>(entry.RuinResource);
            void Complete(bool normal)
            {
                var texture=(normal?pair.NormalLoad.asset:pair.RuinLoad.asset) as Texture2D;
                if(currentGeneration!=generation||!pairs.TryGetValue(index,out var registered)||registered!=pair){if(texture!=null&&texture.name!="VeldrathGate"&&!pairs.ContainsKey(index))Resources.UnloadAsset(texture);return;}
                if(texture==null){Debug.LogError("Missing cinematic texture: "+(normal?entry.NormalResource:entry.RuinResource));return;}
                if(normal)pair.Normal=texture;else pair.Ruin=texture;
            }
            pair.NormalLoad.completed+=_=>Complete(true);pair.RuinLoad.completed+=_=>Complete(false);return pair;
        }
        static void Unload(Pair pair)
        {
            if(pair.Normal!=null&&pair.Normal.name!="VeldrathGate")Resources.UnloadAsset(pair.Normal);
            if(pair.Ruin!=null)Resources.UnloadAsset(pair.Ruin);
            foreach(var map in pair.Masks)if(map!=null)Resources.UnloadAsset(map);
        }
        void OnDestroy()
        {
            stages.Remove(this);if(stages.Count!=0)return;
            foreach(var pair in pairs.Values)Unload(pair);pairs.Clear();generation++;
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CinematicPlateGraphic : MaskableGraphic
    {
        public Texture2D Normal {get;private set;}public Texture2D Ruin {get;private set;}
        public override Texture mainTexture=>Normal!=null?Normal:Texture2D.blackTexture;
        Material owned;CinematicFrame frame;Vector2 pan;bool reduced;int region;
        public void Initialize()
        {
            var shader=Resources.Load<Shader>("UICinematic/CinematicPlate");if(shader==null)throw new InvalidOperationException("Cinematic UI shader missing");owned=new Material(shader){name="Edrath cinematic pair (runtime)"};material=owned;
        }
        public void SetMotionMaps(Texture2D[] maps)
        {owned.SetTexture("_NormalMask",maps[0]);owned.SetTexture("_NormalFlow",maps[1]);owned.SetTexture("_RuinMask",maps[2]);owned.SetTexture("_RuinFlow",maps[3]);}
        public void SetPair(Texture2D normal,Texture2D ruin)
        {
            if(Normal==normal&&Ruin==ruin)return;if(normal.width!=ruin.width||normal.height!=ruin.height)throw new InvalidOperationException("Registered cinematic pair dimensions differ");
            Normal=normal;Ruin=ruin;owned.SetTexture("_MainTex",Normal);owned.SetTexture("_RuinTex",Ruin);SetMaterialDirty();SetVerticesDirty();
        }
        public void SetFrame(CinematicFrame value,Vector2 cameraPan,CinematicRegion entry,bool reduce,float clock)
        {
            bool geometryChanged=frame.Zoom!=value.Zoom||pan!=cameraPan||region!=value.Region;frame=value;pan=cameraPan;region=value.Region;reduced=reduce;
            owned.SetFloat("_Vision",value.Vision);owned.SetFloat("_Curtain",value.Curtain);owned.SetFloat("_Clock",clock);owned.SetFloat("_Motion",reduce?0:1);owned.SetFloat("_Region",value.Region);owned.SetVector("_Water",entry.WaterBounds);owned.SetColor("_FogColor",entry.Atmosphere);
            if(geometryChanged)SetVerticesDirty();
        }
        public void SetCurtain(float value){if(owned!=null)owned.SetFloat("_Curtain",value);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(Normal==null)return;var r=GetPixelAdjustedRect();const int nx=72,ny=40;
            float ratio=Normal.width/(float)Normal.height,h=Mathf.Max(r.height,r.width/ratio),w=h*ratio;
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++)
            {
                var uv=new Vector2(x/(float)nx,y/(float)ny);float depth=CinematicTimeline.Depth(uv,region);
                float zoom=frame.Zoom+(reduced?0:depth*.022f);var point=new Vector2((uv.x-.5f)*w*zoom,(uv.y-.5f)*h*zoom)+r.center+new Vector2(pan.x*w,pan.y*h)*(.3f+depth*.7f);
                vh.AddVert(point,color,uv);
            }
            for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){int i=y*(nx+1)+x;vh.AddTriangle(i,i+nx+1,i+1);vh.AddTriangle(i+1,i+nx+1,i+nx+2);}
        }
        protected override void OnDestroy(){base.OnDestroy();if(owned!=null)Destroy(owned);}
    }
}
