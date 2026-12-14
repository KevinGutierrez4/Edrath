Shader "Edrath/Nivoria/SoftSettlementGround"
{
 Properties { [MainColor]_BaseColor("Color",Color)=(.3,.32,.31,1) _Stone("Paving",Float)=1 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"}
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;float _Stone;
   CBUFFER_END
   struct A{float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;};
   struct V{float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;half fog:TEXCOORD2;float4 color:COLOR;};
   V Vert(A a){V v;v.world=TransformObjectToWorld(a.p.xyz);v.p=TransformWorldToHClip(v.world);v.n=TransformObjectToWorldNormal(a.n);v.color=a.c;v.fog=ComputeFogFactor(v.p.z);return v;}
   float Hash(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x*p.y);}
   half4 Frag(V v):SV_Target
   {
    float2 q=v.world.xz*1.18;q.x+=floor(q.y)*.43;float2 cell=floor(q),local=frac(q);float edge=min(min(local.x,1-local.x),min(local.y,1-local.y));
    float variation=Hash(cell),grain=Hash(floor(v.world.xz*19));float face=smoothstep(.018,.075+variation*.025,edge);
    half3 color=_BaseColor.rgb*lerp(.93+grain*.08,lerp(.57,.88+variation*.22,face),_Stone);
    half3 normal=normalize(v.n);Light key=GetMainLight(TransformWorldToShadowCoord(v.world));half3 light=SampleSH(normal)*.65+key.color*(.3+.7*saturate(dot(normal,key.direction)))*lerp(.45,1,key.shadowAttenuation);
    #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
    InputData inputData=(InputData)0;inputData.positionWS=v.world;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.p);
    uint count=GetAdditionalLightsCount();LIGHT_LOOP_BEGIN(count)
    Light lamp=GetAdditionalLight(lightIndex,v.world);light+=lamp.color*saturate(dot(normal,lamp.direction))*lamp.distanceAttenuation;
    LIGHT_LOOP_END
    #endif
    float alpha=saturate(v.color.a)*lerp(.75,1,grain);
    return half4(MixFog(color*max(light,half3(.3,.32,.35)),v.fog),alpha);
   }
   ENDHLSL
  }
 }
}
