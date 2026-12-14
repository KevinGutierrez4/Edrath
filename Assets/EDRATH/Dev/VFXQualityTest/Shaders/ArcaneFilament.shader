Shader "Edrath/Dev/VFXQuality/ArcaneFilament"
{
 Properties { _Clock("Laboratory clock",Float)=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha One
   ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Clock;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;half4 color:COLOR;};
   V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.world=TransformObjectToWorld(a.positionOS.xyz);o.uv=a.uv;o.color=a.color;return o;}
   half4 Frag(V i):SV_Target
   {
    if(i.uv.x>1.5){float r=length(float2(i.uv.x-2.5,i.uv.y-.5))*2;float fall=pow(saturate(1-r),3);float dither=frac(sin(dot(floor(i.positionCS.xy),float2(12.9898,78.233)))*43758.5453);return half4(i.color.rgb*1.6,max(0,fall*i.color.a+(dither-.5)/255));}
    float edge=pow(saturate(1-abs(i.uv.y*2-1)),.65);
    float flow=sin(i.uv.x*46-_Clock*13+sin(i.uv.x*17+_Clock*3)*1.3)*.5+.5;
    float vein=pow(saturate(flow),6);
    float grain=frac(sin(dot(floor(i.world*28),float3(12.97,78.23,34.51)))*43758.54);
    half a=saturate(i.color.a)*edge*lerp(.73,1,grain);
    half3 rgb=i.color.rgb*(.65+vein*.7)+i.color.rgb*pow(edge,8)*.28;
    return half4(rgb*2.8,a);
   }
   ENDHLSL
  }
 }
}
