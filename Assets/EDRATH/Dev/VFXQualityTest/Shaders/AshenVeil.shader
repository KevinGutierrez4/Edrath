Shader "Edrath/Dev/VFXQuality/AshenVeil"
{
 Properties { _Clock("Laboratory clock",Float)=0 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent"}
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Clock;
   CBUFFER_END
   struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.uv=a.uv;o.color=a.color;return o;}
   half4 Frag(V i):SV_Target
   {
    float2 p=i.uv*2-1;float edge=saturate(1-dot(p,p));
    float waves=sin(p.x*9+sin(p.y*7+_Clock)*2)*sin(p.y*8-_Clock*.7);
    float a=pow(edge,1.7)*saturate(.5+waves*.3)*i.color.a;
    return half4(i.color.rgb*(.75+edge*.25),a);
   }
   ENDHLSL
  }
 }
}
