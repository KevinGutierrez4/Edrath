Shader "Edrath/Nivoria/AscentHorizon"
{
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Background"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"} Cull Front ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct A{float4 p:POSITION;};struct V{float4 p:SV_POSITION;float3 direction:TEXCOORD0;};
   V Vert(A a){V v;v.p=TransformObjectToHClip(a.p.xyz);v.direction=a.p.xyz;return v;}
   half4 Frag(V v):SV_Target
   {
    float3 d=normalize(v.direction);float t=saturate(d.y*.8+.28);half3 low=half3(.48,.61,.72),high=half3(.12,.22,.34);
    float cloud=sin(d.x*23+d.z*17+sin(d.z*31)*.4)*sin(d.y*29+d.x*8);cloud=smoothstep(.05,.8,cloud)*.07;
    return half4(lerp(low,high,t)+cloud,1);
   }
   ENDHLSL
  }
 }
}
