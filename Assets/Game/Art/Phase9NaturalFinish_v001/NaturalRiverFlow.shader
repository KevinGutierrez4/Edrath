Shader "Edrath/NaturalRiverFlow"
{
 Properties { _DeepColor("Deep water",Color)=(.035,.10,.105,1) _ShallowColor("Shallows",Color)=(.16,.23,.20,1) _FoamColor("Broken current",Color)=(.30,.38,.32,1) _FlowSpeed("Flow m/s",Float)=.48 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
  Pass
  {
   Name "RiverFlow" Tags {"LightMode"="UniversalForward"} Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _DeepColor,_ShallowColor,_FoamColor; float _FlowSpeed;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float fog:TEXCOORD1;};
   V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.uv=a.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   float Hash21(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash21(i),Hash21(i+float2(1,0)),f.x),lerp(Hash21(i+float2(0,1)),Hash21(i+1),f.x),f.y);}
   half4 Frag(V i):SV_Target
   {
    float t=_Time.y*_FlowSpeed;
    float x=floor((i.uv.x-t)*10)/10,y=floor(i.uv.y*72)/72;
    float shore=pow(saturate(abs(y-.5)*2),3);
    float bend=Noise(float2(x*.11,y*4))*2.6;
    float broad=Noise(float2(x*.28,y*5+bend));
    float fine=Noise(float2(x*.70,y*29+bend*1.5));
    float glint=smoothstep(.70,.94,fine)*(.055+shore*.12);
    float brokenFoam=smoothstep(.78,.95,Noise(float2(x*.36,y*53+bend)))*shore*.12;
    half3 color=lerp(_DeepColor.rgb,_ShallowColor.rgb,saturate(shore*.72+(broad-.5)*.13));
    color=lerp(color,_FoamColor.rgb,glint+brokenFoam);color+=(broad-.5)*.009;
    return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
 }
}
