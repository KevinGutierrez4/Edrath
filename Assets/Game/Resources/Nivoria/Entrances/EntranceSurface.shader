Shader "Edrath/Nivoria/EntranceSurface"
{
 Properties { [MainColor]_BaseColor("Tint",Color)=(1,1,1,1) _Atlas("Four materials",2D)="white"{} _Cell("Stone / Timber / Copper / Cloth",Float)=0 _Scale("Tiles per metre",Float)=.3 _Cull("Cull",Float)=2 }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  half4 _BaseColor;float _Cell,_Scale,_Cull;
  CBUFFER_END
  TEXTURE2D(_Atlas);SAMPLER(sampler_Atlas);
  ENDHLSL
  Pass
  {
   Tags {"LightMode"="UniversalForward"} Cull [_Cull]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   struct A{float4 position:POSITION;float3 normal:NORMAL;};
   struct V{float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A a){V v;v.world=TransformObjectToWorld(a.position.xyz);v.position=TransformWorldToHClip(v.world);v.normal=TransformObjectToWorldNormal(a.normal);v.fog=ComputeFogFactor(v.position.z);return v;}
   half3 Tile(float2 uv){float2 cell=float2(fmod(_Cell,2),1-floor(_Cell/2));if(_Cell>.5&&_Cell<1.5)uv=uv.yx;return SAMPLE_TEXTURE2D_GRAD(_Atlas,sampler_Atlas,cell*.5+.006+frac(uv)*.488,ddx(uv)*.488,ddy(uv)*.488).rgb;}
   half4 Frag(V v):SV_Target
   {
    half3 n=normalize(v.normal);float3 weights=pow(abs(n),6);weights/=max(.001,weights.x+weights.y+weights.z);
    half3 tex=Tile(v.world.zy*_Scale)*weights.x+Tile(v.world.xz*_Scale)*weights.y+Tile(v.world.xy*_Scale)*weights.z;
    half3 albedo=tex*_BaseColor.rgb;Light key=GetMainLight(TransformWorldToShadowCoord(v.world));
    half3 light=SampleSH(n)*.75+key.color*saturate(dot(n,key.direction))*lerp(.15,1,key.shadowAttenuation);
    #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
    InputData inputData=(InputData)0;inputData.positionWS=v.world;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.position);
    uint count=GetAdditionalLightsCount();LIGHT_LOOP_BEGIN(count)
    Light lamp=GetAdditionalLight(lightIndex,v.world);light+=lamp.color*saturate(dot(n,lamp.direction))*lamp.distanceAttenuation;
    LIGHT_LOOP_END
    #endif
    half3 view=normalize(GetWorldSpaceViewDir(v.world));half rim=pow(1-saturate(dot(n,view)),3)*.04;half frost=smoothstep(.78,.97,n.y)*.08;
    return half4(MixFog(albedo*max(light,half3(.22,.23,.24))+rim+frost,v.fog),1);
   }
   ENDHLSL
  }
  Pass
  {
   Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
   HLSLPROGRAM
   #pragma target 4.5
   #pragma vertex ShadowVert
   #pragma fragment ShadowFrag
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
   float3 _LightDirection,_LightPosition;
   struct A{float4 position:POSITION;float3 normal:NORMAL;};
   float4 ShadowVert(A a):SV_POSITION
   {
    float3 p=TransformObjectToWorld(a.position.xyz),n=TransformObjectToWorldNormal(a.normal);
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 direction=normalize(_LightPosition-p);
    #else
    float3 direction=_LightDirection;
    #endif
    float4 clip=TransformWorldToHClip(ApplyShadowBias(p,n,direction));
    #if UNITY_REVERSED_Z
    clip.z=min(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
    #else
    clip.z=max(clip.z,clip.w*UNITY_NEAR_CLIP_VALUE);
    #endif
    return clip;
   }
   half4 ShadowFrag():SV_Target{return 0;}
   ENDHLSL
  }
 }
}
