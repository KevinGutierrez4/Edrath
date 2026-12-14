Shader "Edrath/Combat/SpatialStatus3D"
{
 Properties { _Tint("Tint",Color)=(1,1,1,1) _Clock("Scaled clock",Float)=0 _Pattern("Spatial pattern",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+14" "RenderType"="Transparent" }
  Pass
  {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A { float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR; };
   struct V { float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 color:COLOR; };
   CBUFFER_START(UnityPerMaterial)
   float4 _Tint;float _Clock;float _Pattern;
   CBUFFER_END
   V Vert(A a) { V v;v.positionWS=TransformObjectToWorld(a.positionOS.xyz);v.positionCS=TransformWorldToHClip(v.positionWS);v.normalWS=TransformObjectToWorldNormal(a.normalOS);v.color=a.color*_Tint;return v; }
   half4 Frag(V v):SV_Target
   {
    float3 p=v.positionWS;
    float grain=sin(dot(p,float3(17.3,23.7,11.9))+_Clock*4)*sin(p.y*13-_Clock*2);
    float bands=sin(p.y*9+p.z*4-_Clock*3+_Pattern);
    float density=lerp(.72+.2*grain,.8+.16*bands,step(.5,frac(_Pattern*.31)));
    float lighting=.55+.45*abs(dot(normalize(v.normalWS),normalize(float3(.4,.8,-.3))));
    return half4(v.color.rgb*(lighting+.2)*density,saturate(v.color.a*density));
   }
   ENDHLSL
  }
 }
}
