Shader "Edrath/Prologue/OriginSky"
{
 Properties { _Horizon("Horizonte",Color)=(.57,.66,.61,1) _Zenith("Cenit",Color)=(.18,.34,.43,1) }
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
  Cull Off ZWrite Off
  Pass
  {
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _Horizon,_Zenith;
   struct A {float4 vertex:POSITION;}; struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
   V Vert(A a){V o;o.positionCS=TransformObjectToHClip(a.vertex.xyz);o.direction=a.vertex.xyz;return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   half4 Frag(V i):SV_Target
   {
    float3 d=normalize(i.direction);float h=saturate(d.y);
    float3 sky=lerp(_Horizon.rgb,_Zenith.rgb,pow(h,.55));
    float2 p=d.xz/(h+.24)*2.2+float2(_Time.y*.003,0);
    float cloud=Noise(p)*.6+Noise(p*2.1)*.27+Noise(p*4.3)*.13;
    float opacity=smoothstep(.53,.76,cloud)*smoothstep(0,.12,h)*.6;
    return half4(lerp(sky,float3(.78,.81,.73),opacity),1);
   }
   ENDHLSL
  }
 }
}
